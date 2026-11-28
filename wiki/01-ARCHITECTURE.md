# Architecture

## Stack
- .NET 8, WPF (`net8.0-windows`)
- **ModernWpfUI** — Fluent theming (Light/Dark/System + accent color). This alone satisfies "various themes including dark" for v1. A second theme pack (e.g. MaterialDesignThemes) was deferred — see [[02-DECISIONS]] — so custom styles use semantic `DynamicResource`/brush keys (see `src/CPTrace.App/Themes/SemanticBrushes.xaml`) rather than binding directly to ModernWpf keys, keeping a second skin addable later without rewriting views.
- **CommunityToolkit.Mvvm** — MVVM via source generators (`[ObservableProperty]`, `[RelayCommand]`)
- **Microsoft.Extensions.Hosting/DependencyInjection/Http** (pinned to 8.0.0 — see [[02-DECISIONS]]) — DI container + `IHttpClientFactory` + background hosted services
- **Nethereum.Web3** — EVM JSON-RPC calls (`eth_blockNumber`) for RPC health/latency checks
- **LiveChartsCore.SkiaSharpView.WPF** — reserved for TVL history charts (chart views not yet built — see [[03-STATUS]])
- **xunit** — unit tests

## Solution layout
```
CPTrace.sln
src/
  CPTrace.Core/          # models + interfaces, zero framework deps
    Models/              # Chain, Protocol, TvlPoint, RpcEndpoint, ProxySettings, ChainHealth, AppSettings
    Abstractions/        # ITvlDataProvider, IChainRpcClient, ISettingsStore, IRpcEndpointStore,
                          # IProxyConfigProvider, IMarketDataFeed, IRpcHealthFeed
  CPTrace.Data/          # implementations
    DefiLlama/           # DefiLlamaClient : ITvlDataProvider (+ internal DTOs)
    Rpc/                 # EvmRpcClient : IChainRpcClient (Nethereum), DefaultRpcEndpoints (seed list)
    Networking/          # DynamicWebProxy (IWebProxy), TvlPollingService, RpcHealthPollingService
    Persistence/         # JsonSettingsStore : ISettingsStore, SettingsService (in-memory cache)
    ServiceCollectionExtensions.cs  # AddCPTraceData() — wires all of the above into DI
  CPTrace.App/           # WPF app
    Views/               # DashboardView, ProtocolsView, SettingsView (UserControls, DataTemplate-selected)
    ViewModels/          # MainViewModel (nav), DashboardViewModel, ProtocolsViewModel, SettingsViewModel,
                          # ChainRowViewModel, RpcEndpointRowViewModel
    Services/            # ThemeService (wraps ModernWpf.ThemeManager)
    Converters/          # ChainsJoinConverter
    Themes/              # SemanticBrushes.xaml
    App.xaml.cs          # builds a Generic Host, applies saved theme, shows MainWindow
  CPTrace.Tests/         # xunit — DefiLlama DTO mapping, SettingsService CRUD, ProxySettings logic
wiki/                    # this folder
```

## Data flow
1. `TvlPollingService` (hosted `BackgroundService`) polls `ITvlDataProvider` (DefiLlama) on a timer (default 300s) and raises `IMarketDataFeed.ChainsUpdated` / `ProtocolsUpdated`.
2. `RpcHealthPollingService` (hosted `BackgroundService`) polls `IChainRpcClient` (EVM RPC) per chain's default endpoint on a timer (default 30s) and raises `IRpcHealthFeed.HealthUpdated`.
3. `DashboardViewModel`/`ProtocolsViewModel` subscribe to these feed interfaces in their constructors and marshal updates onto the WPF dispatcher (`Application.Current.Dispatcher.BeginInvoke`) — the polling services themselves have no WPF dependency, keeping `CPTrace.Data` UI-framework-agnostic.
4. `SettingsService` is the single in-memory source of truth for `AppSettings` at runtime (theme, accent, proxy, RPC endpoints, refresh intervals). It implements `IProxyConfigProvider` and `IRpcEndpointStore` directly so the data layer and the Settings UI share one instance. `JsonSettingsStore` is the underlying file I/O (`%AppData%\CPTrace\settings.json`).
5. `DynamicWebProxy : IWebProxy` re-reads `IProxyConfigProvider.Current` on every `GetProxy` call, so changing the proxy in Settings takes effect immediately without recreating `HttpClient` handlers. Both the DefiLlama `HttpClient` and the RPC `HttpClient` are configured with this proxy in `ServiceCollectionExtensions.AddCPTraceData()`.

## Known scope boundary
RPC health checks only run for EVM-compatible chains (anything with a `chainId` from DefiLlama's `/chains` response). Non-EVM chains (Bitcoin, Solana, etc.) show TVL from DefiLlama but no RPC health badge — there is no seeded probe for them. See [[03-STATUS]] for whether this has changed.
