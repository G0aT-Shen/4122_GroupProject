# 项目工具与本地参考

> 开发记录署名：Shen Hanyang

`local-reference/unity-csharpconsole/` 是2026-10-01从 `E:\4122Game\unity-csharpconsole` 收进来的额外源码，完整保留268个文件，由Git忽略规则排除重复提交。

Unity实际依赖仍为 `Vendor/com.zh1zh1.csharpconsole/`，由 `Packages/manifest.json` 的本地包路径引用。本地参考目录不加载为Unity包；需要维护当前依赖时修改Vendor中实际引用的版本。

项目材料分类见 [目录与归档规范](../docs/目录与归档规范.md)。

2026-10-05 CA-01当前武器改为黄铜机械潮钩杖：LibreSprite原生 `gdd/design/art/tools/recut_ca01_reference.js` 恢复三视图剪影，`clean_tidehook_alpha.js` 清理生图外晕。`prepare_tidehook_weapon.py` 归一化六个武器图；`retarget_ca01_motion.py` 重建当前339帧图集与八图层ASE；`validate_ca01_tidehook.py` 检查透明精度、原画RGB、恢复像素、裁切和接触帧。Unity执行 `Whisper > Art > Import Tide Hook Character Motion`。编辑当前ASE后用 `gdd/design/art/tools/export_tidehook_from_ase.py` 回导，避免重建脚本覆盖手工改动。详见[武器与透明交付](../docs/evidence/current/ca01-tidehook-2026-10-05.md)。下方撬棍说明记录旧版本。

`python tools/prepare_entrance_tilemap.py`（Pillow、NumPy）配准内置image_gen生成的入口四层源稿，导出PPU48素材、770格图集、三类47形态材质和192×192样片。`python tools/validate_entrance_art.py`检查24色、二值alpha、前景裁切完整性与重复边缘。随后执行Unity `Whisper > Levels > Rebuild Entrance Tilemap 48`；[验收与待补项](../docs/evidence/current/entrance-tilemap-rebuild-2026-10-04.md)。

普通战斗房使用 `prepare_combat_tilemap.py`、LibreSprite MCP原生 `gdd/design/art/tools/clean_combat_stone_faces.js`、`prepare_combat_tilemap.py --finalize`、`prepare_combat_surface_details.py` 与 `validate_combat_art.py`，依次配准、清理石板碎色、打包、放置8类18处独立地表细节及检查。`gdd/design/art/tools/build_combat_ase.py` 封装16层2帧原生源；最后执行Unity `Whisper > Levels > Rebuild Combat Tilemap 48`。1920×1344 / PPU48、1120格、11处独立遮挡，原逻辑布局及碰撞不变。`surface_details` Tilemap及Palette的8种笔刷可编辑，覆盖地表14.56%；先保存手工编辑，重建脚本会重写资源。详见[源稿和编辑流程](../gdd/design/art/source/combat_tilemap48/README.md)及[实机与测试](../docs/evidence/current/combat-tilemap-rebuild-2026-10-05.md)。

`python tools/polish_courtyard_art.py`（依赖 Pillow）从保留的庭院原图生成锐化底图、前景遮挡切片、水波、灯焰、光池、交互标记与增强特效。输出位于 `Assets/_Project/Resources/Courtyard/`；随后在 Unity 执行 `Whisper > Levels > Import Courtyard Polish`。脚本不下载字体；已随工程交付的 Noto Sans CJK SC 与 OFL 位于 `Resources/UI`。

`python tools/prepare_free_visuals.py`（Pillow、numpy）从 `Vendor/FreeVisuals` 两份 CC0 原件生成原 CA-01 撬棍动作、战斗特效与 18 条赐福表现映射。其中 `retarget_ca01_motion.py` 测量免费动作并变换原主角部件，输出三方向 30 clips / 339 帧，不覆盖原 ASE 或部件源图。随后执行 `Whisper > Art > Import CC0 Visual Library`，生成原 Animator 的动作覆盖资源。见[来源与许可](../Vendor/FreeVisuals/README.md)及[接入说明](../docs/development/免费角色与赐福特效.md)。

`python tools/check_project_layout.py` 检查工作区；提交前暂存后用 `--tracked-only` 检查实际进入仓库的文件。检查包括材料目录、相对链接、Unity资产与meta配对、开发文档署名、现行规则入口，以及旧企划原件SHA-256。GitHub的 `Project layout and document authority` 工作流在push和PR时运行同样检查；归档原件由.gitattributes禁用文本换行转换，避免不同系统误改字节。
