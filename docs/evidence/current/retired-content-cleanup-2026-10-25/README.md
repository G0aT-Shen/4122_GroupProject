# 旧版内容清单与清理记录 · 2026-10-25

> 开发记录署名：Shen Hanyang

已将 **1,904 个文件、575.11 MiB** 从活动目录移入经过SHA256核对的本地恢复ZIP。所有删除均来自逐文件清单；现有玩法代码、现用地图、动画、字体、玩家存档及有效制作输入不属于删除范围。

用户先要求清理废案、没用文稿、地图和美术，追加要求完整列出旧版内容，随后授权自主执行。本清单按项目实际引用区分废案与有效历史材料，不把文件年龄、Trial或Prototype名称当作删除依据。

## 清理量

| 范围 | 文件数 | 原文件体积 |
| --- | ---: | ---: |
| 项目文稿、美术与旧试音 | 395 | 143.24 MiB |
| 历史临时文件 | 1,509 | 431.87 MiB |

备份ZIP为 **546.48 MiB**；本次主要减少活动目录杂项，并非释放同等磁盘空间。

## 完整清单

下面逐项列出本次识别的旧版、历史材料和容易误判的资源。目录行统计包含内部文件，保留组与单独退役子项可能重叠，不能将整张表求和当作清理总量。

- [逐文件退役清单 CSV](retired-files.csv)：全部1,904个文件的原路径、原因、字节数与SHA256。
- [完整分类清单 JSON](inventory.json)：目录与文件分类、处理理由、保留范围及共享目录链接。
- [清理后验证](validation.json)：实际执行结果与边界。

### 已移出的废案与临时副本

