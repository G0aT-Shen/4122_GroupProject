# 入口房 Tilemap 与分层环境

> 开发记录署名：Shen Hanyang

入口视觉画布1648×1056，PPU48，场景缩放1；Point过滤、无MipMap、无压缩、Clamp。地面切片48×48，Grid单元1×1世界单位。原1280×820逻辑坐标、16像素逻辑网格、artScale=0.4292683与房间碰撞JSON保持原坐标系。

- `ground_tiles.png`：35×22切片，770个Tile子资产在 `Tiles/ground_tiles.asset`。右侧32像素透明补边只用于切片，不计入相机边界。
- `architecture_base.png` / `props_base.png`：已移除独立遮挡块，避免淡化时下方仍有不透明副本。
- 七个遮挡PNG：按实际alpha覆盖角色头或躯干才淡化至42%；高物件按脚底排序，近景墙固定前景。
- `Tiles/stone.asset` / `water.asset` / `timber.asset`：各47条RuleTile规则；`EntranceTerrainPalette.prefab` 可在Unity Tile Palette中选择。
- `Tiles/*_wet.asset` / `*_broken.asset`：独立生成的六个潮湿/破损状态Tile，放在Palette底部；`material_states_preview.png`为六状态预览。
- `material_edits`：独立空覆盖Tilemap，可用三种RuleTile修订局部地面。底图是登记过原布局的非均匀图集切片，**不是三种RuleTile自动拼出的整个场景**。

Unity菜单 `Whisper / Levels / Rebuild Entrance Tilemap 48` 重建入口Prefab及独立预览场景并重新打开Playable。原雾港导入器也调用新构建器，后续重建不会回退至旧单张图。Tilemap不生成碰撞；碰撞由原房间JSON生成。

`manifest.json`记录色板、切片与地形状态。24色工作色板包含圣经12色与12个新增材质明暗阶；wet/broken已从独立生成稿导出，仍待美术正式验收。四种表面变体是湿材质的相位偏移。本次只接入入口房，不代表其余七房或ENV全套验收完成。

源稿与提示词见 [分层源稿](../../../../../gdd/design/art/source/entrance_tilemap48/README.md)。验收见 [工程记录](../../../../../docs/evidence/current/entrance-tilemap-rebuild-2026-10-04.md)。
