using System.Collections.ObjectModel;
using System.Windows.Data;
using System.Windows.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CPTrace.Core.Abstractions;
using CPTrace.Core.Export;
using CPTrace.Core.Formatting;
using CPTrace.Core.Models;
using CPTrace.App.Services;

namespace CPTrace.App.ViewModels;

/// <summary>One bar in the Overview's "TVL distribution" card. BarPct is relative to the largest chain.</summary>
public sealed record ChainShareItem(string Name, double TvlUsd, double SharePct, double BarPct);

/// <summary>
/// One card in the Dashboard's Watchlist section. TvlUsd is null until the item's data has
/// arrived (or if it's no longer listed); Change1dPct is only known for protocols.
/// </summary>
public sealed record WatchCardItem(WatchKind Kind, string Key, string Name, double? TvlUsd, double? Change1dPct, string? LogoUrl)
{
    public string KindLabel => Kind == WatchKind.Chain ? "CHAIN" : "PROTOCOL";
}

public sealed partial class DashboardViewModel : ObservableObject
{
    private const int DistributionCount = 8;

    // Master map of one row per chain ever seen, independent of the current search filter —
    // used both to back the filtered `Chains` view and to compute global health stats.
    private readonly Dictionary<string, ChainRowViewModel> _rowsBySlug = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dispatcher _dispatcher;
    private readonly ITvlDataProvider _dataProvider;
    private readonly IRpcEndpointStore _rpcEndpointStore;
    private readonly IWatchlistStore _watchlist;
    private readonly ExportService _exportService;
    private List<Chain> _allChains = new();
    private Dictionary<string, Protocol> _protocolsBySlug = new(StringComparer.OrdinalIgnoreCase);

    public ObservableCollection<ChainRowViewModel> Chains { get; } = new();

    public ObservableCollection<ChainShareItem> Distribution { get; } = new();

    public ObservableCollection<WatchCardItem> Watchlist { get; } = new();

    [ObservableProperty]
    private bool _hasWatchlist;

    [ObservableProperty]
    private string _summaryText = "Loading the latest TVL across all chains…";

    [ObservableProperty]
    private string _topChainName = "—";

    [ObservableProperty]
    private double _topChainSharePct;

    [ObservableProperty]
    private double _top5SharePct;

    [ObservableProperty]
    private double _top10SharePct;

    [ObservableProperty]
    private bool _isLoading = true;

    [ObservableProperty]
    private bool _isRefreshing;

    [ObservableProperty]
    private string _searchText = string.Empty;

    [ObservableProperty]
    private DateTimeOffset? _lastUpdatedAt;

    [ObservableProperty]
    private double _totalTvlUsd;

    [ObservableProperty]
    private int _chainsTrackedCount;

    [ObservableProperty]
    private int _chainsOnlineCount;

    [ObservableProperty]
    private int _chainsDownCount;

    public event Action<object>? NavigationRequested;

    public DashboardViewModel(
        IMarketDataFeed marketDataFeed,
        IRpcHealthFeed rpcHealthFeed,
        ITvlDataProvider dataProvider,
        IRpcEndpointStore rpcEndpointStore,
        IWatchlistStore watchlist,
        ExportService exportService)
    {
        _dispatcher = System.Windows.Application.Current!.Dispatcher;
        _exportService = exportService;
        _dataProvider = dataProvider;
        _rpcEndpointStore = rpcEndpointStore;
        _watchlist = watchlist;

        marketDataFeed.ChainsUpdated += OnChainsUpdated;
        marketDataFeed.ProtocolsUpdated += OnProtocolsUpdated;
        rpcHealthFeed.HealthUpdated += OnHealthUpdated;
        _watchlist.WatchlistChanged += (_, _) => _dispatcher.BeginInvoke(RebuildWatchlist);
        RebuildWatchlist();
    }

    private void OnProtocolsUpdated(object? sender, IReadOnlyList<Protocol> protocols)
    {
        var bySlug = new Dictionary<string, Protocol>(StringComparer.OrdinalIgnoreCase);
        foreach (var protocol in protocols)
        {
            bySlug.TryAdd(protocol.Slug, protocol);
        }

        _dispatcher.BeginInvoke(() =>
        {
            _protocolsBySlug = bySlug;
            RebuildWatchlist();
        });
    }

