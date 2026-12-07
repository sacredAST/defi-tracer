using System.Collections.ObjectModel;
using System.Windows.Media;
using System.Windows.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CPTrace.Core.Abstractions;
using CPTrace.Core.Analytics;
using CPTrace.Core.Formatting;
using CPTrace.Core.Models;
using LiveChartsCore;
using LiveChartsCore.Defaults;
using LiveChartsCore.SkiaSharpView;
using LiveChartsCore.SkiaSharpView.Painting;
using SkiaSharp;

namespace CPTrace.App.ViewModels;

/// <summary>A chain or protocol that can be added to the comparison.</summary>
public sealed record CompareCandidate(WatchKind Kind, string Key, string Name, double TvlUsd, string? LogoUrl)
{
    public string KindLabel => Kind == WatchKind.Chain ? "Chain" : "Protocol";
}

/// <summary>One plotted series. Points stay null while its history is loading.</summary>
public sealed partial class CompareSeriesItem : ObservableObject
{
    public CompareSeriesItem(CompareCandidate source, SKColor color)
    {
        Source = source;
        Color = color;
        Brush = new SolidColorBrush(System.Windows.Media.Color.FromRgb(color.Red, color.Green, color.Blue));
        Brush.Freeze();
    }

    public CompareCandidate Source { get; }

    public string Name => Source.Name;

    public string KindLabel => Source.KindLabel;

    public SKColor Color { get; }

    public SolidColorBrush Brush { get; }

    public IReadOnlyList<TvlPoint>? Points { get; set; }

    [ObservableProperty]
    private bool _isLoading = true;

    [ObservableProperty]
    private string? _error;
}

public sealed partial class CompareViewModel : ObservableObject
{
    public const int MaxSeries = 5;
    private const int SearchResultCount = 8;

    // Blue, amber, emerald, rose, violet — distinguishable from each other on both themes.
    private static readonly SKColor[] Palette =
    {
        new(0x3B, 0x82, 0xF6), new(0xF5, 0x9E, 0x0B), new(0x10, 0xB9, 0x81), new(0xF4, 0x3F, 0x5E), new(0xA8, 0x55, 0xF7),
    };

    private static readonly SolidColorPaint AxisLabelPaint = new(new SKColor(0x90, 0x90, 0x90));
    private static readonly SolidColorPaint GridPaint = new(new SKColor(0x80, 0x80, 0x80, 0x30));

    private readonly Dispatcher _dispatcher;
    private readonly ITvlDataProvider _dataProvider;
    private readonly IWatchlistStore _watchlist;
    private IReadOnlyList<CompareCandidate> _candidates = Array.Empty<CompareCandidate>();
    private IReadOnlyList<Chain> _chains = Array.Empty<Chain>();
    private IReadOnlyList<Protocol> _protocols = Array.Empty<Protocol>();

    public ObservableCollection<CompareSeriesItem> Selected { get; } = new();

    public ObservableCollection<CompareCandidate> SearchResults { get; } = new();

    public ObservableCollection<CompareCandidate> QuickAdd { get; } = new();

    public ObservableCollection<ISeries> Series { get; } = new();

    [ObservableProperty]
    private Axis[] _xAxes = Array.Empty<Axis>();

    [ObservableProperty]
    private Axis[] _yAxes = Array.Empty<Axis>();

    [ObservableProperty]
    private string _searchText = string.Empty;

    [ObservableProperty]
    private CompareRange _selectedRange = CompareRange.Year1;

    [ObservableProperty]
    private CompareMode _selectedMode = CompareMode.Percent;

    [ObservableProperty]
    private bool _hasSelection;

    [ObservableProperty]
    private bool _canAddMore = true;

    [ObservableProperty]
    private string _statusText = $"Add up to {MaxSeries} chains or protocols to compare their TVL history.";

    public CompareViewModel(IMarketDataFeed marketDataFeed, ITvlDataProvider dataProvider, IWatchlistStore watchlist)
    {
        _dispatcher = System.Windows.Application.Current!.Dispatcher;
        _dataProvider = dataProvider;
        _watchlist = watchlist;

        marketDataFeed.ChainsUpdated += (_, chains) => _dispatcher.BeginInvoke(() => { _chains = chains; RebuildCandidates(); });
        marketDataFeed.ProtocolsUpdated += (_, protocols) => _dispatcher.BeginInvoke(() => { _protocols = protocols; RebuildCandidates(); });
        _watchlist.WatchlistChanged += (_, _) => _dispatcher.BeginInvoke(RebuildQuickAdd);
    }

    partial void OnSearchTextChanged(string value) => RefreshSearchResults();

    partial void OnSelectedRangeChanged(CompareRange value) => RebuildChart();

    partial void OnSelectedModeChanged(CompareMode value) => RebuildChart();

