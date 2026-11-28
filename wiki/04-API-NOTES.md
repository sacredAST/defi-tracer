# API Notes

## DefiLlama (`https://api.llama.fi`) — free, no API key

| Endpoint | Used for | Notes |
|---|---|---|
| `GET /chains` | `ITvlDataProvider.GetChainsAsync` | Array of `{ name, tokenSymbol, tvl, chainId, gecko_id }`. `chainId` is `null` for non-EVM chains — used to set `Chain.IsEvm`. `name` is used as-is for `Chain.Slug` (not lowercased) because it must round-trip into the historical-TVL path segment below. |
| `GET /protocols` | `ITvlDataProvider.GetProtocolsAsync` | Array of protocol summaries. **`tvl` here is a single current number.** |
| `GET /protocol/{slug}` | `ITvlDataProvider.GetProtocolHistoryAsync` | Detailed object. **`tvl` here is an ARRAY of `{ date, totalLiquidityUSD }` points** — a different shape than `/protocols`' `tvl` field. `{slug}` is the DefiLlama slug (e.g. `uniswap`), not the display name. |
| `GET /v2/historicalChainTvl/{chain}` | `ITvlDataProvider.GetChainHistoryAsync` | Array of `{ date, tvl }` points. `{chain}` is the chain's display name as returned by `/chains` (e.g. `Ethereum`, `World Chain`) — URL-escaped by `DefiLlamaClient`, not a separate slug. |

No published rate limit for the free tier as of this writing; `TvlPollingService` defaults to a 300s poll interval, which has been well under any observed throttling. If 429s start appearing, back off the interval in Settings before assuming code is broken.

## RPC endpoints (chain health checks)

Seeded defaults live in `CPTrace.Data/Rpc/DefaultRpcEndpoints.cs` — all public, free, community/foundation-run endpoints (e.g. `eth.llamarpc.com`, `arb1.arbitrum.io/rpc`, `mainnet.base.org`). These are convenience defaults, not guaranteed-reliable infrastructure: they can rate-limit or go down independently of the chain itself. Users should swap in their own provider (Alchemy, Infura, QuickNode, etc.) from Settings → RPC endpoints for anything beyond casual monitoring.

Health check = single `eth_blockNumber` JSON-RPC call via Nethereum, timed. Thresholds (in `CPTrace.Data/Rpc/EvmRpcClient.cs`): `<1500ms` → Online, `>=1500ms` → Slow, exception → Down (error message captured in `ChainHealth.Error`).

## Proxy

`DynamicWebProxy` builds a `Uri` like `http://host:port` or `socks5://host:port` based on `ProxySettings.Kind`, and sets `HttpClientHandler.Proxy`/`UseProxy = true`. SOCKS4/4a/5 support comes from .NET's `SocketsHttpHandler` recognizing the `socks*://` scheme — no third-party SOCKS package is referenced. Credentials (if set) are attached as `NetworkCredential` on every `GetProxy()` call.
