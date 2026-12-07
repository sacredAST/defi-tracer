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
    private const string InstanceMutexName = "CPTrace.SingleInstance";
    private const string ShowEventName = "CPTrace.ShowWindow";

    private IHost? _host;
    private Mutex? _instanceMutex;
    private EventWaitHandle? _showEvent;

    protected override async void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        _instanceMutex = new Mutex(initiallyOwned: true, InstanceMutexName, out var isFirstInstance);
        if (!isFirstInstance)
        {
            if (EventWaitHandle.TryOpenExisting(ShowEventName, out var existing))
            {
                existing.Set();
                existing.Dispose();
            }

            Shutdown();
            return;
        }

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
        mainWindow.Show();

        ListenForSecondInstance(mainWindow);
    }

    private void ListenForSecondInstance(MainWindow mainWindow)
    {
        _showEvent = new EventWaitHandle(false, EventResetMode.AutoReset, ShowEventName);
        var thread = new Thread(() =>
        {
            try
            {
                while (_showEvent.WaitOne())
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
