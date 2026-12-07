using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CPTrace.App.Services;
using CPTrace.Core.Models;

namespace CPTrace.App.ViewModels;

public sealed partial class MainViewModel : ObservableObject
{
    private readonly DashboardViewModel _dashboard;
    private readonly SettingsViewModel _settings;
    private readonly ThemeService _themeService;
    private readonly Dictionary<string, object> _pagesByTag;
    private readonly Stack<object> _backStack = new();

    /// <summary>Exposed so the sidebar footer, title bar and tray header can show live totals.</summary>
    public DashboardViewModel Dashboard => _dashboard;

    public ToastService Toast { get; }

    public IReadOnlyList<NavSection> NavSections { get; }

    [ObservableProperty]
    private object? _currentView;

    [ObservableProperty]
    private string _selectedNavTag = "Dashboard";

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(GoBackCommand))]
    private bool _canGoBack;

    /// <summary>Title bar breadcrumb: the section, then the open detail page (if any).</summary>
    [ObservableProperty]
    private string _sectionTitle = "Dashboard";

    [ObservableProperty]
    private string? _detailTitle;

    /// <summary>Segoe MDL2 glyph for the title bar theme toggle: a sun while dark, a moon while light.</summary>
    [ObservableProperty]
    private string _themeToggleGlyph = "";

    /// <summary>Raised when the tray asks for the window (Open, or a page shortcut).</summary>
    public event EventHandler? ShowWindowRequested;

    /// <summary>Raised by the tray's Quit item — a real exit, bypassing close-to-tray.</summary>
    public event EventHandler? QuitRequested;

    public MainViewModel(
        DashboardViewModel dashboard,
        ProtocolsViewModel protocols,
        CompareViewModel compare,
        AlertsViewModel alerts,
        MarketsViewModel markets,
        SettingsViewModel settings,
        ThemeService themeService,
        ToastService toast)
    {
        _dashboard = dashboard;
        _settings = settings;
        _themeService = themeService;
        Toast = toast;

        // Keys are NavItem.Tag values.
        _pagesByTag = new Dictionary<string, object>
        {
            ["Dashboard"] = dashboard,
            ["Protocols"] = protocols,
            ["Compare"] = compare,
            ["Alerts"] = alerts,
            ["Stablecoins"] = markets.Stablecoins,
            ["Yields"] = markets.Yields,
            ["Dexs"] = markets.Dexs,
            ["Settings"] = settings,
        };

        NavSections = new[]
        {
            new NavSection("MONITOR", new[]
            {
                new NavItem("Dashboard", "Dashboard", ""),
                new NavItem("Protocols", "Protocols", ""),
                new NavItem("Compare", "Compare", ""),
                new NavItem("Alerts", "Alerts", ""),
            }),
            new NavSection("MARKETS", new[]
            {
                new NavItem("Stablecoins", "Stablecoins", ""),
                new NavItem("Yields", "Yields", ""),
                new NavItem("Dexs", "DEX volume", ""),
            }),
            new NavSection("SYSTEM", new[]
            {
                new NavItem("Settings", "Settings", ""),
            }),
        };

        dashboard.NavigationRequested += PushDetail;
        protocols.NavigationRequested += PushDetail;

        _themeService.ThemeApplied += (_, _) => UpdateThemeGlyph();
        UpdateThemeGlyph();

        CurrentView = _dashboard;
        MarkSelected("Dashboard");
    }

    [RelayCommand]
    private void Navigate(string tag)
    {
        _backStack.Clear();
        CanGoBack = false;
        CurrentView = _pagesByTag.TryGetValue(tag, out var page) ? page : _dashboard;
        MarkSelected(_pagesByTag.ContainsKey(tag) ? tag : "Dashboard");
    }

    [RelayCommand(CanExecute = nameof(CanGoBack))]
    private void GoBack()
    {
        if (_backStack.Count == 0)
        {
            return;
        }

        CurrentView = _backStack.Pop();
        CanGoBack = _backStack.Count > 0;
        DetailTitle = CanGoBack ? DescribeDetail(CurrentView) : null;
    }

    [RelayCommand]
    private void ShowWindow() => ShowWindowRequested?.Invoke(this, EventArgs.Empty);

    /// <summary>Tray page shortcut: switch page, then bring the window up.</summary>
    [RelayCommand]
    private void OpenPage(string tag)
    {
        Navigate(tag);
        ShowWindow();
    }

    [RelayCommand]
    private void Quit() => QuitRequested?.Invoke(this, EventArgs.Empty);

    [RelayCommand]
    private Task ToggleThemeAsync() =>
        _settings.SetThemeAndSaveAsync(_themeService.IsDark ? AppTheme.Light : AppTheme.Dark);

    private void MarkSelected(string tag)
    {
        SelectedNavTag = tag;
        foreach (var item in NavSections.SelectMany(s => s.Items))
        {
            item.IsSelected = item.Tag == tag;
        }

        SectionTitle = NavSections.SelectMany(s => s.Items).First(i => i.Tag == tag).Label;
        DetailTitle = null;
    }

    private void PushDetail(object detail)
    {
        if (CurrentView is not null)
        {
            _backStack.Push(CurrentView);
        }

        CurrentView = detail;
        CanGoBack = true;
        DetailTitle = DescribeDetail(detail);
    }

    private static string? DescribeDetail(object? view) => view switch
    {
        ChainDetailViewModel chain => chain.Chain.Name,
        ProtocolDetailViewModel protocol => protocol.Protocol.Name,
        _ => null,
    };

    private void UpdateThemeGlyph() => ThemeToggleGlyph = _themeService.IsDark ? "" : "";
}
