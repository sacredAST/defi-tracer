using CPTrace.Core.Models;

namespace CPTrace.Tests.Models;

public class ProxySettingsTests
{
    [Fact]
    public void IsEnabled_FalseByDefault()
    {
        var settings = new ProxySettings();
        Assert.False(settings.IsEnabled);
    }

    [Fact]
    public void IsEnabled_FalseWhenKindIsNone_EvenWithHostSet()
    {
        var settings = new ProxySettings { Kind = ProxyKind.None, Host = "127.0.0.1", Port = 1080 };
        Assert.False(settings.IsEnabled);
    }

    [Theory]
    [InlineData(ProxyKind.Http)]
    [InlineData(ProxyKind.Https)]
    [InlineData(ProxyKind.Socks4)]
    [InlineData(ProxyKind.Socks5)]
    public void IsEnabled_TrueWhenKindSetAndHostPresent(ProxyKind kind)
    {
        var settings = new ProxySettings { Kind = kind, Host = "127.0.0.1", Port = 1080 };
        Assert.True(settings.IsEnabled);
    }

    [Theory]
    [InlineData(ProxyKind.Http)]
    [InlineData(ProxyKind.Https)]
    [InlineData(ProxyKind.Socks4)]
    [InlineData(ProxyKind.Socks5)]
    public void IsEnabled_FalseWhenHostMissing(ProxyKind kind)
    {
        var settings = new ProxySettings { Kind = kind, Host = null };
        Assert.False(settings.IsEnabled);
    }

    [Fact]
    public void IsEnabled_TrueForSystemKind_EvenWithoutHost()
    {
        var settings = new ProxySettings { Kind = ProxyKind.System, Host = null };
        Assert.True(settings.IsEnabled);
    }

    [Theory]
    [InlineData(ProxyKind.None, false)]
    [InlineData(ProxyKind.System, false)]
    [InlineData(ProxyKind.Http, true)]
    [InlineData(ProxyKind.Https, true)]
    [InlineData(ProxyKind.Socks4, true)]
    [InlineData(ProxyKind.Socks5, true)]
    public void RequiresManualHost_MatchesKind(ProxyKind kind, bool expected)
    {
        var settings = new ProxySettings { Kind = kind };
        Assert.Equal(expected, settings.RequiresManualHost);
    }
}
