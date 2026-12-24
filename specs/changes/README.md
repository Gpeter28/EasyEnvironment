# 进行中的变更（Changes）

每次非微小改动在此创建一个子目录：

```text
specs/changes/YYYY-MM-DD-<short-name>/
├── spec.md
├── plan.md
└── tasks.md
```

模板见 [specs/templates/](../templates/)。CI 会检查本目录下新增或修改的每个变更子目录是否包含 `spec.md`、`plan.md` 和 `tasks.md` 三个文件。

功能合并后，将对应目录移动至 `specs/archive/`，并同步更新 `specs/features/` 与 `docs/`。
