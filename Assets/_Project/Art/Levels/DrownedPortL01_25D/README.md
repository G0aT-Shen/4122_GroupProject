# 雾港低语 · 潮蚀教区

这是项目当前的 2.5D 房间地图资源。地图由入口、战斗、赐福、精英、休整、商店、宝箱和 Boss 八个房间组成。入口“潮蚀庭院”使用 1600×900 单张组合图 `rooms/entrance_harbor.png`，以房间 JSON 中的多边形定义可走边界、货箱障碍和前后门触发范围；其余七房仍使用分层贴图及逻辑碰撞 CSV。

入口组合图是高细节试玩参考，但仍是单层画面，未拆出可遮挡角色的前景层；其余七房 PNG 属于 `ENV-PROTOTYPE`。正式环境需按 Art Bible 的 ENV-01 至 ENV-06 补齐材质变化、结构细节、房间专属地标、道具簇、破损 / 潮湿叙事和前景遮挡层。

Unity 导入约定：

- 房间贴图：逻辑网格与导入基准 PPU `16`、Filter `Point`、Compression `None`、Mip Maps 关闭、Wrap `Clamp`；正式高密度组合件仍须按 16px 网格对齐
- 投影：2:1 斜俯视；逻辑格步长为 X `16px`、Y `8px`
- 碰撞：入口房由 `entrance_room.json` 的多边形和两扇门位运行时生成；其余房间由对应的 `_collision.csv` 生成
- 当前雾港敌人：`drowned`、`keeper`、`bishop` 使用 40×56、PPU 24、脚底 Pivot `(0.5,0.07)`；CA-01 使用独立的高精度 PPU 48 规格
- 房间 JSON 中的 `native` 字段为 `null`，因为可编辑 `.ase` 源文件不在本仓库；入口组合图与 JSON，以及其余房间的分层 PNG、CSV 和 JSON 是当前 Unity 导入输入
- 可玩场景：`Assets/_Project/Scenes/DrownedPortL01_25D/Playable.unity`

地图构建和试玩入口：

- `Whisper > Levels > Build Drowned Port Previews`
- `Whisper > Levels > Build Entrance Room`
- `Whisper > Levels > Build Playable Drowned Port`

最新入口房和战斗房画面见 [`docs/evidence/drowned-port-playable/`](../../../../../docs/evidence/drowned-port-playable/)。
