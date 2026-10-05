# 沉水广场战斗房 Tilemap 重构与降噪

> 开发记录署名：Shen Hanyang
>
> 2026-10-05｜Unity 6000.6.2f1｜普通战斗房 `combat`

已按入口房流程把沉水广场接入当前 Playable：先核对 Art Bible、CA-09 与原房间布局，再用内置 image_gen 生成分层稿，配准、切片后通过 Unity Tilemap MCP 实际创建、绘制、读取和保存。用户指出噪点过重后重新生成低纹理地面，并用 LibreSprite MCP 清理石板内部的碎色。四柱掩体、浅潮池和货物叙事保持；攻击及冲刺路线沿用原碰撞。

后续收到“有点太素了”的反馈，补入8类、18处成组的地表细节：石板裂损、盐蚀、静态积水、池底黄铜潮位盘、浸湿账纸、朽木、锈蚀排水格栅与水下海草。地标和损耗形成中等密度层次，主移动路线保留安静底色；当前新增细节覆盖地表区域14.56%的像素。它们是独立的 `surface_details` Tilemap，8种可用Palette笔刷，无碰撞。原低噪点地面、布局和全部11个遮挡切片保持不变。

![当前实机全幅](combat-tilemap-2026-10-05/runtime-native.png)

## 画面与资源

地面改为大色块石板，水面保留少量连续暗纹；裂缝、盐蚀和小物集中在墙边、柱脚与货物区域。采用入口共享24色，不使用抖色、抗锯齿或模糊滤镜。LibreSprite 原生脚本清理167块石板色岛、重着色51431个像素，保留灰缝、池沿和像素轮廓；[原生处理记录](combat-tilemap-2026-10-05/native-floor-cleanup.json)。背景和墙体仍有旧港纹理，未将全部场景涂成纯色。

| 项目 | 当前交付 |
| --- | --- |
| 逻辑与物理 | 原640×448、16×16逻辑网格，世界40×28；JSON/CSV字节哈希未变 |
| 视觉画布 | 1920×1344、PPU48；Point、Clamp、无Mip、无压缩 |
| 地面 | 40×28，共1120个48×48切片；独立 `material_edits` 覆盖层 |
| 材质工具 | 石、水、木共享入口的各47条RuleTile规则、6种潮湿/破损状态；战斗房独立Palette有72个样片 |
| 分层 | 地面、建筑底层、道具底层与11个独立遮挡切片；4柱、2货物、2灯和3段前沿 |
| 门 | 独立闭合/开启图；击败两波后保持闭合，确认奖励才开启 |
| 地表细节 | 8类、18个Tile，独立地表Tilemap排序-80；Palette新增8种笔刷，无碰撞 |
| 原生源 | 1920×1344 ASE，16图层、2状态帧，标签 `locked` / `cleared`；低噪点15层v1备份保留 |

生成器大部分原始输出为1500×1049，并非原生1920×1344手工逐像素稿。当前通过实测锚点、最近邻尺寸归一化、墙段配准和独立道具脚底定位达到目标尺寸；原输出与完整提示词均保留在[源图目录](../../../gdd/design/art/source/combat_tilemap48/README.md)。四柱和两堆货物对齐原CSV底座，淡化切片底下没有重复的柱子。墙段的局部砖宽比例仍需正式美术校核。

## 实际验证

