using System.Windows;
using System.Windows.Input;
using WinRemoteDesktop.ViewModels;

namespace WinRemoteDesktop.Views;

public partial class MainWindow : Window
{
    private MainViewModel ViewModel => (MainViewModel)DataContext;

    public MainWindow()
    {
        InitializeComponent();
    }

    private void Window_PreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.F && Keyboard.Modifiers == ModifierKeys.Control)
        {
            searchBox.Focus();
            searchBox.SelectAll();
            e.Handled = true;
        }
        else if (e.Key == Key.F5)
        {
            ViewModel.LoadConnectionsCommand.Execute(null);
            e.Handled = true;
        }
        else if (e.Key == Key.Delete && dataGrid.SelectedItem != null)
        {
            ViewModel.DeleteConnectionCommand.Execute(null);
            e.Handled = true;
        }
        else if (e.Key == Key.Enter && dataGrid.SelectedItem != null)
        {
            ViewModel.ConnectCommand.Execute(null);
            e.Handled = true;
        }
    }

    private void DataGrid_MouseDoubleClick(object sender, MouseButtonEventArgs e)
    {
        if (ViewModel.SelectedConnection != null)
            ViewModel.ConnectCommand.Execute(null);
    }

    private void DataGrid_SelectionChanged(object sender, System.Windows.Controls.SelectionChangedEventArgs e)
    {
        ViewModel.HasSelection = ViewModel.SelectedConnection != null;
    }

    private void Connect_Click(object sender, RoutedEventArgs e) => ViewModel.ConnectCommand.Execute(null);
    private void Edit_Click(object sender, RoutedEventArgs e) => ViewModel.EditConnectionCommand.Execute(null);
    private void Delete_Click(object sender, RoutedEventArgs e) => ViewModel.DeleteConnectionCommand.Execute(null);
}
