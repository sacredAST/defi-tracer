using CPTrace.Core.Abstractions;
using CPTrace.Core.Models;
using CPTrace.Data.Persistence;
using Microsoft.Extensions.Hosting;

namespace CPTrace.Data.Networking;

public sealed class TvlPollingService : BackgroundService, IMarketDataFeed
{
    private readonly ITvlDataProvider _dataProvider;
    private readonly SettingsService _settingsService;
    private readonly IContractDataStore _contractDataStore;

    public TvlPollingService(ITvlDataProvider dataProvider, SettingsService settingsService, IContractDataStore contractDataStore)
    {
        _dataProvider = dataProvider;
        _settingsService = settingsService;
        _contractDataStore = contractDataStore;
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

    private Task RefreshAsync(CancellationToken ct)
    {
        // Run independently (not sequentially): /protocols is a much larger, occasionally slow
        // payload than /chains, and the Dashboard shouldn't wait on it to get fresh chain data.
        return Task.WhenAll(RefreshChainsAsync(ct), RefreshProtocolsAsync(ct));
    }

    private async Task RefreshChainsAsync(CancellationToken ct)
    {
        try
        {
            var chains = await _dataProvider.GetChainsAsync(ct);
            ChainsUpdated?.Invoke(this, chains);
            await _contractDataStore.ReconcileChainsAsync(chains, ct);
        }
        catch (Exception)
        {
            // Transient network/API failure (or a per-request timeout) — next tick will retry.
        }
    }

    private async Task RefreshProtocolsAsync(CancellationToken ct)
    {
        try
        {
            var protocols = await _dataProvider.GetProtocolsAsync(ct);
            ProtocolsUpdated?.Invoke(this, protocols);
            await _contractDataStore.ReconcileProtocolsAsync(protocols, ct);
        }
        catch (Exception)
        {
            // Transient network/API failure (or a per-request timeout) — next tick will retry.
        }
    }
}
