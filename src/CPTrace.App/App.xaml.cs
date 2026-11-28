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
    private IHost? _host;

    protected override async void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        _host = Host.CreateDefaultBuilder()
            .ConfigureServices(services =>
            {
                services.AddCPTraceData();

                services.AddSingleton<ThemeService>();
                services.AddSingleton<MainViewModel>();
                services.AddSingleton<DashboardViewModel>();
                services.AddSingleton<ProtocolsViewModel>();
                services.AddSingleton<SettingsViewModel>();
                services.AddSingleton<MainWindow>();
            })
            .Build();

        await _host.StartAsync();

        var settingsService = _host.Services.GetRequiredService<SettingsService>();
        var themeService = _host.Services.GetRequiredService<ThemeService>();
        themeService.Apply(settingsService.Settings.Theme, settingsService.Settings.AccentColor);

        var mainWindow = _host.Services.GetRequiredService<MainWindow>();
        mainWindow.Show();
    }

    protected override async void OnExit(ExitEventArgs e)
    {
        if (_host is not null)
        {
            await _host.StopAsync();
            _host.Dispose();
        }

        base.OnExit(e);
    }
}
