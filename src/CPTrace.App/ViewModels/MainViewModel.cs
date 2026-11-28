using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace CPTrace.App.ViewModels;

public sealed partial class MainViewModel : ObservableObject
{
    private readonly DashboardViewModel _dashboard;
    private readonly ProtocolsViewModel _protocols;
    private readonly SettingsViewModel _settings;

    [ObservableProperty]
    private object? _currentView;

    [ObservableProperty]
    private string _selectedNavTag = "Dashboard";

    public MainViewModel(DashboardViewModel dashboard, ProtocolsViewModel protocols, SettingsViewModel settings)
    {
        _dashboard = dashboard;
        _protocols = protocols;
        _settings = settings;
        CurrentView = _dashboard;
    }

    [RelayCommand]
    private void Navigate(string tag)
    {
        SelectedNavTag = tag;
        CurrentView = tag switch
        {
            "Protocols" => (object)_protocols,
            "Settings" => _settings,
            _ => _dashboard,
        };
    }
}
