using CPTrace.Core.Models;
using CPTrace.Data.Persistence;

namespace CPTrace.Tests.Persistence;

public class JsonContractDataStoreTests : IDisposable
{
    private readonly string _dir = Path.Combine(Path.GetTempPath(), "cptrace-tests-" + Guid.NewGuid());

    [Fact]
    public async Task ReconcileChainsAsync_FirstRun_MarksEverythingAsChanged()
    {
        var store = new JsonContractDataStore(_dir);
        var chains = new[] { new Chain { Slug = "ethereum", Name = "Ethereum", TvlUsd = 1, EvmChainId = 1 } };

        var result = await store.ReconcileChainsAsync(chains);

        var record = Assert.Single(result);
        Assert.Equal("ethereum", record.Slug);
        Assert.Equal(ContractRecordKind.Chain, record.Kind);
        Assert.Equal("1", record.Identifier);
        Assert.Equal(record.LastSyncedUtc, record.LastChangedUtc);
        Assert.True(File.Exists(Path.Combine(_dir, "chains.json")));
    }

    [Fact]
    public async Task ReconcileChainsAsync_SameDataAgain_KeepsLastChangedUtc_ButBumpsLastSyncedUtc()
    {
        var store = new JsonContractDataStore(_dir);
        var chains = new[] { new Chain { Slug = "ethereum", Name = "Ethereum", TvlUsd = 1, EvmChainId = 1 } };

        var first = (await store.ReconcileChainsAsync(chains)).Single();
        await Task.Delay(10);
        var second = (await store.ReconcileChainsAsync(chains)).Single();

        Assert.Equal(first.LastChangedUtc, second.LastChangedUtc);
        Assert.True(second.LastSyncedUtc > first.LastSyncedUtc);
    }

    [Fact]
    public async Task ReconcileChainsAsync_IdentifierChanges_BumpsLastChangedUtc()
    {
        var store = new JsonContractDataStore(_dir);
        var first = (await store.ReconcileChainsAsync(new[]
        {
            new Chain { Slug = "ethereum", Name = "Ethereum", TvlUsd = 1, EvmChainId = 1 },
        })).Single();

        await Task.Delay(10);
        var second = (await store.ReconcileChainsAsync(new[]
        {
            new Chain { Slug = "ethereum", Name = "Ethereum", TvlUsd = 1, EvmChainId = 2 },
        })).Single();

        Assert.NotEqual(first.LastChangedUtc, second.LastChangedUtc);
        Assert.Equal("2", second.Identifier);
    }

    [Fact]
    public async Task ReconcileProtocolsAsync_PersistsContractAddressAsIdentifier()
    {
        var store = new JsonContractDataStore(_dir);
        var protocols = new[]
        {
            new Protocol { Slug = "lido", Name = "Lido", TvlUsd = 100, ContractAddress = "ethereum:0xabc" },
        };

        var result = (await store.ReconcileProtocolsAsync(protocols)).Single();

        Assert.Equal(ContractRecordKind.Protocol, result.Kind);
        Assert.Equal("ethereum:0xabc", result.Identifier);
        Assert.True(File.Exists(Path.Combine(_dir, "protocols.json")));
    }

    [Fact]
    public async Task ReconcileChainsAsync_ReloadsPreviousSnapshotAcrossInstances()
    {
        var first = new JsonContractDataStore(_dir);
        var firstResult = (await first.ReconcileChainsAsync(new[]
        {
            new Chain { Slug = "ethereum", Name = "Ethereum", TvlUsd = 1, EvmChainId = 1 },
        })).Single();

        await Task.Delay(10);

        var second = new JsonContractDataStore(_dir);
        var secondResult = (await second.ReconcileChainsAsync(new[]
        {
            new Chain { Slug = "ethereum", Name = "Ethereum", TvlUsd = 2, EvmChainId = 1 },
        })).Single();

        // Identity unchanged (same name/chain id) across the two store instances, so LastChangedUtc
        // should carry over from the first call even though a brand-new JsonContractDataStore
        // instance loaded it fresh from disk (proves on-disk persistence + reload works).
        Assert.Equal(firstResult.LastChangedUtc, secondResult.LastChangedUtc);
        Assert.True(secondResult.LastSyncedUtc > firstResult.LastSyncedUtc);
    }

    public void Dispose()
    {
        if (Directory.Exists(_dir))
        {
            Directory.Delete(_dir, recursive: true);
        }
    }
}
