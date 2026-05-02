using System.Windows;
using System.Windows.Controls;

namespace WinRemoteDesktop.Views;

public partial class ConnectionDialog : Window
{
    private readonly ViewModels.ConnectionViewModel _vm;

    public ConnectionDialog(string? editServer = null)
    {
        InitializeComponent();
        _vm = new ViewModels.ConnectionViewModel(editServer);
        DataContext = _vm;
        Title = _vm.Title;

        pwdBox.PasswordChanged += (s, e) => _vm.Password = pwdBox.Password;
        if (_vm.IsEditMode)
            Loaded += (s, e) => pwdBox.Password = _vm.Password;
    }

    private void Save_Click(object sender, RoutedEventArgs e)
    {
        _vm.SaveCommand.Execute(this);
    }
}
