using CPTrace.Core.Abstractions;
using CPTrace.Data.DefiLlama;
using CPTrace.Data.Networking;
using CPTrace.Data.Persistence;
using CPTrace.Data.Rpc;
using Microsoft.Extensions.DependencyInjection;

namespace CPTrace.Data;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddCPTraceData(this IServiceCollection services)
    {
        services.AddSingleton<ISettingsStore, JsonSettingsStore>();
        services.AddSingleton<SettingsService>();
        services.AddSingleton<IProxyConfigProvider>(sp => sp.GetRequiredService<SettingsService>());
        services.AddSingleton<IRpcEndpointStore>(sp => sp.GetRequiredService<SettingsService>());
        services.AddSingleton<IWatchlistStore>(sp => sp.GetRequiredService<SettingsService>());
        services.AddSingleton<IContractDataStore, JsonContractDataStore>();

        services.AddTransient<DynamicWebProxy>();

        services.AddHttpClient(DefiLlamaClient.HttpClientName, client =>
            {
                // The /protocols payload is several MB; DefiLlama can occasionally be slow to
                // serve it. Without a bound, a single stuck request would stall the polling
                // loop's await forever, silently freezing all future TVL refreshes.
                client.Timeout = TimeSpan.FromSeconds(30);
            })
            .ConfigurePrimaryHttpMessageHandler(sp => new HttpClientHandler
            {
                Proxy = sp.GetRequiredService<DynamicWebProxy>(),
                UseProxy = true,
            });

        services.AddHttpClient(EvmRpcClient.HttpClientName, client =>
            {
                client.Timeout = TimeSpan.FromSeconds(10);
            })
            .ConfigurePrimaryHttpMessageHandler(sp => new HttpClientHandler
            {
                Proxy = sp.GetRequiredService<DynamicWebProxy>(),
                UseProxy = true,
            });

        services.AddHttpClient(MarketsClient.HttpClientName, client =>
            {
                client.Timeout = TimeSpan.FromSeconds(120);
            })
            .ConfigurePrimaryHttpMessageHandler(sp => new HttpClientHandler
            {
                Proxy = sp.GetRequiredService<DynamicWebProxy>(),
                UseProxy = true,
                AutomaticDecompression = System.Net.DecompressionMethods.All,
            });

        services.AddSingleton<ITvlDataProvider, DefiLlamaClient>();
        services.AddSingleton<IMarketsDataProvider, MarketsClient>();
        services.AddSingleton<IAlertStore>(sp => sp.GetRequiredService<SettingsService>());
        services.AddSingleton<IChainRpcClient, EvmRpcClient>();

        services.AddSingleton<TvlPollingService>();
        services.AddHostedService(sp => sp.GetRequiredService<TvlPollingService>());
        services.AddSingleton<IMarketDataFeed>(sp => sp.GetRequiredService<TvlPollingService>());

        // Not registered as a hosted service: per the user's request, the app no longer
        // automatically polls RPC health for every chain/protocol in the background.
        // RpcHealthPollingService stays registered as IRpcHealthFeed purely so DI can resolve it
        // (DashboardViewModel subscribes to IRpcHealthFeed.HealthUpdated); it just never runs on a
        // timer, so chains show "Unknown" status unless manually tested. Settings' per-endpoint
        // "Test" button is unaffected — it calls IChainRpcClient directly, not this service.
        services.AddSingleton<RpcHealthPollingService>();
        services.AddSingleton<IRpcHealthFeed>(sp => sp.GetRequiredService<RpcHealthPollingService>());

        return services;
    }
}
