using CommunityToolkit.Mvvm.ComponentModel;
using CPTrace.Core.Models;

namespace CPTrace.App.ViewModels;

public sealed partial class ChainRowViewModel : ObservableObject
{
    public string Slug { get; }
    public string Name { get; }
    public string? TokenSymbol { get; }
    public bool IsEvm { get; }
    public long? EvmChainId { get; }

    [ObservableProperty]
    private double _tvlUsd;

    [ObservableProperty]
    private HealthStatus _health = HealthStatus.Unknown;

    [ObservableProperty]
    private long? _latencyMs;

    /// <summary>1-based position by TVL among all chains (not the filtered view).</summary>
    [ObservableProperty]
    private int _rank;

    /// <summary>This chain's share of total TVL across all chains, 0–100.</summary>
    [ObservableProperty]
    private double _sharePct;

    [ObservableProperty]
    private bool _isWatched;

    public ChainRowViewModel(Chain chain)
    {
        Slug = chain.Slug;
        Name = chain.Name;
        TokenSymbol = chain.TokenSymbol;
        IsEvm = chain.IsEvm;
        EvmChainId = chain.EvmChainId;
        TvlUsd = chain.TvlUsd;
    }

    public void UpdateTvl(Chain chain) => TvlUsd = chain.TvlUsd;

    public void UpdateHealth(ChainHealth health)
    {
        Health = health.Status;
        LatencyMs = health.LatencyMs;
    }
}
