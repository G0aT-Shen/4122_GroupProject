# 项目工具与本地参考

> 开发记录署名：Shen Hanyang

2026-10-18 新增 `generate_harbor_voices.ps1` 与 `generate_harbor_audio.py`：使用本机中文语音和 NumPy 生成海潮、远钟、木绳、潮钩杖机械声与三神低语，共12个WAV，并自动检查峰值、循环接缝和重建散列。声音可直接在Playable中使用，见[交付与验证](../docs/evidence/current/harbor-audio-2026-10-18.md)；背景配乐的[AI提示词](../docs/development/music-current-standards.md)单独交付。

`local-reference/unity-csharpconsole/` 是2026-10-01从 `E:\4122Game\unity-csharpconsole` 收进来的额外源码，完整保留268个文件，由Git忽略规则排除重复提交。

Unity实际依赖仍为 `Vendor/com.zh1zh1.csharpconsole/`，由 `Packages/manifest.json` 的本地包路径引用。本地参考目录不加载为Unity包；需要维护当前依赖时修改Vendor中实际引用的版本。

项目材料分类见 [目录与归档规范](../docs/目录与归档规范.md)。

2026-10-18 用户确认采用当前主角动作与像素特效，旧动作、旧特效及其专用生成器和回退脚本已删除。`prepare_ca01_video_trial.py` 整理源视频动作，`prepare_ca01_weapon_trails.py` 生成对应武器拖尾，`prepare_pixel_vfx.py` 生成原生像素特效。Unity 中分别通过 `CA01VideoTrialBuilder.Build()`、`CA01WeaponTrailBuilder.Build()` 和 `PixelVfxTrialBuilder.Build()` 导入；`CA01LibreSpriteBuilder.Build()` 将共享 Animator、Clips 和 Prefab 重建为当前动作引用。详见[清理范围与验证](../docs/evidence/current/legacy-visual-cleanup-2026-10-18.md)。

`python tools/prepare_entrance_tilemap.py`（Pillow、NumPy）配准内置image_gen生成的入口四层源稿，导出PPU48素材、770格图集、三类47形态材质和192×192样片。`python tools/validate_entrance_art.py`检查24色、二值alpha、前景裁切完整性与重复边缘。随后执行Unity `Whisper > Levels > Rebuild Entrance Tilemap 48`；[验收与待补项](../docs/evidence/current/entrance-tilemap-rebuild-2026-10-04.md)。

普通战斗房使用 `prepare_combat_tilemap.py`、LibreSprite MCP原生 `gdd/design/art/tools/clean_combat_stone_faces.js`、`prepare_combat_tilemap.py --finalize`、`prepare_combat_surface_details.py` 与 `validate_combat_art.py`，依次配准、清理石板碎色、打包、放置8类18处独立地表细节及检查。`gdd/design/art/tools/build_combat_ase.py` 封装16层2帧原生源；最后执行Unity `Whisper > Levels > Rebuild Combat Tilemap 48`。1920×1344 / PPU48、1120格、11处独立遮挡，原逻辑布局及碰撞不变。`surface_details` Tilemap及Palette的8种笔刷可编辑，覆盖地表14.56%；先保存手工编辑，重建脚本会重写资源。详见[源稿和编辑流程](../gdd/design/art/source/combat_tilemap48/README.md)及[实机与测试](../docs/evidence/current/combat-tilemap-rebuild-2026-10-05.md)。

2026-10-20新增11套环境使用独立制作与玩法流程，原入口及沉水广场素材/碰撞保留。`prepare_room_expansion48.py`整理生图原稿、四层PNG、ORA、色板与来源记录；`--verify`核对美术资源并更新`validation.json`。Unity `Build New Room Art Previews 48`只建纯美术预览，不承担正式房间注册。历史646文件散列报告属于当时美术阶段，不代表后续授权的Playable引用不能更新。

