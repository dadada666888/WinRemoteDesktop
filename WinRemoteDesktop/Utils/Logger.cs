using System;
using System.IO;

namespace WinRemoteDesktop.Utils;

public static class Logger
{
    private static readonly object _lock = new();
    private static string? _logDir;

    private static string LogDir => _logDir ??= Path.Combine(AppContext.BaseDirectory, "logs");

    public static void Info(string message) => WriteLog("INFO", message);
    public static void Warn(string message) => WriteLog("WARN", message);
    public static void Error(string message, Exception? ex = null)
        => WriteLog("ERROR", ex != null ? $"{message}\n{ex}" : message);

    private static void WriteLog(string level, string message)
    {
        try
        {
            lock (_lock)
            {
                if (!Directory.Exists(LogDir)) Directory.CreateDirectory(LogDir);
                string file = Path.Combine(LogDir, $"{DateTime.Now:yyyy-MM-dd}.log");
                string line = $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] [{level}] {message}";
                File.AppendAllText(file, line + Environment.NewLine);
            }
        }
        catch { }
    }
}
