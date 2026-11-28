using CPTrace.Core.Models;

namespace CPTrace.Data.Rpc;

/// <summary>
/// Seed values for first run only. These are well-known public RPC endpoints (see wiki/04-API-NOTES.md) —
/// swap in your own provider (Alchemy/Infura/etc.) from Settings for better reliability/rate limits.
/// </summary>
public static class DefaultRpcEndpoints
{
    public static IReadOnlyList<RpcEndpoint> Seed { get; } = new List<RpcEndpoint>
    {
        new() { ChainSlug = "Ethereum", Name = "Public (llamarpc)", Url = "https://eth.llamarpc.com", IsDefault = true },
        new() { ChainSlug = "Arbitrum", Name = "Public (Arbitrum Foundation)", Url = "https://arb1.arbitrum.io/rpc", IsDefault = true },
        new() { ChainSlug = "Optimism", Name = "Public (OP Foundation)", Url = "https://mainnet.optimism.io", IsDefault = true },
        new() { ChainSlug = "Base", Name = "Public (Base)", Url = "https://mainnet.base.org", IsDefault = true },
        new() { ChainSlug = "Polygon", Name = "Public (Polygon)", Url = "https://polygon-rpc.com", IsDefault = true },
        new() { ChainSlug = "BSC", Name = "Public (Binance)", Url = "https://bsc-dataseed.binance.org", IsDefault = true },
        new() { ChainSlug = "Avalanche", Name = "Public (Ava Labs)", Url = "https://api.avax.network/ext/bc/C/rpc", IsDefault = true },
        new() { ChainSlug = "World Chain", Name = "Public (Alchemy)", Url = "https://worldchain-mainnet.g.alchemy.com/public", IsDefault = true },
    };
}
