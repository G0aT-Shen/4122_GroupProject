# 入口庭院 Tilemap 重构与验证

> 开发记录署名：Shen Hanyang

日期：2026-10-04。Unity6000.6.2f1。入口Prefab和独立预览场景已保存，Playable保持原场景引用；验证后退出播放并重新打开干净的Playable。

## 已落地

按[美术风格圣经](../../../gdd/design/art/像素美术与UI风格圣经.md)、[PPU48决策](../../decisions/ADR-0016-unified-gameplay-pixel-density.md)重绘潮湿石砌、老木货物、黄铜灯具与水面，保留入口庭院、中央潮印、前后门的空间布局。生成参考稿及四层源图，保留完整提示词和配准矩阵；没有用改变旧图PPU替代重绘。

1648×1056画布、PPU48、缩放1，Point / 无Mip / 无压缩 / Clamp；地面改为35×22的770个48像素切片。建筑、道具和前景分层；7个独立遮挡块按实际alpha覆盖角色头或躯干才淡化至42%，离开后恢复100%。建筑/道具底层移除对应不透明副本，避免透明切片下方仍挡住角色。

Unity MCP已实际创建Grid/Tilemap、3种RuleTile和普通Tile，完成绘制→读取→擦除测试。底图由非均匀图集切片复现布局；石、水、木各47条规则、4种表面变体和两种独立生成的潮湿/破损状态。独立 `material_edits` Tilemap和原生Tile Palette可用于后续局部修改，Palette有72个地形示例格及6个状态Tile。**完整入口底图不是仅靠三种RuleTile自动拼成**。没有Tilemap碰撞器；原逻辑布局与21处障碍仍由入口JSON生成。

构建菜单：`Whisper / Levels / Rebuild Entrance Tilemap 48`。原雾港导入器也接入新构建器，后续导入入口不会回退成旧单张图。新增构建器不重建Playable，不改其他七房Prefab或房间JSON。

## 验证结果

| 检查 | 实际结果 | 证据 |
| --- | --- | --- |
| 保存后资产结构 | 770占用格、770唯一Sprite；石/水/木各47条规则；6独立状态Tile、7遮挡块；Playable干净 | [构建检查](entrance-tilemap-2026-10-04/final-build-result.json) |
| 原生Tile Palette | 72地形示例格、6独立状态Tile，实际渲染无丢失 | [Palette检查](entrance-tilemap-2026-10-04/palette-result.json) |
| MCP地形绘制读取 | `material_edits` 的(17,11)正确返回stone，Collider=None；随后擦除 | [读取记录](entrance-tilemap-2026-10-04/mcp-paint-proof.json) |
| PNG像素检查 | 178PNG均在24色工作色板内，alpha仅0/255；12种表面变体及6状态上下/左右边缘一致，各材质湿/破损像素不同；前景裁切漏像素0 | [像素QA](entrance-tilemap-2026-10-04/pixel-qa.json) |
| 导入与最终编辑器状态 | 178PNG导入器全部PPU48 / Point / 无压缩 / 无Mip / Clamp；Prefab7遮挡块；Playable未脏、未播放、未编译 | [最终状态](entrance-tilemap-2026-10-04/final-state.json) |
| 真实运行遮挡 | 将角色头部放到不透明前景像素下，实际淡化至0.42；恢复出生点后还原1.0 | [淡化](entrance-tilemap-2026-10-04/fade-check.json)、[恢复](entrance-tilemap-2026-10-04/fade-restore.json) |
| 碰撞与流程 | 运行仍有21个障碍多边形；祭坛重开奖励、锁门限制、清房后门切房与庭院对象清理测试通过 | [运行结构](entrance-tilemap-2026-10-04/runtime-result.json)、下列PlayMode完整结果 |
| EditMode项目组 | **83通过、0失败、0跳过**，包含新增3项透明像素/变换翻转/相机排除补边检查 | [完整结果](entrance-tilemap-2026-10-04/editmode-results.json) |
| PlayMode项目组 | **15通过、1失败、0跳过**；失败与重构前相同 | [完整结果](entrance-tilemap-2026-10-04/playmode-results.json) |