- Unity MCP实际建立Grid与Tilemap，绘制石材、读取确认后擦除试验格并保存：[创建](combat-tilemap-2026-10-05/mcp-create-grid.json)、[绘制读取](combat-tilemap-2026-10-05/mcp-paint-proof.json)、[保存](combat-tilemap-2026-10-05/save-result.json)。
- [像素QA](combat-tilemap-2026-10-05/pixel-qa.json)：当前30张PNG、24色、二值alpha、1120基础切片与18处地表细节；6处底座对齐；前沿、遮挡切片和地表Tile均可精确重组；细节全部位于场地内，覆盖14.56%；布局哈希未变。
- [LibreSprite回导QA](combat-tilemap-2026-10-05/native-roundtrip-qa.json)：原生导出两状态，与运行分层合成逐像素RGBA完全一致，当前16图层可编辑。
- [Unity地表Tilemap实测](combat-tilemap-2026-10-05/surface-tilemap-proof.json)：18个Tile、全部Collider=None、排序-80、Grid单元1×1，8种笔刷已保存到战斗房Palette。
- 实机从入口领奖后进入战斗房，3名首波敌人生成。角色站到南柱后，头部和躯干均命中不透明像素检测，柱alpha为0.42；回到入口落点后恢复1。[遮挡记录](combat-tilemap-2026-10-05/runtime-occlusion.json)、[恢复记录](combat-tilemap-2026-10-05/runtime-restored.json)。截图临时冻结敌人用于画面检查；退出播放后不保存冻结状态。
- 实机联调击败遭遇后，奖励待选时仍为 `gate_closed`；确认后 `ExitOpen=True` 且实际Sprite为 `gate_open`。[领奖过程](combat-tilemap-2026-10-05/runtime-reward.json)、[开启状态](combat-tilemap-2026-10-05/runtime-cleared.json)。
- 检查后退出播放，恢复Playable，场景 `dirty=False`，编辑器未暂停、未编译；[最终状态](combat-tilemap-2026-10-05/final-scene.json)。最后15分钟Console保留首次只读MCP证明脚本访问 `layoutGrid` 的错误，该脚本已修正并重新通过；日志未清空以保留审计记录。[Console记录](combat-tilemap-2026-10-05/final-console-errors.json)。
- 完整EditMode **83/83**，0失败、0跳过，runId `7d5c17e0-ae8c-4aca-81ec-19662cf7fd1b`；[原始结果](combat-tilemap-2026-10-05/editmode-results.json)。
- 完整PlayMode **23/23**，0失败、0跳过，runId `fd9de320-6f9e-4c42-9b38-22cce77bc6e7`；[原始结果](combat-tilemap-2026-10-05/playmode-results.json)。新增测试真实加载Playable，检查原6多边形/1墙沿、出生点、未领奖关门、领奖开门及离房清理，原武器和赐福流程也在这次完整套件中。
- 地表细节接入后再次完整运行：EditMode **83/83**（runId `78f884cb-dfa6-4527-8312-3db5cbfb716b`）、PlayMode **23/23**（runId `fecff821-7a49-4fe9-b23a-b6c1e159bf3c`），均0失败、0跳过；[当前Edit结果](combat-tilemap-2026-10-05/surface-editmode-results.json)、[当前Play结果](combat-tilemap-2026-10-05/surface-playmode-results.json)。首次只读证明脚本错误访问持久化Prefab的 `layoutGrid`，改为读取实际父Grid后通过；该工具脚本失败不记作运行功能失败。

![Game View](combat-tilemap-2026-10-05/runtime-gameview.png)

![低噪点v1与成组地表细节v2对照](combat-tilemap-2026-10-05/surface-before-after.png)

本次地表图集由内置image_gen生成，原始1774×887输出与[完整提示](../../../gdd/design/art/source/combat_tilemap48/surface_detail_prompt.txt)均保留。普通工具仅裁切、限色、二值alpha、最近邻尺寸/2:1视角归一化与布局；未对原石板或海港背景重新加随机纹理。

## 继续编辑

打开 `Assets/_Project/Scenes/DrownedPortL01_25D/combat.unity` 编辑房间，或打开原生ASE编辑像素层。资源生成和Native清理顺序见[源图说明](../../../gdd/design/art/source/combat_tilemap48/README.md)与[工具说明](../../../tools/README.md)。Unity菜单为 `Whisper > Levels > Rebuild Combat Tilemap 48`；重建会按当前资源重铺切片，先保存手工改动。

本次完成普通战斗房的可运行重构与用户要求的降噪。完整环境验收仍待材质独立变体、工作色板确认、墙段比例和三层视差；当前沿用入口材质库的相位变体，不把它记成四套独立设计。其余六种房间仍为旧原型，敌人仍为现有占位素材。本记录不将整个ENV或六周Demo标为完成。

工作区目录检查已运行，相对链接、署名及Unity资产/meta配对未新增错误；仍有先前 `tmp/pdfs/` 的10个旧路径问题，未移动用户已有导出材料。未提交或推送Git。
