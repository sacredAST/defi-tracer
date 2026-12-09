using System.ComponentModel;
using System.Windows;
using CPTrace.App.Services;
using CPTrace.App.ViewModels;
using CPTrace.Core.Models;
using CPTrace.Data.Persistence;
using H.NotifyIcon.Core;

namespace CPTrace.App;

public partial class MainWindow : Window
{
    private readonly MainViewModel _viewModel;
    private readonly SettingsService _settings;
    private bool _isQuitting;
    private bool _trayHintShown;
    private NativeAppIcon? _appIcon;

    private const string AppIconUri = "pack://application:,,,/CPTrace.App;component/Assets/app.ico";

    public MainWindow(MainViewModel viewModel, SettingsService settings, AlertService alerts, ToastService toast)
    {
        InitializeComponent();
        _viewModel = viewModel;
        _settings = settings;
        DataContext = _viewModel;

        _viewModel.ShowWindowRequested += (_, _) => BringToFront();
        _viewModel.QuitRequested += (_, _) => Quit();
        Behaviors.ClickToCopy.Copied += (_, text) => toast.Show("Copied to clipboard", text, ToastKind.Success);
        alerts.AlertFired += (_, alert) => Notify($"Alert · {alert.Rule.Name}", alert.Message, NotificationIcon.Warning);

        StateChanged += (_, _) => UpdateMaximizedLayout();
        Loaded += (_, _) =>
        {
            TrayIcon.ForceCreate(enablesEfficiencyMode: false);
            OpenTrayMenuForDebugCapture();
        };
    }

    /// <summary>
    /// Debug builds only: CPTRACE_DEBUG_TRAY_MENU=1 opens the tray menu over the window, so its
    /// design can be checked without clicking the shell's notification area.
    /// </summary>
    [System.Diagnostics.Conditional("DEBUG")]
    private void OpenTrayMenuForDebugCapture()
    {
        if (Environment.GetEnvironmentVariable("CPTRACE_DEBUG_TRAY_MENU") != "1" || TrayIcon.ContextMenu is not { } menu)
        {
            return;
        }

        Dispatcher.BeginInvoke(() =>
        {
            menu.DataContext = DataContext;
            menu.PlacementTarget = this;
            menu.Placement = System.Windows.Controls.Primitives.PlacementMode.Center;
            menu.StaysOpen = true;
            menu.IsOpen = true;
        }, System.Windows.Threading.DispatcherPriority.ApplicationIdle);
    }

    /// <summary>Real exit (tray "Quit"), bypassing close-to-tray.</summary>
    public void Quit()
    {
        _isQuitting = true;
        TrayIcon.Dispose();
        Application.Current.Shutdown();
    }

    protected override void OnClosing(CancelEventArgs e)
    {
        if (!_isQuitting && _settings.Settings.CloseToTray)
        {
            e.Cancel = true;
            Hide();
            if (!_trayHintShown)
            {
                _trayHintShown = true;
                NotifyWithAppIcon("CPTrace is still running", "Monitoring and alerts continue in the background. Right-click the tray icon to quit.");
            }

            return;
        }

        _isQuitting = true;
        TrayIcon.Dispose();
        base.OnClosing(e);
    }

    protected override void OnClosed(EventArgs e)
    {
        base.OnClosed(e);
        _appIcon?.Dispose();
        Application.Current.Shutdown();
    }

    /// <summary>Called when a second launch of the exe asks this instance to come forward.</summary>
    public void ShowFromTray() => BringToFront();

    private void BringToFront()
    {
        Show();
        if (WindowState == WindowState.Minimized)
        {
            WindowState = WindowState.Normal;
        }

        Activate();
        Topmost = true;  // nudge past foreground-lock so the window really comes up
        Topmost = false;
        Focus();
    }

    private void Notify(string title, string message, NotificationIcon icon)
    {
        try
        {
            TrayIcon.ShowNotification(title, message, icon);
        }
        catch (Exception ex)
        {
            // Notifications are best-effort (e.g. Focus Assist, policy); never crash for one.
            System.Diagnostics.Debug.WriteLine($"Tray notification failed: {ex.Message}");
        }
    }

    /// <summary>Balloon that shows the CPTrace logo as its large icon instead of a stock symbol.</summary>
    private void NotifyWithAppIcon(string title, string message)
    {
        _appIcon ??= NativeAppIcon.TryLoad(AppIconUri);
        if (_appIcon is null)
        {
            Notify(title, message, NotificationIcon.Info);
            return;
        }

        try
        {
            TrayIcon.ShowNotification(title, message, NotificationIcon.None, _appIcon.Handle, largeIcon: true);
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Tray notification failed: {ex.Message}");
        }
    }

    /// <summary>
    /// A WindowChrome window maximizes past the screen by the resize border on every side, so
    /// pad the content in by that much while maximized, and swap the maximize/restore glyph.
    /// </summary>
    private void UpdateMaximizedLayout()
    {
        var maximized = WindowState == WindowState.Maximized;
        var border = SystemParameters.WindowResizeBorderThickness;
        RootGrid.Margin = maximized
            ? new Thickness(border.Left + 4, border.Top + 4, border.Right + 4, border.Bottom + 4)
            : new Thickness(0);
        MaxButton.Content = maximized ? "" : "";
        MaxButton.SetValue(System.Windows.Automation.AutomationProperties.NameProperty, maximized ? "Restore" : "Maximize");
    }

    private void Minimize_Click(object sender, RoutedEventArgs e) => WindowState = WindowState.Minimized;

    private void Maximize_Click(object sender, RoutedEventArgs e) =>
        WindowState = WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized;

    private void Close_Click(object sender, RoutedEventArgs e) => Close();
}
