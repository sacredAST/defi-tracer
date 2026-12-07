using System.Windows.Controls;
using CPTrace.App.ViewModels;

namespace CPTrace.App.Views;

public partial class DashboardView : UserControl
{
    public DashboardView()
    {
        InitializeComponent();
    }

    private void ChainRow_DoubleClick(object sender, System.Windows.Input.MouseButtonEventArgs e)
    {
        if (sender is DataGridRow { DataContext: ChainRowViewModel row } &&
            DataContext is DashboardViewModel viewModel &&
            viewModel.ViewDetailsCommand.CanExecute(row))
        {
            viewModel.ViewDetailsCommand.Execute(row);
        }
    }
}