PlayMode失败为 `RealCA01RigShowsStrikePoseAtDamageWindow`：期望 `chr_hushed_attack3_s_05`，实际 `attack3_s_006`。本次未改动画或旧断言，仍须核对正确击中帧；不能称全项目回归全绿。地形边缘像素一致只证明纹理周期边界一致，47种邻接形态的美术轮廓仍需人工铺图验收。

构建时修复了Unity切片显示名不一致，改用Sprite矩形坐标映射Tile；补齐前景切片上边界遗漏833像素。MCP空值擦除被拒后改用空字符串成功；脚本临时使用旧GetInstanceID被拒后改用Sprite对象集合成功。退出PlayMode时的一次刷新遇到重载断线，重载完成后状态查询恢复。这些工具错误保留在编辑器日志中，不当成游戏运行异常，也未清空日志制造通过记录。

完整工作区[目录检查](entrance-tilemap-2026-10-04/layout-results.json)仅剩原有10个 `tmp/pdfs/` 路径问题，本次交付的本地链接、署名和Unity资产meta配对均通过。改动代码、场景、Prefab与记录的差异空白检查通过。新文件尚未暂存，因此直接对真实索引执行 `--tracked-only` 会提示6个新增交付链接不在索引；这不表示工作区缺文件。本次没有暂存、提交或推送，也未改用户已有临时文件和企划修改。

## 美术完成边界

| ENV要求 | 当前交付 / 尚缺 |
| --- | --- |
| 三类材质、47形态、4种表面 | 已有RuleTile资源与3×3重复预览；形态为独立生成的湿材质、四种相位偏移及确定性边缘遮罩，正式材质轮廓需美术复核 |
| 每材质2种破损/潮湿状态 | 独立生成潮湿石板/水波/木板及裂石/漂木碎屑水/裂木，六个48×48状态Tile已入Palette；正式细节仍待美术复核 |
| 房间地标与叙事 | 重绘中央潮印、背墙雕像、货物/绳索/灯具；是否达到三组叙事物件的正式验收由美术确认 |
| 原生视觉密度 | 已按目标画布重绘、配准和PPU48接入；生成器原始尺寸与要求不完全一致，后处理最近邻采样，不宣称全套原生手绘ENV验收 |
| 色板与光照 | 12个圣经锚点+12材质明暗阶，共24色；新增阶仍是入口工作色板，未改全项目正式色板。未新增Bloom或灯光周期闪烁 |
| 四层样片与其余七房 | 已有[192×192四层样片](../../../gdd/design/art/source/entrance_ppu48_sample/README.md)及源稿；其他七房正式环境仍待制作 |

本次完成入口房的重绘、可编辑Tilemap、潮湿/破损材质和遮挡重构；完整ENV-01～06的美术正式验收与全八房正式环境尚未关闭。

## 复现与预览

素材说明：[分层源稿与提示词](../../../gdd/design/art/source/entrance_tilemap48/README.md)、[Unity资产与编辑方法](../../../Assets/_Project/Art/Environment/EntranceTilemap48/README.md)。`python tools/prepare_entrance_tilemap.py` 重现导出，`python tools/validate_entrance_art.py` 校验像素；二者依赖Pillow与NumPy。原生成PNG保留，配准303个有效点，中位误差1.273逻辑像素；道具层只有9个有效点，局部仍需人工美术审查。

实际相机1648×1056截图：

![重构入口实际运行画面](entrance-tilemap-2026-10-04/runtime.png)

原生Game View及临时HUD：

![入口游戏视图](entrance-tilemap-2026-10-04/gameview.png)

原生Tile Palette，底部依次为每种材质的潮湿/破损状态：

![三类地形与六状态](entrance-tilemap-2026-10-04/palette.png)
