# 扫描与快照 v1

## 使用

用 VS2026 打开 EasyEnvironment.slnx，或运行 `dotnet run --project src/EasyEnvironment.Desktop`。

1. 选择软件注册表、开发环境目录或额外 EXE 文件扫描。
2. 可添加一个磁盘根目录（如 D:\）或多个目录；文本框用分号分隔。
3. 设置目录深度及数量上限，按需允许读取 PATH、开发环境路径及用户工具目录。
4. 勾选授权并开始扫描；确认弹窗展示本次的具体范围，默认选择“不允许”。
5. 查看扫描结果及“未完整读取 / 限制”，再保存 JSON 或快照包。

## 读取已有清单与快照

点击工具栏“读取 JSON / 快照…”，选择本程序导出的 `.json` 或 `.eesnapshot`。
无需先扫描，也无需授予本机扫描权限。成功后，结果列表显示导入的软件和开发环境，
“未完整读取 / 限制”显示原扫描警告，“清单信息 / 扫描配置”显示来源文件、原时间、系统及范围。
可以将导入结果重新导出为 JSON 或快照，原创建时间及清单数据保留。

导入不会应用历史扫描选项，不会继承历史授权，不会执行任何程序、安装软件或读取清单中指向的路径。
导入失败保留现有结果。JSON 必须使用本程序的 v1 清单格式，不支持任意第三方 JSON。
快照在内存中读取，校验 manifest.json 的 SHA-256，不解压到磁盘；
拒绝未知版本、缺失/无效字段、重复字段或压缩条目、不支持的条目、缺失或错误校验值。
文件和解压后清单均限制为 32 MB，支持带 BOM 的 UTF-8 JSON。

读取使用当前进程权限，不请求管理员权限、不修改注册表、不安装或运行发现的程序。
拒绝访问的来源会记录到警告中。取消会丢弃本次部分结果，避免误导为完整快照。
程序不会主动读取密码、许可证、SSH 密钥或完整环境变量表。

## 范围语义

- 不填范围：注册表读取 HKCU/HKLM 的 32/64 位卸载项；开发环境只扫描预定义安装位置。
- 填入范围：注册表按 InstallLocation 限制；没有安装位置的项目默认排除，可以明确勾选纳入。
- 已登记位置存在但在范围外的项目不会纳入。无法根据未知位置推断软件属于某个磁盘。
- 自定义目录的文件发现需勾选“扫描所选目录内的 EXE 候选”。仅输入磁盘不会自动遍历整盘。
- 勾选 PATH 授权且启用开发环境扫描时，增加 PATH、JAVA_HOME、DOTNET_ROOT、Go/Rust/Android/Conda 等路径及预定义用户工具目录；仍遵守磁盘范围。
- 深度按每个扫描入口计算。常见 SDK 路径和所选目录均可以成为入口。
- 跳过链接目录、链接文件、steamapps、.git、node_modules 和部分系统目录。达到深度或目录数量上限会记录警告。
- Steam App 卸载项、Steam 卸载协议、steamapps 路径被排除；Steam 客户端本身保留。

## 识别能力

软件注册表提供名称、版本、发布者、安装位置和作用域。开发环境分类为名称规则推断。
文件识别覆盖 .NET Host、Python、Node.js、Java/JDK、Go、Rust/Cargo、Ruby、PHP、GCC、LLVM、MSVC、CMake、Git、Docker CLI、Conda、Android adb、Flutter 和 Dart。
.NET SDK/runtime 另按版本目录及组件标记识别。不同路径/版本/注册表作用域保留为独立记录。

文件产品版本并不总是工具版本；缺少版本资源显示未知，不启动程序求版本。
例如发现 Docker CLI 不表示 Docker 服务已启动，发现 javac 不表示 JAVA_HOME 已正确配置。
普通 EXE 显示为“软件候选”，可能是某个程序的辅助进程或重复文件。
本版不承诺完整发现所有 Store/MSIX 应用、便携软件、WSL 环境、容器或项目内依赖；
Python venv 的包列表、Node 的包依赖、VS 工作负载及 SDK 可用性验证留待后续适配。

## 文件格式

JSON 包含 schemaVersion=1、kind=inventory-only、时间、系统版本、授权扫描配置、items、warnings 和覆盖范围说明。
每项包含 name/version/category/publisher/location/source/scope/evidence/recoveryStatus。

`.eesnapshot` 是 ZIP 格式，包含：

```text
manifest.json   完整 JSON 清单
checksums.json  manifest.json 的 SHA-256
README.txt      快照内容及限制说明
```

导出先写同目录临时文件，成功后替换目标；失败清理临时文件。
这是清单快照，不包含软件二进制、安装包或用户配置附件，也不支持自动恢复。
导出的路径可能包含用户名，分享前需自行检查。SHA-256 用于完整性检查，不用于证明可信来源。

## 代码约定与验证

独立模型、服务和工具各用一个文件；WPF 视图沿用 XAML 与 code-behind 的框架约定。
工具类统一位于 Peter28.Tools 命名空间，Models 保存数据模型，Services 编排扫描。
当前无第三方 NuGet 依赖，C# 10.0 / .NET 10 / WPF。

`dotnet run --project tests/EasyEnvironment.Checks` 运行独立验证程序：
Steam 过滤、路径边界、授权拦截、多个环境识别、深度/数量限制、取消、JSON、ZIP 校验及 WPF 布局。
验证只使用临时夹具，不读取真实的软件注册表或整盘扫描。

来源：[Windows 卸载注册表字段](https://learn.microsoft.com/en-us/windows/win32/msi/uninstall-registry-key)、
[.NET 版本发现](https://learn.microsoft.com/en-us/dotnet/core/install/how-to-detect-installed-versions)。
