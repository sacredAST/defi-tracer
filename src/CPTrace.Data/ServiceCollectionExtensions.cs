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

        services.AddTransient<DynamicWebProxy>();

        services.AddHttpClient(DefiLlamaClient.HttpClientName)
            .ConfigurePrimaryHttpMessageHandler(sp => new HttpClientHandler
            {
                Proxy = sp.GetRequiredService<DynamicWebProxy>(),
                UseProxy = true,
            });

        services.AddHttpClient(EvmRpcClient.HttpClientName)
            .ConfigurePrimaryHttpMessageHandler(sp => new HttpClientHandler
            {
                Proxy = sp.GetRequiredService<DynamicWebProxy>(),
                UseProxy = true,
            });

        services.AddSingleton<ITvlDataProvider, DefiLlamaClient>();
        services.AddSingleton<IChainRpcClient, EvmRpcClient>();

        services.AddSingleton<TvlPollingService>();
        services.AddHostedService(sp => sp.GetRequiredService<TvlPollingService>());
        services.AddSingleton<IMarketDataFeed>(sp => sp.GetRequiredService<TvlPollingService>());

        services.AddSingleton<RpcHealthPollingService>();
        services.AddHostedService(sp => sp.GetRequiredService<RpcHealthPollingService>());
        services.AddSingleton<IRpcHealthFeed>(sp => sp.GetRequiredService<RpcHealthPollingService>());

        return services;
    }
}
