using System.Collections.ObjectModel;
using System.Windows.Data;
using System.Windows.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CPTrace.Core.Abstractions;
using CPTrace.Core.Export;
using CPTrace.Core.Models;
using CPTrace.App.Services;

namespace CPTrace.App.ViewModels;

public sealed partial class ProtocolsViewModel : ObservableObject
{
    private const string AllCategories = "All categories";

    private readonly Dispatcher _dispatcher;
    private readonly ITvlDataProvider _dataProvider;
    private readonly IWatchlistStore _watchlist;
    private List<ProtocolRowViewModel> _all = new();

    public ObservableCollection<ProtocolRowViewModel> Protocols { get; } = new();

    public ObservableCollection<string> Categories { get; } = new() { AllCategories };

    [ObservableProperty]
    private string _searchText = string.Empty;

    [ObservableProperty]
    private string _selectedCategory = AllCategories;

    [ObservableProperty]
    private bool _isLoading = true;

    [ObservableProperty]
    private int _protocolCount;

    [ObservableProperty]
    private double _totalTvlUsd;

    [ObservableProperty]
    private Protocol? _topGainer;

    [ObservableProperty]
    private Protocol? _topLoser;

    /// <summary>
    /// Movers only count protocols at or above this TVL — below it, a few dollars moving in or
    /// out of a near-empty pool shows up as a meaningless +4,000% "gainer".
    /// </summary>
    public const double MoverMinTvlUsd = 10_000_000;

    public event Action<object>? NavigationRequested;

    private readonly ExportService _exportService;

    public ProtocolsViewModel(IMarketDataFeed marketDataFeed, ITvlDataProvider dataProvider, IWatchlistStore watchlist, ExportService exportService)
    {
        _dispatcher = System.Windows.Application.Current!.Dispatcher;
        _exportService = exportService;
        _dataProvider = dataProvider;
        _watchlist = watchlist;
        marketDataFeed.ProtocolsUpdated += OnProtocolsUpdated;
        _watchlist.WatchlistChanged += (_, _) => _dispatcher.BeginInvoke(SyncWatchedFlags);
    }

    partial void OnSearchTextChanged(string value) => ApplyFilter();

    partial void OnSelectedCategoryChanged(string value) => ApplyFilter();

    private void OnProtocolsUpdated(object? sender, IReadOnlyList<Protocol> protocols)
    {
        _dispatcher.BeginInvoke(() =>
        {
            _all = protocols.Select(p => new ProtocolRowViewModel(p)).ToList();
            SyncWatchedFlags();
            IsLoading = false;

            var categories = _all
                .Select(p => p.Category)
                .Where(c => !string.IsNullOrWhiteSpace(c))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .OrderBy(c => c, StringComparer.OrdinalIgnoreCase)
                .ToList();

            var previousSelection = SelectedCategory;
            Categories.Clear();
            Categories.Add(AllCategories);
            foreach (var category in categories)
            {
                Categories.Add(category!);
            }

            SelectedCategory = Categories.Contains(previousSelection) ? previousSelection : AllCategories;

            ApplyFilter();
        });
    }

    private void SyncWatchedFlags()
    {
        var watched = _watchlist.GetWatchlist()
            .Where(w => w.Kind == WatchKind.Protocol)
            .Select(w => w.Key)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        foreach (var row in _all)
        {
            row.IsWatched = watched.Contains(row.Slug);
        }
    }

    private void ApplyFilter()
    {
        IEnumerable<ProtocolRowViewModel> filtered = _all;

        if (!string.IsNullOrWhiteSpace(SearchText))
        {
            filtered = filtered.Where(p =>
                p.Name.Contains(SearchText, StringComparison.OrdinalIgnoreCase) ||
                (p.Category?.Contains(SearchText, StringComparison.OrdinalIgnoreCase) ?? false));
        }

        if (!string.IsNullOrEmpty(SelectedCategory) && SelectedCategory != AllCategories)
        {
            filtered = filtered.Where(p => string.Equals(p.Category, SelectedCategory, StringComparison.OrdinalIgnoreCase));
        }

        var ordered = filtered.OrderByDescending(p => p.TvlUsd).ToList();

        Protocols.Clear();
        foreach (var protocol in ordered)
        {
            Protocols.Add(protocol);
        }

        ProtocolCount = ordered.Count;
        TotalTvlUsd = ordered.Sum(p => p.TvlUsd);

        var movers = ordered.Where(p => p.TvlUsd >= MoverMinTvlUsd && p.Change1dPct is not null).ToList();
        TopGainer = movers.Where(p => p.Change1dPct > 0).MaxBy(p => p.Change1dPct)?.Protocol;
        TopLoser = movers.Where(p => p.Change1dPct < 0).MinBy(p => p.Change1dPct)?.Protocol;
    }

    [RelayCommand]
    private async Task ToggleWatchAsync(ProtocolRowViewModel? row)
    {
        if (row is not null)
        {
            row.IsWatched = await _watchlist.ToggleAsync(WatchKind.Protocol, row.Slug, row.Name);
        }
    }

    private static readonly ExportColumn<ProtocolRowViewModel>[] ExportColumns =
    {
        new("Protocol", "name", p => p.Name),
        new("Slug", "slug", p => p.Slug),
        new("Category", "category", p => p.Category),
        new("TVL (USD)", "tvlUsd", p => p.TvlUsd, 2),
        new("24h change (%)", "change1dPct", p => p.Change1dPct, 2),
        new("7d change (%)", "change7dPct", p => p.Change7dPct, 2),
        new("Chain count", "chainCount", p => p.Chains.Count),
        new("Chains", "chains", p => p.Chains),
        new("Website", "url", p => p.Protocol.Url),
        new("Watched", "watched", p => p.IsWatched),
    };

    /// <summary>
    /// Exports exactly what's on screen: the search/category-filtered rows, read through the
    /// default collection view so a column-header sort (which sorts the view, not the
    /// collection) is reflected in the file's row order. Parameter is "Csv" or "Json".
    /// </summary>
    [RelayCommand]
    private void Export(string format)
    {
        _exportService.Export(Enum.Parse<ExportFormat>(format), new ExportDataset<ProtocolRowViewModel>
        {
            Dataset = "protocols",
            Columns = ExportColumns,
            Rows = CollectionViewSource.GetDefaultView(Protocols).Cast<ProtocolRowViewModel>().ToList(),
            Filters = new Dictionary<string, string?>
            {
                ["search"] = SearchText,
                ["category"] = SelectedCategory == AllCategories ? null : SelectedCategory,
            },
        }, "protocols");
    }

    [RelayCommand]
    private void ViewDetails(ProtocolRowViewModel? row)
    {
        if (row is null)
        {
            return;
        }

        NavigationRequested?.Invoke(new ProtocolDetailViewModel(row.Protocol, _dataProvider));
    }
}
