using CPTrace.Core.Abstractions;
using CPTrace.Core.Models;
using CPTrace.Data.Persistence;
using Microsoft.Extensions.Hosting;

namespace CPTrace.Data.Networking;

public sealed class RpcHealthPollingService : BackgroundService, IRpcHealthFeed
{
    private readonly IChainRpcClient _rpcClient;
    private readonly SettingsService _settingsService;

    public RpcHealthPollingService(IChainRpcClient rpcClient, SettingsService settingsService)
    {
        _rpcClient = rpcClient;
        _settingsService = settingsService;
    }

    public event EventHandler<ChainHealth>? HealthUpdated;

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            await RefreshAsync(stoppingToken);

            var delaySeconds = Math.Max(10, _settingsService.Settings.RpcHealthRefreshSeconds);
            await Task.Delay(TimeSpan.FromSeconds(delaySeconds), stoppingToken);
        }
    }

    private async Task RefreshAsync(CancellationToken ct)
    {
        var endpoints = _settingsService.GetAllEndpoints()
            .GroupBy(e => e.ChainSlug, StringComparer.OrdinalIgnoreCase)
            .Select(g => g.FirstOrDefault(e => e.IsDefault) ?? g.First());

        foreach (var endpoint in endpoints)
        {
            if (ct.IsCancellationRequested)
            {
                break;
            }

            try
            {
                var health = await _rpcClient.CheckHealthAsync(endpoint, ct);
                HealthUpdated?.Invoke(this, health);
            }
            catch (Exception)
            {
                // Individual endpoint failures are already surfaced as HealthStatus.Down by the client;
                // an exception here means something unexpected — skip and retry next tick.
            }
        }
    }
}