    /// <summary>Rebuilds the Watchlist cards and the chain rows' star state from the saved watchlist.</summary>
    private void RebuildWatchlist()
    {
        var items = _watchlist.GetWatchlist();

        Watchlist.Clear();
        foreach (var item in items)
        {
            if (item.Kind == WatchKind.Chain)
            {
                var chain = _allChains.FirstOrDefault(c => string.Equals(c.Slug, item.Key, StringComparison.OrdinalIgnoreCase));
                Watchlist.Add(new WatchCardItem(item.Kind, item.Key, chain?.Name ?? item.Name, chain?.TvlUsd, null, null));
            }
            else
            {
                _protocolsBySlug.TryGetValue(item.Key, out var protocol);
                Watchlist.Add(new WatchCardItem(item.Kind, item.Key, protocol?.Name ?? item.Name,
                    protocol?.TvlUsd, protocol?.Change1dPct, protocol?.LogoUrl));
            }
        }

        HasWatchlist = Watchlist.Count > 0;

        var watchedChains = items.Where(i => i.Kind == WatchKind.Chain).Select(i => i.Key)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
        foreach (var row in _rowsBySlug.Values)
        {
            row.IsWatched = watchedChains.Contains(row.Slug);
        }
    }

    [RelayCommand]
    private async Task ToggleWatchAsync(ChainRowViewModel? row)
    {
        if (row is not null)
        {
            await _watchlist.ToggleAsync(WatchKind.Chain, row.Slug, row.Name);
        }
    }

    [RelayCommand]
    private async Task UnwatchAsync(WatchCardItem? item)
    {
        if (item is not null)
        {
            await _watchlist.ToggleAsync(item.Kind, item.Key, item.Name);
        }
    }

    [RelayCommand]
    private void OpenWatchItem(WatchCardItem? item)
    {
        if (item is null)
        {
            return;
        }

        if (item.Kind == WatchKind.Chain)
        {
            var chain = _allChains.FirstOrDefault(c => string.Equals(c.Slug, item.Key, StringComparison.OrdinalIgnoreCase));
            if (chain is not null)
            {
                NavigationRequested?.Invoke(new ChainDetailViewModel(chain, _dataProvider, _rpcEndpointStore));
            }
        }
        else if (_protocolsBySlug.TryGetValue(item.Key, out var protocol))
        {
            NavigationRequested?.Invoke(new ProtocolDetailViewModel(protocol, _dataProvider));
        }
    }

    partial void OnSearchTextChanged(string value) => ApplyFilter();

    private void OnChainsUpdated(object? sender, IReadOnlyList<Chain> chains)
    {
        _dispatcher.BeginInvoke(() =>
        {
            _allChains = chains.ToList();

            foreach (var chain in _allChains)
            {
                if (_rowsBySlug.TryGetValue(chain.Slug, out var row))
                {
                    row.UpdateTvl(chain);
                }
                else
                {
                    _rowsBySlug[chain.Slug] = new ChainRowViewModel(chain);
                }
            }

            TotalTvlUsd = _allChains.Sum(c => c.TvlUsd);
            ChainsTrackedCount = _allChains.Count;
            UpdateRankingsAndConcentration();
            RebuildWatchlist();

            ApplyFilter();

            LastUpdatedAt = DateTimeOffset.Now;
            IsLoading = false;
        });
    }

    private void UpdateRankingsAndConcentration()
    {
        var byTvl = _allChains.OrderByDescending(c => c.TvlUsd).ToList();
        var total = TotalTvlUsd;
        double Share(double tvl) => total > 0 ? tvl / total * 100 : 0;

        for (var i = 0; i < byTvl.Count; i++)
        {
            var row = _rowsBySlug[byTvl[i].Slug];
            row.Rank = i + 1;
            row.SharePct = Share(byTvl[i].TvlUsd);
        }

        if (byTvl.Count == 0)
        {
            return;
        }

        var top = byTvl[0];
        TopChainName = top.Name;
        TopChainSharePct = Share(top.TvlUsd);
        Top5SharePct = Share(byTvl.Take(5).Sum(c => c.TvlUsd));
        Top10SharePct = Share(byTvl.Take(10).Sum(c => c.TvlUsd));
        SummaryText = $"{CompactNumberFormatter.FormatUsd(total)} locked across {byTvl.Count:N0} chains. " +
                      $"{top.Name} leads with {TopChainSharePct:0.0}% of all TVL, and the top 10 chains hold {Top10SharePct:0.0}%.";

        Distribution.Clear();
        foreach (var chain in byTvl.Take(DistributionCount))
        {
            Distribution.Add(new ChainShareItem(
                chain.Name, chain.TvlUsd, Share(chain.TvlUsd), top.TvlUsd > 0 ? chain.TvlUsd / top.TvlUsd * 100 : 0));
        }
    }

