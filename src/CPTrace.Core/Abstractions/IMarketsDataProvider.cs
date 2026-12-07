using CPTrace.Core.Models;

namespace CPTrace.Core.Abstractions;

/// <summary>Stablecoin, yield and DEX volume data (fetched on demand by the Markets pages, not polled).</summary>
public interface IMarketsDataProvider
{
    Task<IReadOnlyList<Stablecoin>> GetStablecoinsAsync(CancellationToken ct = default);

    /// <summary>Pools with at least <paramref name="minTvlUsd"/> TVL, largest first.</summary>
    Task<IReadOnlyList<YieldPool>> GetYieldPoolsAsync(double minTvlUsd, CancellationToken ct = default);

    Task<DexOverview> GetDexOverviewAsync(CancellationToken ct = default);
}
