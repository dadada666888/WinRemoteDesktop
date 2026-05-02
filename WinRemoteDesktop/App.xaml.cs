using System.Threading;
using System.Windows;
using WinRemoteDesktop.Services;
using WinRemoteDesktop.Utils;

namespace WinRemoteDesktop;

public partial class App : Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        Logger.Info("=== 应用程序启动 ===");

        DispatcherUnhandledException += (s, args) =>
        {
            Logger.Error("未处理的全局异常", args.Exception);
            MessageBox.Show($"程序发生未预期的错误：\n{args.Exception.Message}", "致命错误",
                MessageBoxButton.OK, MessageBoxImage.Error);
            args.Handled = true;
        };

        base.OnStartup(e);
    }

    protected override void OnExit(ExitEventArgs e)
    {
        AppState.Instance.Dispose();
        Logger.Info("=== 应用程序退出 ===");
        base.OnExit(e);
    }
}