    private void ApplyFilter()
    {
        IEnumerable<Chain> filtered = _allChains;

        if (!string.IsNullOrWhiteSpace(SearchText))
        {
            filtered = filtered.Where(c => c.Name.Contains(SearchText, StringComparison.OrdinalIgnoreCase));
        }

        var ordered = filtered
            .OrderByDescending(c => c.TvlUsd)
            .Select(c => _rowsBySlug[c.Slug])
            .ToList();

        for (var i = Chains.Count - 1; i >= 0; i--)
        {
            if (!ordered.Contains(Chains[i]))
            {
                Chains.RemoveAt(i);
            }
        }

        for (var i = 0; i < ordered.Count; i++)
        {
            if (i >= Chains.Count || !ReferenceEquals(Chains[i], ordered[i]))
            {
                var existingIndex = Chains.IndexOf(ordered[i]);
                if (existingIndex < 0)
                {
                    Chains.Insert(i, ordered[i]);
                }
                else if (existingIndex != i)
                {
                    Chains.Move(existingIndex, i);
                }
            }
        }
    }

    private void OnHealthUpdated(object? sender, ChainHealth health)
    {
        _dispatcher.BeginInvoke(() =>
        {
            if (_rowsBySlug.TryGetValue(health.ChainSlug, out var row))
            {
                row.UpdateHealth(health);
            }

            ChainsOnlineCount = _rowsBySlug.Values.Count(r => r.Health is HealthStatus.Online or HealthStatus.Slow);
            ChainsDownCount = _rowsBySlug.Values.Count(r => r.Health == HealthStatus.Down);
        });
    }

    [RelayCommand]
    private void ViewDetails(ChainRowViewModel? row)
    {
        if (row is null)
        {
            return;
        }

        var chain = _allChains.FirstOrDefault(c => string.Equals(c.Slug, row.Slug, StringComparison.OrdinalIgnoreCase));
        if (chain is null)
        {
            return;
        }

        NavigationRequested?.Invoke(new ChainDetailViewModel(chain, _dataProvider, _rpcEndpointStore));
    }

    private static readonly ExportColumn<ChainRowViewModel>[] ExportColumns =
    {
        new("Rank", "rank", c => c.Rank),
        new("Chain", "name", c => c.Name),
        new("Token", "tokenSymbol", c => c.TokenSymbol),
        new("TVL (USD)", "tvlUsd", c => c.TvlUsd, 2),
        new("Share of total TVL (%)", "sharePct", c => c.SharePct, 4),
        new("EVM", "isEvm", c => c.IsEvm),
        new("EVM chain ID", "evmChainId", c => c.EvmChainId),
        new("RPC status", "rpcStatus", c => c.Health.ToString()),
        new("RPC latency (ms)", "rpcLatencyMs", c => c.LatencyMs),
        new("Watched", "watched", c => c.IsWatched),
    };

    /// <summary>
    /// Exports exactly what's on screen: the search-filtered chains, read through the default
    /// collection view so a column-header sort (which sorts the view, not the collection) is
    /// reflected in the file's row order. Parameter is "Csv" or "Json".
    /// </summary>
    [RelayCommand]
    private void Export(string format)
    {
        _exportService.Export(Enum.Parse<ExportFormat>(format), new ExportDataset<ChainRowViewModel>
        {
            Dataset = "chains",
            Columns = ExportColumns,
            Rows = CollectionViewSource.GetDefaultView(Chains).Cast<ChainRowViewModel>().ToList(),
            Filters = new Dictionary<string, string?> { ["search"] = SearchText },
        }, "chains");
    }

    [RelayCommand]
    private async Task RefreshAsync()
    {
        if (IsRefreshing)
        {
            return;
        }

        IsRefreshing = true;
        try
        {
            var chains = await _dataProvider.GetChainsAsync();
            OnChainsUpdated(this, chains);
        }
        catch (Exception)
        {
            // Transient failure — the background poller will retry on its own schedule anyway.
        }
        finally
        {
            IsRefreshing = false;
        }
    }
}
