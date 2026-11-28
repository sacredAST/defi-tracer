namespace CPTrace.Core.Models;

public enum ProxyKind
{
    None,
    Http,
    Socks5,
}

public sealed class ProxySettings
{
    public ProxyKind Kind { get; set; } = ProxyKind.None;
    public string? Host { get; set; }
    public int Port { get; set; }
    public string? Username { get; set; }
    public string? Password { get; set; }

    public bool IsEnabled => Kind != ProxyKind.None && !string.IsNullOrWhiteSpace(Host);
}
