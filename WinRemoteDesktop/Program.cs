using System;
using System.Threading;
using System.Windows;

namespace WinRemoteDesktop;

public static class Program
{
    [STAThread]
    public static void Main()
    {
        bool createdNew;
        using var mutex = new Mutex(true, @"Global\WinRemoteDesktop_SingleInstance_v3", out createdNew);

        if (!createdNew)
        {
            MessageBox.Show("程序已在运行中！", "提示", MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }

        var app = new App();
        app.InitializeComponent();
        app.Run();
    }
}
