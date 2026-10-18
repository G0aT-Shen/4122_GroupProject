# 协作与提交规范

> 开发记录署名：Shen Hanyang

## 开发环境

- Unity：`6000.6.2f1`。
- 打开项目前先确认 `ProjectSettings/ProjectVersion.txt`。
- 不提交 `Library/`、`Temp/`、`Logs/`、`UserSettings/`、本地 `.sln`/`.slnx` 或 IDE 配置。

## 分支

- `main` 只接收可编译、可运行并通过验收的提交。
- 功能分支：`feature/<简短主题>`。
- 修复分支：`fix/<简短主题>`。
- 文档或流程：`docs/<简短主题>`。
- 一个分支只处理一个可独立验收的目标；不要混入无关格式化或资源移动。

## 提交

使用 Conventional Commits：

- `feat:` 新功能。
- `fix:` 缺陷修复。
- `test:` 测试覆盖。
- `docs:` 文档和决策记录。
- `chore:` 构建、配置或仓库维护。

提交前使用 `git status` 和 `git diff --cached` 检查范围。Unity `.meta` 必须和对应资源一起提交。

## 材料归档

- 企划与排期放 `gdd/`，开发接口放 `docs/development/`，交接放 `docs/handoffs/`。
- PDF、xlsx和演示导出按格式放 `docs/exports/`；证据和截图放 `docs/evidence/`。
- 项目材料统一收在项目目录内，不散放到 `E:\4122Game` 外层；搬移文档同时修复相对链接。
- 详细分类与废案清理规则见 [目录与归档规范](docs/目录与归档规范.md)。
- 现行开发文档统一标注 `开发记录署名：Shen Hanyang`；废弃方案移出当前版本，历史通过 Git 追溯。
- 暂存后运行 `python tools/check_project_layout.py --tracked-only`，通过目录、链接、署名、meta和废案检查再提交。GitHub工作流自动复查；不重新引入已移除的旧企划、角色源包与免费素材压缩包。

## Unity 资源协作

- 场景、Prefab 和大型二进制资源在任务分配时指定单一负责人，避免并行修改同一文件。
- 不手工合并无法理解的场景或 Prefab YAML；发生冲突时由文件负责人在 Unity 中重做并验证。
- 正式玩法视觉资源按 ADR-0016 统一为 PPU 48，环境 16×16 仅作逻辑网格；UI 继续按独立屏幕像素规格执行。现有地图 / 敌人旧图及 Unity Importer 设置须在高精度源图完成并验收后迁移，不能只改 PPU 或插值放大。
- 不修改 `Assets/Scenes/SampleScene.unity`，除非任务明确要求。

## 测试与评审

- 玩法规则优先用 EditMode 测试覆盖；修复缺陷时先写可复现测试。
- 提交合并前必须完成 Unity 编译、相关 EditMode 测试和受影响流程的 Play Mode 验证。
- Pull Request 至少由一名非作者成员评审；涉及范围、数值或核心流程时由项目主理/制作人确认。
- 最新自动测试固定放入 `docs/evidence/current/`；专项验证只保留当前有效版本和已知限制。旧测试、旧截图及阶段交接通过 Git 历史追溯，不维护平行副本。
