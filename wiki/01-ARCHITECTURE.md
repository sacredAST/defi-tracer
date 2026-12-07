# Architecture

## Stack
- .NET 8, WPF (`net8.0-windows`)
- **ModernWpfUI** — Fluent theming (Light/Dark/System + accent color). This alone satisfies "various themes including dark" for v1. A second theme pack (e.g. MaterialDesignThemes) was deferred — see [[02-DECISIONS]] — so custom styles use semantic `DynamicResource`/brush keys (see `src/CPTrace.App/Themes/SemanticBrushes.xaml`) rather than binding directly to ModernWpf keys, keeping a second skin addable later without rewriting views.
- **CommunityToolkit.Mvvm** — MVVM via source generators (`[ObservableProperty]`, `[RelayCommand]`)
- **Microsoft.Extensions.Hosting/DependencyInjection/Http** (pinned to 8.0.0 — see [[02-DECISIONS]]) — DI container + `IHttpClientFactory` + background hosted services
- **Nethereum.Web3** — EVM JSON-RPC calls (`eth_blockNumber`) for RPC health/latency checks
- **H.NotifyIcon.Wpf 2.3.2** — tray icon, styled tray menu, Windows notifications (alerts, close-to-tray hint). Pinned to 2.3.2: 2.4.x ships only net10/net462 builds, no net8.
- **LiveChartsCore.SkiaSharpView.WPF** — TVL history line charts on the Chain/Protocol detail views. Gotcha: `CartesianChart`'s default `Background` is opaque white (not theme-aware) — always set `Background="Transparent"` explicitly, see [[02-DECISIONS]].
- **xunit** — unit tests

## UI control choices (learned the hard way)
- **Tables use `DataGrid` with `ModernDataGridStyle` (Styles/Components.xaml) — never a bare `DataGrid`.** A bare `DataGrid` is not restyled by ModernWpf and renders white rows under dark-theme white text (the original Protocols bug). `ModernDataGridStyle` fixes that at the root: transparent grid/row backgrounds, explicit foreground, and re-templated `DataGridRow`/`DataGridCell`/`DataGridColumnHeader`. It's preferred over `ListView`+`GridView` because star-width columns stretch with the window and header-click sorting is built in (it sorts the default `ICollectionView`, so exports follow the on-screen order). Verified in dark and light. Settings' small RPC list is still a `GridView`.
- **No `NavigationView` / no ModernWpf window style.** The window uses a plain `WindowChrome` (custom title bar: back, breadcrumb, sync chip, theme toggle, caption buttons) and a data-driven sidebar (`MainViewModel.NavSections` of `NavItem`). ModernWpf is still used for theme resources and controls (TextBox, ComboBox, ToggleSwitch, ProgressRing).
- **Cross-dictionary `StaticResource` doesn't resolve** between sibling merged dictionaries in App.xaml (and the CardStyle pack is swapped at runtime anyway). Shared dictionaries only `StaticResource` keys in their own file; anything needing app-level converters or pack styles is referenced from views, or uses `DynamicResource`/triggers.
- Formatting logic (`CompactNumberFormatter`, `ChangeFormatter`) lives in `CPTrace.Core/Formatting/`, not `CPTrace.App/Converters/` — it's framework-agnostic and needs to be unit-testable from `CPTrace.Tests` (net8.0), which cannot reference the `net8.0-windows`/WPF `CPTrace.App` project. The `Converters/` classes in `CPTrace.App` are now thin `IValueConverter` wrappers around these Core helpers.
- **Style packs**: `Styles/CardStyle.{Soft,Flat,Glass}.xaml` each define the *same* resource keys (`CardBackgroundBrush`, `CardBorderStyle`, `PrimaryButtonStyle`, `NavButtonStyle`, `ModernRowStyle`, etc.) with different values (corner radius, shadow, fill alpha). `ThemeService.ApplyStyle` swaps whichever one is merged into `Application.Resources` at runtime based on `AppSettings.Style`, the same way ModernWpf's own `ThemeManager` swaps Light/Dark. Adding a 4th pack means copying one of these files and changing values — no other code changes.