| 类型 | 原路径（项目根目录下） | 文件数 | MiB | 处理依据 |
| --- | --- | ---: | ---: | --- |
| 明确废弃：地图退稿 | `gdd/design/art/source/room_expansion_2026_10_20/rejected` | 1 | 2.897 | 档案馆v1退稿与旧高柜v2；当前仅使用generated内v3。 |
| 明确废弃：地图退稿 | `gdd/design/art/source/room_expansion_2026_10_20/revisions` | 1 | 1.454 | 档案馆v1退稿与旧高柜v2；当前仅使用generated内v3。 |
| 明确废弃：新入口候选 | `gdd/design/art/source/room_expansion_2026_10_20/generated/entrance_01_tidal_courtyard_plate.png` | 1 | 3.066 | 已明确排除新入口，保留正式潮蚀庭院。 |
| 明确废弃：旧Boss地图 | `gdd/design/art/source/room_expansion_2026_10_20/generated/boss_01_drowned_cathedral_plate.png` | 1 | 2.663 | 2026-10-25新版座堂已接管打包，旧原图不是现用输入。 |
| 明确废弃：旧Boss地图 | `gdd/design/art/source/room_expansion_2026_10_20/generated/boss_01_drowned_cathedral_ground.png` | 1 | 2.299 | 2026-10-25新版座堂已接管打包，旧原图不是现用输入。 |
| 明确废弃：旧Boss地图 | `gdd/design/art/source/room_expansion_2026_10_20/generated/boss_01_drowned_cathedral_objects.png` | 1 | 1.548 | 2026-10-25新版座堂已接管打包，旧原图不是现用输入。 |
| 明确废弃：旧Boss地图 | `gdd/design/art/source/room_expansion_2026_10_20/rooms/boss_01_drowned_cathedral` | 2 | 4.000 | 旧ORA与provenance；当前可编辑源为boss_cathedral_rebuild_2026_10_25/boss-cathedral.ora。 |
| 明确废弃：旧铜管零件 | `Assets/_Project/Resources/Investigation/Pipes/elbow-ne.png` | 1 | 0.035 | 现用代码只加载bell/manifold；新地图使用图内铜管和listening_lamp；GUID无外部引用。 对应.meta一同备份移出。 |
| 明确废弃：旧铜管零件 | `Assets/_Project/Resources/Investigation/Pipes/elbow-se.png` | 1 | 0.034 | 现用代码只加载bell/manifold；新地图使用图内铜管和listening_lamp；GUID无外部引用。 对应.meta一同备份移出。 |
| 明确废弃：旧铜管零件 | `Assets/_Project/Resources/Investigation/Pipes/lamp.png` | 1 | 0.052 | 现用代码只加载bell/manifold；新地图使用图内铜管和listening_lamp；GUID无外部引用。 对应.meta一同备份移出。 |
| 明确废弃：旧铜管零件 | `Assets/_Project/Resources/Investigation/Pipes/outlet.png` | 1 | 0.046 | 现用代码只加载bell/manifold；新地图使用图内铜管和listening_lamp；GUID无外部引用。 对应.meta一同备份移出。 |
| 明确废弃：旧铜管零件 | `Assets/_Project/Resources/Investigation/Pipes/pipe-ne.png` | 1 | 0.023 | 现用代码只加载bell/manifold；新地图使用图内铜管和listening_lamp；GUID无外部引用。 对应.meta一同备份移出。 |
| 明确废弃：旧铜管零件 | `Assets/_Project/Resources/Investigation/Pipes/pipe-se.png` | 1 | 0.025 | 现用代码只加载bell/manifold；新地图使用图内铜管和listening_lamp；GUID无外部引用。 对应.meta一同备份移出。 |
| 明确废弃：旧铜管零件 | `Assets/_Project/Resources/Investigation/Pipes/pipe-upright.png` | 1 | 0.030 | 现用代码只加载bell/manifold；新地图使用图内铜管和listening_lamp；GUID无外部引用。 对应.meta一同备份移出。 |
| 明确废弃：旧铜管零件 | `Assets/_Project/Resources/Investigation/Pipes/pipe-ne-run.png` | 1 | 0.005 | 现用代码只加载bell/manifold；新地图使用图内铜管和listening_lamp；GUID无外部引用。 对应.meta一同备份移出。 |
| 明确废弃：旧铜管零件 | `Assets/_Project/Resources/Investigation/Pipes/pipe-se-run.png` | 1 | 0.004 | 现用代码只加载bell/manifold；新地图使用图内铜管和listening_lamp；GUID无外部引用。 对应.meta一同备份移出。 |
| 明确废弃：旧生成器 | `tools/normalize_chapel_pipes.py` | 1 | 0.004 | 会重新生成废弃长管，并覆盖新版钟座、三通。 |
| 明确废弃：旧铜管源稿 | `gdd/design/art/source/chapel_pipe_network_2026_10_25` | 5 | 1.232 | 旧九宫格源稿、裁切记录与预览；新配件源稿已独立保存。 |
| 过时文稿 | `docs/development/剧情接入架构.md` | 1 | 0.005 | 首轮白盒、9档案、UI Toolkit和schemaVersion1；入口改指现行存档标准与多局叙事。 |
| 过时文稿 | `docs/development/免费角色与赐福特效.md` | 1 | 0.009 | 旧免费角色/撬棍章节淘汰；仍有效的赐福触发接口迁入新文稿。 |
| 已淘汰的语音试音与方向 | `docs/evidence/archive/deity-voice-direction-before-final-2026-10-21.md` | 1 | 0.046 | 当前认可音源、原音与生成参数已集中在deity-voice-integration-2026-10-21；常规生成器不读取旧试音。 |
| 已淘汰的语音试音与方向 | `docs/evidence/archive/elevenlabs-deity-trial-2026-10-21` | 16 | 3.348 | 当前认可音源、原音与生成参数已集中在deity-voice-integration-2026-10-21；常规生成器不读取旧试音。 |
| 已淘汰的语音试音与方向 | `docs/evidence/archive/elevenlabs-night-trial-2026-10-21` | 199 | 109.039 | 当前认可音源、原音与生成参数已集中在deity-voice-integration-2026-10-21；常规生成器不读取旧试音。 |
| 已淘汰的语音试音与方向 | `docs/evidence/archive/elevenlabs-sun-trial-2026-10-21` | 21 | 2.102 | 当前认可音源、原音与生成参数已集中在deity-voice-integration-2026-10-21；常规生成器不读取旧试音。 |
| 已淘汰的语音试音与方向 | `docs/evidence/archive/harbor-voice-trial-2026-10-18` | 14 | 1.155 | 当前认可音源、原音与生成参数已集中在deity-voice-integration-2026-10-21；常规生成器不读取旧试音。 |
| 已淘汰的语音试音与方向 | `docs/evidence/archive/harbor-voice-trial-2026-10-20` | 37 | 2.943 | 当前认可音源、原音与生成参数已集中在deity-voice-integration-2026-10-21；常规生成器不读取旧试音。 |
| 已淘汰的语音试音与方向 | `docs/evidence/archive/night-voice-trial-2026-10-20` | 37 | 2.254 | 当前认可音源、原音与生成参数已集中在deity-voice-integration-2026-10-21；常规生成器不读取旧试音。 |
| 已淘汰的语音试音与方向 | `docs/evidence/archive/sun-voice-trial-2026-10-20` | 31 | 2.858 | 当前认可音源、原音与生成参数已集中在deity-voice-integration-2026-10-21；常规生成器不读取旧试音。 |
| 历史一次性语音脚本 | `docs/evidence/current/deity-voice-integration-2026-10-21/prepare_selected_voices.py` | 1 | 0.008 | 仅用于旧轮次接入/归档/校验，仍指向旧试音；当前重建入口为tools/generate_harbor_audio.py。 |
| 历史一次性语音脚本 | `docs/evidence/current/deity-voice-integration-2026-10-21/stage_manifest.py` | 1 | 0.002 | 仅用于旧轮次接入/归档/校验，仍指向旧试音；当前重建入口为tools/generate_harbor_audio.py。 |
| 历史一次性语音脚本 | `docs/evidence/current/deity-voice-integration-2026-10-21/archive_trials.py` | 1 | 0.004 | 仅用于旧轮次接入/归档/校验，仍指向旧试音；当前重建入口为tools/generate_harbor_audio.py。 |
| 历史一次性语音脚本 | `docs/evidence/current/deity-voice-integration-2026-10-21/finalize_records.py` | 1 | 0.013 | 仅用于旧轮次接入/归档/校验，仍指向旧试音；当前重建入口为tools/generate_harbor_audio.py。 |
| 历史一次性语音脚本 | `docs/evidence/current/deity-voice-integration-2026-10-21/verify_final.py` | 1 | 0.004 | 仅用于旧轮次接入/归档/校验，仍指向旧试音；当前重建入口为tools/generate_harbor_audio.py。 |
| 历史临时导出与捕获 | `tmp/animation-deliveries-2026-10-20` | 5 | 49.449 | 旧汇报工作副本、交付压缩包、帧捕获或旧基线；未见现行制作脚本读取。 |
| 历史临时导出与捕获 | `tmp/animation-production-2026-10-20.zip` | 1 | 74.065 | 旧汇报工作副本、交付压缩包、帧捕获或旧基线；未见现行制作脚本读取。 |
| 历史临时导出与捕获 | `tmp/boss-music-review` | 2 | 7.542 | 旧汇报工作副本、交付压缩包、帧捕获或旧基线；未见现行制作脚本读取。 |
| 历史临时导出与捕获 | `tmp/boss-sacred-integration-20261021` | 5 | 32.971 | 旧汇报工作副本、交付压缩包、帧捕获或旧基线；未见现行制作脚本读取。 |
| 历史临时导出与捕获 | `tmp/briefing-2026-10-09` | 36 | 8.441 | 旧汇报工作副本、交付压缩包、帧捕获或旧基线；未见现行制作脚本读取。 |
| 历史临时导出与捕获 | `tmp/briefing-2026-10-09-revised` | 36 | 7.899 | 旧汇报工作副本、交付压缩包、帧捕获或旧基线；未见现行制作脚本读取。 |
| 历史临时导出与捕获 | `tmp/ca01-video-trial-baseline-2026-10-18` | 7 | 0.715 | 旧汇报工作副本、交付压缩包、帧捕获或旧基线；未见现行制作脚本读取。 |
| 历史临时导出与捕获 | `tmp/ca01-video-trial-capture` | 424 | 64.558 | 旧汇报工作副本、交付压缩包、帧捕获或旧基线；未见现行制作脚本读取。 |
| 历史临时导出与捕获 | `tmp/disabled-ca01-video-trial` | 0 | 0.000 | 旧汇报工作副本、交付压缩包、帧捕获或旧基线；未见现行制作脚本读取。 |
| 历史临时导出与捕获 | `tmp/disabled-pixel-vfx-trial` | 0 | 0.000 | 旧汇报工作副本、交付压缩包、帧捕获或旧基线；未见现行制作脚本读取。 |
| 历史临时导出与捕获 | `tmp/foreground-occlusion-baseline-2026-10-18` | 6 | 0.154 | 旧汇报工作副本、交付压缩包、帧捕获或旧基线；未见现行制作脚本读取。 |
| 历史临时导出与捕获 | `tmp/harbor-audio-baseline-2026-10-18` | 6 | 0.083 | 旧汇报工作副本、交付压缩包、帧捕获或旧基线；未见现行制作脚本读取。 |
| 历史临时导出与捕获 | `tmp/pdfs` | 10 | 2.186 | 旧汇报工作副本、交付压缩包、帧捕获或旧基线；未见现行制作脚本读取。 |
| 历史临时导出与捕获 | `tmp/pixel-vfx-baseline-2026-10-18` | 5 | 0.219 | 旧汇报工作副本、交付压缩包、帧捕获或旧基线；未见现行制作脚本读取。 |
| 历史临时导出与捕获 | `tmp/pixel-vfx-capture` | 372 | 88.855 | 旧汇报工作副本、交付压缩包、帧捕获或旧基线；未见现行制作脚本读取。 |
| 历史临时导出与捕获 | `tmp/weapon-trace-baseline-2026-10-18` | 3 | 0.020 | 旧汇报工作副本、交付压缩包、帧捕获或旧基线；未见现行制作脚本读取。 |
| 历史临时导出与捕获 | `tmp/weapon-trace-capture` | 567 | 92.291 | 旧汇报工作副本、交付压缩包、帧捕获或旧基线；未见现行制作脚本读取。 |
| 历史临时导出与捕获 | `tmp/weapon-trace-legacy` | 24 | 2.424 | 旧汇报工作副本、交付压缩包、帧捕获或旧基线；未见现行制作脚本读取。 |
### 仍保留的旧版、历史材料和实际依赖

