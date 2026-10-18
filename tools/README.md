# 项目工具与本地参考

> 开发记录署名：Shen Hanyang

2026-10-18 新增 `generate_harbor_voices.ps1` 与 `generate_harbor_audio.py`：使用本机中文语音和 NumPy 生成海潮、远钟、木绳、潮钩杖机械声与三神低语，共12个WAV，并自动检查峰值、循环接缝和重建散列。声音可直接在Playable中使用，见[交付与验证](../docs/evidence/current/harbor-audio-2026-10-18.md)；背景配乐的[AI提示词](../docs/development/雾港低语_AI配乐提示词.md)单独交付。

`local-reference/unity-csharpconsole/` 是2026-10-01从 `E:\4122Game\unity-csharpconsole` 收进来的额外源码，完整保留268个文件，由Git忽略规则排除重复提交。

Unity实际依赖仍为 `Vendor/com.zh1zh1.csharpconsole/`，由 `Packages/manifest.json` 的本地包路径引用。本地参考目录不加载为Unity包；需要维护当前依赖时修改Vendor中实际引用的版本。

项目材料分类见 [目录与归档规范](../docs/目录与归档规范.md)。

2026-10-18 用户确认采用当前主角动作与像素特效，旧动作、旧特效及其专用生成器和回退脚本已删除。`prepare_ca01_video_trial.py` 整理源视频动作，`prepare_ca01_weapon_trails.py` 生成对应武器拖尾，`prepare_pixel_vfx.py` 生成原生像素特效。Unity 中分别通过 `CA01VideoTrialBuilder.Build()`、`CA01WeaponTrailBuilder.Build()` 和 `PixelVfxTrialBuilder.Build()` 导入；`CA01LibreSpriteBuilder.Build()` 将共享 Animator、Clips 和 Prefab 重建为当前动作引用。详见[清理范围与验证](../docs/evidence/current/legacy-visual-cleanup-2026-10-18.md)。

`python tools/prepare_entrance_tilemap.py`（Pillow、NumPy）配准内置image_gen生成的入口四层源稿，导出PPU48素材、770格图集、三类47形态材质和192×192样片。`python tools/validate_entrance_art.py`检查24色、二值alpha、前景裁切完整性与重复边缘。随后执行Unity `Whisper > Levels > Rebuild Entrance Tilemap 48`；[验收与待补项](../docs/evidence/current/entrance-tilemap-rebuild-2026-10-04.md)。

普通战斗房使用 `prepare_combat_tilemap.py`、LibreSprite MCP原生 `gdd/design/art/tools/clean_combat_stone_faces.js`、`prepare_combat_tilemap.py --finalize`、`prepare_combat_surface_details.py` 与 `validate_combat_art.py`，依次配准、清理石板碎色、打包、放置8类18处独立地表细节及检查。`gdd/design/art/tools/build_combat_ase.py` 封装16层2帧原生源；最后执行Unity `Whisper > Levels > Rebuild Combat Tilemap 48`。1920×1344 / PPU48、1120格、11处独立遮挡，原逻辑布局及碰撞不变。`surface_details` Tilemap及Palette的8种笔刷可编辑，覆盖地表14.56%；先保存手工编辑，重建脚本会重写资源。详见[源稿和编辑流程](../gdd/design/art/source/combat_tilemap48/README.md)及[实机与测试](../docs/evidence/current/combat-tilemap-rebuild-2026-10-05.md)。

`python tools/polish_courtyard_art.py`（依赖 Pillow）从保留的庭院原图生成锐化底图、前景遮挡切片、水波、灯焰、光池和交互标记。输出位于 `Assets/_Project/Resources/Courtyard/`；随后在 Unity 执行 `Whisper > Levels > Import Courtyard Polish`。战斗特效由当前像素工具生成；`gdd/design/art/tools/generate_combat_feedback.py` 只保留命中、挥击、冲刺及技能音效合成。脚本不下载字体；已随工程交付的 Noto Sans CJK SC 与 OFL 位于 `Resources/UI`。

早期免费素材的[来源与许可](../Vendor/FreeVisuals/README.md)及[接入记录](../docs/development/免费角色与赐福特效.md)继续保存供追溯，旧运行图集和生成入口已停用。

`python tools/check_project_layout.py` 检查工作区；提交前暂存后用 `--tracked-only` 检查实际进入仓库的文件。检查包括材料目录、相对链接、Unity资产与meta配对、开发文档署名、现行规则入口，以及防止已清理废案被重新提交。GitHub的 `Project layout and document authority` 工作流在push和PR时运行同样检查。

2026-10-18废案清理移除了旧角色分层源包、旧角色生成器及免费素材压缩包。战斗房仍需的ASE写入逻辑已提取为 `gdd/design/art/tools/ase_writer.py`，`build_combat_ase.py`直接使用它，支持 `--output <临时路径>`验证；重建16层／2帧／30 cels与原文件逐字节一致，见[本轮验证](../docs/evidence/current/repository-sync-2026-10-18/README.md)。武器参考和当前视频输入仍是有效制作源稿。
