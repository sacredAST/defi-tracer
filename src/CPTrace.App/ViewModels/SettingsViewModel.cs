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

    public IReadOnlyList<ProxyKind> ProxyKinds { get; } = Enum.GetValues<ProxyKind>();

    public IReadOnlyList<string> AccentPresets { get; } = new[]
    {
        "#0078D4", "#E81123", "#107C10", "#FF8C00", "#5C2D91", "#00B7C3",
    };

    [ObservableProperty]
    private AppTheme _theme;

    [ObservableProperty]
    private string _accentColor = "#0078D4";

    [ObservableProperty]
    private ProxyKind _selectedProxyKind;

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
        _accentColor = settings.AccentColor;
        _selectedProxyKind = settings.Proxy.Kind;
        _proxyHost = settings.Proxy.Host;
        _proxyPort = settings.Proxy.Port;
        _proxyUsername = settings.Proxy.Username;
        _proxyPassword = settings.Proxy.Password;
        _tvlRefreshSeconds = settings.TvlRefreshSeconds;
        _rpcHealthRefreshSeconds = settings.RpcHealthRefreshSeconds;

        RefreshEndpoints();
    }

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

    [RelayCommand]
    private void PreviewTheme()
    {
        _themeService.Apply(Theme, AccentColor);
    }

    [RelayCommand]
    private async Task SaveAsync()
    {
        var settings = _settingsService.Settings;
        settings.Theme = Theme;
        settings.AccentColor = AccentColor;
        settings.Proxy.Kind = SelectedProxyKind;
        settings.Proxy.Host = ProxyHost;
        settings.Proxy.Port = ProxyPort;
        settings.Proxy.Username = ProxyUsername;
        settings.Proxy.Password = ProxyPassword;
        settings.TvlRefreshSeconds = Math.Max(30, TvlRefreshSeconds);
        settings.RpcHealthRefreshSeconds = Math.Max(10, RpcHealthRefreshSeconds);

        await _settingsStore.SaveAsync(settings);
        _themeService.Apply(Theme, AccentColor);
        StatusMessage = "Settings saved.";
    }
}
