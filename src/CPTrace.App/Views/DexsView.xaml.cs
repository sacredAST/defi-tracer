using System.Windows;
using System.Windows.Controls;
using CPTrace.App.ViewModels;

namespace CPTrace.App.Views;

public partial class DexsView : UserControl
{
    public DexsView()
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
