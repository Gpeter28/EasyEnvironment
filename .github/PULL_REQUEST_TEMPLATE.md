## 变更摘要

<!-- 简述本 PR 做了什么以及为什么这样做 -->

## SDD 规范关联

- [ ] 非微小改动已在 `specs/changes/YYYY-MM-DD-<name>/` 下提供 `spec.md`、`plan.md`、`tasks.md`
  - 规范路径：`specs/changes/...`
- [ ] 微小改动（错别字 / 注释 / 不改变契约的小修复），无需新建 Spec

## 宪法与安全自查（必选）

- [ ] 未绕过 `ConsentGranted` 显式授权，导入历史清单不会继承扫描权限
- [ ] 保持只读、不提权、不执行发现的 EXE/脚本、不采集敏感凭证/完整环境变量
- [ ] 尊重目录边界、`ReparsePoint` 跳过与 Steam 排除规则
- [ ] 若涉及 JSON / `.eesnapshot`：维持 `32 MB` 上限、内存 SHA-256 校验、严格字段校验与原子写入
- [ ] 保持 `C# 10.0` 兼容，且未引入未经 Spec 批准的第三方 NuGet 依赖
- [ ] `EasyEnvironment.Checks` 仍仅使用临时夹具，不读取真实注册表或整盘

## 验证结果

请勾选已执行的本地验证：

- [ ] `dotnet build EasyEnvironment.slnx --configuration Release -p:TreatWarningsAsErrors=true`
- [ ] `dotnet build tests/EasyEnvironment.Checks/EasyEnvironment.Checks.csproj --configuration Release -p:TreatWarningsAsErrors=true`
- [ ] `dotnet run --project tests/EasyEnvironment.Checks/EasyEnvironment.Checks.csproj --configuration Release --no-build --no-launch-profile`（记录 PASS 数量：`__` checks）
- [ ] 如涉及 WPF UI，已本地启动人工确认布局与交互

## AI 协作说明（可选）

- 是否使用 AI 辅助编写规范/代码/评审：是 / 否
- 若已配置密钥，可在 PR 评论输入 `/ai-review` 触发自动化评审。
- 最终设计、安全性与合并均由人工确认。
