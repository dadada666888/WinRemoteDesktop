using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Windows;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using WinRemoteDesktop.Models;
using WinRemoteDesktop.Services;
using WinRemoteDesktop.Utils;
using WinRemoteDesktop.Views;

namespace WinRemoteDesktop.ViewModels;

public partial class MainViewModel : ObservableObject
{
    private readonly AppState _app = AppState.Instance;

    [ObservableProperty] private ObservableCollection<Connection> _connections = new();
    [ObservableProperty] private ObservableCollection<GroupItem> _groups = new();
    [ObservableProperty] private Connection? _selectedConnection;
    [ObservableProperty] private string _searchText = "";
    [ObservableProperty] private int _selectedGroupIndex;
    [ObservableProperty] private string _statusText = "共 0 项";
    [ObservableProperty] private bool _hasSelection;
    [ObservableProperty] private string _title = "";

    private readonly HashSet<string> _connectedServers = new();
    private readonly Dictionary<string, int> _historyIds = new();

    /// <summary>
    /// 分组下拉选项（包含"全部"和"未分组"）
    /// </summary>
    public class GroupItem
    {
        public long Id { get; set; }  // -1=全部, 0=未分组, >0=具体分组
        public string Name { get; set; } = "";
        public int Count { get; set; }
        public override string ToString() => Count > 0 ? $"{Name} ({Count})" : Name;
    }

    public MainViewModel()
    {
        try
        {
            Title = $"{AppState.AppName} v{AppState.AppVersion}";
            LoadGroups();
            LoadConnections();
        }
        catch (Exception ex)
        {
            MessageBox.Show($"MainViewModel 初始化失败:\n\n{ex}", "错误",
                MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    [RelayCommand]
    private void LoadConnections()
    {
        long groupFilter = GetGroupFilter();
        var list = string.IsNullOrWhiteSpace(SearchText)
            ? _app.Db.GetAll(groupFilter)
            : _app.Db.Search(SearchText, groupFilter);

        Connections = new ObservableCollection<Connection>(list);
        StatusText = $"共 {list.Count} 项";
    }

    [RelayCommand]
    private void LoadGroups()
    {
        var dbGroups = _app.Db.GetGroups();
        int totalConnections = _app.Db.GetAll(-1).Count;
        int ungroupedCount = _app.Db.GetAll(0).Count;

        var items = new List<GroupItem>
        {
            new GroupItem { Id = -1, Name = "全部分组", Count = totalConnections },
            new GroupItem { Id = 0, Name = "未分组", Count = ungroupedCount }
        };

        foreach (var g in dbGroups)
            items.Add(new GroupItem { Id = g.Id, Name = g.Name, Count = g.ConnectionCount });

        int prevId = SelectedGroupIndex >= 0 && SelectedGroupIndex < Groups.Count
            ? (int)Groups[SelectedGroupIndex].Id : -1;

        Groups = new ObservableCollection<GroupItem>(items);

        // 恢复之前的选中项
        for (int i = 0; i < Groups.Count; i++)
        {
            if (Groups[i].Id == prevId) { SelectedGroupIndex = i; return; }
        }
        SelectedGroupIndex = 0;
    }

    partial void OnSearchTextChanged(string value) => LoadConnections();
    partial void OnSelectedGroupIndexChanged(int value) => LoadConnections();
    partial void OnSelectedConnectionChanged(Connection? value) => HasSelection = value != null;

    private long GetGroupFilter()
    {
        if (SelectedGroupIndex < 0 || SelectedGroupIndex >= Groups.Count) return -1;
        return Groups[SelectedGroupIndex].Id;
    }

    [RelayCommand]
    private void AddConnection()
    {
        var dlg = new ConnectionDialog();
        if (dlg.ShowDialog() == true) { LoadConnections(); LoadGroups(); }
    }

    [RelayCommand]
    private void EditConnection()
    {
        if (SelectedConnection == null) return;
        var dlg = new ConnectionDialog(SelectedConnection.ServerAddress);
        if (dlg.ShowDialog() == true) { LoadConnections(); LoadGroups(); }
    }

    [RelayCommand]
    private void DeleteConnection()
    {
        if (SelectedConnection == null) return;
        if (MessageBox.Show("确认删除？", "删除", MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes)
            return;
        _app.Db.Delete(SelectedConnection.ServerAddress);
        LoadConnections();
        LoadGroups();
    }

    [RelayCommand]
    private void Connect()
    {
        if (SelectedConnection == null) return;
        ConnectTo(SelectedConnection);
    }

    [RelayCommand]
    private void ConnectAll()
    {
        if (Connections.Count == 0) return;
        if (MessageBox.Show($"连接全部 {Connections.Count} 个？", "批量连接",
            MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes) return;
        foreach (var conn in Connections) ConnectTo(conn);
    }

    [RelayCommand]
    private void ImportRdp()
    {
        var dialog = new Microsoft.Win32.OpenFileDialog
        {
            Filter = "RDP|*.rdp|所有|*.*",
            Multiselect = true
        };
        if (dialog.ShowDialog() != true) return;
        var list = RdpImporter.ParseMultiple(dialog.FileNames);
        if (list.Count == 0) { MessageBox.Show("未提取到信息"); return; }

        int n = 0;
        foreach (var info in list)
        {
            string addr = info.Port != 3389 ? $"{info.ServerAddress}:{info.Port}" : info.ServerAddress;
            if (_app.Db.Insert(addr, info.Username ?? "", "", "")) n++;
        }
        LoadConnections();
        LoadGroups();
        MessageBox.Show($"导入 {n} 个连接");
    }

    [RelayCommand]
    private void ShowHistory() => new HistoryWindow().ShowDialog();

    [RelayCommand]
    private void ShowAbout() => new AboutWindow().ShowDialog();

    [RelayCommand]
    private void AddGroup()
    {
        var dlg = new InputDialog("新建分组", "请输入分组名称：");
        if (dlg.ShowDialog() == true && !string.IsNullOrWhiteSpace(dlg.InputText))
        {
            _app.Db.GetOrCreateGroup(dlg.InputText);
            LoadGroups();
        }
    }

    private void ConnectTo(Connection conn)
    {
        string key = conn.ServerAddress.Replace(".", "");
        if (_connectedServers.Contains(key))
        {
            MessageBox.Show("已连接，请勿重复！");
            return;
        }

        var rdpWindow = new RdpWindow(conn.ServerAddress, conn.Username,
            CryptoHelper.Decrypt(conn.PasswordEncrypted), conn.Remark, key, _historyIds);

        _connectedServers.Add(key);
        int hid = _app.Db.LogConnection(conn.ServerAddress, conn.Username);
        if (hid > 0) _historyIds[key] = hid;

        rdpWindow.Closed += (s, e) =>
        {
            _connectedServers.Remove(key);
            if (_historyIds.ContainsKey(key))
            {
                _app.Db.UpdateHistoryStatus(_historyIds[key], "已断开");
                _historyIds.Remove(key);
            }
        };
        rdpWindow.Show();
        Logger.Info($"连接: {conn.ServerAddress}");
    }
}
