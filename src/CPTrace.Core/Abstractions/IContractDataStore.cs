using CPTrace.Core.Models;

namespace CPTrace.Core.Abstractions;

/// <summary>
/// Persists a local "contracts source" snapshot (identity + last-updated date) per chain/protocol,
/// reconciled against fresh online data on every successful TVL poll.
/// </summary>
public interface IContractDataStore
{
    Task<IReadOnlyList<ContractRecord>> ReconcileChainsAsync(IReadOnlyList<Chain> chains, CancellationToken ct = default);

    Task<IReadOnlyList<ContractRecord>> ReconcileProtocolsAsync(IReadOnlyList<Protocol> protocols, CancellationToken ct = default);
}