| 类型 | 原路径（项目根目录下） | 文件数 | MiB | 处理依据 |
| --- | --- | ---: | ---: | --- |
| 仍使用：旧命名制作输入 | `tmp/ca01-video-review` | 2608 | 264.071 | prepare_ca01_video_trial.py实际读取batch_input和deps；保留视频源与处理环境。 |
| 仍使用：旧地图兼容资源 | `Assets/_Project/Art/Levels/DrownedPortL01_25D` | 174 | 3.693 | 原入口/沉水广场逻辑与碰撞、构建器及兼容预制体仍有依赖，不按地图年代删除。 |
| 仍使用：正式/技术/预览场景 | `Assets/_Project/Scenes/CA01AnimationPreview.unity` | 1 | 0.009 | Playable为正式入口；其余由构建器、动画预览或测试使用，保持工程可重建。 |
| 仍使用：正式/技术/预览场景 | `Assets/_Project/Scenes/DrownedPortL01_25D/blessing.unity` | 1 | 0.010 | Playable为正式入口；其余由构建器、动画预览或测试使用，保持工程可重建。 |
| 仍使用：正式/技术/预览场景 | `Assets/_Project/Scenes/DrownedPortL01_25D/boss.unity` | 1 | 0.010 | Playable为正式入口；其余由构建器、动画预览或测试使用，保持工程可重建。 |
| 仍使用：正式/技术/预览场景 | `Assets/_Project/Scenes/DrownedPortL01_25D/combat.unity` | 1 | 0.008 | Playable为正式入口；其余由构建器、动画预览或测试使用，保持工程可重建。 |
| 仍使用：正式/技术/预览场景 | `Assets/_Project/Scenes/DrownedPortL01_25D/elite.unity` | 1 | 0.010 | Playable为正式入口；其余由构建器、动画预览或测试使用，保持工程可重建。 |
| 仍使用：正式/技术/预览场景 | `Assets/_Project/Scenes/DrownedPortL01_25D/entrance.unity` | 1 | 0.008 | Playable为正式入口；其余由构建器、动画预览或测试使用，保持工程可重建。 |
| 仍使用：正式/技术/预览场景 | `Assets/_Project/Scenes/DrownedPortL01_25D/LevelOverview.unity` | 1 | 0.008 | Playable为正式入口；其余由构建器、动画预览或测试使用，保持工程可重建。 |
| 仍使用：正式/技术/预览场景 | `Assets/_Project/Scenes/DrownedPortL01_25D/Playable.unity` | 1 | 0.030 | Playable为正式入口；其余由构建器、动画预览或测试使用，保持工程可重建。 |
| 仍使用：正式/技术/预览场景 | `Assets/_Project/Scenes/DrownedPortL01_25D/rest.unity` | 1 | 0.010 | Playable为正式入口；其余由构建器、动画预览或测试使用，保持工程可重建。 |
| 仍使用：正式/技术/预览场景 | `Assets/_Project/Scenes/DrownedPortL01_25D/RoomFlow.unity` | 1 | 0.008 | Playable为正式入口；其余由构建器、动画预览或测试使用，保持工程可重建。 |
| 仍使用：正式/技术/预览场景 | `Assets/_Project/Scenes/DrownedPortL01_25D/shop.unity` | 1 | 0.010 | Playable为正式入口；其余由构建器、动画预览或测试使用，保持工程可重建。 |
| 仍使用：正式/技术/预览场景 | `Assets/_Project/Scenes/DrownedPortL01_25D/treasure.unity` | 1 | 0.010 | Playable为正式入口；其余由构建器、动画预览或测试使用，保持工程可重建。 |
| 仍使用：正式/技术/预览场景 | `Assets/_Project/Scenes/Pseudo3DTechPrototype.unity` | 1 | 0.102 | Playable为正式入口；其余由构建器、动画预览或测试使用，保持工程可重建。 |
| 仍使用：正式/技术/预览场景 | `Assets/_Project/Scenes/RoomExpansion48/blessing_01_sealed_sanctuary.unity` | 1 | 0.018 | Playable为正式入口；其余由构建器、动画预览或测试使用，保持工程可重建。 |
| 仍使用：正式/技术/预览场景 | `Assets/_Project/Scenes/RoomExpansion48/boss_01_drowned_cathedral.unity` | 1 | 0.018 | Playable为正式入口；其余由构建器、动画预览或测试使用，保持工程可重建。 |
| 仍使用：正式/技术/预览场景 | `Assets/_Project/Scenes/RoomExpansion48/combat_01_drydock.unity` | 1 | 0.018 | Playable为正式入口；其余由构建器、动画预览或测试使用，保持工程可重建。 |
| 仍使用：正式/技术/预览场景 | `Assets/_Project/Scenes/RoomExpansion48/combat_02_chain_foundry.unity` | 1 | 0.018 | Playable为正式入口；其余由构建器、动画预览或测试使用，保持工程可重建。 |
| 仍使用：正式/技术/预览场景 | `Assets/_Project/Scenes/RoomExpansion48/combat_03_quarantine_market.unity` | 1 | 0.018 | Playable为正式入口；其余由构建器、动画预览或测试使用，保持工程可重建。 |
| 仍使用：正式/技术/预览场景 | `Assets/_Project/Scenes/RoomExpansion48/combat_04_tide_archive.unity` | 1 | 0.018 | Playable为正式入口；其余由构建器、动画预览或测试使用，保持工程可重建。 |
| 仍使用：正式/技术/预览场景 | `Assets/_Project/Scenes/RoomExpansion48/combat_05_broken_observatory.unity` | 1 | 0.018 | Playable为正式入口；其余由构建器、动画预览或测试使用，保持工程可重建。 |
| 仍使用：正式/技术/预览场景 | `Assets/_Project/Scenes/RoomExpansion48/elite_01_bell_chapel.unity` | 1 | 0.018 | Playable为正式入口；其余由构建器、动画预览或测试使用，保持工程可重建。 |
| 仍使用：正式/技术/预览场景 | `Assets/_Project/Scenes/RoomExpansion48/rest_01_lamplit_basin.unity` | 1 | 0.018 | Playable为正式入口；其余由构建器、动画预览或测试使用，保持工程可重建。 |
| 仍使用：正式/技术/预览场景 | `Assets/_Project/Scenes/RoomExpansion48/shop_01_manifest_exchange.unity` | 1 | 0.018 | Playable为正式入口；其余由构建器、动画预览或测试使用，保持工程可重建。 |
| 仍使用：正式/技术/预览场景 | `Assets/_Project/Scenes/RoomExpansion48/treasure_01_sealed_reliquary.unity` | 1 | 0.018 | Playable为正式入口；其余由构建器、动画预览或测试使用，保持工程可重建。 |
| 仍使用：正式/技术/预览场景 | `Assets/_Project/Scenes/Week1Prototype.unity` | 1 | 0.109 | Playable为正式入口；其余由构建器、动画预览或测试使用，保持工程可重建。 |
| 仍使用：正式/技术/预览场景 | `Assets/_Project/Scenes/Week2CombatRoom.unity` | 1 | 0.109 | Playable为正式入口；其余由构建器、动画预览或测试使用，保持工程可重建。 |
| 仍使用：Trial/旧命名资源 | `Assets/_Project/Resources/CA01VideoTrial` | 76 | 6.313 | 动态Resources加载、当前界面、测试或字体链仍依赖；无GUID引用不代表未使用。 |
| 仍使用：Trial/旧命名资源 | `Assets/_Project/Resources/CA01WeaponTrails` | 26 | 0.209 | 动态Resources加载、当前界面、测试或字体链仍依赖；无GUID引用不代表未使用。 |
| 仍使用：Trial/旧命名资源 | `Assets/_Project/Resources/PixelVfxTrial` | 116 | 0.763 | 动态Resources加载、当前界面、测试或字体链仍依赖；无GUID引用不代表未使用。 |
| 仍使用：Trial/旧命名资源 | `Assets/_Project/Resources/SanVisions` | 38 | 6.510 | 动态Resources加载、当前界面、测试或字体链仍依赖；无GUID引用不代表未使用。 |
| 仍使用：Trial/旧命名资源 | `Assets/_Project/Resources/UI` | 136 | 91.652 | 动态Resources加载、当前界面、测试或字体链仍依赖；无GUID引用不代表未使用。 |
| 保留：制作源稿/交付记录 | `gdd/design/art/source/animation_production_2026_10_20` | 469 | 75.645 | 保留现用可编辑源、输入原图、提示词和成员交付依据；其中已确认退稿单独列出，不重复计入删除。 |
| 保留：制作源稿/交付记录 | `gdd/design/art/source/boss_cathedral_rebuild_2026_10_25` | 19 | 28.659 | 保留现用可编辑源、输入原图、提示词和成员交付依据；其中已确认退稿单独列出，不重复计入删除。 |
| 保留：制作源稿/交付记录 | `gdd/design/art/source/ca01_video_generation` | 47 | 0.229 | 保留现用可编辑源、输入原图、提示词和成员交付依据；其中已确认退稿单独列出，不重复计入删除。 |
| 保留：制作源稿/交付记录 | `gdd/design/art/source/combat_tilemap48` | 19 | 18.214 | 保留现用可编辑源、输入原图、提示词和成员交付依据；其中已确认退稿单独列出，不重复计入删除。 |
| 保留：制作源稿/交付记录 | `gdd/design/art/source/deity_blessing_canvas_2026_10_20` | 26 | 15.013 | 保留现用可编辑源、输入原图、提示词和成员交付依据；其中已确认退稿单独列出，不重复计入删除。 |
| 保留：制作源稿/交付记录 | `gdd/design/art/source/entrance_ppu48_sample` | 14 | 1.493 | 保留现用可编辑源、输入原图、提示词和成员交付依据；其中已确认退稿单独列出，不重复计入删除。 |
| 保留：制作源稿/交付记录 | `gdd/design/art/source/entrance_tilemap48` | 10 | 10.516 | 保留现用可编辑源、输入原图、提示词和成员交付依据；其中已确认退稿单独列出，不重复计入删除。 |
| 保留：制作源稿/交付记录 | `gdd/design/art/source/home_2026_10_20` | 39 | 30.036 | 保留现用可编辑源、输入原图、提示词和成员交付依据；其中已确认退稿单独列出，不重复计入删除。 |
| 保留：制作源稿/交付记录 | `gdd/design/art/source/investigation_blessing_icons_2026_10_24` | 122 | 100.181 | 保留现用可编辑源、输入原图、提示词和成员交付依据；其中已确认退稿单独列出，不重复计入删除。 |
| 保留：制作源稿/交付记录 | `gdd/design/art/source/player_dialogue_portrait_2026_10_24` | 2 | 2.268 | 保留现用可编辑源、输入原图、提示词和成员交付依据；其中已确认退稿单独列出，不重复计入删除。 |
| 保留：制作源稿/交付记录 | `gdd/design/art/source/room_expansion_2026_10_20` | 163 | 150.035 | 保留现用可编辑源、输入原图、提示词和成员交付依据；其中已确认退稿单独列出，不重复计入删除。 |
| 保留：制作源稿/交付记录 | `gdd/design/art/source/san_visions_2026_10_20` | 16 | 10.976 | 保留现用可编辑源、输入原图、提示词和成员交付依据；其中已确认退稿单独列出，不重复计入删除。 |
| 保留：制作源稿/交付记录 | `gdd/design/art/source/weapon_tidehook` | 13 | 1.680 | 保留现用可编辑源、输入原图、提示词和成员交付依据；其中已确认退稿单独列出，不重复计入删除。 |
| 保留：含历史阶段的设计文稿 | `docs/development/局外据点构思.md` | 1 | 0.020 | 含有效设计方向、接口或反馈；首轮未接入/旧UI/旧档案数量不能当成当前状态，现行标准优先。 |
| 保留：含历史阶段的设计文稿 | `docs/development/剧情接入方案.md` | 1 | 0.013 | 含有效设计方向、接口或反馈；首轮未接入/旧UI/旧档案数量不能当成当前状态，现行标准优先。 |
| 保留：含历史阶段的设计文稿 | `docs/development/神明赐福界面方案.md` | 1 | 0.019 | 含有效设计方向、接口或反馈；首轮未接入/旧UI/旧档案数量不能当成当前状态，现行标准优先。 |
| 保留：含历史阶段的设计文稿 | `docs/development/home-facilities-2026-10-20.md` | 1 | 0.004 | 含有效设计方向、接口或反馈；首轮未接入/旧UI/旧档案数量不能当成当前状态，现行标准优先。 |
| 保留：含历史阶段的设计文稿 | `docs/development/role6-local-implementation.md` | 1 | 0.003 | 含有效设计方向、接口或反馈；首轮未接入/旧UI/旧档案数量不能当成当前状态，现行标准优先。 |
| 保留：含历史阶段的设计文稿 | `docs/development/dialogue-polish-2026-10-22.md` | 1 | 0.019 | 含有效设计方向、接口或反馈；首轮未接入/旧UI/旧档案数量不能当成当前状态，现行标准优先。 |
| 保留：含历史阶段的设计文稿 | `docs/development/deity-dialogue-sequences-2026-10-21.md` | 1 | 0.008 | 含有效设计方向、接口或反馈；首轮未接入/旧UI/旧档案数量不能当成当前状态，现行标准优先。 |
| 保留：含历史阶段的设计文稿 | `docs/development/game-improvements-checkpoint-2026-10-20.md` | 1 | 0.009 | 含有效设计方向、接口或反馈；首轮未接入/旧UI/旧档案数量不能当成当前状态，现行标准优先。 |
| 保留：历史/当前证据与交付 | `docs/evidence/current/archive-documents-doctor-2026-10-25` | 99 | 20.102 | 用于现有文档、制作溯源、故障复现或课程交付；不以日期或截图重复直接判为废案。 |
| 保留：历史/当前证据与交付 | `docs/evidence/current/audit-2026-10-04` | 4 | 0.003 | 用于现有文档、制作溯源、故障复现或课程交付；不以日期或截图重复直接判为废案。 |
| 保留：历史/当前证据与交付 | `docs/evidence/current/blessing-mystery-boss-2026-10-22` | 26 | 4.114 | 用于现有文档、制作溯源、故障复现或课程交付；不以日期或截图重复直接判为废案。 |
| 保留：历史/当前证据与交付 | `docs/evidence/current/blessing-trigger-review.md` | 1 | 0.002 | 用于现有文档、制作溯源、故障复现或课程交付；不以日期或截图重复直接判为废案。 |
| 保留：历史/当前证据与交付 | `docs/evidence/current/boss-cathedral-rebuild-2026-10-25` | 16 | 7.810 | 用于现有文档、制作溯源、故障复现或课程交付；不以日期或截图重复直接判为废案。 |
| 保留：历史/当前证据与交付 | `docs/evidence/current/boss-npc-voice-production-2026-10-25` | 187 | 20.116 | 用于现有文档、制作溯源、故障复现或课程交付；不以日期或截图重复直接判为废案。 |
| 保留：历史/当前证据与交付 | `docs/evidence/current/boss-npc-voice-trial-2026-10-25` | 31 | 10.400 | 用于现有文档、制作溯源、故障复现或课程交付；不以日期或截图重复直接判为废案。 |
| 保留：历史/当前证据与交付 | `docs/evidence/current/boss-sacred-music-2026-10-21` | 14 | 0.019 | 用于现有文档、制作溯源、故障复现或课程交付；不以日期或截图重复直接判为废案。 |
| 保留：历史/当前证据与交付 | `docs/evidence/current/ca01-grip-repair.md` | 1 | 0.002 | 用于现有文档、制作溯源、故障复现或课程交付；不以日期或截图重复直接判为废案。 |
| 保留：历史/当前证据与交付 | `docs/evidence/current/ca01-tidehook-2026-10-05` | 95 | 26.803 | 用于现有文档、制作溯源、故障复现或课程交付；不以日期或截图重复直接判为废案。 |
| 保留：历史/当前证据与交付 | `docs/evidence/current/ca01-tidehook-2026-10-05.md` | 1 | 0.006 | 用于现有文档、制作溯源、故障复现或课程交付；不以日期或截图重复直接判为废案。 |
| 保留：历史/当前证据与交付 | `docs/evidence/current/ca01-video-trial-2026-10-18` | 84 | 28.667 | 用于现有文档、制作溯源、故障复现或课程交付；不以日期或截图重复直接判为废案。 |
| 保留：历史/当前证据与交付 | `docs/evidence/current/ca01-video-trial-2026-10-18.md` | 1 | 0.005 | 用于现有文档、制作溯源、故障复现或课程交付；不以日期或截图重复直接判为废案。 |
| 保留：历史/当前证据与交付 | `docs/evidence/current/campaign-ui-stylesheet-fix-2026-10-18` | 2 | 0.876 | 用于现有文档、制作溯源、故障复现或课程交付；不以日期或截图重复直接判为废案。 |
| 保留：历史/当前证据与交付 | `docs/evidence/current/campaign-ui-stylesheet-fix-2026-10-18.md` | 1 | 0.003 | 用于现有文档、制作溯源、故障复现或课程交付；不以日期或截图重复直接判为废案。 |
| 保留：历史/当前证据与交付 | `docs/evidence/current/canvas-ui-2026-10-20` | 25 | 25.446 | 用于现有文档、制作溯源、故障复现或课程交付；不以日期或截图重复直接判为废案。 |
| 保留：历史/当前证据与交付 | `docs/evidence/current/chapel-pipe-network-2026-10-25` | 14 | 3.163 | 用于现有文档、制作溯源、故障复现或课程交付；不以日期或截图重复直接判为废案。 |
| 保留：历史/当前证据与交付 | `docs/evidence/current/character-readability-2026-10-22` | 47 | 19.068 | 用于现有文档、制作溯源、故障复现或课程交付；不以日期或截图重复直接判为废案。 |
| 保留：历史/当前证据与交付 | `docs/evidence/current/combat-tilemap-2026-10-05` | 28 | 2.305 | 用于现有文档、制作溯源、故障复现或课程交付；不以日期或截图重复直接判为废案。 |
| 保留：历史/当前证据与交付 | `docs/evidence/current/combat-tilemap-rebuild-2026-10-05.md` | 1 | 0.007 | 用于现有文档、制作溯源、故障复现或课程交付；不以日期或截图重复直接判为废案。 |
| 保留：历史/当前证据与交付 | `docs/evidence/current/courtyard-polish-review.md` | 1 | 0.003 | 用于现有文档、制作溯源、故障复现或课程交付；不以日期或截图重复直接判为废案。 |
| 保留：历史/当前证据与交付 | `docs/evidence/current/deity-dialogue-2026-10-21` | 17 | 6.339 | 用于现有文档、制作溯源、故障复现或课程交付；不以日期或截图重复直接判为废案。 |
| 保留：历史/当前证据与交付 | `docs/evidence/current/deity-voice-integration-2026-10-21` | 48 | 5.465 | 用于现有文档、制作溯源、故障复现或课程交付；不以日期或截图重复直接判为废案。 |
| 保留：历史/当前证据与交付 | `docs/evidence/current/dialogue-polish-2026-10-22` | 15 | 4.490 | 用于现有文档、制作溯源、故障复现或课程交付；不以日期或截图重复直接判为废案。 |
| 保留：历史/当前证据与交付 | `docs/evidence/current/dialogue-voice-expansion-2026-10-24` | 1147 | 141.702 | 用于现有文档、制作溯源、故障复现或课程交付；不以日期或截图重复直接判为废案。 |
| 保留：历史/当前证据与交付 | `docs/evidence/current/editmode-results.xml` | 1 | 0.038 | 用于现有文档、制作溯源、故障复现或课程交付；不以日期或截图重复直接判为废案。 |
| 保留：历史/当前证据与交付 | `docs/evidence/current/eleven-deities-production-2026-10-25` | 1 | 0.147 | 用于现有文档、制作溯源、故障复现或课程交付；不以日期或截图重复直接判为废案。 |
| 保留：历史/当前证据与交付 | `docs/evidence/current/encounter-pacing-2026-10-18` | 8 | 0.063 | 用于现有文档、制作溯源、故障复现或课程交付；不以日期或截图重复直接判为废案。 |
| 保留：历史/当前证据与交付 | `docs/evidence/current/entrance-tilemap-2026-10-04` | 16 | 1.978 | 用于现有文档、制作溯源、故障复现或课程交付；不以日期或截图重复直接判为废案。 |
| 保留：历史/当前证据与交付 | `docs/evidence/current/entrance-tilemap-rebuild-2026-10-04.md` | 1 | 0.007 | 用于现有文档、制作溯源、故障复现或课程交付；不以日期或截图重复直接判为废案。 |
| 保留：历史/当前证据与交付 | `docs/evidence/current/foreground-occlusion-fix-2026-10-18` | 11 | 0.534 | 用于现有文档、制作溯源、故障复现或课程交付；不以日期或截图重复直接判为废案。 |
| 保留：历史/当前证据与交付 | `docs/evidence/current/foreground-occlusion-fix-2026-10-18.md` | 1 | 0.003 | 用于现有文档、制作溯源、故障复现或课程交付；不以日期或截图重复直接判为废案。 |
| 保留：历史/当前证据与交付 | `docs/evidence/current/forward-only-2026-10-20` | 3 | 0.002 | 用于现有文档、制作溯源、故障复现或课程交付；不以日期或截图重复直接判为废案。 |
| 保留：历史/当前证据与交付 | `docs/evidence/current/free-visuals-review.md` | 1 | 0.003 | 用于现有文档、制作溯源、故障复现或课程交付；不以日期或截图重复直接判为废案。 |
| 保留：历史/当前证据与交付 | `docs/evidence/current/game-improvement-review-2026-10-20` | 6 | 1.521 | 用于现有文档、制作溯源、故障复现或课程交付；不以日期或截图重复直接判为废案。 |
| 保留：历史/当前证据与交付 | `docs/evidence/current/game-improvements-implementation-2026-10-20` | 50 | 7.649 | 用于现有文档、制作溯源、故障复现或课程交付；不以日期或截图重复直接判为废案。 |
| 保留：历史/当前证据与交付 | `docs/evidence/current/game-music-2026-10-18` | 3 | 0.005 | 用于现有文档、制作溯源、故障复现或课程交付；不以日期或截图重复直接判为废案。 |
| 保留：历史/当前证据与交付 | `docs/evidence/current/generated-content-integration-2026-10-24` | 41 | 13.912 | 用于现有文档、制作溯源、故障复现或课程交付；不以日期或截图重复直接判为废案。 |
| 保留：历史/当前证据与交付 | `docs/evidence/current/hades-boon-flow-2026-10-21` | 106 | 18.670 | 用于现有文档、制作溯源、故障复现或课程交付；不以日期或截图重复直接判为废案。 |
| 保留：历史/当前证据与交付 | `docs/evidence/current/hades-feel-report-review-2026-10-16.md` | 1 | 0.015 | 用于现有文档、制作溯源、故障复现或课程交付；不以日期或截图重复直接判为废案。 |
| 保留：历史/当前证据与交付 | `docs/evidence/current/harbor-audio-2026-10-18` | 8 | 6.816 | 用于现有文档、制作溯源、故障复现或课程交付；不以日期或截图重复直接判为废案。 |
| 保留：历史/当前证据与交付 | `docs/evidence/current/harbor-audio-2026-10-18.md` | 1 | 0.004 | 用于现有文档、制作溯源、故障复现或课程交付；不以日期或截图重复直接判为废案。 |
| 保留：历史/当前证据与交付 | `docs/evidence/current/home-archive-save-refactor-2026-10-25` | 15 | 0.346 | 用于现有文档、制作溯源、故障复现或课程交付；不以日期或截图重复直接判为废案。 |
| 保留：历史/当前证据与交付 | `docs/evidence/current/home-directory-refactor-2026-10-25` | 16 | 0.951 | 用于现有文档、制作溯源、故障复现或课程交付；不以日期或截图重复直接判为废案。 |
| 保留：历史/当前证据与交付 | `docs/evidence/current/home-integration-2026-10-20` | 90 | 109.019 | 用于现有文档、制作溯源、故障复现或课程交付；不以日期或截图重复直接判为废案。 |
| 保留：历史/当前证据与交付 | `docs/evidence/current/home-npc-proximity-2026-10-21` | 65 | 40.673 | 用于现有文档、制作溯源、故障复现或课程交付；不以日期或截图重复直接判为废案。 |
| 保留：历史/当前证据与交付 | `docs/evidence/current/legacy-visual-cleanup-2026-10-18` | 8 | 0.146 | 用于现有文档、制作溯源、故障复现或课程交付；不以日期或截图重复直接判为废案。 |
| 保留：历史/当前证据与交付 | `docs/evidence/current/legacy-visual-cleanup-2026-10-18.md` | 1 | 0.003 | 用于现有文档、制作溯源、故障复现或课程交付；不以日期或截图重复直接判为废案。 |
| 保留：历史/当前证据与交付 | `docs/evidence/current/member-delivery-2026-10-20` | 8 | 0.131 | 用于现有文档、制作溯源、故障复现或课程交付；不以日期或截图重复直接判为废案。 |
| 保留：历史/当前证据与交付 | `docs/evidence/current/multirun-narrative-2026-10-22` | 3 | 0.003 | 用于现有文档、制作溯源、故障复现或课程交付；不以日期或截图重复直接判为废案。 |
| 保留：历史/当前证据与交付 | `docs/evidence/current/narrative-home-2026-10-20` | 12 | 0.474 | 用于现有文档、制作溯源、故障复现或课程交付；不以日期或截图重复直接判为废案。 |
| 保留：历史/当前证据与交付 | `docs/evidence/current/occlusion-san-2026-10-22` | 31 | 9.023 | 用于现有文档、制作溯源、故障复现或课程交付；不以日期或截图重复直接判为废案。 |
| 保留：历史/当前证据与交付 | `docs/evidence/current/pixel-vfx-trial-2026-10-18` | 69 | 4.449 | 用于现有文档、制作溯源、故障复现或课程交付；不以日期或截图重复直接判为废案。 |
| 保留：历史/当前证据与交付 | `docs/evidence/current/pixel-vfx-trial-2026-10-18.md` | 1 | 0.004 | 用于现有文档、制作溯源、故障复现或课程交付；不以日期或截图重复直接判为废案。 |
| 保留：历史/当前证据与交付 | `docs/evidence/current/player-combat-rework-2026-10-16` | 10 | 1.839 | 用于现有文档、制作溯源、故障复现或课程交付；不以日期或截图重复直接判为废案。 |
| 保留：历史/当前证据与交付 | `docs/evidence/current/player-combat-rework-2026-10-16.md` | 1 | 0.006 | 用于现有文档、制作溯源、故障复现或课程交付；不以日期或截图重复直接判为废案。 |
| 保留：历史/当前证据与交付 | `docs/evidence/current/playmode-results.xml` | 1 | 0.010 | 用于现有文档、制作溯源、故障复现或课程交付；不以日期或截图重复直接判为废案。 |
| 保留：历史/当前证据与交付 | `docs/evidence/current/project-audit-2026-10-04.md` | 1 | 0.012 | 用于现有文档、制作溯源、故障复现或课程交付；不以日期或截图重复直接判为废案。 |
| 保留：历史/当前证据与交付 | `docs/evidence/current/protagonist-clarity-boss-dialogue-2026-10-24` | 1458 | 221.918 | 用于现有文档、制作溯源、故障复现或课程交付；不以日期或截图重复直接判为废案。 |
| 保留：历史/当前证据与交付 | `docs/evidence/current/protagonist-voice-trial-2026-10-24` | 11 | 3.505 | 用于现有文档、制作溯源、故障复现或课程交付；不以日期或截图重复直接判为废案。 |
| 保留：历史/当前证据与交付 | `docs/evidence/current/README.md` | 1 | 0.020 | 用于现有文档、制作溯源、故障复现或课程交付；不以日期或截图重复直接判为废案。 |
| 保留：历史/当前证据与交付 | `docs/evidence/current/repository-review.md` | 1 | 0.003 | 用于现有文档、制作溯源、故障复现或课程交付；不以日期或截图重复直接判为废案。 |
| 保留：历史/当前证据与交付 | `docs/evidence/current/repository-sync-2026-10-18` | 7 | 0.007 | 用于现有文档、制作溯源、故障复现或课程交付；不以日期或截图重复直接判为废案。 |
| 保留：历史/当前证据与交付 | `docs/evidence/current/role6-editmode.xml` | 1 | 0.085 | 用于现有文档、制作溯源、故障复现或课程交付；不以日期或截图重复直接判为废案。 |
| 保留：历史/当前证据与交付 | `docs/evidence/current/role6-local-validation.json` | 1 | 0.004 | 用于现有文档、制作溯源、故障复现或课程交付；不以日期或截图重复直接判为废案。 |
| 保留：历史/当前证据与交付 | `docs/evidence/current/role6-playmode.xml` | 1 | 0.038 | 用于现有文档、制作溯源、故障复现或课程交付；不以日期或截图重复直接判为废案。 |
| 保留：历史/当前证据与交付 | `docs/evidence/current/role6-review-validation.json` | 1 | 0.001 | 用于现有文档、制作溯源、故障复现或课程交付；不以日期或截图重复直接判为废案。 |
| 保留：历史/当前证据与交付 | `docs/evidence/current/role6-review-validation.md` | 1 | 0.002 | 用于现有文档、制作溯源、故障复现或课程交付；不以日期或截图重复直接判为废案。 |
| 保留：历史/当前证据与交付 | `docs/evidence/current/role6-windows-build-provenance.json` | 1 | 0.004 | 用于现有文档、制作溯源、故障复现或课程交付；不以日期或截图重复直接判为废案。 |
| 保留：历史/当前证据与交付 | `docs/evidence/current/room-expansion-gameplay-2026-10-20` | 26 | 7.866 | 用于现有文档、制作溯源、故障复现或课程交付；不以日期或截图重复直接判为废案。 |
| 保留：历史/当前证据与交付 | `docs/evidence/current/san-apparition-animation-2026-10-22` | 158 | 88.702 | 用于现有文档、制作溯源、故障复现或课程交付；不以日期或截图重复直接判为废案。 |
| 保留：历史/当前证据与交付 | `docs/evidence/current/voice-audibility-fix-2026-10-24` | 5 | 0.007 | 用于现有文档、制作溯源、故障复现或课程交付；不以日期或截图重复直接判为废案。 |
| 保留：历史/当前证据与交付 | `docs/evidence/current/weapon-trace-fix-2026-10-18` | 51 | 8.658 | 用于现有文档、制作溯源、故障复现或课程交付；不以日期或截图重复直接判为废案。 |
| 保留：历史/当前证据与交付 | `docs/evidence/current/weapon-trace-fix-2026-10-18.md` | 1 | 0.006 | 用于现有文档、制作溯源、故障复现或课程交付；不以日期或截图重复直接判为废案。 |
| 保留：历史/当前证据与交付 | `docs/evidence/current/weapon-trace-video-2026-10-18` | 0 | 0.000 | 用于现有文档、制作溯源、故障复现或课程交付；不以日期或截图重复直接判为废案。 |
| 保留：历史/当前证据与交付 | `docs/evidence/current/week3-blessing-data-review.md` | 1 | 0.010 | 用于现有文档、制作溯源、故障复现或课程交付；不以日期或截图重复直接判为废案。 |
| 保留：历史/当前证据与交付 | `docs/evidence/current/week3-blessing-san-test-cases.md` | 1 | 0.011 | 用于现有文档、制作溯源、故障复现或课程交付；不以日期或截图重复直接判为废案。 |
| 保留：历史/当前证据与交付 | `docs/evidence/current/week3-editmode-results.json` | 1 | 0.001 | 用于现有文档、制作溯源、故障复现或课程交付；不以日期或截图重复直接判为废案。 |
| 保留：历史/当前证据与交付 | `docs/evidence/current/week3-entrance-blessing.png` | 1 | 0.790 | 用于现有文档、制作溯源、故障复现或课程交付；不以日期或截图重复直接判为废案。 |
| 保留：历史/当前证据与交付 | `docs/evidence/current/week3-map-manual.md` | 1 | 0.015 | 用于现有文档、制作溯源、故障复现或课程交付；不以日期或截图重复直接判为废案。 |
| 保留：历史/当前证据与交付 | `docs/evidence/current/week3-playmode-results.json` | 1 | 0.001 | 用于现有文档、制作溯源、故障复现或课程交付；不以日期或截图重复直接判为废案。 |
| 保留：历史/当前证据与交付 | `docs/evidence/screenshots/blessing-crowbar-hit.png` | 1 | 0.089 | 用于现有文档、制作溯源、故障复现或课程交付；不以日期或截图重复直接判为废案。 |
| 保留：历史/当前证据与交付 | `docs/evidence/screenshots/blessing-reveal.png` | 1 | 0.088 | 用于现有文档、制作溯源、故障复现或课程交付；不以日期或截图重复直接判为废案。 |
| 保留：历史/当前证据与交付 | `docs/evidence/screenshots/blessing-stealth.png` | 1 | 0.078 | 用于现有文档、制作溯源、故障复现或课程交付；不以日期或截图重复直接判为废案。 |
| 保留：历史/当前证据与交付 | `docs/evidence/screenshots/ca01-crowbar-courtyard.png` | 1 | 0.866 | 用于现有文档、制作溯源、故障复现或课程交付；不以日期或截图重复直接判为废案。 |
| 保留：历史/当前证据与交付 | `docs/evidence/screenshots/ca01-crowbar-grip-frames.png` | 1 | 0.196 | 用于现有文档、制作溯源、故障复现或课程交付；不以日期或截图重复直接判为废案。 |
| 保留：历史/当前证据与交付 | `docs/evidence/screenshots/ca01-crowbar-grip-gameview.png` | 1 | 0.216 | 用于现有文档、制作溯源、故障复现或课程交付；不以日期或截图重复直接判为废案。 |
| 保留：历史/当前证据与交付 | `docs/evidence/screenshots/ca01-crowbar-grip-heavy-gameview.png` | 1 | 0.216 | 用于现有文档、制作溯源、故障复现或课程交付；不以日期或截图重复直接判为废案。 |
| 保留：历史/当前证据与交付 | `docs/evidence/screenshots/ca01-crowbar-motion-transfer.png` | 1 | 0.117 | 用于现有文档、制作溯源、故障复现或课程交付；不以日期或截图重复直接判为废案。 |
| 保留：历史/当前证据与交付 | `docs/evidence/screenshots/ca01-crowbar-strike.png` | 1 | 0.916 | 用于现有文档、制作溯源、故障复现或课程交付；不以日期或截图重复直接判为废案。 |
| 保留：历史/当前证据与交付 | `docs/evidence/screenshots/ca01-tidehook-combo.gif` | 1 | 0.570 | 用于现有文档、制作溯源、故障复现或课程交付；不以日期或截图重复直接判为废案。 |
| 保留：历史/当前证据与交付 | `docs/evidence/screenshots/ca01-tidehook-grip-frames.png` | 1 | 0.220 | 用于现有文档、制作溯源、故障复现或课程交付；不以日期或截图重复直接判为废案。 |
| 保留：历史/当前证据与交付 | `docs/evidence/screenshots/ca01-tidehook-motion-transfer.png` | 1 | 0.132 | 用于现有文档、制作溯源、故障复现或课程交付；不以日期或截图重复直接判为废案。 |
| 保留：历史/当前证据与交付 | `docs/evidence/screenshots/courtyard-attack-polished.png` | 1 | 2.184 | 用于现有文档、制作溯源、故障复现或课程交付；不以日期或截图重复直接判为废案。 |
| 保留：历史/当前证据与交付 | `docs/evidence/screenshots/courtyard-occlusion-polished.png` | 1 | 2.218 | 用于现有文档、制作溯源、故障复现或课程交付；不以日期或截图重复直接判为废案。 |
| 保留：历史/当前证据与交付 | `docs/evidence/screenshots/courtyard-polished-gameview.png` | 1 | 2.217 | 用于现有文档、制作溯源、故障复现或课程交付；不以日期或截图重复直接判为废案。 |
| 保留：历史/当前证据与交付 | `docs/evidence/screenshots/courtyard-skill-polished.png` | 1 | 2.180 | 用于现有文档、制作溯源、故障复现或课程交付；不以日期或截图重复直接判为废案。 |
| 保留：历史/当前证据与交付 | `docs/evidence/screenshots/courtyard-ui-640x480.png` | 1 | 0.563 | 用于现有文档、制作溯源、故障复现或课程交付；不以日期或截图重复直接判为废案。 |
| 保留：历史/当前证据与交付 | `docs/evidence/screenshots/entrance-collision-overlay.png` | 1 | 1.656 | 用于现有文档、制作溯源、故障复现或课程交付；不以日期或截图重复直接判为废案。 |
| 保留：历史/当前证据与交付 | `docs/evidence/screenshots/entrance-fullscreen-gameview.png` | 1 | 0.831 | 用于现有文档、制作溯源、故障复现或课程交付；不以日期或截图重复直接判为废案。 |
| 保留：历史/当前证据与交付 | `docs/evidence/screenshots/free-vfx-families.png` | 1 | 0.045 | 用于现有文档、制作溯源、故障复现或课程交付；不以日期或截图重复直接判为废案。 |
| 保留：历史/当前证据与交付 | `docs/exports/docx` | 1 | 0.039 | 用于现有文档、制作溯源、故障复现或课程交付；不以日期或截图重复直接判为废案。 |
| 保留：历史/当前证据与交付 | `docs/exports/pdf` | 2 | 0.254 | 用于现有文档、制作溯源、故障复现或课程交付；不以日期或截图重复直接判为废案。 |
| 保留：历史/当前证据与交付 | `docs/exports/presentations` | 9 | 4.586 | 用于现有文档、制作溯源、故障复现或课程交付；不以日期或截图重复直接判为废案。 |
| 保留：历史/当前证据与交付 | `docs/exports/README.md` | 1 | 0.001 | 用于现有文档、制作溯源、故障复现或课程交付；不以日期或截图重复直接判为废案。 |
| 保留：历史/当前证据与交付 | `docs/handoffs/2026-10-05至2026-10-11-协作交接清单.md` | 1 | 0.009 | 用于现有文档、制作溯源、故障复现或课程交付；不以日期或截图重复直接判为废案。 |
| 保留：历史/当前证据与交付 | `docs/handoffs/2026-10-20-分工交付状态.md` | 1 | 0.003 | 用于现有文档、制作溯源、故障复现或课程交付；不以日期或截图重复直接判为废案。 |
| 保留：历史/当前证据与交付 | `docs/handoffs/2026-10-20-新增地图生图交付.md` | 1 | 0.004 | 用于现有文档、制作溯源、故障复现或课程交付；不以日期或截图重复直接判为废案。 |
| 保留：历史/当前证据与交付 | `docs/handoffs/2026-10-20-组员交付审查与整合-对话摘要.md` | 1 | 0.006 | 用于现有文档、制作溯源、故障复现或课程交付；不以日期或截图重复直接判为废案。 |
| 保留：历史/当前证据与交付 | `docs/handoffs/development-history-index.md` | 1 | 0.023 | 用于现有文档、制作溯源、故障复现或课程交付；不以日期或截图重复直接判为废案。 |
| 保留：历史/当前证据与交付 | `docs/handoffs/DEVELOPMENT.md` | 1 | 0.058 | 用于现有文档、制作溯源、故障复现或课程交付；不以日期或截图重复直接判为废案。 |
| 保留：历史/当前证据与交付 | `docs/handoffs/README.md` | 1 | 0.001 | 用于现有文档、制作溯源、故障复现或课程交付；不以日期或截图重复直接判为废案。 |
| 保留：历史/当前证据与交付 | `docs/decisions/ADR-0001-boss-san-gate.md` | 1 | 0.001 | 用于现有文档、制作溯源、故障复现或课程交付；不以日期或截图重复直接判为废案。 |
| 保留：历史/当前证据与交付 | `docs/decisions/ADR-0003-six-week-scope.md` | 1 | 0.001 | 用于现有文档、制作溯源、故障复现或课程交付；不以日期或截图重复直接判为废案。 |
| 保留：历史/当前证据与交付 | `docs/decisions/ADR-0004-extension-features.md` | 1 | 0.001 | 用于现有文档、制作溯源、故障复现或课程交付；不以日期或截图重复直接判为废案。 |
| 保留：历史/当前证据与交付 | `docs/decisions/ADR-0005-run-structure.md` | 1 | 0.001 | 用于现有文档、制作溯源、故障复现或课程交付；不以日期或截图重复直接判为废案。 |
| 保留：历史/当前证据与交付 | `docs/decisions/ADR-0006-enemy-roster.md` | 1 | 0.001 | 用于现有文档、制作溯源、故障复现或课程交付；不以日期或截图重复直接判为废案。 |
| 保留：历史/当前证据与交付 | `docs/decisions/ADR-0007-numeric-validation.md` | 1 | 0.001 | 用于现有文档、制作溯源、故障复现或课程交付；不以日期或截图重复直接判为废案。 |
| 保留：历史/当前证据与交付 | `docs/decisions/ADR-0008-unity-version.md` | 1 | 0.001 | 用于现有文档、制作溯源、故障复现或课程交付；不以日期或截图重复直接判为废案。 |
| 保留：历史/当前证据与交付 | `docs/decisions/ADR-0009-input-actions.md` | 1 | 0.001 | 用于现有文档、制作溯源、故障复现或课程交付；不以日期或截图重复直接判为废案。 |
| 保留：历史/当前证据与交付 | `docs/decisions/ADR-0010-ui-toolkit.md` | 1 | 0.001 | 用于现有文档、制作溯源、故障复现或课程交付；不以日期或截图重复直接判为废案。 |
| 保留：历史/当前证据与交付 | `docs/decisions/ADR-0011-san-events.md` | 1 | 0.001 | 用于现有文档、制作溯源、故障复现或课程交付；不以日期或截图重复直接判为废案。 |
| 保留：历史/当前证据与交付 | `docs/decisions/ADR-0012-pseudo-3d-map.md` | 1 | 0.001 | 用于现有文档、制作溯源、故障复现或课程交付；不以日期或截图重复直接判为废案。 |
| 保留：历史/当前证据与交付 | `docs/decisions/ADR-0013-art-asset-profiles.md` | 1 | 0.002 | 用于现有文档、制作溯源、故障复现或课程交付；不以日期或截图重复直接判为废案。 |
| 保留：历史/当前证据与交付 | `docs/decisions/ADR-0014-environment-art-fidelity.md` | 1 | 0.002 | 用于现有文档、制作溯源、故障复现或课程交付；不以日期或截图重复直接判为废案。 |
| 保留：历史/当前证据与交付 | `docs/decisions/ADR-0015-blessing-reward-selection.md` | 1 | 0.002 | 用于现有文档、制作溯源、故障复现或课程交付；不以日期或截图重复直接判为废案。 |
| 保留：历史/当前证据与交付 | `docs/decisions/ADR-0016-unified-gameplay-pixel-density.md` | 1 | 0.004 | 用于现有文档、制作溯源、故障复现或课程交付；不以日期或截图重复直接判为废案。 |
| 保留：历史/当前证据与交付 | `docs/decisions/ADR-0017-responsive-player-combat.md` | 1 | 0.002 | 用于现有文档、制作溯源、故障复现或课程交付；不以日期或截图重复直接判为废案。 |
| 保留：历史/当前证据与交付 | `docs/decisions/ADR-0018-forward-only-rooms.md` | 1 | 0.002 | 用于现有文档、制作溯源、故障复现或课程交付；不以日期或截图重复直接判为废案。 |
| 保留：历史/当前证据与交付 | `docs/decisions/README.md` | 1 | 0.002 | 用于现有文档、制作溯源、故障复现或课程交付；不以日期或截图重复直接判为废案。 |
| 保留：历史/当前证据与交付 | `Builds/PR6-20261018` | 203 | 321.602 | 用于现有文档、制作溯源、故障复现或课程交付；不以日期或截图重复直接判为废案。 |
| 保留：历史/当前证据与交付 | `Builds/PR6-local-20261018` | 203 | 321.606 | 用于现有文档、制作溯源、故障复现或课程交付；不以日期或截图重复直接判为废案。 |
| 保留：历史/当前证据与交付 | `tools/local-reference/unity-csharpconsole` | 268 | 15.982 | 用于现有文档、制作溯源、故障复现或课程交付；不以日期或截图重复直接判为废案。 |
| 保留：历史/当前证据与交付 | `Assets/_Recovery/0.unity` | 1 | 0.028 | 用于现有文档、制作溯源、故障复现或课程交付；不以日期或截图重复直接判为废案。 |
| 保留：历史/当前证据与交付 | `Assets/_Recovery/0.unity.meta` | 1 | 0.000 | 用于现有文档、制作溯源、故障复现或课程交付；不以日期或截图重复直接判为废案。 |

