# EasyEnvironment

## 第一版扫描与导出

已实现扫描授权、磁盘/目录范围、软件注册表及开发环境发现、取消扫描、JSON 清单及 `.eesnapshot` 清单快照。
工具栏“读取 JSON / 快照…”可以打开已有导出文件，查看原始清单、扫描配置和警告，也可以重新导出。
详见 [第一版使用说明](docs/scanning-v1.md)。下方“仅创建起始窗口”等文字是重启时的历史记录。

启动：`dotnet run --project src/EasyEnvironment.Desktop`。
验证：`dotnet run --project tests/EasyEnvironment.Checks`（仅扫描临时测试文件，不扫描真实软件清单）。

## 当前项目

旧源码和依赖已清理，使用 `dotnet new wpf` 重新创建。
技术栈：**.NET 10 + WPF/XAML + C# 10.0 + Visual Studio 2026**。
使用 .NET 10.0.301 或更新的 .NET 10 SDK（详见 global.json）。

用 VS2026 打开 `EasyEnvironment.slnx`，或执行：

```powershell
dotnet build EasyEnvironment.slnx
dotnet run --project src/EasyEnvironment.Desktop
```

界面布局位于 `src/EasyEnvironment.Desktop/MainWindow.xaml`，
C# 窗口代码位于同目录的 `MainWindow.xaml.cs`。
当前仅创建了起始窗口，扫描、快照和恢复尚未实现。
后续使用 XAML 数据绑定及 MVVM 组织界面，业务逻辑从窗口代码分离。

WPF 在 .NET 10 仍持续更新；WinForms 也没有被废弃。
WinUI 3 是另一个较新的 Windows 原生 UI 选择，本项目目前选择 WPF，便于 CLI 构建及部署。
参考 [WPF .NET 10 更新](https://learn.microsoft.com/en-us/dotnet/desktop/wpf/whats-new/net100)
和 [WinUI 3 入门](https://learn.microsoft.com/en-us/windows/apps/get-started/start-here)。

以下内容保留为历史记录，旧解决方案及 Framework 配置已不再适用。

## 项目重启（2026-09）

主解决方案使用 **Visual Studio 2026 + C# 10.0**，当前运行时仍为 **.NET Framework 4.8 / WinForms**。
C# 语言版本和 .NET 运行时版本独立；本次仅调整语言和开发工具配置。
Framework 4.8 默认对应 C# 7.3，显式启用 C# 10 不代表运行时支持所有新特性，
也不属于微软支持的语言/目标框架组合。此配置用于旧项目过渡；后续建议迁移至现代 .NET。
参见 [微软语言版本说明](https://learn.microsoft.com/en-us/dotnet/csharp/language-reference/configure-language-version)。

在 Visual Studio Installer 中安装“.NET 桌面开发”、.NET Framework 4.8 SDK 和 Targeting Pack；
仓库根目录的 `.vsconfig` 提供这些组件的安装配置。用 VS2026 打开 `EasyEnvironment.sln`。
在 VS2026 Developer PowerShell 中运行：

```powershell
msbuild EasyEnvironment.sln /t:Restore /p:RestorePackagesConfig=true
msbuild EasyEnvironment.sln /t:Build /p:Configuration=Debug
msbuild EasyEnvironment.sln /t:Build /p:Configuration=Release
```

旧项目使用 `packages.config`，依赖恢复到根目录 `packages`，请使用 Visual Studio 的 MSBuild。
`AvaloniaTest` 是未加入主解决方案的历史 WPF 实验项目，本次没有迁移它。

快照与恢复的设计、首版范围和验收方式见 [项目重启方案](docs/restart-design.md)。以下保留历史进度。




 个人用于自己多台电脑间软件、环境无缝切换。目前正在建设阶段
- [x] 开机启动
- [ ] 界面
- [ ] 联机
- [ ] 英语中文语言改变
- [x] 解压
- [x] 运行.exe
- [x] 运行日常exe(如QQ、VSCode安装)
- [x] 环境的配置
- [ ] 实现环境的安装（重点 被平时的语言环境整烦了）
- [ ] 优化下载后的界面
- [ ] 允许下载的中断和恢复
- [ ] 通过个人服务器下载.ini 了解更新版本



项目结构

-CustomerControls 自制控件  
-Language 语言  
-Utils 工具类  
-Forms (目前暂时使用WinForm 未来希望能用上spp那种)  
ChangeEnvironmentForm 用户变量窗口  
MainForm 主页窗口  
OptionsForm 选项小窗口  
SaveConfigForm 保存Config窗口  
