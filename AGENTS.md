# AGENTS.md

本文件为所有 AI 编码代理（Codex、Claude Code、GitHub Copilot、Cursor、Windsurf、OpenCode、Antigravity 等）及自动化评审流程提供统一的仓库规则。

## 1. 项目概览

- **项目名称**：EasyEnvironment
- **目标**：Windows 环境下将本机选定的软件、开发环境与配置保存为可携带清单/快照，并在后续阶段支持差异预览与安全恢复。
- **当前阶段**：v1 只读扫描、导出与导入（`.json` / `.eesnapshot`），详见 [docs/scanning-v1.md](docs/scanning-v1.md)；长期设计见 [docs/restart-design.md](docs/restart-design.md)。
- **技术栈**：`.NET 10` (`net10.0-windows`) + `WPF/XAML` + `C# 10.0` + `Nullable=enable` + `ImplicitUsings=enable`。
- **依赖策略**：当前**零第三方 NuGet 依赖**。引入任何外部依赖前必须先在 Spec 中说明理由并获得确认。
- **解决方案文件**：`EasyEnvironment.slnx`（当前仅包含 `src/EasyEnvironment.Desktop`；验证项目 `tests/EasyEnvironment.Checks` 单独运行）。

## 2. 常用命令

```powershell
# 还原与构建主应用（与 CI 一致）
dotnet restore EasyEnvironment.slnx
dotnet build EasyEnvironment.slnx --configuration Release --no-restore -p:TreatWarningsAsErrors=true

# 还原、构建并运行独立验证项目（仅使用临时夹具，不读取真实注册表/整盘）
dotnet restore tests/EasyEnvironment.Checks/EasyEnvironment.Checks.csproj
dotnet build tests/EasyEnvironment.Checks/EasyEnvironment.Checks.csproj --configuration Release --no-restore -p:TreatWarningsAsErrors=true
dotnet run --project tests/EasyEnvironment.Checks/EasyEnvironment.Checks.csproj --configuration Release --no-build --no-launch-profile

# 启动桌面应用（本地手动运行）
dotnet run --project src/EasyEnvironment.Desktop
```

> SDK 版本由 `global.json` 固定（`10.0.301`，`rollForward: latestFeature`）。

## 3. 目录与代码约定

- `src/EasyEnvironment.Desktop/Models/`：数据模型（命名空间 `EasyEnvironment.Desktop.Models`），一个模型一个文件。
- `src/EasyEnvironment.Desktop/Services/`：扫描/编排服务（命名空间 `EasyEnvironment.Desktop.Services`），一个服务一个文件。
- `src/EasyEnvironment.Desktop/Tools/`：无状态工具类（命名空间 `Peter28.Tools`），一个工具类一个文件。
- `src/EasyEnvironment.Desktop/MainWindow.xaml(.cs)`：WPF 视图沿用 XAML + code-behind 约定。
- `tests/EasyEnvironment.Checks/`：独立自动化检查程序（34+ 项临时夹具检查），不引入测试框架依赖。
- `specs/`：SDD（规范驱动开发）事实来源，详见 [specs/README.md](specs/README.md) 与 [specs/constitution.md](specs/constitution.md)。
- `docs/`：面向用户的说明与历史设计文档。

修改代码时：
- 保持最小、聚焦的 diff，不顺手重构无关文件。
- 新增模型/服务/工具时遵循单文件单类型与既有命名空间。
- 面向用户的 UI 文案与错误提示保持中文、清晰、准确。
- 保持 `C# 10.0` 语法兼容（不要使用 C# 11/12/13 专属语法，除非先通过 Spec 调整 `LangVersion`）。

## 4. 安全与行为红线（不可违反）

在任何实现、重构或 Review 中都必须严格遵守：

1. **显式授权**：本机扫描必须检查 `ConsentGranted`；导入历史清单绝不继承或授予本机扫描权限。
2. **只读与最小权限**：不请求管理员提权、不修改注册表、不执行发现的 EXE/脚本、不主动读取密码/令牌/SSH 私钥/完整环境变量表。
3. **路径与范围边界**：尊重目录边界（大小写不敏感前缀边界判断）、跳过链接目录/链接文件（`ReparsePoint`）、排除 Steam 游戏及 `steamapps` 目录（保留 Steam 客户端本身）。
4. **快照与输入安全**：
   - 文件与解压后清单限制 `32 MB`；支持 UTF-8 BOM JSON。
   - `.eesnapshot` 在内存中校验，禁止解压到磁盘，拒绝目录穿越、重复条目、未知条目、缺失或错误 SHA-256。
   - JSON 拒绝未知 `schemaVersion`、未知 `kind`、重复字段、缺失/空/无效字段。
   - 导出先写同目录 `.tmp` 文件再原子替换（`File.Move(..., true)`），`finally` 中清理临时文件。
5. **测试隔离**：`EasyEnvironment.Checks` 只能扫描临时目录夹具，绝不允许在测试或 CI 中读取真实软件注册表、扫描真实磁盘或启动外部安装包。

## 5. SDD（规范驱动开发）工作流

非微小改动（新增功能、修改快照 Schema、变更扫描/安全规则、引入依赖、架构调整）必须走以下流程：

1. **先读规范**：阅读 [specs/constitution.md](specs/constitution.md) 和相关 `specs/features/*.md`。
2. **新建变更目录**：在 `specs/changes/YYYY-MM-DD-<short-name>/` 下使用 `specs/templates/` 创建 `spec.md`、`plan.md`、`tasks.md`。
3. **确认后再写代码**：先澄清目标、非目标、边界条件与验收标准；明确后按 `tasks.md` 逐步实现。
4. **同步验证与文档**：每次实现后运行 `dotnet build`（零警告）和 `tests/EasyEnvironment.Checks`；如行为变化，同步更新 `specs/features/` 或 `docs/`。
5. **归档**：功能合并后，将变更目录移入 `specs/archive/`，并把稳定规范合入 `specs/features/`。

单纯修 typo、补注释、极小 Bug 修复可直接修改，但仍需通过构建与检查。

## 6. 交付与 PR 规范

- 提交信息简洁明了，建议使用约定式提交前缀：`feat:`、`fix:`、`docs:`、`spec:`、`chore:`、`ci:`、`refactor:`、`test:`。
- 完成后明确说明：改动文件、执行的验证命令与结果、未覆盖的风险或限制。
- AI Review 与 CI 仅提供门禁与建议，最终合并由人工确认。
