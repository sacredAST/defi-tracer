using CommunityToolkit.Mvvm.ComponentModel;
using CPTrace.Core.Models;

namespace CPTrace.App.ViewModels;

public sealed partial class ChainRowViewModel : ObservableObject
{
    public string Slug { get; }
    public string Name { get; }
    public string? TokenSymbol { get; }
    public bool IsEvm { get; }

    [ObservableProperty]
    private double _tvlUsd;

    [ObservableProperty]
    private HealthStatus _health = HealthStatus.Unknown;

    [ObservableProperty]
    private long? _latencyMs;

    public ChainRowViewModel(Chain chain)
    {
        Slug = chain.Slug;
        Name = chain.Name;
        TokenSymbol = chain.TokenSymbol;
        IsEvm = chain.IsEvm;
        TvlUsd = chain.TvlUsd;
    }

    public void UpdateTvl(Chain chain) => TvlUsd = chain.TvlUsd;

    public void UpdateHealth(ChainHealth health)
    {
        Health = health.Status;
        LatencyMs = health.LatencyMs;
    }
}
