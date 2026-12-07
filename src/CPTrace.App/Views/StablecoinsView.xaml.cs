using System.Windows;
using System.Windows.Controls;
using CPTrace.App.ViewModels;

namespace CPTrace.App.Views;

public partial class StablecoinsView : UserControl
{
    public StablecoinsView()
    {
        InitializeComponent();
    }

    private async void OnLoaded(object sender, RoutedEventArgs e)
    {
        if (DataContext is ILazyPage page)
        {
            await page.EnsureLoadedAsync();
        }
    }
}
