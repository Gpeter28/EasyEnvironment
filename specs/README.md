# EasyEnvironment SDD 规范目录

本目录采用轻量级、工具无关的 **SDD（Spec-Driven Development，规范驱动开发）** 结构，融合了：
- **GitHub Spec Kit** 的 `constitution` + `spec / plan / tasks` 三段式推进；
- **OpenSpec** 适合存量项目（brownfield）的 `specs/changes/` 增量变更目录与归档机制。

不依赖特定 IDE 或额外 npm 包，可配合 Claude Code、Codex、GitHub Copilot、Cursor、Antigravity 等任意 AI 工具使用。

## 目录结构

```text
specs/
├── README.md              # 本说明
├── constitution.md        # 项目宪法：不可妥协的架构、安全与质量原则
├── features/              # 活文档：当前已实现并生效的基线规范
│   └── scanning-v1.md     # v1 只读扫描与快照基线（索引至 docs/scanning-v1.md）
├── changes/               # 进行中的变更提案（每次非微小改动建一个子目录）
│   └── YYYY-MM-DD-<name>/
│       ├── spec.md        # 需求、边界、非目标、EARS 条款与验收标准
│       ├── plan.md        # 技术方案、影响文件、风险与验证策略
│       └── tasks.md       # 原子化任务清单与完成标志
├── archive/               # 已合并归档的历史变更目录
└── templates/             # 新建变更的模板
    ├── spec.md
    ├── plan.md
    └── tasks.md
```

## 标准工作流

```text
Idea / Issue
   │
   ▼
1. Copy specs/templates/* → specs/changes/YYYY-MM-DD-<short-name>/
   │
   ▼
2. 编写 spec.md（让 AI 先反问澄清边界，禁止直接写代码）
   │
   ▼
3. 编写 plan.md 与 tasks.md（人工审阅通过后再进入编码）
   │
   ▼
4. 按 tasks.md 小步实现 + 同步补充 EasyEnvironment.Checks 夹具验证
   │
   ▼
5. 推送 PR → CI 构建/检查/规范校验 + AI Review（可选）→ 人工合并
   │
   ▼
6. 更新 specs/features/（及必要的 docs/），并将变更目录移入 specs/archive/
```

## 什么时候需要建变更目录？

- **需要 SDD 变更目录**：新增功能（如恢复引擎、WinGet/Python 适配器）、修改快照 Schema、变更扫描/安全规则、引入第三方依赖、调整目录/分层架构。
- **可跳过**：修正错别字、补充注释、不改变外部契约的极小 Bug 修复（但仍需通过 CI 与检查）。
