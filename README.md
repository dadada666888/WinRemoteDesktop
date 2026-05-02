# WinRemoteDesktop v3.0

简易远程桌面连接管理器 — WPF + Material Design 重构版

## 功能

- 🔌 RDP 远程桌面连接管理（添加/编辑/删除/搜索）
- 📁 分组管理，按分组筛选连接
- 🔒 DPAPI 密码加密（仅当前 Windows 用户可解密）
- 📥 导入 .rdp 文件
- 📋 连接历史记录
- 🖥️ 全屏模式（F11）
- 🎨 Material Design 深色主题

## 技术栈

| 层级 | 技术 |
|------|------|
| UI | WPF + MaterialDesignInXAML 5.x |
| MVVM | CommunityToolkit.Mvvm 8.x |
| 数据库 | SQLite (Microsoft.Data.Sqlite) |
| 加密 | Windows DPAPI |
| RDP | AxMsRdpClient7 COM 组件 |
| 目标框架 | .NET 8.0 (Windows) |

## 项目结构

```
WinRemoteDesktop/
├── App.xaml / App.xaml.cs          入口 + Material 主题
├── Program.cs                      启动 + 单实例检测
├── Models/                         数据模型
├── Data/                           SQLite 数据访问
├── Services/                       全局状态
├── ViewModels/                     MVVM ViewModel
├── Views/                          XAML 视图
├── Converters/                     WPF 值转换器
├── Utils/                          工具类（日志/加密/RDP解析）
└── Resources/                      图标资源
```

## 构建

```bash
# 还原依赖
dotnet restore

# 编译
dotnet build

# 发布独立单文件
dotnet publish -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true
```

## 系统要求

- Windows 10/11
- .NET 8 SDK（开发时）
- 发布版本独立运行，无需安装运行时

## 快捷键

| 快捷键 | 功能 |
|--------|------|
| Ctrl+N | 添加连接 |
| Ctrl+E | 编辑连接 |
| Delete | 删除连接 |
| Ctrl+F | 搜索 |
| Ctrl+H | 连接历史 |
| Ctrl+I | 导入 RDP |
| F5 | 刷新 |
| F11 | 全屏（RDP 窗口） |
| Enter | 连接选中项 |
