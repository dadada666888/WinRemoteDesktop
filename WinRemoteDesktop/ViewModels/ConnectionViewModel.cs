using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel.DataAnnotations;
using System.Windows;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using WinRemoteDesktop.Models;
using WinRemoteDesktop.Services;
using WinRemoteDesktop.Utils;

namespace WinRemoteDesktop.ViewModels;

public partial class ConnectionViewModel : ObservableValidator
{
    private readonly AppState _app = AppState.Instance;
    private readonly string? _originalServer;

    [ObservableProperty]
    [NotifyDataErrorInfo]
    [Required(ErrorMessage = "请输入服务器地址")]
    [RegularExpression(@"^\d{1,3}\.\d{1,3}\.\d{1,3}\.\d{1,3}(:\d{1,5})?$",
        ErrorMessage = "IP格式不合法")]
    private string _serverAddress = "";

    [ObservableProperty]
    [NotifyDataErrorInfo]
    [Required(ErrorMessage = "请输入账号")]
    private string _username = "";

    [ObservableProperty] private string _password = "";
    [ObservableProperty] private string _remark = "";
    [ObservableProperty] private string _title = "添加连接";
    [ObservableProperty] private ObservableCollection<ConnectionGroup> _groups = new();
    [ObservableProperty] private int _selectedGroupIndex;

    public bool IsEditMode { get; }
    public bool DialogResult { get; private set; }

    public ConnectionViewModel(string? editServer = null)
    {
        _originalServer = editServer;
        IsEditMode = editServer != null;
        Title = IsEditMode ? "编辑连接" : "添加连接";

        // 加载分组列表
        Groups.Add(new ConnectionGroup { Id = 0, Name = "未分组" });
        foreach (var g in _app.Db.GetGroups())
            Groups.Add(g);

        if (IsEditMode) LoadExisting();
    }

    private void LoadExisting()
    {
        var conn = _app.Db.GetByServerAddress(_originalServer!);
        if (conn == null) return;

        ServerAddress = conn.ServerAddress;
        Username = conn.Username;
        Password = CryptoHelper.Decrypt(conn.PasswordEncrypted);
        Remark = conn.Remark;

        // 选中对应分组
        for (int i = 0; i < Groups.Count; i++)
        {
            if (Groups[i].Id == conn.GroupId)
            {
                SelectedGroupIndex = i;
                break;
            }
        }
    }

    [RelayCommand]
    private void Save(Window? window)
    {
        ValidateAllProperties();
        if (HasErrors) return;

        long gid = GetSelectedGroupId();
        bool ok = IsEditMode
            ? _app.Db.Update(_originalServer!, ServerAddress, Username, Password, Remark, gid)
            : _app.Db.Insert(ServerAddress, Username, Password, Remark, gid);

        if (!ok && !IsEditMode)
        {
            MessageBox.Show("地址已存在！");
            return;
        }

        DialogResult = true;
        if (window != null) window.DialogResult = true;
        window?.Close();
    }

    [RelayCommand]
    private void Cancel(Window? window)
    {
        window?.Close();
    }

    private long GetSelectedGroupId()
    {
        if (SelectedGroupIndex < 0 || SelectedGroupIndex >= Groups.Count) return 0;
        var g = Groups[SelectedGroupIndex];

        // 如果用户修改了分组名称，创建新分组
        if (g.Id == 0 && !string.IsNullOrWhiteSpace(g.Name) && g.Name != "未分组")
            return _app.Db.GetOrCreateGroup(g.Name);

        return g.Id;
    }
}
