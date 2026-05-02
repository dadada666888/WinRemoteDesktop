namespace WinRemoteDesktop.Models;

public class ConnectionGroup
{
    public long Id { get; set; }
    public string Name { get; set; } = "";
    public int ConnectionCount { get; set; }
    public override string ToString() => Name;
}
