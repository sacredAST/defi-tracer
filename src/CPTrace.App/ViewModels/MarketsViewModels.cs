using System.Collections.ObjectModel;
using System.Windows.Data;
using System.Windows.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CPTrace.App.Services;
using CPTrace.Core.Abstractions;
using CPTrace.Core.Export;
using CPTrace.Core.Models;
using CPTrace.Data.Persistence;

namespace CPTrace.App.ViewModels;

/// <summary>A page that fetches its data on first display (its view calls this from Loaded).</summary>
public interface ILazyPage
{
    Task EnsureLoadedAsync();
}

/// <summary>Holds the three Markets pages so MainViewModel takes one dependency.</summary>
public sealed class MarketsViewModel
{
    public MarketsViewModel(StablecoinsViewModel stablecoins, YieldsViewModel yields, DexsViewModel dexs)
    {
        Stablecoins = stablecoins;
        Yields = yields;
        Dexs = dexs;
    }

    public StablecoinsViewModel Stablecoins { get; }

    public YieldsViewModel Yields { get; }

    public DexsViewModel Dexs { get; }
}

/// <summary>
/// Shared plumbing for a Markets table: fetched on first visit, then re-fetched quietly in the
/// background every <see cref="AppSettings.MarketsRefreshMinutes"/> (pages never opened are never
/// fetched — Yields alone is ~10 MB), filtered client-side, refreshed on demand, exported in
/// on-screen order.
/// </summary>
public abstract partial class MarketPageViewModel<TRow> : ObservableObject, ILazyPage
{
    private readonly ExportService _exportService;
    private readonly SettingsService _settingsService;
    private readonly DispatcherTimer _autoRefreshTimer;
    private IReadOnlyList<TRow> _all = Array.Empty<TRow>();
    private bool _loadStarted;
    private bool _isFetching;
    private DateTimeOffset _lastAttemptAt;

    protected MarketPageViewModel(ExportService exportService, SettingsService settingsService)
    {
        _exportService = exportService;
        _settingsService = settingsService;

        // Check once a minute rather than arming a timer per interval, so a new interval chosen
        // in Settings takes effect without any wiring between the two.
        _autoRefreshTimer = new DispatcherTimer(DispatcherPriority.Background) { Interval = TimeSpan.FromMinutes(1) };
        _autoRefreshTimer.Tick += async (_, _) => await AutoRefreshIfDueAsync();
    }

    public ObservableCollection<TRow> Items { get; } = new();

    [ObservableProperty]
    private string _searchText = string.Empty;

    [ObservableProperty]
    private bool _isLoading;

    [ObservableProperty]
    private string? _errorMessage;

    [ObservableProperty]
    private DateTimeOffset? _lastUpdatedAt;

    [ObservableProperty]
    private int _shownCount;

    protected IReadOnlyList<TRow> All => _all;

    protected abstract string Dataset { get; }

    protected abstract string DisplayName { get; }

    protected abstract IReadOnlyList<ExportColumn<TRow>> ExportColumns { get; }

    protected abstract Task<IReadOnlyList<TRow>> FetchAsync();

    protected abstract bool Matches(TRow row, string query);

    /// <summary>Extra filters beyond search (toggles, minimums); default accepts all.</summary>
    protected virtual bool PassesFilters(TRow row) => true;

    /// <summary>Recompute KPI cards from the full (unfiltered) data set.</summary>
    protected abstract void UpdateSummary(IReadOnlyList<TRow> all);

    protected virtual IReadOnlyDictionary<string, string?> ActiveFilters => new Dictionary<string, string?> { ["search"] = SearchText };

    partial void OnSearchTextChanged(string value) => ApplyFilter();

    /// <summary>Called from the view's Loaded event; only the first call fetches.</summary>
    public Task EnsureLoadedAsync() => _loadStarted ? Task.CompletedTask : RefreshAsync();

    [RelayCommand]
    private async Task RefreshAsync()
    {
        if (_isFetching)
        {
            return;
        }

        _loadStarted = true;
        _autoRefreshTimer.Start();
        IsLoading = true;
        ErrorMessage = null;
        try
        {
            await FetchAndApplyAsync();
        }
        catch (Exception ex) when (IsFetchFailure(ex))
        {
            ErrorMessage = $"Couldn't load {DisplayName} from DefiLlama. Check your connection or proxy, then Refresh.";
        }
        finally
        {
            IsLoading = false;
        }
    }

