# AI 开发与 CI 工作流指南

本仓库已配置一套轻量级、工具无关的 **SDD（Spec-Driven Development）+ AI 上下文规则 + CI 门禁** 体系。

## 已配置的组件

| 组件 | 路径 | 作用 |
| --- | --- | --- |
| 统一 AI 规则 | [AGENTS.md](../AGENTS.md) | 跨工具唯一规则来源（项目结构、命令、安全红线、SDD 流程） |
| Claude Code 入口 | [CLAUDE.md](../CLAUDE.md) | 通过 `@AGENTS.md` 引用统一规则，避免重复维护 |
| Copilot 指令 | [.github/copilot-instructions.md](../.github/copilot-instructions.md) | 面向 VS2026 / VS Code / GitHub Copilot 的生成与评审摘要 |
| 项目宪法 | [specs/constitution.md](../specs/constitution.md) | 不可妥协的安全、架构、依赖与测试隔离底线 |
| SDD 规范与模板 | [specs/README.md](../specs/README.md) | `features/` 基线 + `changes/` 增量变更 + `templates/` 模板 |
| 确定性 CI | [.github/workflows/ci.yml](../.github/workflows/ci.yml) | SDD 文件完整性检查 + `windows-latest` 下 `.NET 10` 零警告构建与 34+ 夹具验证 |
| AI PR 评审（可选） | [.github/workflows/ai-review.yml](../.github/workflows/ai-review.yml) | 评论 `/ai-review` 或手动触发，按宪法对 PR 做只读评审 |
| PR / Issue 模板 | `.github/PULL_REQUEST_TEMPLATE.md`、`.github/ISSUE_TEMPLATE/feature-spec.yml` | 固化 Spec 关联、安全自查与验证结果汇报 |
| 依赖更新 | `.github/dependabot.yml` | 按月检查 GitHub Actions 版本更新 |

## 日常开发推荐闭环（SDD + AI）

1. **先写 Spec，不直接 Vibe Coding**
   - 复制 `specs/templates/*` 到 `specs/changes/YYYY-MM-DD-<name>/`。
   - 对 AI 说：“请阅读 `AGENTS.md`、`specs/constitution.md` 和我这次的想法，帮我起草 `spec.md`，有歧义请先反问我，不要写代码。”
2. **Plan 与 Tasks 审核**
   - 让 AI 基于确认后的 `spec.md` 生成 `plan.md` 与 `tasks.md`。
   - 重点人工检查：安全边界、Schema 兼容性、是否引入依赖、测试夹具方案。
3. **小步实现 + 自动化检查**
   - 让 AI 按 `tasks.md` 逐步实现，并在每步后运行 `dotnet build` 与 `tests/EasyEnvironment.Checks`。
4. **PR + CI + AI Review**
   - 推送分支并开 PR，确定性 CI 会自动在 `ubuntu-latest`（SDD 校验）与 `windows-latest`（.NET 10 WPF 构建 + 夹具测试）运行。
   - 按需进行 AI 评审，最后由人工决定是否合并。
5. **归档**
   - 合并后更新 `specs/features/`（及必要的 `docs/`），将 `specs/changes/...` 移到 `specs/archive/`。

## 如何启用 AI 自动评审

当前 `.github/workflows/ai-review.yml` 默认按需触发且带凭证检查（无 Secret 时自动跳过、不会标红）。

- **方式 A（内置 Claude Code Action）**：在 GitHub 仓库 `Settings -> Secrets and variables -> Actions` 添加 `ANTHROPIC_API_KEY`（或 `CLAUDE_CODE_OAUTH_TOKEN`），即可在任意 PR 下评论 `/ai-review` 触发。若要每次 PR 自动运行，取消 `ai-review.yml` 中 `pull_request` 触发器的注释即可。
- **方式 B（零 YAML 原生方案）**：在 GitHub 上直接启用 GitHub Copilot Code Review 或安装 CodeRabbit 等 PR 评审 App；它们会读取本仓库的 `.github/copilot-instructions.md` 或 `AGENTS.md`。

## 后续可选演进

- 若项目扩大，可将 `EasyEnvironment.Desktop` 内的纯逻辑进一步拆分为无 WPF 依赖的 `EasyEnvironment.Core` 类库，让更多核心检查能在更快的 `ubuntu-latest` runner 上执行。
- 可引入 `dotnet format` / `.editorconfig` 或 Roslyn 分析器，并在 `ci.yml` 中开启格式与静态分析门禁。
- 若需在 PR 中自动生成带版本的 Windows 发布包，可新增 `.github/workflows/release.yml`（tag 触发 `dotnet publish`）。
