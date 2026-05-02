using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Windows;
using System.Windows.Input;
using AxMSTSCLib;
using WinRemoteDesktop.Utils;

namespace WinRemoteDesktop.Views;

public partial class RdpWindow : Window
{
    private readonly string _key;
    private readonly Dictionary<string, int> _historyIds;
    private readonly string _server;
    private readonly string _username;
    private readonly string _password;
    private readonly int _port;
    private AxMsRdpClient7NotSafeForScripting? _rdp;
    private bool _isFullScreen;

    public RdpWindow(string serverAddress, string username, string password, string remark,
                     string key, Dictionary<string, int> historyIds)
    {
        _key = key;
        _historyIds = historyIds;
        _username = username;
        _password = password;

        string[] parts = serverAddress.Split(':');
        _server = parts[0];
        _port = parts.Length > 1 && int.TryParse(parts[1], out int p) ? p : 3389;

        InitializeComponent();
        Title = $"{remark} ({_server})";

        // 等窗口完全加载后再连接，确保尺寸正确
        Loaded += OnLoaded;
        SizeChanged += OnSizeChanged;
    }

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        InitRdp();
    }

    private void InitRdp()
    {
        _rdp = new AxMsRdpClient7NotSafeForScripting();
        ((ISupportInitialize)_rdp).BeginInit();
        wfHost.Child = (System.Windows.Forms.Control)_rdp;
        ((ISupportInitialize)_rdp).EndInit();

        // 用屏幕实际分辨率，而不是窗口尺寸
        var screenWidth = SystemParameters.PrimaryScreenWidth;
        var screenHeight = SystemParameters.PrimaryScreenHeight;

        _rdp.Server = _server;
        _rdp.UserName = _username;
        _rdp.AdvancedSettings7.RDPPort = _port;
        _rdp.AdvancedSettings7.EnableCredSspSupport = true;
        _rdp.AdvancedSettings7.ClearTextPassword = _password;
        _rdp.ColorDepth = 32;
        _rdp.DesktopWidth = (int)screenWidth;
        _rdp.DesktopHeight = (int)screenHeight;
        // 让远程桌面自适应窗口大小
        _rdp.AdvancedSettings7.SmartSizing = true;

        _rdp.OnDisconnected += Rdp_OnDisconnected;
        _rdp.Connect();
    }

    private void OnSizeChanged(object sender, SizeChangedEventArgs e)
    {
        // 窗口大小改变时，让 RDP 控件自动填充（WindowsFormsHost 默认 Dock=Fill）
        // SmartSizing 会自动缩放远程桌面
    }

    private void Window_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.F11)
        {
            ToggleFullScreen();
            e.Handled = true;
        }
        else if (e.Key == Key.Escape && _isFullScreen)
        {
            ToggleFullScreen();
            e.Handled = true;
        }
    }

    private void ToggleFullScreen()
    {
        _isFullScreen = !_isFullScreen;

        if (_isFullScreen)
        {
            WindowStyle = WindowStyle.None;
            WindowState = WindowState.Maximized;
            ResizeMode = ResizeMode.NoResize;
            Topmost = true;

            // RDP 也切到全屏
            if (_rdp != null)
            {
                try { _rdp.FullScreen = true; } catch { }
            }
        }
        else
        {
            WindowStyle = WindowStyle.SingleBorderWindow;
            WindowState = WindowState.Maximized;
            ResizeMode = ResizeMode.CanResize;
            Topmost = false;

            if (_rdp != null)
            {
                try { _rdp.FullScreen = false; } catch { }
            }
        }
    }

    private void Rdp_OnDisconnected(object sender, IMsTscAxEvents_OnDisconnectedEvent e)
    {
        Dispatcher.Invoke(() =>
        {
            string msg = $"{_rdp?.Server} 已断开";
            Logger.Info(msg);
            Close();
        });
    }

    protected override void OnClosed(EventArgs e)
    {
        try
        {
            if (_rdp?.Connected != 0) _rdp?.Disconnect();
            _rdp?.Dispose();
        }
        catch { }

        base.OnClosed(e);
    }
}
