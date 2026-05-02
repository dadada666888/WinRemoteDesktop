using System;

namespace WinRemoteDesktop.Models;

public class Connection
{
    public long Id { get; set; }
    public string ServerAddress { get; set; } = "";
    public string Username { get; set; } = "";
    public string PasswordEncrypted { get; set; } = "";
    public string Remark { get; set; } = "";
    public long GroupId { get; set; }
    public string GroupName { get; set; } = "";
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}
