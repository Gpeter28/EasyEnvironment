# GitHub Copilot Instructions — EasyEnvironment

本仓库的完整工程规则与安全红线以根目录 `AGENTS.md` 和 `specs/constitution.md` 为准；以下为 Copilot 代码生成与 PR Review 的核心摘要。

## 技术栈与约束
- `.NET 10` (`net10.0-windows`)、WPF/XAML、`C# 10.0`、`Nullable=enable`、`ImplicitUsings=enable`。
- **禁止使用 C# 11+ 专属语法**（除非 Spec 明确升级 `LangVersion`）。
- **零第三方 NuGet 依赖**；不要建议或引入未经 Spec 批准的包。
- 命名空间与文件结构：模型放 `Models/` (`EasyEnvironment.Desktop.Models`)，服务放 `Services/` (`EasyEnvironment.Desktop.Services`)，无状态工具放 `Tools/` (`Peter28.Tools`)；单文件单类型。

## 验证命令
- `dotnet build EasyEnvironment.slnx --configuration Release -p:TreatWarningsAsErrors=true`
- `dotnet build tests/EasyEnvironment.Checks/EasyEnvironment.Checks.csproj --configuration Release -p:TreatWarningsAsErrors=true`
- `dotnet run --project tests/EasyEnvironment.Checks/EasyEnvironment.Checks.csproj --configuration Release --no-build --no-launch-profile`

## 评审重点（高优先级）
1. **授权与只读安全**：是否绕过 `ConsentGranted`？导入清单是否误授予扫描权限？是否引入提权、执行外部程序或读取敏感环境变量/密钥？
2. **路径与解析安全**：是否正确处理 `ReparsePoint`、目录前缀边界、Steam 排除、`32 MB` 上限、ZIP 目录穿越/重复条目、SHA-256 校验、JSON 重复字段与未知 Schema？
3. **原子写入与异常边界**：导出是否仍走 `.tmp` + `File.Move(..., true)` 并在 `finally` 中清理？取消令牌 `CancellationToken` 是否被正确传播？
4. **测试隔离**：`EasyEnvironment.Checks` 是否只使用临时夹具，不接触真实注册表或磁盘？
5. **SDD 一致性**：非微小改动是否在 `specs/changes/` 中具备对应的 `spec.md`、`plan.md`、`tasks.md`？