## 特别保留

- `tmp/ca01-video-review/batch_input` 和 `deps` 是现版动作整理器实际读取的输入；整组保留。
- 外层 `E:/4122Game/tmp/qwen-voice-trial` 约15.96 GiB，是现用配音与ASR模型环境，保留；外层地图交付ZIP、成员交付检查材料及独立XSXB-Band工程本轮未删。
- 三神当前固定音源、原音和参数位于 `docs/evidence/current/deity-voice-integration-2026-10-21/{selected,sources,parameters}`，三神认可清单继续指向这些文件。
- `boss_cathedral_rebuild_2026_10_25/ground-clean-v2.png`、`objects-v2.png` 和当前ORA都是实际输入。
- 旧名场景、旧地图逻辑/碰撞、Trial资源、静态幻视图均仍有实际引用。
- 两个旧汇报目录内的 `node_modules` 是指向外部共享依赖的目录链接，未进入备份或删除清单。

## 文稿和重建入口

旧剧情白盒架构已移出，入口改指 [当前档案与存档标准](../../../development/home-archive-save-current-standards.md)。旧免费角色文稿中仍有效的18条触发接口提取到 [赐福战斗表现接口](../../../development/赐福战斗表现接口.md)，旧撬棍、旧图集制作说明已退役。

旧长铜管生成器及旧语音一次性接入/检查脚本一同退役，避免重新生成废图、覆盖新配件或检查已删除的试音目录。两份房间计划的Boss原图与可编辑源指向选定新座堂；历史提示词保留并明确标记。文档链接同步修正，项目已有缺失的开发署名按仓库规范补齐。

