# CA-01 高精度角色包

> 开发记录署名：Shen Hanyang

2026-10-05 当前运行时使用潮钩杖：`ca01_tidehook_f.ase`、`ca01_tidehook_b.ase`、`ca01_tidehook_s.ase` 各113帧、8图层、10标签，合计339帧。透明重新依据原参考剪影抠出，原精度288/312/291×458的透明源图在 `alpha_repair_2026-10-05/`；旧稿已归档。当前动作编辑后运行 `../../tools/export_tidehook_from_ase.py`，Unity执行 `Whisper > Art > Import Tide Hook Character Motion`。下述192帧手杖包保留为修复透明后的历史源包，不是当前武器。

这是按所选 CA-01 三视图制作的 **3 方向 / 10 动作 / 192 帧**角色包，不含 32×32 版。

- 在 LibreSprite 打开 `chr_hushed_f.ase`（正面）、`chr_hushed_b.ase`（背面）、`chr_hushed_s.ase`（右侧）。每份 8 层、64 帧、10 个动作标签。
- `gifs/`：30 个动作 GIF。包含三段攻击、冲刺、行走、跑步、受击、死亡、交互与静止待机。
- `frames/`：192 张透明 PNG；`layers/`：分部件整理基准；`chr_hushed.gpl`：42 色色表。
- `previews/01_identity.png`：三视图；`previews/02_action_contact_sheet.png`：动作关键帧。
- Unity 文件已放入工程 `Assets/_Project/Art/Sprites/chr_hushed_ca01/`。拖入 `ca01_character.prefab` 即可使用；预览场景为 `Assets/_Project/Scenes/CA01AnimationPreview.unity`。
- 战斗房现已接入三段普攻、Space 冲刺位移/无敌/冷却和 Q 机械重击；动画仍可独立预览，玩法参数见 Assets/_Project/Combat/ca01_combat.asset。
- 验证结果：`ase_roundtrip_validation.json`、`unity_validation.json`；画布、二值透明与裁切检查见 `qa.json`。

画布固定为 256×160，角色细节相当于 96×128 基准；透明安全边为动作预留空间。PPU=48，Unity Pivot=(0.5,0.175)。GIF 会重复播放方便查看；Unity 中受击、冲刺、攻击、死亡等不会循环。

修改 ASE 后，运行 `../../tools/export_ca01_from_ase.py`，再执行 Unity 菜单 `Whisper > CA01 > Rebuild Animation Assets`。不要运行 `build_ca01_libresprite.py` 来导出手工修改稿，该脚本会从原始参考重新生成本包。

素材来源：用户提供的项目内 AI 概念图。制作采用参考像素整理、手工遮罩、隐藏区域补画与分部件关键姿势；无第三方付费或下载动画资产。美术策划详见 `../../HUSHED_CA01_ANIMATION_SPEC.md`。
