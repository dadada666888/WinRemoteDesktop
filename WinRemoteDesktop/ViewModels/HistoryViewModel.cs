using System.Collections.ObjectModel;
using System.Windows;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using WinRemoteDesktop.Models;
using WinRemoteDesktop.Services;

namespace WinRemoteDesktop.ViewModels;

public partial class HistoryViewModel : ObservableObject
{
    private readonly AppState _app = AppState.Instance;

    [ObservableProperty] private ObservableCollection<ConnectionHistory> _history = new();
    [ObservableProperty] private string _countText = "共 0 条";

    public HistoryViewModel()
    {
        LoadHistory();
    }

    [RelayCommand]
    private void LoadHistory()
    {
        var list = _app.Db.GetHistory();
        History = new ObservableCollection<ConnectionHistory>(list);
        CountText = $"共 {list.Count} 条";
    }

    [RelayCommand]
    private void ClearHistory()
    {
        if (MessageBox.Show("确认清空？", "提示", MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes)
            return;
        _app.Db.ClearHistory();
        LoadHistory();
    }
}
