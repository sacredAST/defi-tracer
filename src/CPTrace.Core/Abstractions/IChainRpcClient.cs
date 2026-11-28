using CPTrace.Core.Models;

namespace CPTrace.Core.Abstractions;

public interface IChainRpcClient
{
    Task<ChainHealth> CheckHealthAsync(RpcEndpoint endpoint, CancellationToken ct = default);
}
