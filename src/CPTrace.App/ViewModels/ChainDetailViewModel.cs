using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CPTrace.App.Charts;
using CPTrace.Core.Abstractions;
using CPTrace.Core.Models;
using LiveChartsCore;
using LiveChartsCore.Defaults;
using LiveChartsCore.SkiaSharpView;
using SkiaSharp;

namespace CPTrace.App.ViewModels;

public sealed partial class ChainDetailViewModel : ObservableObject
{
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
                Series.Add(TimelineChart.Line(Chain.Name, values, new SKColor(0x63, 0x66, 0xF1), TimelineChart.FormatUsdExact, 2.5f, fill: true));

                var timeAxis = new TimeAxis();
                timeAxis.SetDataRange(values[0].DateTime, values[^1].DateTime);
                XAxes = new Axis[] { timeAxis };
                YAxes = new[] { TimelineChart.ValueAxis(CPTrace.Core.Formatting.CompactNumberFormatter.FormatUsd) };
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
