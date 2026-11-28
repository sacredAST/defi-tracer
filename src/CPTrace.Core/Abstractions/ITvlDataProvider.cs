using CPTrace.Core.Models;

namespace CPTrace.Core.Abstractions;

public interface ITvlDataProvider
{
    Task<IReadOnlyList<Chain>> GetChainsAsync(CancellationToken ct = default);

    Task<IReadOnlyList<Protocol>> GetProtocolsAsync(CancellationToken ct = default);

    Task<IReadOnlyList<TvlPoint>> GetProtocolHistoryAsync(string protocolSlug, CancellationToken ct = default);

    Task<IReadOnlyList<TvlPoint>> GetChainHistoryAsync(string chainSlug, CancellationToken ct = default);
}