## Solution layout
```
CPTrace.sln
src/
  CPTrace.Core/          # models + interfaces, zero framework deps
    Models/              # Chain, Protocol, TvlPoint, RpcEndpoint, ProxySettings, ChainHealth, AppSettings,
                          # ContractRecord (local chain/protocol identity snapshot, see [[02-DECISIONS]])
    Abstractions/        # ITvlDataProvider, IChainRpcClient, ISettingsStore, IRpcEndpointStore,
                          # IProxyConfigProvider, IMarketDataFeed, IRpcHealthFeed, IContractDataStore
    Formatting/          # CompactNumberFormatter ($77.81B), CompactNumberParser ("1.2B"), ChangeFormatter — unit tested
    Analytics/           # TvlSeriesMath (Compare ranges / % change), AlertEvaluator (edge-triggered rules) — unit tested
    Export/              # DataExporter: ExportColumn/ExportDataset → CSV (BOM, CRLF, human headers) or JSON (meta + data)
  CPTrace.Data/          # implementations
    DefiLlama/           # DefiLlamaClient : ITvlDataProvider (+ internal DTOs)
                          # MarketsClient : IMarketsDataProvider — stablecoins, yield pools, DEX volumes (120s client)
    Rpc/                 # EvmRpcClient : IChainRpcClient (Nethereum), DefaultRpcEndpoints (seed list)
    Networking/          # DynamicWebProxy (IWebProxy), TvlPollingService, RpcHealthPollingService
    Persistence/         # JsonSettingsStore : ISettingsStore, SettingsService (in-memory cache),
                          # JsonContractDataStore : IContractDataStore (writes data/chains.json + data/protocols.json)
    ServiceCollectionExtensions.cs  # AddCPTraceData() — wires all of the above into DI; sets HttpClient
                          # timeouts (30s DefiLlama, 10s RPC) so one slow/hung request can't freeze polling forever;
                          # RpcHealthPollingService is registered but NOT added as a hosted service (see [[02-DECISIONS]])
  CPTrace.App/           # WPF app
    Views/               # Dashboard, Protocols, Compare, Alerts, Stablecoins, Yields, Dexs, Settings,
                          # ChainDetail, ProtocolDetail (UserControls, DataTemplate-selected by MainWindow.xaml)
    ViewModels/          # MainViewModel (nav + back-stack), DashboardViewModel, ProtocolsViewModel,
                          # SettingsViewModel, ChainDetailViewModel, ProtocolDetailViewModel (LiveCharts2),
                          # ChainRowViewModel, RpcEndpointRowViewModel
    Services/            # ThemeService (theme + accent + style pack + per-theme surface palette),
                          # AlertService (evaluates rules on each poll, history, raises AlertFired → tray toast),
                          # ExportService (Save-As + toast), ToastService (in-window toast)
    Behaviors/           # DropDownMenu (button opens its ContextMenu — Export dropdowns)
    Converters/          # ChainsJoinConverter, CompactNumberConverter, ChangePercentConverter,
                          # ChangeToBrushConverter, BoolToVisibilityConverter, NullToVisibilityConverter,
                          # StringEqualsConverter (accent-swatch selection ring)
    Themes/              # SemanticBrushes.xaml (ChangeNeutralBrush/AccentSoftBrush/Health*SoftBrush — NOT
                          # CardBackgroundBrush/CardBorderBrush anymore; those moved into each style pack)
    Styles/              # CardStyle.{Soft,Flat,Glass}.xaml (shape per pack), Components.xaml (typography, pills,
                          # DataGrid styles, market overlay), Chrome.xaml (caption buttons, tray/export menus), ScrollBarStyle.xaml
    Assets/              # app.ico (generated; see [[02-DECISIONS]] for why it needs two separate csproj entries)
    App.xaml.cs          # single-instance mutex (2nd launch signals the 1st to show), Generic Host, theme, MainWindow
  CPTrace.Tests/         # xunit — DefiLlama DTO mapping, SettingsService/JsonContractDataStore CRUD,
                          # ProxySettings/Formatting logic
wiki/                    # this folder
data/                    # (runtime-created, next to the built exe) chains.json / protocols.json — see [[02-DECISIONS]]
```

## Data flow
1. `TvlPollingService` (hosted `BackgroundService`) polls `ITvlDataProvider` (DefiLlama) on a timer (default 300s), raises `IMarketDataFeed.ChainsUpdated` / `ProtocolsUpdated`, then calls `IContractDataStore.Reconcile{Chains,Protocols}Async` to refresh the on-disk `data/*.json` snapshot (see [[02-DECISIONS]]).
2. `RpcHealthPollingService` implements `IChainRpcClient` (EVM RPC) health polling per chain's default endpoint, but per the user's request it is **not** registered as a hosted service (see [[02-DECISIONS]]) — it never runs automatically. It's kept registered as `IRpcHealthFeed` purely so DI resolves; `DashboardViewModel` still subscribes to `HealthUpdated` but the event never fires, so chains show "Unknown" status unless a user manually clicks "Test" in Settings (which goes through `IChainRpcClient` directly, not this service).
3. `DashboardViewModel`/`ProtocolsViewModel` subscribe to these feed interfaces in their constructors and marshal updates onto the WPF dispatcher (`Application.Current.Dispatcher.BeginInvoke`) — the polling services themselves have no WPF dependency, keeping `CPTrace.Data` UI-framework-agnostic.
4. `SettingsService` is the single in-memory source of truth for `AppSettings` at runtime (theme, accent, proxy, RPC endpoints, refresh intervals). It implements `IProxyConfigProvider` and `IRpcEndpointStore` directly so the data layer and the Settings UI share one instance. `JsonSettingsStore` is the underlying file I/O (`%AppData%\CPTrace\settings.json`).
5. `DynamicWebProxy : IWebProxy` re-reads `IProxyConfigProvider.Current` on every `GetProxy` call, so changing the proxy in Settings takes effect immediately without recreating `HttpClient` handlers. Both the DefiLlama `HttpClient` and the RPC `HttpClient` are configured with this proxy in `ServiceCollectionExtensions.AddCPTraceData()`.

5. **Navigation**: `MainViewModel` holds a simple `Stack<object>` back-stack. `DashboardViewModel`/`ProtocolsViewModel` expose `event Action<object>? NavigationRequested` fired when a row's "Details" button/double-click constructs a `ChainDetailViewModel`/`ProtocolDetailViewModel` (plain `new`, not DI-resolved — they take a specific `Chain`/`Protocol` instance plus injected services). The custom title bar's back button binds `MainViewModel.GoBackCommand`, and its breadcrumb shows `SectionTitle › DetailTitle`.

6. **Window lifecycle**: closing hides to the tray when `AppSettings.CloseToTray` (default on); the tray menu's Quit is the real exit. `AlertService` is resolved before the host starts so alerts run whether or not the Alerts page was ever opened.

## Known scope boundary
RPC health checks only run for EVM-compatible chains (anything with a `chainId` from DefiLlama's `/chains` response). Non-EVM chains (Bitcoin, Solana, etc.) show TVL from DefiLlama but no RPC health badge — there is no seeded probe for them. See [[03-STATUS]] for whether this has changed.
