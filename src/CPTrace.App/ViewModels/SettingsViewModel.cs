using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CPTrace.App.Services;
using CPTrace.Core.Abstractions;
using CPTrace.Core.Models;
using CPTrace.Data.Persistence;

namespace CPTrace.App.ViewModels;

public sealed partial class SettingsViewModel : ObservableObject
{
    private readonly SettingsService _settingsService;
    private readonly ISettingsStore _settingsStore;
    private readonly ThemeService _themeService;
    private readonly IChainRpcClient _rpcClient;

    public ObservableCollection<RpcEndpointRowViewModel> Endpoints { get; } = new();

    public IReadOnlyList<AppTheme> Themes { get; } = Enum.GetValues<AppTheme>();

    public IReadOnlyList<AppStyle> Styles { get; } = Enum.GetValues<AppStyle>();

    public IReadOnlyList<ProxyKind> ProxyKinds { get; } = Enum.GetValues<ProxyKind>();

    public IReadOnlyList<string> AccentPresets { get; } = new[]
    {
        // Indigo, sky, cyan, emerald, amber, rose, violet, classic Windows blue.
        "#6366F1", "#0EA5E9", "#06B6D4", "#10B981", "#F59E0B", "#F43F5E", "#8B5CF6", "#0078D4",
    };

    [ObservableProperty]
    private bool _closeToTray;

    [ObservableProperty]
    private AppTheme _theme;

    [ObservableProperty]
    private AppStyle _style;

