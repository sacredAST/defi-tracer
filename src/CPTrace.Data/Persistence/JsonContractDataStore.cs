using System.Text.Json;
using CPTrace.Core.Abstractions;
using CPTrace.Core.Models;

namespace CPTrace.Data.Persistence;

/// <summary>
/// Stores <see cref="ContractRecord"/> snapshots as JSON under a "data" directory next to the
/// app (not %AppData%, per the user's request for a visible, ship-alongside database folder).
/// </summary>
public sealed class JsonContractDataStore : IContractDataStore
{
    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };

    private readonly string _chainsFilePath;
    private readonly string _protocolsFilePath;
    private readonly SemaphoreSlim _lock = new(1, 1);

    public JsonContractDataStore(string? baseDirectory = null)
    {
        var dir = baseDirectory ?? Path.Combine(AppContext.BaseDirectory, "data");
        Directory.CreateDirectory(dir);
        _chainsFilePath = Path.Combine(dir, "chains.json");
        _protocolsFilePath = Path.Combine(dir, "protocols.json");
    }

    public async Task<IReadOnlyList<ContractRecord>> ReconcileChainsAsync(IReadOnlyList<Chain> chains, CancellationToken ct = default)
    {
        await _lock.WaitAsync(ct);
        try
        {
            var existing = await LoadAsync(_chainsFilePath, ct);
            var now = DateTimeOffset.UtcNow;

            var updated = chains.Select(chain =>
            {
                var identifier = chain.EvmChainId?.ToString();
                existing.TryGetValue(chain.Slug, out var previous);
                var changed = previous is null || previous.Name != chain.Name || previous.Identifier != identifier;

                return new ContractRecord
                {
                    Slug = chain.Slug,
                    Name = chain.Name,
                    Kind = ContractRecordKind.Chain,
                    Identifier = identifier,
                    TvlUsd = chain.TvlUsd,
                    LastSyncedUtc = now,
                    LastChangedUtc = changed ? now : previous!.LastChangedUtc,
                };
            }).ToList();

            await SaveAsync(_chainsFilePath, updated, ct);
            return updated;
        }
        finally
        {
            _lock.Release();
        }
    }

    public async Task<IReadOnlyList<ContractRecord>> ReconcileProtocolsAsync(IReadOnlyList<Protocol> protocols, CancellationToken ct = default)
    {
        await _lock.WaitAsync(ct);
        try
        {
            var existing = await LoadAsync(_protocolsFilePath, ct);
            var now = DateTimeOffset.UtcNow;

            var updated = protocols.Select(protocol =>
            {
                existing.TryGetValue(protocol.Slug, out var previous);
                var changed = previous is null || previous.Name != protocol.Name || previous.Identifier != protocol.ContractAddress;

                return new ContractRecord
                {
                    Slug = protocol.Slug,
                    Name = protocol.Name,
                    Kind = ContractRecordKind.Protocol,
                    Identifier = protocol.ContractAddress,
                    TvlUsd = protocol.TvlUsd,
                    LastSyncedUtc = now,
                    LastChangedUtc = changed ? now : previous!.LastChangedUtc,
                };
            }).ToList();

            await SaveAsync(_protocolsFilePath, updated, ct);
            return updated;
        }
        finally
        {
            _lock.Release();
        }
    }

    private static async Task<Dictionary<string, ContractRecord>> LoadAsync(string path, CancellationToken ct)
    {
        if (!File.Exists(path))
        {
            return new Dictionary<string, ContractRecord>();
        }

        try
        {
            await using var stream = File.OpenRead(path);
            var records = await JsonSerializer.DeserializeAsync<List<ContractRecord>>(stream, JsonOptions, ct)
                ?? new List<ContractRecord>();
            return records.ToDictionary(r => r.Slug);
        }
        catch (Exception)
        {
            // Corrupt or unreadable snapshot — treat as empty so reconciliation just rebuilds it.
            return new Dictionary<string, ContractRecord>();
        }
    }

    private static async Task SaveAsync(string path, List<ContractRecord> records, CancellationToken ct)
    {
        await using var stream = File.Create(path);
        await JsonSerializer.SerializeAsync(stream, records, JsonOptions, ct);
    }
}
