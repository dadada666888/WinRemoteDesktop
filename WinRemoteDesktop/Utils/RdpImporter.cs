using System.Collections.Generic;
using System.IO;

namespace WinRemoteDesktop.Utils;

public static class RdpImporter
{
    public class RdpInfo
    {
        public string ServerAddress { get; set; } = "";
        public string Username { get; set; } = "";
        public int Port { get; set; } = 3389;
    }

    public static RdpInfo? Parse(string filePath)
    {
        if (!File.Exists(filePath)) return null;
        var info = new RdpInfo();
        var dict = new Dictionary<string, string>();

        foreach (string line in File.ReadAllLines(filePath))
        {
            string trimmed = line.Trim();
            if (string.IsNullOrEmpty(trimmed)) continue;
            int colon1 = trimmed.IndexOf(':');
            if (colon1 < 0) continue;
            int colon2 = trimmed.IndexOf(':', colon1 + 1);
            if (colon2 < 0) continue;
            dict[trimmed[..colon1].Trim().ToLower()] = trimmed[(colon2 + 1)..].Trim();
        }

        if (dict.TryGetValue("full address", out string? addr) && addr != null)
        {
            string[] parts = addr.Split(':');
            info.ServerAddress = parts[0];
            if (parts.Length > 1 && int.TryParse(parts[1], out int port))
            {
                info.Port = port;
                info.ServerAddress = $"{parts[0]}:{port}";
            }
        }

        if (dict.TryGetValue("username", out string? user))
            info.Username = user ?? "";

        return string.IsNullOrEmpty(info.ServerAddress) ? null : info;
    }

    public static List<RdpInfo> ParseMultiple(string[] filePaths)
    {
        var list = new List<RdpInfo>();
        foreach (string path in filePaths)
        {
            var info = Parse(path);
            if (info != null) list.Add(info);
        }
        return list;
    }
}