    [ObservableProperty]
    private string _accentColor = "#6366F1";

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsManualProxy))]
    private ProxyKind _selectedProxyKind;

    /// <summary>Host/port/credentials only apply to manual proxy kinds, not None/System.</summary>
    public bool IsManualProxy => SelectedProxyKind is not ProxyKind.None and not ProxyKind.System;

    [ObservableProperty]
    private string? _proxyHost;

    [ObservableProperty]
    private int _proxyPort;

    [ObservableProperty]
    private string? _proxyUsername;

    [ObservableProperty]
    private string? _proxyPassword;

    [ObservableProperty]
    private int _tvlRefreshSeconds;

    [ObservableProperty]
    private int _rpcHealthRefreshSeconds;

    /// <summary>Background refresh choices for the Stablecoins / Yields / DEX volume pages.</summary>
    public IReadOnlyList<int> MarketsRefreshOptions => AppSettings.MarketsRefreshOptions;

    [ObservableProperty]
    private int _marketsRefreshMinutes;

    [ObservableProperty]
    private string _newEndpointChainSlug = string.Empty;

    [ObservableProperty]
    private string _newEndpointName = string.Empty;

    [ObservableProperty]
    private string _newEndpointUrl = string.Empty;

    [ObservableProperty]
    private string? _statusMessage;

    public SettingsViewModel(
        SettingsService settingsService,
        ISettingsStore settingsStore,
        ThemeService themeService,
        IChainRpcClient rpcClient)
    {
        _settingsService = settingsService;
        _settingsStore = settingsStore;
        _themeService = themeService;
        _rpcClient = rpcClient;

        var settings = _settingsService.Settings;
        _theme = settings.Theme;
        _style = settings.Style;
        _accentColor = settings.AccentColor;
        _closeToTray = settings.CloseToTray;
        _selectedProxyKind = settings.Proxy.Kind;
        _proxyHost = settings.Proxy.Host;
        _proxyPort = settings.Proxy.Port;
        _proxyUsername = settings.Proxy.Username;
        _proxyPassword = settings.Proxy.Password;
        _tvlRefreshSeconds = settings.TvlRefreshSeconds;
        _rpcHealthRefreshSeconds = settings.RpcHealthRefreshSeconds;
        _marketsRefreshMinutes = AppSettings.NormalizeMarketsRefreshMinutes(settings.MarketsRefreshMinutes);

        RefreshEndpoints();
    }

    partial void OnThemeChanged(AppTheme value) => _themeService.Apply(value, AccentColor, Style);

    partial void OnStyleChanged(AppStyle value) => _themeService.Apply(Theme, AccentColor, value);

    private void RefreshEndpoints()
    {
        Endpoints.Clear();
        foreach (var endpoint in _settingsService.GetAllEndpoints().OrderBy(e => e.ChainSlug))
        {
            Endpoints.Add(new RpcEndpointRowViewModel(endpoint));
        }
    }

    [RelayCommand]
    private void AddEndpoint()
    {
        if (string.IsNullOrWhiteSpace(NewEndpointChainSlug) || string.IsNullOrWhiteSpace(NewEndpointUrl))
        {
            StatusMessage = "Chain and URL are required.";
            return;
        }

        _settingsService.AddOrUpdate(new RpcEndpoint
        {
            ChainSlug = NewEndpointChainSlug.Trim(),
            Name = string.IsNullOrWhiteSpace(NewEndpointName) ? "Custom" : NewEndpointName.Trim(),
            Url = NewEndpointUrl.Trim(),
            IsDefault = false,
        });

        NewEndpointChainSlug = string.Empty;
        NewEndpointName = string.Empty;
        NewEndpointUrl = string.Empty;
        StatusMessage = "Endpoint added — remember to Save.";
        RefreshEndpoints();
    }

    [RelayCommand]
    private void RemoveEndpoint(RpcEndpointRowViewModel? row)
    {
        if (row is null)
        {
            return;
        }

        _settingsService.Remove(row.ChainSlug, row.Url);
        StatusMessage = "Endpoint removed — remember to Save.";
        RefreshEndpoints();
    }

    [RelayCommand]
    private async Task TestEndpointAsync(RpcEndpointRowViewModel? row)
    {
        if (row is null)
        {
            return;
        }

        row.TestStatus = "Testing...";
        var health = await _rpcClient.CheckHealthAsync(new RpcEndpoint
        {
            ChainSlug = row.ChainSlug,
            Name = row.Name,
            Url = row.Url,
        });

        row.TestStatus = health.Status switch
        {
            HealthStatus.Online => $"Online — {health.LatencyMs} ms, block {health.BlockNumber}",
            HealthStatus.Slow => $"Slow — {health.LatencyMs} ms, block {health.BlockNumber}",
            HealthStatus.Down => $"Down — {health.Error}",
            _ => "Unknown",
        };
    }

    /// <summary>Title bar theme toggle: applies and persists immediately (no Save needed).</summary>
    public async Task SetThemeAndSaveAsync(AppTheme theme)
    {
        Theme = theme;
        _settingsService.Settings.Theme = theme;
        await _settingsService.PersistAsync();
    }

    [RelayCommand]
    private void PreviewTheme()
    {
        _themeService.Apply(Theme, AccentColor, Style);
    }

    [RelayCommand]
    private void SelectAccent(string? hex)
    {
        if (string.IsNullOrWhiteSpace(hex))
        {
            return;
        }

        AccentColor = hex;
        _themeService.Apply(Theme, AccentColor, Style);
    }

    [RelayCommand]
    private async Task SaveAsync()
    {
        var settings = _settingsService.Settings;
        settings.Theme = Theme;
        settings.Style = Style;
        settings.AccentColor = AccentColor;
        settings.CloseToTray = CloseToTray;
        settings.Proxy.Kind = SelectedProxyKind;
        settings.Proxy.Host = ProxyHost;
        settings.Proxy.Port = ProxyPort;
        settings.Proxy.Username = ProxyUsername;
        settings.Proxy.Password = ProxyPassword;
        settings.TvlRefreshSeconds = Math.Max(30, TvlRefreshSeconds);
        settings.RpcHealthRefreshSeconds = Math.Max(10, RpcHealthRefreshSeconds);
        settings.MarketsRefreshMinutes = AppSettings.NormalizeMarketsRefreshMinutes(MarketsRefreshMinutes);

        await _settingsStore.SaveAsync(settings);
        _themeService.Apply(Theme, AccentColor, Style);
        StatusMessage = "Settings saved.";
    }
}
