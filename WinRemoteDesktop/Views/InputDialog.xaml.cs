using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows;

namespace WinRemoteDesktop.Views;

public partial class InputDialog : Window, INotifyPropertyChanged
{
    private string _dialogTitle = "";
    private string _prompt = "";
    private string _inputText = "";

    public string DialogTitle { get => _dialogTitle; set { _dialogTitle = value; OnPropertyChanged(); } }
    public string Prompt { get => _prompt; set { _prompt = value; OnPropertyChanged(); } }
    public string InputText { get => _inputText; set { _inputText = value; OnPropertyChanged(); } }

    public InputDialog(string title, string prompt)
    {
        DialogTitle = title;
        Prompt = prompt;
        DataContext = this;
        InitializeComponent();
        Loaded += (s, e) => txtInput.Focus();
    }

    private void Ok_Click(object sender, RoutedEventArgs e) { DialogResult = true; Close(); }
    private void Cancel_Click(object sender, RoutedEventArgs e) { DialogResult = false; Close(); }

    public event PropertyChangedEventHandler? PropertyChanged;
    private void OnPropertyChanged([CallerMemberName] string? name = null)
        => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
}
