# Spec：<功能/变更标题>

- **日期**：YYYY-MM-DD
- **状态**：Draft | Reviewing | Approved | Implemented | Archived
- **关联 Issue / PR**：#<number>

## 1. 背景与问题

简述当前痛点或要解决的场景。

## 2. 目标（Goals）

- [ ] 目标 1
- [ ] 目标 2

## 3. 非目标（Non-Goals）

明确本次**不做**什么，防止 AI 过度设计或范围蔓延。

- 不做：...

## 4. 功能需求（EARS 句式）

> 推荐使用 EARS 模式：`WHEN <触发条件>, THE SYSTEM SHALL <预期行为>.` / `IF <异常条件>, THEN THE SYSTEM SHALL <降级/拒绝行为>.`

1. **REQ-1**：WHEN ...，系统应当 ...。
2. **REQ-2**：IF ...，系统应当 ...。

## 5. 安全、权限与兼容性边界

- 是否影响用户授权（`ConsentGranted`）或扫描范围？
- 是否影响只读保证、权限级别、外部进程执行或敏感信息读取？
- 是否影响 `.json` / `.eesnapshot` 的 `schemaVersion` 与向后兼容性？
- 是否需要引入新的 NuGet 依赖？（默认：否）

## 6. 验收标准（Acceptance Criteria）

- [ ] 正常场景：...
- [ ] 边界/异常场景（取消、权限拒绝、非法输入、超限等）：...
- [ ] 夹具检查：`EasyEnvironment.Checks` 新增哪些用例并通过。
- [ ] 宪法核对：已逐条核对 [specs/constitution.md](../../constitution.md)。
