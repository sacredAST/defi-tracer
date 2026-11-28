using CPTrace.Core.Models;

namespace CPTrace.Core.Abstractions;

public interface IMarketDataFeed
{
    event EventHandler<IReadOnlyList<Chain>>? ChainsUpdated;

    event EventHandler<IReadOnlyList<Protocol>>? ProtocolsUpdated;
}
