using CPTrace.Core.Abstractions;
using CPTrace.Core.Models;
using CPTrace.Data.Rpc;

namespace CPTrace.Data.Persistence;

/// <summary>
/// In-memory cache over <see cref="ISettingsStore"/>. Single source of truth for current
/// AppSettings at runtime; the HTTP/RPC layers read proxy + endpoint config through this
/// so Settings changes apply immediately without recreating clients.
/// </summary>
public sealed class SettingsService : IProxyConfigProvider, IRpcEndpointStore
{
    private readonly ISettingsStore _store;
    private AppSettings _settings;

    public SettingsService(ISettingsStore store)
    {
        _store = store;
        _settings = _store.Load();

        if (_settings.RpcEndpoints.Count == 0)
        {
            _settings.RpcEndpoints.AddRange(DefaultRpcEndpoints.Seed);
        }
    }

    public AppSettings Settings => _settings;

    public ProxySettings Current => _settings.Proxy;

    public IReadOnlyList<RpcEndpoint> GetEndpointsForChain(string chainSlug) =>
        _settings.RpcEndpoints
            .Where(e => string.Equals(e.ChainSlug, chainSlug, StringComparison.OrdinalIgnoreCase))
            .ToList();

    public IReadOnlyList<RpcEndpoint> GetAllEndpoints() => _settings.RpcEndpoints.ToList();

    public void AddOrUpdate(RpcEndpoint endpoint)
    {
        var existing = _settings.RpcEndpoints.FirstOrDefault(e =>
            string.Equals(e.ChainSlug, endpoint.ChainSlug, StringComparison.OrdinalIgnoreCase) &&
            string.Equals(e.Url, endpoint.Url, StringComparison.OrdinalIgnoreCase));

        if (existing is not null)
        {
            existing.Name = endpoint.Name;
            existing.IsDefault = endpoint.IsDefault;
        }
        else
        {
            _settings.RpcEndpoints.Add(endpoint);
        }
    }

    public void Remove(string chainSlug, string url)
    {
        _settings.RpcEndpoints.RemoveAll(e =>
            string.Equals(e.ChainSlug, chainSlug, StringComparison.OrdinalIgnoreCase) &&
            string.Equals(e.Url, url, StringComparison.OrdinalIgnoreCase));
    }

    public void ReplaceSettings(AppSettings settings) => _settings = settings;

    public Task PersistAsync(CancellationToken ct = default) => _store.SaveAsync(_settings, ct);
}
