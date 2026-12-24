# 基线规范：扫描与快照 v1（scanning-v1）

- **状态**：Implemented（当前基线）
- **详细说明**：[docs/scanning-v1.md](../../docs/scanning-v1.md)
- **长期设计参考**：[docs/restart-design.md](../../docs/restart-design.md)

## 已生效的核心契约摘要

> 本文件作为 `specs/features/` 的活文档索引，避免与 `docs/scanning-v1.md` 双份维护；后续变更请先通过 `specs/changes/` 提交增量 Spec，再合并更新本文件与 `docs/scanning-v1.md`。

- **授权与只读**：必须显式勾选授权（`ConsentGranted`）才可执行扫描；不提权、不修改注册表、不运行发现的程序。
- **范围与排除**：支持磁盘/目录范围限制与深度/目录上限；跳过链接目录与文件；排除 Steam App / `steamapps`（保留 Steam 客户端）。
- **清单格式**：`schemaVersion = 1`、`kind = "inventory-only"`；支持 `.json` 与 `.eesnapshot`（ZIP 含 `manifest.json`、`checksums.json`、`README.txt`）。
- **安全导入**：限制 `32 MB`、支持 UTF-8 BOM、内存校验 SHA-256、拒绝重复字段/重复或异常 ZIP 条目/未知版本；导入不继承扫描授权。
- **原子导出**：先写同目录 `.tmp` 文件再替换目标，异常清理临时文件。
- **自动化验证**：`tests/EasyEnvironment.Checks`（34 项临时夹具检查，覆盖路径边界、授权拦截、取消、截断、JSON/ZIP 安全校验及 WPF 窗口初始化布局）。

## 后续候选变更（尚未立项）

参考 [docs/restart-design.md](../../docs/restart-design.md) 规划阶段二/阶段三：
- WinGet 软件匹配与差异预览计划（`Discover / Plan / Apply / Verify`）
- .NET SDK/Runtime 与全局工具恢复适配器
- Python 解释器与 venv 依赖清单采集/恢复
- 环境变量白名单与 PATH 分项去重合并
- Visual Studio `.vsconfig` 导出与导入
