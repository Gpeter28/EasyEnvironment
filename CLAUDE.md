# CLAUDE.md

本仓库使用根目录的 `AGENTS.md` 作为所有 AI 代理的统一规则来源，请先阅读并严格遵守：

@AGENTS.md

补充提示：
- 涉及功能变更、Schema 变更或安全边界变更时，先检查 `specs/constitution.md` 与 `specs/changes/`。
- 所有改动必须保证 `EasyEnvironment.slnx` 与 `tests/EasyEnvironment.Checks` 在 `Release` 配置下零警告通过。