    private void RebuildCandidates()
    {
        _candidates = _chains.Select(c => new CompareCandidate(WatchKind.Chain, c.Slug, c.Name, c.TvlUsd, null))
            .Concat(_protocols.Select(p => new CompareCandidate(WatchKind.Protocol, p.Slug, p.Name, p.TvlUsd, p.LogoUrl)))
            .OrderByDescending(c => c.TvlUsd)
            .ToList();
        RefreshSearchResults();
        RebuildQuickAdd();
    }

    private void RefreshSearchResults()
    {
        SearchResults.Clear();
        if (string.IsNullOrWhiteSpace(SearchText))
        {
            return;
        }

        foreach (var candidate in _candidates
                     .Where(c => c.Name.Contains(SearchText.Trim(), StringComparison.OrdinalIgnoreCase))
                     .Take(SearchResultCount))
        {
            SearchResults.Add(candidate);
        }
    }

    private void RebuildQuickAdd()
    {
        QuickAdd.Clear();
        foreach (var item in _watchlist.GetWatchlist())
        {
            var match = _candidates.FirstOrDefault(c => c.Kind == item.Kind && string.Equals(c.Key, item.Key, StringComparison.OrdinalIgnoreCase));
            QuickAdd.Add(match ?? new CompareCandidate(item.Kind, item.Key, item.Name, 0, null));
        }
    }

    [RelayCommand]
    private async Task AddAsync(CompareCandidate? candidate)
    {
        if (candidate is null || Selected.Count >= MaxSeries ||
            Selected.Any(s => s.Source.Kind == candidate.Kind && string.Equals(s.Source.Key, candidate.Key, StringComparison.OrdinalIgnoreCase)))
        {
            return;
        }

        var usedColors = Selected.Select(s => s.Color).ToHashSet();
        var item = new CompareSeriesItem(candidate, Palette.First(c => !usedColors.Contains(c)));
        Selected.Add(item);
        SearchText = string.Empty;
        UpdateSelectionState();

        try
        {
            item.Points = candidate.Kind == WatchKind.Chain
                ? await _dataProvider.GetChainHistoryAsync(candidate.Key)
                : await _dataProvider.GetProtocolHistoryAsync(candidate.Key);
            if (item.Points.Count == 0)
            {
                item.Error = "No history available";
            }
        }
        catch (Exception ex)
        {
            item.Error = "Couldn't load history";
            item.Points = Array.Empty<TvlPoint>();
            System.Diagnostics.Debug.WriteLine($"Compare history load failed for {candidate.Name}: {ex.Message}");
        }
        finally
        {
            item.IsLoading = false;
        }

        if (Selected.Contains(item))
        {
            RebuildChart();
        }
    }

    [RelayCommand]
    private void Remove(CompareSeriesItem? item)
    {
        if (item is not null && Selected.Remove(item))
        {
            UpdateSelectionState();
            RebuildChart();
        }
    }

    [RelayCommand]
    private void Clear()
    {
        Selected.Clear();
        UpdateSelectionState();
        RebuildChart();
    }

    private void UpdateSelectionState()
    {
        HasSelection = Selected.Count > 0;
        CanAddMore = Selected.Count < MaxSeries;
        StatusText = CanAddMore
            ? $"{Selected.Count} of {MaxSeries} selected"
            : $"{MaxSeries} of {MaxSeries} selected — remove one to add another";
    }

    private void RebuildChart()
    {
        Series.Clear();
        var now = DateTimeOffset.UtcNow;
        var percent = SelectedMode == CompareMode.Percent;

        foreach (var item in Selected.Where(s => s.Points is { Count: > 0 }))
        {
            var sliced = TvlSeriesMath.Slice(item.Points!, SelectedRange, now);
            var plotted = percent ? TvlSeriesMath.ToPercentChange(sliced) : sliced;

            Series.Add(new LineSeries<DateTimePoint>
            {
                Name = item.Name,
                Values = plotted.Select(p => new DateTimePoint(p.Timestamp.UtcDateTime, p.TvlUsd)).ToList(),
                Fill = null,
                Stroke = new SolidColorPaint(item.Color, 2.5f),
                GeometrySize = 0,
                LineSmoothness = 0,
            });
        }

        XAxes = new[]
        {
            new Axis
            {
                Labeler = value => new DateTime((long)value).ToString(SelectedRange is CompareRange.Days30 or CompareRange.Days90 ? "MMM d" : "MMM yyyy"),
                LabelsPaint = AxisLabelPaint,
                SeparatorsPaint = GridPaint,
            },
        };

        YAxes = new[]
        {
            new Axis
            {
                Labeler = percent
                    ? value => $"{(value > 0 ? "+" : string.Empty)}{value:0.#}%"
                    : value => CompactNumberFormatter.FormatUsd(value),
                LabelsPaint = AxisLabelPaint,
                SeparatorsPaint = GridPaint,
            },
        };
    }
}
