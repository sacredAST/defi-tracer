using CPTrace.Data.DefiLlama;
using CPTrace.Tests.Support;

namespace CPTrace.Tests.DefiLlama;

public class DefiLlamaClientTests
{
    [Fact]
    public async Task GetChainsAsync_MapsFieldsAndSortsByTvlDescending()
    {
        const string json = """
        [
          { "name": "Ethereum", "tokenSymbol": "ETH", "tvl": 50000000.0, "chainId": 1 },
          { "name": "Bitcoin", "tokenSymbol": "BTC", "tvl": 90000000.0, "chainId": null },
          { "name": "World Chain", "tokenSymbol": "ETH", "tvl": 1000.0, "chainId": 480 }
        ]
        """;

        var handler = new FakeHttpMessageHandler(new Dictionary<string, string>
        {
            ["https://api.llama.fi/chains"] = json,
        });
        var client = new DefiLlamaClient(new FakeHttpClientFactory(handler));

        var chains = await client.GetChainsAsync();

        Assert.Equal(3, chains.Count);
        Assert.Equal("Bitcoin", chains[0].Name);
        Assert.Equal("Ethereum", chains[1].Name);
        Assert.Equal("World Chain", chains[2].Name);

        var ethereum = chains.Single(c => c.Slug == "Ethereum");
        Assert.True(ethereum.IsEvm);
        Assert.Equal(1, ethereum.EvmChainId);

        var bitcoin = chains.Single(c => c.Slug == "Bitcoin");
        Assert.False(bitcoin.IsEvm);
        Assert.Null(bitcoin.EvmChainId);
    }

    [Fact]
    public async Task GetProtocolsAsync_MapsFieldsAndSortsByTvlDescending()
    {
        const string json = """
        [
          { "slug": "aave", "name": "Aave", "category": "Lending", "chains": ["Ethereum", "Arbitrum"], "tvl": 1000.0, "change_1d": 1.5, "change_7d": -2.0 },
          { "slug": "uniswap", "name": "Uniswap", "category": "Dexes", "chains": ["Ethereum"], "tvl": 5000.0, "change_1d": 0.5, "change_7d": 3.0 }
        ]
        """;

        var handler = new FakeHttpMessageHandler(new Dictionary<string, string>
        {
            ["https://api.llama.fi/protocols"] = json,
        });
        var client = new DefiLlamaClient(new FakeHttpClientFactory(handler));

        var protocols = await client.GetProtocolsAsync();

        Assert.Equal(2, protocols.Count);
        Assert.Equal("uniswap", protocols[0].Slug);
        Assert.Equal(5000.0, protocols[0].TvlUsd);
        Assert.Equal(2, protocols[1].Chains.Count);
        Assert.Equal(-2.0, protocols[1].Change7dPct);
    }

    [Fact]
    public async Task GetChainHistoryAsync_MapsPointsAndSortsByTimestampAscending()
    {
        const string json = """
        [
          { "date": 1700000000, "tvl": 200.0 },
          { "date": 1600000000, "tvl": 100.0 }
        ]
        """;

        var handler = new FakeHttpMessageHandler(new Dictionary<string, string>
        {
            ["https://api.llama.fi/v2/historicalChainTvl/Ethereum"] = json,
        });
        var client = new DefiLlamaClient(new FakeHttpClientFactory(handler));

        var history = await client.GetChainHistoryAsync("Ethereum");

        Assert.Equal(2, history.Count);
        Assert.True(history[0].Timestamp < history[1].Timestamp);
        Assert.Equal(100.0, history[0].TvlUsd);
        Assert.Equal(200.0, history[1].TvlUsd);
    }

    [Fact]
    public async Task GetProtocolHistoryAsync_PrefersTotalLiquidityUsdOverTvlField()
    {
        const string json = """
        { "tvl": [ { "date": 1700000000, "totalLiquidityUSD": 42.0, "tvl": 999.0 } ] }
        """;

        var handler = new FakeHttpMessageHandler(new Dictionary<string, string>
        {
            ["https://api.llama.fi/protocol/uniswap"] = json,
        });
        var client = new DefiLlamaClient(new FakeHttpClientFactory(handler));

        var history = await client.GetProtocolHistoryAsync("uniswap");

        Assert.Single(history);
        Assert.Equal(42.0, history[0].TvlUsd);
    }
}
