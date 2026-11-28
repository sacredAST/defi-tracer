# Status

_Last updated: 2026-11-28 (initial build)_

## Built and verified working
- Solution scaffold: `CPTrace.Core`, `CPTrace.Data`, `CPTrace.App` (WPF), `CPTrace.Tests` (xunit), all referencing correctly, local git repo initialized.
- DefiLlama client (`/chains`, `/protocols`, `/protocol/{slug}`, `/v2/historicalChainTvl/{chain}`) — unit tested (DTO mapping, sort order, the `/protocols` vs `/protocol/{slug}` `tvl` field shape difference).
- EVM RPC health client (Nethereum, `eth_blockNumber`) with Online/Slow/Down thresholds.
- Proxy-aware `HttpClientFactory` wiring (`DynamicWebProxy`), JSON settings persistence (`%AppData%\CPTrace\settings.json`), `SettingsService` CRUD — unit tested.
- WPF shell: ModernWpf Light/Dark/System + accent theming, `NavigationView` shell, DI-hosted startup (`Generic Host` + `IHostedService` polling).
- **Smoke-tested end-to-end by actually running the app** (not just build/test): launched `CPTrace.App.exe`, confirmed via window capture that:
  - Dashboard renders live DefiLlama chain data (Ethereum, Solana, Base, Bitcoin, Arbitrum, etc.), sorted by TVL descending, dark theme applied correctly.
  - RPC health badges render correctly and color-code live: Online (green) for Base/Arbitrum/Optimism, Down (red) for Ethereum/Avalanche/Polygon (their public endpoints returned HTTP 525/401 — endpoint-specific, not an app bug), Unknown (grey) for non-EVM/non-seeded chains.
  - Background polling genuinely live-updates the UI: re-captured the window ~30s apart and latency values changed (e.g. Avalanche 1946ms → 396ms), confirming the `RpcHealthPollingService → IRpcHealthFeed → DashboardViewModel → ObservableCollection` pipeline works without a restart.
- `dotnet build CPTrace.sln` and `dotnet test` both pass (16/16 tests).

## Not yet interactively verified
Screen was locked during the smoke test, which blocks simulated mouse/keyboard input to the app (Windows routes input through the secure desktop while locked) even though passive window capture still works. As a result:
- **Protocols view** and **Settings view** were never actually clicked into during this session — they compile and use the same ViewModel/DataTemplate navigation pattern as Dashboard, but their live rendering/behavior (search/sort, RPC endpoint add/remove/test, theme picker, proxy fields, save-to-disk round-trip) has not been visually confirmed.
- Theme switching (Light ⇄ Dark ⇄ System, accent color change) has not been visually confirmed at runtime — `ThemeService`/`ModernWpf.ThemeManager` calls compile, but no screenshot shows a theme change actually happening.
- **Next session should**: run the app with the screen unlocked, click through Dashboard → Protocols → Settings, change the theme, add/test/remove an RPC endpoint, and confirm `settings.json` is written correctly on Save.

## Not yet built (fast-follows, see plan)
- Chain detail view (TVL history chart via LiveChartsCore — package is referenced but no chart UI exists yet) and protocol detail/click-through with history chart.
- Second theme skin (e.g. MaterialDesignThemes) — deferred per [[02-DECISIONS]].
- SOCKS5/HTTP proxy has not been tested against a real proxy server (code path implemented and reasoned through, not exercised).

## Known issues
- None blocking. Public RPC endpoints for Ethereum/Avalanche/Polygon returned non-200 responses during testing (525, likely Cloudflare-fronted llamarpc hiccup; 401 for polygon-rpc.com) — this is an upstream public-endpoint reliability issue, not a CPTrace bug, and is exactly why Settings lets users swap in their own provider (see [[04-API-NOTES]]).