    /// <summary>
    /// Background tick: silent — no loading overlay over the table and no error banner; on
    /// failure the current rows stay and the next attempt waits a full interval.
    /// </summary>
    private async Task AutoRefreshIfDueAsync()
    {
        var interval = TimeSpan.FromMinutes(AppSettings.NormalizeMarketsRefreshMinutes(_settingsService.Settings.MarketsRefreshMinutes));
        if (!_loadStarted || _isFetching || DateTimeOffset.Now - _lastAttemptAt < interval)
        {
            return;
        }

        try
        {
            await FetchAndApplyAsync();
            ErrorMessage = null;  // a good background fetch clears a stale failure banner
        }
        catch (Exception ex) when (IsFetchFailure(ex))
        {
            System.Diagnostics.Debug.WriteLine($"Auto-refresh of {DisplayName} failed: {ex.Message}");
        }
    }

    private async Task FetchAndApplyAsync()
    {
        _isFetching = true;
        _lastAttemptAt = DateTimeOffset.Now;
        try
        {
            _all = await FetchAsync();
            LastUpdatedAt = DateTimeOffset.Now;
            UpdateSummary(_all);
            ApplyFilter();
        }
        finally
        {
            _isFetching = false;
        }
    }

    private static bool IsFetchFailure(Exception ex) =>
        ex is System.Net.Http.HttpRequestException or TaskCanceledException or System.Text.Json.JsonException;

    protected void ApplyFilter()
    {
        var query = SearchText.Trim();
        Items.Clear();
        foreach (var row in _all.Where(r => (query.Length == 0 || Matches(r, query)) && PassesFilters(r)))
        {
            Items.Add(row);
        }

        ShownCount = Items.Count;
    }

    [RelayCommand]
    private void Export(string format)
    {
        _exportService.Export(Enum.Parse<ExportFormat>(format), new ExportDataset<TRow>
        {
            Dataset = Dataset,
            Columns = ExportColumns,
            Rows = CollectionViewSource.GetDefaultView(Items).Cast<TRow>().ToList(),
            Filters = ActiveFilters,
        }, DisplayName);
    }

    protected static bool Has(string? value, string query) =>
        value is not null && value.Contains(query, StringComparison.OrdinalIgnoreCase);
}

public sealed partial class StablecoinsViewModel : MarketPageViewModel<Stablecoin>
{
    private readonly IMarketsDataProvider _provider;

    public StablecoinsViewModel(IMarketsDataProvider provider, ExportService exportService, SettingsService settingsService) : base(exportService, settingsService)
    {
        _provider = provider;
    }

    [ObservableProperty]
    private double _totalCirculatingUsd;

    [ObservableProperty]
    private double? _totalChange7dPct;

    [ObservableProperty]
    private string _leaderName = "—";

    [ObservableProperty]
    private double _leaderSharePct;

    [ObservableProperty]
    private int _depeggedCount;

    [ObservableProperty]
    private int _coinCount;

    /// <summary>USD stablecoins more than this far from $1 count as off-peg.</summary>
    public const double DepegThresholdPct = 1;

    protected override string Dataset => "stablecoins";

    protected override string DisplayName => "stablecoins";

    protected override IReadOnlyList<ExportColumn<Stablecoin>> ExportColumns { get; } = new ExportColumn<Stablecoin>[]
    {
        new("Name", "name", s => s.Name),
        new("Symbol", "symbol", s => s.Symbol),
        new("Peg type", "pegType", s => s.PegType),
        new("Peg mechanism", "pegMechanism", s => s.PegMechanism),
        new("Price (USD)", "priceUsd", s => s.Price, 6),
        new("Peg deviation (%)", "pegDeviationPct", s => s.PegDeviationPct, 4),
        new("Circulating (USD)", "circulatingUsd", s => s.CirculatingUsd, 2),
        new("24h supply change (%)", "change1dPct", s => s.Change1dPct, 2),
        new("7d supply change (%)", "change7dPct", s => s.Change7dPct, 2),
        new("30d supply change (%)", "change30dPct", s => s.Change30dPct, 2),
        new("Chain count", "chainCount", s => s.ChainCount),
    };

