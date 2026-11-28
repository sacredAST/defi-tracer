using System.Diagnostics;
using CPTrace.Core.Abstractions;
using CPTrace.Core.Models;
using Nethereum.JsonRpc.Client;
using Nethereum.Web3;

namespace CPTrace.Data.Rpc;

public sealed class EvmRpcClient : IChainRpcClient
{
    public const string HttpClientName = "EvmRpc";
    private const long SlowThresholdMs = 1500;

    private readonly IHttpClientFactory _httpClientFactory;

    public EvmRpcClient(IHttpClientFactory httpClientFactory)
    {
        _httpClientFactory = httpClientFactory;
    }

    public async Task<ChainHealth> CheckHealthAsync(RpcEndpoint endpoint, CancellationToken ct = default)
    {
        var httpClient = _httpClientFactory.CreateClient(HttpClientName);
        var stopwatch = Stopwatch.StartNew();

        try
        {
            var rpcClient = new RpcClient(new Uri(endpoint.Url), httpClient);
            var web3 = new Web3(rpcClient);
            var blockNumber = await web3.Eth.Blocks.GetBlockNumber.SendRequestAsync().WaitAsync(ct);
            stopwatch.Stop();

            var status = stopwatch.ElapsedMilliseconds > SlowThresholdMs ? HealthStatus.Slow : HealthStatus.Online;

            return new ChainHealth
            {
                ChainSlug = endpoint.ChainSlug,
                EndpointUrl = endpoint.Url,
                Status = status,
                LatencyMs = stopwatch.ElapsedMilliseconds,
                BlockNumber = (long)blockNumber.Value,
                CheckedAt = DateTimeOffset.UtcNow,
            };
        }
        catch (Exception ex)
        {
            stopwatch.Stop();
            return new ChainHealth
            {
                ChainSlug = endpoint.ChainSlug,
                EndpointUrl = endpoint.Url,
                Status = HealthStatus.Down,
                LatencyMs = stopwatch.ElapsedMilliseconds,
                CheckedAt = DateTimeOffset.UtcNow,
                Error = ex.Message,
            };
        }
    }
}
