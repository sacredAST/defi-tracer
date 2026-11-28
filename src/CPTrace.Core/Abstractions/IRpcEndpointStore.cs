using CPTrace.Core.Models;

namespace CPTrace.Core.Abstractions;

public interface IRpcEndpointStore
{
    IReadOnlyList<RpcEndpoint> GetEndpointsForChain(string chainSlug);

    IReadOnlyList<RpcEndpoint> GetAllEndpoints();

    void AddOrUpdate(RpcEndpoint endpoint);

    void Remove(string chainSlug, string url);
}