    protected override Task<IReadOnlyList<Stablecoin>> FetchAsync() => _provider.GetStablecoinsAsync();

    protected override bool Matches(Stablecoin row, string query) =>
        Has(row.Name, query) || Has(row.Symbol, query) || Has(row.PegMechanism, query);

    protected override void UpdateSummary(IReadOnlyList<Stablecoin> all)
    {
        CoinCount = all.Count;
        TotalCirculatingUsd = all.Sum(s => s.CirculatingUsd);

        // Total 7d change, reconstructed from each coin's own change.
        var weekAgo = all.Where(s => s.Change7dPct is not null).Sum(s => s.CirculatingUsd / (1 + s.Change7dPct!.Value / 100));
        var nowMatched = all.Where(s => s.Change7dPct is not null).Sum(s => s.CirculatingUsd);
        TotalChange7dPct = weekAgo > 0 ? (nowMatched / weekAgo - 1) * 100 : null;

        var leader = all.FirstOrDefault();
        LeaderName = leader?.Symbol ?? "—";
        LeaderSharePct = leader is not null && TotalCirculatingUsd > 0 ? leader.CirculatingUsd / TotalCirculatingUsd * 100 : 0;

        // Only coins large enough to matter; tiny ones often carry stale prices.
        DepeggedCount = all.Count(s => s.CirculatingUsd >= 10_000_000 && s.PegDeviationPct is double d && Math.Abs(d) >= DepegThresholdPct);
    }
}

public sealed partial class YieldsViewModel : MarketPageViewModel<YieldPool>
{
    /// <summary>Pools below this TVL are dropped at load time (there are ~15k pools in total).</summary>
    private const double LoadMinTvlUsd = 1_000_000;

    private readonly IMarketsDataProvider _provider;

    public YieldsViewModel(IMarketsDataProvider provider, ExportService exportService, SettingsService settingsService) : base(exportService, settingsService)
    {
        _provider = provider;
    }

    public IReadOnlyList<string> MinTvlOptions { get; } = new[] { "$1M+", "$10M+", "$100M+" };

    [ObservableProperty]
    private string _selectedMinTvl = "$10M+";

    [ObservableProperty]
    private bool _stablecoinsOnly;

    [ObservableProperty]
    private bool _noIlRiskOnly;

    [ObservableProperty]
    private int _poolCount;

    [ObservableProperty]
    private double _totalTvlUsd;

    [ObservableProperty]
    private double? _medianApy;

    [ObservableProperty]
    private YieldPool? _bestStablePool;

    partial void OnSelectedMinTvlChanged(string value) => ApplyFilter();

    partial void OnStablecoinsOnlyChanged(bool value) => ApplyFilter();

    partial void OnNoIlRiskOnlyChanged(bool value) => ApplyFilter();

    private double MinTvl => SelectedMinTvl switch
    {
        "$100M+" => 100_000_000,
        "$10M+" => 10_000_000,
        _ => 1_000_000,
    };

    protected override string Dataset => "yields";

    protected override string DisplayName => "yield pools";

    protected override IReadOnlyDictionary<string, string?> ActiveFilters => new Dictionary<string, string?>
    {
        ["search"] = SearchText,
        ["minTvl"] = SelectedMinTvl,
        ["stablecoinsOnly"] = StablecoinsOnly ? "true" : null,
        ["noImpermanentLossRisk"] = NoIlRiskOnly ? "true" : null,
    };

    protected override IReadOnlyList<ExportColumn<YieldPool>> ExportColumns { get; } = new ExportColumn<YieldPool>[]
    {
        new("Pool", "symbol", p => p.Symbol),
        new("Pool note", "poolMeta", p => p.PoolMeta),
        new("Project", "project", p => p.Project),
        new("Chain", "chain", p => p.Chain),
        new("TVL (USD)", "tvlUsd", p => p.TvlUsd, 2),
        new("APY (%)", "apyPct", p => p.Apy, 4),
        new("Base APY (%)", "apyBasePct", p => p.ApyBase, 4),
        new("Reward APY (%)", "apyRewardPct", p => p.ApyReward, 4),
        new("30d mean APY (%)", "apyMean30dPct", p => p.ApyMean30d, 4),
        new("7d APY change (pts)", "apyChange7d", p => p.ApyChange7d, 4),
        new("Stablecoin pool", "stablecoin", p => p.IsStablecoin),
        new("IL risk", "ilRisk", p => p.IlRisk),
        new("DefiLlama pool ID", "poolId", p => p.PoolId),
    };

