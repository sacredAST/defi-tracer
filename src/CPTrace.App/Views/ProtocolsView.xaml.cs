using System.Windows.Controls;
using CPTrace.App.ViewModels;

namespace CPTrace.App.Views;

public partial class ProtocolsView : UserControl
{
    public ProtocolsView()
    {
        InitializeComponent();
    }

    private void ProtocolRow_DoubleClick(object sender, System.Windows.Input.MouseButtonEventArgs e)
    {
        if (sender is DataGridRow { DataContext: ProtocolRowViewModel row } &&
            DataContext is ProtocolsViewModel viewModel &&
            viewModel.ViewDetailsCommand.CanExecute(row))
        {
            viewModel.ViewDetailsCommand.Execute(row);
        }
    }
}
