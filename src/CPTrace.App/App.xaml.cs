using System.Threading;
using System.Windows;
using CPTrace.App.Services;
using CPTrace.App.ViewModels;
using CPTrace.Data;
using CPTrace.Data.Persistence;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace CPTrace.App;

public partial class App : Application
{
    // Per-user names: one CPTrace per Windows session. A second launch signals the first
    // (which may be hidden in the tray) to show itself, then exits.
    private const string InstanceMutexName = @"Local\CPTrace.SingleInstance";
    private const string ShowEventName = @"Local\CPTrace.ShowWindow";

    private IHost? _host;
    private Mutex? _instanceMutex;
    private EventWaitHandle? _showEvent;

    protected override async void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        var debugInstance = IsDebugTestInstance();
        if (debugInstance)
        {
            await StartAppAsync(debugInstance);
            return;
        }

        // Create the show-event together with the mutex, before any slow startup work, so a
        // second launch during the first one's startup can still signal it. The event is
        // auto-reset and stays set until the listener (started once the window exists) consumes it.
        _showEvent = new EventWaitHandle(false, EventResetMode.AutoReset, ShowEventName);
        // A crashed instance can't block us: Windows destroys the mutex when its last handle closes.
        _instanceMutex = new Mutex(initiallyOwned: true, InstanceMutexName, out var isFirstInstance);
        if (!isFirstInstance)
        {
            _showEvent.Set();
            _showEvent.Dispose();
            _showEvent = null;
            _instanceMutex?.Dispose();
            _instanceMutex = null;
            Shutdown();
            return;
        }

        await StartAppAsync(debugInstance: false);
    }

    private async Task StartAppAsync(bool debugInstance)
    {
        _host = Host.CreateDefaultBuilder()
            .ConfigureServices(services =>
            {
                services.AddCPTraceData();

                services.AddSingleton<ThemeService>();
                services.AddSingleton<ToastService>();
                services.AddSingleton<ExportService>();
                services.AddSingleton<AlertService>();

                services.AddSingleton<MainViewModel>();
                services.AddSingleton<DashboardViewModel>();
                services.AddSingleton<ProtocolsViewModel>();
                services.AddSingleton<CompareViewModel>();
                services.AddSingleton<AlertsViewModel>();
                services.AddSingleton<StablecoinsViewModel>();
                services.AddSingleton<YieldsViewModel>();
                services.AddSingleton<DexsViewModel>();
                services.AddSingleton<MarketsViewModel>();
                services.AddSingleton<SettingsViewModel>();
                services.AddSingleton<MainWindow>();
            })
            .Build();

        // Alerts must be listening before the first poll lands.
        _host.Services.GetRequiredService<AlertService>();

        await _host.StartAsync();

        var settingsService = _host.Services.GetRequiredService<SettingsService>();
        var themeService = _host.Services.GetRequiredService<ThemeService>();
        themeService.Apply(settingsService.Settings.Theme, settingsService.Settings.AccentColor, settingsService.Settings.Style);

        var mainWindow = _host.Services.GetRequiredService<MainWindow>();
        if (debugInstance)
        {
            // Off-screen and never activated: can be captured by handle without covering the
            // user's own (real) CPTrace or stealing focus.
            mainWindow.WindowStartupLocation = WindowStartupLocation.Manual;
            mainWindow.Left = -20000;
            mainWindow.Top = 0;
            mainWindow.ShowActivated = false;
            mainWindow.Show();
            return;
        }

        mainWindow.Show();

        ListenForSecondInstance(mainWindow);
    }

    /// <summary>
    /// Debug builds only: CPTRACE_DEBUG_INSTANCE=1 runs a test copy beside the user's instance
    /// (no single-instance lock, no show-event listener, window placed off-screen).
    /// </summary>
    private static bool IsDebugTestInstance()
    {
#if DEBUG
        return Environment.GetEnvironmentVariable("CPTRACE_DEBUG_INSTANCE") == "1";
#else
        return false;
#endif
    }

    private void ListenForSecondInstance(MainWindow mainWindow)
    {
        var showEvent = _showEvent!;
        var thread = new Thread(() =>
        {
            try
            {
                while (showEvent.WaitOne())
                {
                    Dispatcher.BeginInvoke(() => mainWindow.ShowFromTray());
                }
            }
            catch (ObjectDisposedException)
            {
                // App is exiting.
            }
        })
        {
            IsBackground = true,
            Name = "CPTrace second-instance listener",
        };
        thread.Start();
    }

    protected override async void OnExit(ExitEventArgs e)
    {
        _showEvent?.Dispose();
        if (_instanceMutex is not null)
        {
            try
            {
                _instanceMutex.ReleaseMutex();
            }
            catch (ApplicationException)
            {
                // Not owned (this was a second instance).
            }

            _instanceMutex.Dispose();
        }

        if (_host is not null)
        {
            await _host.StopAsync();
            _host.Dispose();
        }

        base.OnExit(e);
    }
}
