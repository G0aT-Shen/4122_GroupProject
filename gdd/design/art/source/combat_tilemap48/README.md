# 沉水广场战斗房重构源图

> 开发记录署名：Shen Hanyang
>
> 2026-10-05｜当前普通战斗房 `combat`，美术依据 CA-09、Art Bible §5 与 ADR-0016。

逻辑画布640×448，视觉目标1920×1344、PPU48、Point、无压缩、无Mip、Clamp。原16×16逻辑网格、门位、出生点和障碍以 `combat_room.json` / `combat_collision.csv` 为准。

画面为雾港货栈内的沉水广场：四柱掩体、浅潮池地标，盐蚀石材、旧货箱绳索与破损铜灯三类道具叙事。攻击和冲刺路线保持开阔，角色进入近景或石柱后以实际不透明像素检测淡化。

使用内置image_gen生成，保留原始输出和完整提示词；确定性处理只用于尺寸、配准、限色、alpha、切图和检查。生成稿不自动等于正式ENV验收。当前入口的石、水、木RuleTile作为共享材质库，战斗房使用独立Tile Palette和可编辑Tilemap。

用户指出噪点过重后重新生成低纹理地面，并通过LibreSprite原生像素脚本清理167块石板内部的碎色，保留灰缝、池沿和硬边。`generated/` 包含首稿、低噪点稿及最终各层；`prompts.json` 保留完整提示；`registration.json` 记录锚点和脚底定位。生成器原输出大多1500×1049，当前1920×1344经过配准和最近邻归一化，不能当作原生手绘稿验收。

`env_combat_sunken_square.ase` 为当前16层、2帧原生源：`locked` / `cleared`。两帧含独立门状态；地表细节、4柱、2堆货物、2灯和3段前沿可单独编辑。`native_ground.png` 是LibreSprite清理后的全尺寸地面。降噪后较素的15层版另存为 `env_combat_sunken_square_flat_v1.ase`，对应预览 `previews/flat-v1.png`。

用户补充“有点太素了”后，内置image_gen生成 `generated/surface_decals.png`，完整提示在 `surface_detail_prompt.txt` 和 `prompts.json`。8种成组细节分为裂损、盐蚀、积水、潮位盘、账纸、朽木、格栅与海草；`prepare_combat_surface_details.py` 归一化为2:1平面，放置18个独立Tile，覆盖地表14.56%。Unity中可编辑 `surface_details` Tilemap，Palette新增8种笔刷，全部无碰撞。

从保留源稿重建的顺序：

1. `python tools/prepare_combat_tilemap.py` 配准与切片。
2. LibreSprite MCP执行 `gdd/design/art/tools/clean_combat_stone_faces.js`，保存原生处理结果到本次 `native-floor-cleanup.json`。
3. `python tools/prepare_combat_tilemap.py --finalize` 打包清理后的地面与处理统计。
4. `python tools/prepare_combat_surface_details.py` 归一化8种地表图，按保留的Tile格位生成独立细节层；不重新修改原地面。
5. `python tools/validate_combat_art.py` 检查颜色、alpha、底座、分层合成、地表范围/密度和布局哈希。
6. `python gdd/design/art/tools/build_combat_ase.py` 将运行资源封装为16层原生源；该步骤会覆盖当前ASE，已有手工像素修改时先另存。
7. Unity执行 `Whisper > Levels > Rebuild Combat Tilemap 48`，保存combat预制体和预览场景。

Native脚本使用本机项目绝对路径；移动工程后需先更新脚本中的路径。手工修改ASE后，按图层名导出到对应PNG；全画布层保持1920×1344，独立切片使用manifest的pixelRect，门裁切使用 `(1280,304,1408,496)`。运行QA后再重建Unity，避免源稿重建覆盖修改。两帧的地面、建筑、道具及遮挡层应一致，仅门层切换。

地表细节的运行真源是 `Art/Environment/CombatTilemap48/Decals/` 中8种笔刷和manifest中的 `surfaceStamps` 格位，ASE的 `surface_details` 是其合成层。在ASE中手绘此层后须将修改拆回对应笔刷；不同实例需要不同形状时新增笔刷并登记格位。仅覆盖全尺寸 `surface_details.png` 不会自动改变Unity Tilemap。

[交付与实机验证](../../../../../docs/evidence/current/combat-tilemap-rebuild-2026-10-05.md)。正式ENV材质变体、色板和视差验收仍待完成。
