# Tasks：<功能/变更标题>

- **对应 Spec**：[spec.md](./spec.md)
- **对应 Plan**：[plan.md](./plan.md)

> 每个任务保持原子化、可独立审阅与验证；每完成一组即运行验证命令。

## 实施清单

- [ ] **T1**：定义/更新模型与校验规则（`Models/`）
- [ ] **T2**：实现工具或服务逻辑（`Tools/` / `Services/`）
- [ ] **T3**：接入 UI 或调用方（如需要，`MainWindow.xaml(.cs)`）
- [ ] **T4**：在 `tests/EasyEnvironment.Checks` 补充临时夹具验证
- [ ] **T5**：更新相关文档（`specs/features/`、`docs/`）

## 完成前检查

- [ ] `dotnet build EasyEnvironment.slnx --configuration Release -p:TreatWarningsAsErrors=true` 通过（0 警告 0 错误）
- [ ] `dotnet build tests/EasyEnvironment.Checks/EasyEnvironment.Checks.csproj --configuration Release -p:TreatWarningsAsErrors=true` 通过（0 警告 0 错误）
- [ ] `dotnet run --project tests/EasyEnvironment.Checks/EasyEnvironment.Checks.csproj --configuration Release --no-build --no-launch-profile` 全部 PASS
- [ ] 未违反 `specs/constitution.md` 中的任何安全与测试隔离条款
- [ ] 合并后将本目录移至 `specs/archive/`