## 恢复方式

本地备份：`E:/4122Game/4122_GroupProject/tmp/retired-2026-10-25/retired-files.zip`。该目录由Git忽略，未上传。

ZIP SHA256：`65c640d9d76cf864ae6537166ff8f7c2a3b8159fe08fc9a0bac4da077e4dc055`。

ZIP中 `retired/<原项目相对路径>` 是移出的原文件；`before-edit/<原项目相对路径>` 是文稿编辑前副本；`manifest.json` 是清理计划。只需将选定文件还原到项目根目录下的原路径即可恢复；Unity PNG和.meta应一起还原。恢复旧内容前先核对同名新文件，避免覆盖后续修改。

## 验证结果

- 目录、署名、废案禁入与 **1,938个本地链接**检查通过。
- 9个被移除资源GUID无残留引用；604项场景、预制体和动画依赖集合不变。
- 3,156个保留的Unity资源、脚本、包配置及工程设置哈希不变；6个玩家存档文件哈希不变。
- [音频EditMode 1/1](audio-editmode-results.json)通过；[PlayMode 6/6原始XML](playmode-results.xml)及[逐项摘要](playmode-results.json)均通过，零失败、零跳过。覆盖11房碰撞/可达性/结算、路线、敌人绕障、桥面移动、遮挡及座堂配件。
- 已查看本次运行渲染的[座堂全景](screenshots/cathedral-1280x720.png)及[钟座与听窗配件](screenshots/hardware-open.png)，现用新图及配件仍完整显示。此前证据图文件恢复为测试前版本，新截图只保存在本记录中。

测试时关闭域重载会导致执行器返回0用例；临时恢复正常域重载后，Unity原始XML实际记录上述6项通过。CLI跨域重载的状态丢失没有作为通过依据。编辑器选项与原预览场景已恢复。

## 验证边界

清理前由Unity读取100个场景/预制体/Animator/Animation入口的604项依赖；待移出的9张旧铜管图均不在依赖集合，且无存活GUID引用。另按代码核对Resources动态加载，不能仅凭依赖集合判断未使用。独立复核已检查地图、旧语音与临时输入风险。

最终导入、引用、哈希、目录链接和专项运行检查见 validation.json；本次没有进行主观音频试听或人工完整一局，也没有重新打包玩家程序。