2026-10-20正式家图由`prepare_home_art.py`保留生成源图及独立医生、摆渡人；`prepare_home_runtime.py`切出运行用地图层、家具、渡船、NPC、海面和布局，并可重建/检查导航。Unity执行`Whisper > Art > Import Home Layers`导入PPU48 Sprite与碰撞资源。运行素材布局、脚底锚点和当前人物尺度记录在`Assets/_Project/Resources/Home/README.md`与[美术源稿](../gdd/design/art/source/home_2026_10_20/README.md)。原合成图不包含家具遮挡后的隐藏地板，当前不可把这些层视作任意重排的完整手绘源稿。

家具 Canvas 和永久进度位于`HomeFacilityController` / `HomeCanvasPanel`及Narrative运行时代码。需要修改局外交易时先阅读[家具功能与永久进度](../docs/development/home-facilities-2026-10-20.md)和[义肢战斗接入](../docs/development/义肢战斗接入.md)；不要通过测试档案或演示场景改写玩家默认存档。中文字体与角色大立绘使用`Whisper > UI > Build Canvas Typography and Portraits`由`CanvasTypographyBuilder`导入，生成字体资源覆盖929个指定字符，字形报告位于`Assets/_Project/Resources/UI/Fonts/BuildReport.txt`。

正式玩法先执行`python tools/author_room_expansion_layouts.py`生成独立`room.json`、布局注释及连通证据（Pillow）；`--verify`核对布局，`--room <id>`可限制到单房。随后执行`python tools/prepare_room_expansion_gameplay.py`派生独立高物件遮挡切片并核对上层逐像素重组，再在Unity执行`Whisper > Levels > Integrate Expansion Rooms Into Playable`。该入口重建11个玩法Prefab并更新现有Playable房间引用；完整`Build Playable Drowned Port`也会调用新房注册，但会重建整个场景。布局和派生目录有手工改动时先保存，再运行相应重建工具。

`CampaignRoomCatalog`负责确定性美术选择，`RoomNavigation2D`用新房碰撞数据进行按体型绕障寻路；现有场景共19项兼容/新增引用，入口后正常路线6–8房，保留提前Boss和单向推进。工具结果与运行体验分别记录，见[11房源稿与重建](../gdd/design/art/source/room_expansion_2026_10_20/README.md)和[玩法验证](../docs/evidence/current/room-expansion-gameplay-2026-10-20/README.md)。

`python tools/polish_courtyard_art.py`（依赖 Pillow）从保留的庭院原图生成锐化底图、前景遮挡切片、水波、灯焰、光池和交互标记。输出位于 `Assets/_Project/Resources/Courtyard/`；随后在 Unity 执行 `Whisper > Levels > Import Courtyard Polish`。战斗特效由当前像素工具生成；`gdd/design/art/tools/generate_combat_feedback.py` 只保留命中、挥击、冲刺及技能音效合成。脚本不下载字体；已随工程交付的 Noto Sans CJK SC 与 OFL 位于 `Resources/UI`。

早期免费素材的[来源与许可](../Vendor/FreeVisuals/README.md)继续保存供追溯，旧运行图集和生成入口已停用；有效事件约定见[当前赐福战斗表现接口](../docs/development/赐福战斗表现接口.md)。

`python tools/check_project_layout.py` 检查工作区；提交前暂存后用 `--tracked-only` 检查实际进入仓库的文件。检查包括材料目录、相对链接、Unity资产与meta配对、开发文档署名、现行规则入口，以及防止已清理废案被重新提交。GitHub的 `Project layout and document authority` 工作流在push和PR时运行同样检查。

2026-10-18废案清理移除了旧角色分层源包、旧角色生成器及免费素材压缩包。战斗房仍需的ASE写入逻辑已提取为 `gdd/design/art/tools/ase_writer.py`，`build_combat_ase.py`直接使用它，支持 `--output <临时路径>`验证；重建16层／2帧／30 cels与原文件逐字节一致，见[本轮验证](../docs/evidence/current/repository-sync-2026-10-18/README.md)。武器参考和当前视频输入仍是有效制作源稿。
