namespace CPTrace.Core.Models;

public enum ProxyKind
{
    None,
    Http,
    Https,
    Socks4,
    Socks5,

    /// <summary>Use the OS-configured default proxy (Windows proxy settings / env vars) instead of a manual host:port.</summary>
    System,
}

public sealed class ProxySettings
{
    public ProxyKind Kind { get; set; } = ProxyKind.None;
    public string? Host { get; set; }
    public int Port { get; set; }
    public string? Username { get; set; }
    public string? Password { get; set; }

    /// <summary>Manual proxy kinds need a host; <see cref="ProxyKind.System"/> doesn't (it defers to the OS).</summary>
    public bool IsEnabled => Kind switch
    {
        ProxyKind.None => false,
        ProxyKind.System => true,
        _ => !string.IsNullOrWhiteSpace(Host),
    };

    public bool RequiresManualHost => Kind is not ProxyKind.None and not ProxyKind.System;
}