    protected override Task<IReadOnlyList<YieldPool>> FetchAsync() => _provider.GetYieldPoolsAsync(LoadMinTvlUsd);

    protected override bool Matches(YieldPool row, string query) =>
        Has(row.Symbol, query) || Has(row.Project, query) || Has(row.Chain, query) || Has(row.PoolMeta, query);

    protected override bool PassesFilters(YieldPool row) =>
        row.TvlUsd >= MinTvl && (!StablecoinsOnly || row.IsStablecoin) && (!NoIlRiskOnly || row.IlRisk == "no");

    protected override void UpdateSummary(IReadOnlyList<YieldPool> all)
    {
        PoolCount = all.Count;
        TotalTvlUsd = all.Sum(p => p.TvlUsd);

        var apys = all.Where(p => p.Apy is > 0).Select(p => p.Apy!.Value).OrderBy(a => a).ToList();
        MedianApy = apys.Count == 0 ? null : apys[apys.Count / 2];

        // Best stablecoin yield among large, no-IL pools — a sane "safe-ish" headline number.
        BestStablePool = all
            .Where(p => p.IsStablecoin && p.IlRisk == "no" && p.TvlUsd >= 50_000_000 && p.Apy is > 0 and < 100)
            .MaxBy(p => p.Apy);
    }
}

public sealed partial class DexsViewModel : MarketPageViewModel<DexVolume>
{
    private readonly IMarketsDataProvider _provider;

    public DexsViewModel(IMarketsDataProvider provider, ExportService exportService, SettingsService settingsService) : base(exportService, settingsService)
    {
        _provider = provider;
    }

    [ObservableProperty]
    private double _total24hUsd;

    [ObservableProperty]
    private double _total7dUsd;

    [ObservableProperty]
    private double? _change1dPct;

    [ObservableProperty]
    private string _leaderName = "—";

    [ObservableProperty]
    private double _leaderSharePct;

    [ObservableProperty]
    private int _dexCount;

    protected override string Dataset => "dex-volumes";

    protected override string DisplayName => "DEXs";

    protected override IReadOnlyList<ExportColumn<DexVolume>> ExportColumns { get; } = new ExportColumn<DexVolume>[]
    {
        new("DEX", "name", d => d.Name),
        new("Slug", "slug", d => d.Slug),
        new("24h volume (USD)", "volume24hUsd", d => d.Volume24hUsd, 2),
        new("7d volume (USD)", "volume7dUsd", d => d.Volume7dUsd, 2),
        new("30d volume (USD)", "volume30dUsd", d => d.Volume30dUsd, 2),
        new("24h change (%)", "change1dPct", d => d.Change1dPct, 2),
        new("7d change (%)", "change7dPct", d => d.Change7dPct, 2),
        new("Chain count", "chainCount", d => d.Chains.Count),
        new("Chains", "chains", d => d.Chains),
    };

    protected override async Task<IReadOnlyList<DexVolume>> FetchAsync()
    {
        var overview = await _provider.GetDexOverviewAsync();
        Total24hUsd = overview.Total24hUsd;
        Total7dUsd = overview.Total7dUsd;
        Change1dPct = overview.Change1dPct;
        return overview.Dexs;
    }

    protected override bool Matches(DexVolume row, string query) =>
        Has(row.Name, query) || row.Chains.Any(c => Has(c, query));

    protected override void UpdateSummary(IReadOnlyList<DexVolume> all)
    {
        DexCount = all.Count;
        var leader = all.FirstOrDefault();
        LeaderName = leader?.Name ?? "—";
        LeaderSharePct = leader is not null && Total24hUsd > 0 ? leader.Volume24hUsd / Total24hUsd * 100 : 0;
    }
}
