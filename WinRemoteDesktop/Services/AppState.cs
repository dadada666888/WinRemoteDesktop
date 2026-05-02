using System;
using System.IO;
using System.Reflection;
using WinRemoteDesktop.Data;

namespace WinRemoteDesktop.Services;

public sealed class AppState : IDisposable
{
    private static readonly Lazy<AppState> _instance = new(() => new AppState());
    public static AppState Instance => _instance.Value;

    public Database Db { get; }
    public const string AppName = "简易远程桌面";
    public const string AppVersion = "3.0.0";

    private AppState()
    {
        string baseDir = GetBaseDirectory();
        string dbPath = Path.Combine(baseDir, "WinRemoteDesktop.sqlite");
        Db = new Database(dbPath);
    }

    private static string GetBaseDirectory()
    {
        // 优先用 exe 所在目录（单文件发布时最可靠）
        string? processPath = Environment.ProcessPath;
        if (!string.IsNullOrEmpty(processPath))
        {
            string? dir = Path.GetDirectoryName(processPath);
            if (!string.IsNullOrEmpty(dir) && Directory.Exists(dir))
                return dir;
        }

        // 兜底：AppContext.BaseDirectory
        string baseDir = AppContext.BaseDirectory;
        if (!string.IsNullOrEmpty(baseDir))
            return baseDir;

        // 最终兜底
        return ".";
    }

    public void Dispose() => Db.Dispose();
}
