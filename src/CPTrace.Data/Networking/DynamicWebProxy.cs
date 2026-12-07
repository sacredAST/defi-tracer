using System.Net;
using CPTrace.Core.Abstractions;
using CPTrace.Core.Models;

namespace CPTrace.Data.Networking;

/// <summary>
/// Re-reads proxy settings from <see cref="IProxyConfigProvider"/> on every call so that
/// changes made in Settings take effect immediately, without recreating HttpClient handlers.
/// </summary>
public sealed class DynamicWebProxy : IWebProxy
{
    private readonly IProxyConfigProvider _proxyConfigProvider;

    public DynamicWebProxy(IProxyConfigProvider proxyConfigProvider)
    {
        _proxyConfigProvider = proxyConfigProvider;
    }

    public ICredentials? Credentials { get; set; }

    public Uri? GetProxy(Uri destination)
    {
        var settings = _proxyConfigProvider.Current;
        if (!settings.IsEnabled)
        {
            return null;
        }

        if (settings.Kind == ProxyKind.System)
        {
            Credentials = CredentialCache.DefaultCredentials;
            return WebRequest.GetSystemWebProxy().GetProxy(destination);
        }

        Credentials = string.IsNullOrEmpty(settings.Username)
            ? null
            : new NetworkCredential(settings.Username, settings.Password);

        var scheme = settings.Kind switch
        {
            ProxyKind.Https => "https",
            ProxyKind.Socks4 => "socks4",
            ProxyKind.Socks5 => "socks5",
            _ => "http",
        };
        return new Uri($"{scheme}://{settings.Host}:{settings.Port}");
    }

    public bool IsBypassed(Uri host) => !_proxyConfigProvider.Current.IsEnabled;
}
