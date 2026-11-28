namespace CPTrace.Core.Models;

public enum AppTheme
{
    Light,
    Dark,
    System,
}

public sealed class AppSettings
{
    public AppTheme Theme { get; set; } = AppTheme.System;
    public string AccentColor { get; set; } = "#0078D4";
    public ProxySettings Proxy { get; set; } = new();
    public List<RpcEndpoint> RpcEndpoints { get; set; } = new();
    public int TvlRefreshSeconds { get; set; } = 300;
    public int RpcHealthRefreshSeconds { get; set; } = 30;
}
