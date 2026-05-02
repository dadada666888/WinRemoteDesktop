using System;
using System.Collections.Generic;
using System.IO;
using Microsoft.Data.Sqlite;
using WinRemoteDesktop.Models;
using WinRemoteDesktop.Utils;

namespace WinRemoteDesktop.Data;

public class Database : IDisposable
{
    private readonly string _dbPath;
    private SqliteConnection _conn = null!;

    public Database(string dbPath)
    {
        _dbPath = Path.GetFullPath(dbPath);
        Initialize();
    }

    private void Initialize()
    {
        string? dir = Path.GetDirectoryName(_dbPath);
        if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
            Directory.CreateDirectory(dir);

        bool isNew = !File.Exists(_dbPath);
        if (isNew)
        {
            // Microsoft.Data.Sqlite 不需要 CreateFile，打开即创建
        }

        _conn = new SqliteConnection($"Data Source={_dbPath}");
        _conn.Open();

        Exec(@"CREATE TABLE IF NOT EXISTS Groups (
            Id INTEGER PRIMARY KEY AUTOINCREMENT,
            Name TEXT NOT NULL UNIQUE
        )");

        Exec(@"CREATE TABLE IF NOT EXISTS Connections (
            Id INTEGER PRIMARY KEY AUTOINCREMENT,
            ServerAddress TEXT NOT NULL UNIQUE,
            Username TEXT NOT NULL,
            PasswordEncrypted TEXT NOT NULL DEFAULT '',
            Remark TEXT NOT NULL DEFAULT '',
            GroupId INTEGER DEFAULT 0,
            CreatedAt TEXT DEFAULT (datetime('now','localtime')),
            UpdatedAt TEXT DEFAULT (datetime('now','localtime'))
        )");

        Exec(@"CREATE TABLE IF NOT EXISTS ConnectionHistory (
            Id INTEGER PRIMARY KEY AUTOINCREMENT,
            ServerAddress TEXT NOT NULL,
            Username TEXT NOT NULL,
            ConnectTime TEXT NOT NULL,
            DisconnectTime TEXT,
            Status TEXT NOT NULL DEFAULT '已连接'
        )");

        TryAddColumn("Connections", "GroupId", "INTEGER DEFAULT 0");

        if (isNew) MigrateFromTxt();
    }

    private void TryAddColumn(string table, string col, string def)
    {
        try { Exec($"ALTER TABLE {table} ADD COLUMN {col} {def}"); }
        catch { }
    }

    private void Exec(string sql)
    {
        using var cmd = _conn.CreateCommand();
        cmd.CommandText = sql;
        cmd.ExecuteNonQuery();
    }

    private void MigrateFromTxt()
    {
        string txtPath = Path.Combine(Path.GetDirectoryName(_dbPath) ?? ".", "WinRemoteDesktop.db");
        if (!File.Exists(txtPath)) return;

        try
        {
            Logger.Info($"发现旧数据文件 {txtPath}，开始迁移...");
            string[] lines = File.ReadAllLines(txtPath);
            int count = 0;

            foreach (string line in lines)
            {
                if (string.IsNullOrWhiteSpace(line)) continue;
                string[] p = line.Split('|');
                if (p.Length < 3) continue;

                InsertInternal(p[0].Trim(), p[1].Trim(), p[2].Trim(),
                    p.Length > 3 ? p[3].Trim() : "", 0, true);
                count++;
            }

            string bak = txtPath + ".bak";
            if (File.Exists(bak)) File.Delete(bak);
            File.Move(txtPath, bak);
            Logger.Info($"迁移完成，共 {count} 条");
        }
        catch (Exception ex) { Logger.Error("数据迁移失败", ex); }
    }

    #region 连接 CRUD

    public List<Connection> GetAll(long groupFilter = -1)
    {
        string sql = @"
            SELECT c.Id, c.ServerAddress, c.Username, c.PasswordEncrypted, c.Remark,
                   c.GroupId, COALESCE(g.Name, '') AS GroupName
            FROM Connections c LEFT JOIN Groups g ON c.GroupId = g.Id";

        if (groupFilter == 0) sql += " WHERE (c.GroupId = 0 OR c.GroupId IS NULL)";
        else if (groupFilter > 0) sql += " WHERE c.GroupId = @grp";

        sql += " ORDER BY c.ServerAddress";

        using var cmd = _conn.CreateCommand();
        cmd.CommandText = sql;
        if (groupFilter > 0)
        {
            cmd.Parameters.AddWithValue("@grp", groupFilter);
        }
        return ReadConnections(cmd);
    }

