using CPTrace.Core.Models;
using CPTrace.Data.Persistence;

namespace CPTrace.Tests.Persistence;

public class SettingsServiceTests
{
    [Fact]
    public void Constructor_SeedsDefaultEndpoints_WhenNoneStored()
    {
        var store = new FakeSettingsStore(new AppSettings());
        var service = new SettingsService(store);

        Assert.NotEmpty(service.GetAllEndpoints());
    }

    [Fact]
    public void Constructor_DoesNotSeed_WhenEndpointsAlreadyStored()
    {
        var existing = new AppSettings
        {
            RpcEndpoints = { new RpcEndpoint { ChainSlug = "Ethereum", Name = "Custom", Url = "https://example.com" } },
        };
        var store = new FakeSettingsStore(existing);
        var service = new SettingsService(store);

        Assert.Single(service.GetAllEndpoints());
    }

    [Fact]
    public void AddOrUpdate_AddsNewEndpoint()
    {
        var store = new FakeSettingsStore(new AppSettings { RpcEndpoints = { } });
        var service = new SettingsService(store);
        var before = service.GetAllEndpoints().Count;

        service.AddOrUpdate(new RpcEndpoint { ChainSlug = "Base", Name = "Custom", Url = "https://base.example.com" });

        Assert.Equal(before + 1, service.GetAllEndpoints().Count);
        Assert.Contains(service.GetEndpointsForChain("Base"), e => e.Url == "https://base.example.com");
    }

    [Fact]
    public void AddOrUpdate_UpdatesExistingEndpoint_WhenChainAndUrlMatch()
    {
        var existing = new AppSettings
        {
            RpcEndpoints = { new RpcEndpoint { ChainSlug = "Ethereum", Name = "Old Name", Url = "https://eth.example.com" } },
        };
        var store = new FakeSettingsStore(existing);
        var service = new SettingsService(store);

        service.AddOrUpdate(new RpcEndpoint { ChainSlug = "ethereum", Name = "New Name", Url = "https://ETH.example.com" });

        var endpoint = Assert.Single(service.GetEndpointsForChain("Ethereum"));
        Assert.Equal("New Name", endpoint.Name);
    }

    [Fact]
    public void Remove_RemovesMatchingEndpoint_CaseInsensitive()
    {
        var existing = new AppSettings
        {
            RpcEndpoints = { new RpcEndpoint { ChainSlug = "Ethereum", Name = "Public", Url = "https://eth.example.com" } },
        };
        var store = new FakeSettingsStore(existing);
        var service = new SettingsService(store);

        service.Remove("ETHEREUM", "https://ETH.EXAMPLE.COM");

        Assert.Empty(service.GetEndpointsForChain("Ethereum"));
    }

    [Fact]
    public async Task ToggleAsync_StarsThenUnstars_AndSavesEachTime()
    {
        var store = new FakeSettingsStore(new AppSettings());
        var service = new SettingsService(store);

        Assert.True(await service.ToggleAsync(WatchKind.Protocol, "aave-v3", "Aave V3"));
        Assert.True(service.IsWatched(WatchKind.Protocol, "AAVE-V3"));
        Assert.Single(store.Saved!.Watchlist);

        Assert.False(await service.ToggleAsync(WatchKind.Protocol, "aave-v3", "Aave V3"));
        Assert.False(service.IsWatched(WatchKind.Protocol, "aave-v3"));
        Assert.Empty(store.Saved!.Watchlist);
    }

    [Fact]
    public async Task ToggleAsync_TreatsSameKeyOfDifferentKindsAsSeparateItems()
    {
        var service = new SettingsService(new FakeSettingsStore(new AppSettings()));

        await service.ToggleAsync(WatchKind.Chain, "Base", "Base");

        Assert.True(service.IsWatched(WatchKind.Chain, "Base"));
        Assert.False(service.IsWatched(WatchKind.Protocol, "Base"));
    }

    [Fact]
    public async Task ToggleAsync_RaisesWatchlistChanged()
    {
        var service = new SettingsService(new FakeSettingsStore(new AppSettings()));
        var raised = 0;
        service.WatchlistChanged += (_, _) => raised++;

        await service.ToggleAsync(WatchKind.Chain, "Ethereum", "Ethereum");

        Assert.Equal(1, raised);
    }

    [Fact]
    public async Task PersistAsync_SavesCurrentSettingsToStore()
    {
        var store = new FakeSettingsStore(new AppSettings { RpcEndpoints = { } });
        var service = new SettingsService(store);

        service.AddOrUpdate(new RpcEndpoint { ChainSlug = "Base", Name = "Custom", Url = "https://base.example.com" });
        await service.PersistAsync();

        Assert.NotNull(store.Saved);
        Assert.Contains(store.Saved!.RpcEndpoints, e => e.ChainSlug == "Base");
    }
}
