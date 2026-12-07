namespace CPTrace.Core.Models;

public enum AppTheme
{
    Light,
    Dark,
    System,
}

/// <summary>Visual design preset — independent of light/dark/accent color.</summary>
public enum AppStyle
{
    /// <summary>Rounded "floating" cards with soft drop shadows (default, web-dashboard style).</summary>
    Soft,

    /// <summary>Flatter, denser cards with sharper corners and no shadow.</summary>
    Flat,

    /// <summary>Translucent "glass" cards with a stronger accent tint and blur-like layering.</summary>
    Glass,
}

public sealed class AppSettings
{
    public AppTheme Theme { get; set; } = AppTheme.System;
    public AppStyle Style { get; set; } = AppStyle.Soft;
    public string AccentColor { get; set; } = "#6366F1";

    /// <summary>Closing the window hides it to the notification area instead of exiting.</summary>
    public bool CloseToTray { get; set; } = true;
    public ProxySettings Proxy { get; set; } = new();
    public List<RpcEndpoint> RpcEndpoints { get; set; } = new();
    public int TvlRefreshSeconds { get; set; } = 300;
    public int RpcHealthRefreshSeconds { get; set; } = 30;
    public List<WatchItem> Watchlist { get; set; } = new();
    public List<AlertRule> AlertRules { get; set; } = new();
}
