# EasyEnvironment 项目宪法（Constitution）

本文件定义本仓库所有 Spec、技术方案、代码实现与 AI Review 必须遵守的底线原则。若具体 `change` 与本文件冲突，须先显式提案修订本文件。

## I. 安全与显式授权（最高优先级）

1. 本机读取/扫描操作必须在调用边界校验用户显式授权（`ConsentGranted`）。
2. 导入历史 JSON / `.eesnapshot` 绝不继承或授予本机扫描权限，也绝不执行快照内指向的任何路径。
3. 遵循最小权限原则：不请求管理员提权、不修改注册表、不运行发现的 EXE/脚本、不主动采集密码/令牌/SSH 私钥/完整环境变量表。
4. 未来实现“恢复执行”阶段时，所有命令必须由内置适配器生成，并在执行前展示可审阅的计划预览，禁止导入并执行任意脚本。

## II. 输入、路径与快照完整性

1. 路径范围校验必须严格遵守目录边界且大小写不敏感；跳过链接目录与链接文件（`ReparsePoint`）。
2. 排除 Steam 游戏卸载项、Steam 卸载协议与 `steamapps` 路径，同时保留 Steam 客户端本身。
3. 导入限制单文件与解压后清单不超过 `32 MB`；支持 UTF-8 BOM JSON。
4. `.eesnapshot` 校验在内存中完成，禁止解压到磁盘；拒绝目录穿越、未知条目、重复条目、缺失或错误 SHA-256。
5. JSON 严格校验 `schemaVersion`、`kind`、唯一字段名与必填字段，拒绝静默回退默认值。
6. 导出必须原子写入（同目录 `.tmp` → `File.Move(..., true)`），并在 `finally` 中清理临时文件。

## III. 轻量与零不必要依赖

1. 保持 `.NET 10` (`net10.0-windows`) + `WPF/XAML` + `C# 10.0` + `Nullable=enable`。
2. 默认维持**零第三方 NuGet 依赖**；确需引入新包时，必须在 `spec.md` 与 `plan.md` 中说明必要性、体积、维护状态及替代方案。
3. 遵循单文件单类型原则：`Models/`（`EasyEnvironment.Desktop.Models`）、`Services/`（`EasyEnvironment.Desktop.Services`）、`Tools/`（`Peter28.Tools`）。

## IV. 可验证性与测试隔离

1. 每次行为变更必须在 `tests/EasyEnvironment.Checks` 中补充对应的确定性验证（临时夹具）。
2. 测试与 CI **绝不**读取真实软件注册表、扫描真实磁盘、访问网络下载安装包或修改宿主环境。
3. `EasyEnvironment.slnx` 与 `EasyEnvironment.Checks` 在 `Release` 配置下必须零警告、零错误通过。
4. 异步/长时间操作必须响应 `CancellationToken`，取消后不保留半成品可导出状态。

## V. 文档与变更纪律

1. 规范先于代码：非微小变更须先在 `specs/changes/` 中完成 `spec.md`、`plan.md`、`tasks.md`。
2. 活文档同步：功能合并后同步更新 `specs/features/`（必要时同步 `docs/`），变更目录归档至 `specs/archive/`。
3. 人类保留最终决策权：AI 生成的规范、代码与 Review 均须经人工确认后合并。