    public Connection? GetByServerAddress(string serverAddress)
    {
        using var cmd = _conn.CreateCommand();
        cmd.CommandText = @"
            SELECT c.Id, c.ServerAddress, c.Username, c.PasswordEncrypted, c.Remark,
                   c.GroupId, COALESCE(g.Name,'') AS GroupName
            FROM Connections c LEFT JOIN Groups g ON c.GroupId = g.Id
            WHERE c.ServerAddress = @addr";
        cmd.Parameters.AddWithValue("@addr", serverAddress);
        var list = ReadConnections(cmd);
        return list.Count > 0 ? list[0] : null;
    }

    public bool Insert(string server, string username, string password, string remark, long groupId = 0)
        => InsertInternal(server, username, password, remark, groupId, false);

    private bool InsertInternal(string server, string username, string password, string remark, long groupId, bool silent)
    {
        try
        {
            using var cmd = _conn.CreateCommand();
            cmd.CommandText = @"
                INSERT OR IGNORE INTO Connections (ServerAddress, Username, PasswordEncrypted, Remark, GroupId)
                VALUES (@s, @u, @p, @r, @g)";
            cmd.Parameters.AddWithValue("@s", server);
            cmd.Parameters.AddWithValue("@u", username);
            cmd.Parameters.AddWithValue("@p", CryptoHelper.Encrypt(password));
            cmd.Parameters.AddWithValue("@r", remark ?? "");
            cmd.Parameters.AddWithValue("@g", groupId);
            int rows = cmd.ExecuteNonQuery();
            if (rows > 0 && !silent) Logger.Info($"添加连接: {server}");
            return rows > 0;
        }
        catch (Exception ex) { Logger.Error($"添加连接失败: {server}", ex); return false; }
    }

    public bool Update(string oldServer, string newServer, string username, string password, string remark, long groupId = 0)
    {
        try
        {
            using var cmd = _conn.CreateCommand();
            cmd.CommandText = @"
                UPDATE Connections SET ServerAddress=@ns, Username=@u, PasswordEncrypted=@p,
                    Remark=@r, GroupId=@g, UpdatedAt=datetime('now','localtime')
                WHERE ServerAddress=@os";
            cmd.Parameters.AddWithValue("@ns", newServer);
            cmd.Parameters.AddWithValue("@u", username);
            cmd.Parameters.AddWithValue("@p", CryptoHelper.Encrypt(password));
            cmd.Parameters.AddWithValue("@r", remark ?? "");
            cmd.Parameters.AddWithValue("@g", groupId);
            cmd.Parameters.AddWithValue("@os", oldServer);
            int rows = cmd.ExecuteNonQuery();
            if (rows > 0) Logger.Info($"更新连接: {oldServer} -> {newServer}");
            return rows > 0;
        }
        catch (Exception ex) { Logger.Error($"更新连接失败: {oldServer}", ex); return false; }
    }

    public bool Delete(string serverAddress)
    {
        try
        {
            using var cmd = _conn.CreateCommand();
            cmd.CommandText = "DELETE FROM Connections WHERE ServerAddress=@a";
            cmd.Parameters.AddWithValue("@a", serverAddress);
            int rows = cmd.ExecuteNonQuery();
            if (rows > 0) Logger.Info($"删除连接: {serverAddress}");
            return rows > 0;
        }
        catch (Exception ex) { Logger.Error($"删除连接失败: {serverAddress}", ex); return false; }
    }

    public List<Connection> Search(string keyword, long groupFilter = -1)
    {
        string sql = @"
            SELECT c.Id, c.ServerAddress, c.Username, c.PasswordEncrypted, c.Remark,
                   c.GroupId, COALESCE(g.Name, '') AS GroupName
            FROM Connections c LEFT JOIN Groups g ON c.GroupId = g.Id
            WHERE (c.ServerAddress LIKE @kw OR c.Username LIKE @kw OR c.Remark LIKE @kw)";

        if (groupFilter == 0) sql += " AND (c.GroupId = 0 OR c.GroupId IS NULL)";
        else if (groupFilter > 0) sql += " AND c.GroupId = @grp";

        sql += " ORDER BY c.ServerAddress";

        using var cmd = _conn.CreateCommand();
        cmd.CommandText = sql;
        cmd.Parameters.AddWithValue("@kw", $"%{keyword}%");
        if (groupFilter > 0) cmd.Parameters.AddWithValue("@grp", groupFilter);
        return ReadConnections(cmd);
    }

    private List<Connection> ReadConnections(SqliteCommand cmd)
    {
        var list = new List<Connection>();
        using var r = cmd.ExecuteReader();
        while (r.Read())
        {
            list.Add(new Connection
            {
                Id = r.GetInt64(0),
                ServerAddress = r.GetString(1),
                Username = r.GetString(2),
                PasswordEncrypted = r.IsDBNull(3) ? "" : r.GetString(3),
                Remark = r.IsDBNull(4) ? "" : r.GetString(4),
                GroupId = r.IsDBNull(5) ? 0 : r.GetInt64(5),
                GroupName = r.IsDBNull(6) ? "" : r.GetString(6),
            });
        }
        return list;
    }

