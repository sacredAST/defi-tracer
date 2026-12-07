using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CPTrace.Core.Abstractions;
using CPTrace.Core.Models;
using LiveChartsCore;
using LiveChartsCore.Defaults;
using LiveChartsCore.SkiaSharpView;
using LiveChartsCore.SkiaSharpView.Painting;
using SkiaSharp;

namespace CPTrace.App.ViewModels;

public sealed partial class ChainDetailViewModel : ObservableObject
{
    private static readonly SolidColorPaint AxisLabelPaint = new(new SKColor(0x90, 0x90, 0x90));

    private readonly ITvlDataProvider _dataProvider;

    public Chain Chain { get; }

    public ObservableCollection<RpcEndpoint> Endpoints { get; } = new();

    public ObservableCollection<ISeries> Series { get; } = new();

    [ObservableProperty]
    private Axis[] _xAxes = Array.Empty<Axis>();

    [ObservableProperty]
    private Axis[] _yAxes = Array.Empty<Axis>();

    [ObservableProperty]
    private bool _isLoadingHistory = true;

    [ObservableProperty]
    private bool _hasHistory;

    [ObservableProperty]
    private string? _errorMessage;

    public ChainDetailViewModel(Chain chain, ITvlDataProvider dataProvider, IRpcEndpointStore rpcEndpointStore)
    {
        Chain = chain;
        _dataProvider = dataProvider;

        foreach (var endpoint in rpcEndpointStore.GetEndpointsForChain(chain.Slug))
        {
            Endpoints.Add(endpoint);
        }

        _ = LoadHistoryAsync();
    }

    private async Task LoadHistoryAsync()
    {
        try
        {
            var points = await _dataProvider.GetChainHistoryAsync(Chain.Slug);
            var values = points.Select(p => new DateTimePoint(p.Timestamp.UtcDateTime, p.TvlUsd)).ToList();

            HasHistory = values.Count > 0;

            if (HasHistory)
            {
                Series.Add(new LineSeries<DateTimePoint>
                {
                    Values = values,
                    Fill = null,
                    Stroke = new SolidColorPaint(new SKColor(0x00, 0x78, 0xD4), 3),
                    GeometrySize = 0,
                    LineSmoothness = 0.25,
                    Name = Chain.Name,
                });

                XAxes = new[]
                {
                    new Axis
                    {
                        Labeler = value => new DateTime((long)value).ToString("MMM yyyy"),
                        LabelsPaint = AxisLabelPaint,
                    },
                };

                YAxes = new[]
                {
                    new Axis
                    {
                        Labeler = value => CPTrace.Core.Formatting.CompactNumberFormatter.FormatUsd(value),
                        LabelsPaint = AxisLabelPaint,
                    },
                };
            }
        }
        catch (Exception ex)
        {
            ErrorMessage = $"Could not load TVL history: {ex.Message}";
        }
        finally
        {
            IsLoadingHistory = false;
        }
    }
}
