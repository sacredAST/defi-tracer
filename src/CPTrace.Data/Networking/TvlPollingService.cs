using CPTrace.Core.Abstractions;
using CPTrace.Core.Models;
using CPTrace.Data.Persistence;
using Microsoft.Extensions.Hosting;

namespace CPTrace.Data.Networking;

public sealed class TvlPollingService : BackgroundService, IMarketDataFeed
{
    private readonly ITvlDataProvider _dataProvider;
    private readonly SettingsService _settingsService;

    public TvlPollingService(ITvlDataProvider dataProvider, SettingsService settingsService)
    {
        _dataProvider = dataProvider;
        _settingsService = settingsService;
    }

    public event EventHandler<IReadOnlyList<Chain>>? ChainsUpdated;

    public event EventHandler<IReadOnlyList<Protocol>>? ProtocolsUpdated;

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            await RefreshAsync(stoppingToken);

            var delaySeconds = Math.Max(30, _settingsService.Settings.TvlRefreshSeconds);
            await Task.Delay(TimeSpan.FromSeconds(delaySeconds), stoppingToken);
        }
    }

    private async Task RefreshAsync(CancellationToken ct)
    {
        try
        {
            var chains = await _dataProvider.GetChainsAsync(ct);
            ChainsUpdated?.Invoke(this, chains);
        }
        catch (Exception)
        {
            // Transient network/API failure — next tick will retry.
        }

        try
        {
            var protocols = await _dataProvider.GetProtocolsAsync(ct);
            ProtocolsUpdated?.Invoke(this, protocols);
        }
        catch (Exception)
        {
            // Transient network/API failure — next tick will retry.
        }
    }
}
