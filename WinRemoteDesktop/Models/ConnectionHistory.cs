using System;

namespace WinRemoteDesktop.Models;

public class ConnectionHistory
{
    public long Id { get; set; }
    public string ServerAddress { get; set; } = "";
    public string Username { get; set; } = "";
    public string ConnectTime { get; set; } = "";
    public string DisconnectTime { get; set; } = "";
    public string Status { get; set; } = "已连接";
}