    #endregion

    #region 分组管理

    public List<ConnectionGroup> GetGroups()
    {
        var list = new List<ConnectionGroup>();
        using var cmd = _conn.CreateCommand();
        cmd.CommandText = "SELECT g.Id, g.Name, COUNT(c.Id) as Cnt FROM Groups g " +
            "LEFT JOIN Connections c ON c.GroupId = g.Id GROUP BY g.Id ORDER BY g.Name";
        using var r = cmd.ExecuteReader();
        while (r.Read())
            list.Add(new ConnectionGroup { Id = r.GetInt64(0), Name = r.GetString(1), ConnectionCount = r.GetInt32(2) });
        return list;
    }

    public long GetOrCreateGroup(string name)
    {
        if (string.IsNullOrWhiteSpace(name)) return 0;
        using (var cmd = _conn.CreateCommand())
        {
            cmd.CommandText = "SELECT Id FROM Groups WHERE Name=@n";
            cmd.Parameters.AddWithValue("@n", name);
            var result = cmd.ExecuteScalar();
            if (result != null) return Convert.ToInt64(result);
        }
        using (var cmd = _conn.CreateCommand())
        {
            cmd.CommandText = "INSERT INTO Groups (Name) VALUES (@n)";
            cmd.Parameters.AddWithValue("@n", name);
            cmd.ExecuteNonQuery();
            Logger.Info($"创建分组: {name}");
            long id = 0;
            using (var idCmd = _conn.CreateCommand())
            {
                idCmd.CommandText = "SELECT last_insert_rowid()";
                id = Convert.ToInt64(idCmd.ExecuteScalar());
            }
            return id;
        }
    }

    public void DeleteGroup(long groupId)
    {
        if (groupId <= 0) return;
        Exec($"UPDATE Connections SET GroupId=0 WHERE GroupId={groupId}");
        Exec($"DELETE FROM Groups WHERE Id={groupId}");
    }

    #endregion

    #region 连接历史

    public int LogConnection(string serverAddress, string username)
    {
        try
        {
            using var cmd = _conn.CreateCommand();
            cmd.CommandText = @"
                INSERT INTO ConnectionHistory (ServerAddress, Username, ConnectTime, Status)
                VALUES (@s, @u, datetime('now','localtime'), '已连接')";
            cmd.Parameters.AddWithValue("@s", serverAddress);
            cmd.Parameters.AddWithValue("@u", username);
            cmd.ExecuteNonQuery();

            using var idCmd = _conn.CreateCommand();
            idCmd.CommandText = "SELECT last_insert_rowid()";
            return Convert.ToInt32(idCmd.ExecuteScalar());
        }
        catch (Exception ex) { Logger.Error("记录连接历史失败", ex); return -1; }
    }

    public void UpdateHistoryStatus(int historyId, string status)
    {
        if (historyId < 0) return;
        try
        {
            using var cmd = _conn.CreateCommand();
            cmd.CommandText = @"
                UPDATE ConnectionHistory SET Status=@st, DisconnectTime=datetime('now','localtime')
                WHERE Id=@id";
            cmd.Parameters.AddWithValue("@st", status);
            cmd.Parameters.AddWithValue("@id", historyId);
            cmd.ExecuteNonQuery();
        }
        catch (Exception ex) { Logger.Error("更新连接历史失败", ex); }
    }

    public List<ConnectionHistory> GetHistory(int limit = 200)
    {
        var list = new List<ConnectionHistory>();
        using var cmd = _conn.CreateCommand();
        cmd.CommandText = @"
            SELECT Id, ServerAddress, Username, ConnectTime,
                   COALESCE(DisconnectTime,''), Status
            FROM ConnectionHistory ORDER BY Id DESC LIMIT @lim";
        cmd.Parameters.AddWithValue("@lim", limit);
        using var r = cmd.ExecuteReader();
        while (r.Read())
        {
            list.Add(new ConnectionHistory
            {
                Id = r.GetInt64(0),
                ServerAddress = r.GetString(1),
                Username = r.GetString(2),
                ConnectTime = r.GetString(3),
                DisconnectTime = r.IsDBNull(4) ? "" : r.GetString(4),
                Status = r.GetString(5),
            });
        }
        return list;
    }

    public void ClearHistory()
    {
        Exec("DELETE FROM ConnectionHistory");
        Logger.Info("已清空连接历史");
    }

    #endregion

    public void Dispose()
    {
        try { _conn?.Close(); _conn?.Dispose(); }
        catch (Exception ex) { Logger.Error("关闭数据库失败", ex); }
    }
}
