# Decision Log

Append-only. Newest at the bottom. Each entry: decision, rationale, date.

## 2026-11-28 — WPF + ModernWpf chosen over Avalonia/WinUI 3
User picked WPF (with ModernWpf/MaterialDesign as the candidate theming libraries) over Avalonia UI and WinUI 3 when asked directly. Avalonia would have given cross-platform reach; WinUI 3 would have given the deepest native Windows 11 integration. WPF was chosen for ecosystem maturity/familiarity. Windows-only is an accepted tradeoff.

## 2026-11-28 — ModernWpf only for v1; MaterialDesignThemes deferred
Reconciling two full theme engines (ModernWpf + MaterialDesignThemes) simultaneously in v1 risked visual inconsistency and schedule risk for comparatively little user-facing benefit, since ModernWpf alone already provides Light/Dark/System + accent color — satisfying "various themes including dark." Custom app styles were written against a semantic brush layer (`Themes/SemanticBrushes.xaml`) specifically so a second "Material" skin can be added later as a fast-follow without rewriting views. If the user wants a genuinely different design language (not just another accent/dark variant), revisit this.

## 2026-11-28 — DefiLlama as the sole TVL/protocol data source
`https://api.llama.fi` is free, keyless, and already aggregates chains + protocols across the Ethereum ecosystem and most other networks (including World Chain) with historical TVL endpoints. Building a custom aggregator was out of scope given this exists and is the de facto standard data source used by most DeFi trackers. Revisit only if DefiLlama's coverage or rate limits become a blocker.

## 2026-11-28 — RPC health checks scoped to EVM chains only, user-editable endpoint list
Chain "status" (liveness/latency) is tracked separately from TVL (an economic metric from DefiLlama) via direct JSON-RPC calls (`eth_blockNumber`) through Nethereum. This only works for EVM-compatible chains. A seeded list of public RPC endpoints (`CPTrace.Data/Rpc/DefaultRpcEndpoints.cs`) ships for common chains (Ethereum, Arbitrum, Optimism, Base, Polygon, BSC, Avalanche, World Chain); users can add/edit/remove endpoints per chain in Settings — satisfies "could select the rpc api as i needed" from the original request. Non-EVM chain health-checking (Solana, Bitcoin, etc.) is explicitly out of scope for v1.

## 2026-11-28 — Pinned Microsoft.Extensions.* packages to 8.0.0
`dotnet add package` without a version initially resolved several `Microsoft.Extensions.*` packages to 11.0.0, which targets net10.0 and emitted "doesn't support net8.0" warnings even though the project targets net8.0/net8.0-windows. Pinned explicitly to 8.0.0 (the version shipped alongside .NET 8) to keep the dependency graph consistent with the TFM and avoid latent runtime mismatches.

## 2026-11-28 — Proxy applied via a custom `IWebProxy` rather than per-settings-change client rebuilding
`IHttpClientFactory` pools/recycles `HttpClientHandler` instances; rebuilding clients on every Settings save would need extra plumbing (named client invalidation) for no real benefit. Instead, `DynamicWebProxy` reads `IProxyConfigProvider.Current` fresh on every `GetProxy()` call, so Settings changes apply to the very next outbound request regardless of handler lifetime. SOCKS5 support relies on .NET's `SocketsHttpHandler` interpreting a `socks5://` scheme URI directly — no extra SOCKS library needed.
