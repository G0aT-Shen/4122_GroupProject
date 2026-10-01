# 雾港低语 · 潮蚀教区

> 开发记录署名：Shen Hanyang

这是项目当前的 2.5D 房间地图资源。地图由入口、战斗、赐福、精英、休整、商店、宝箱和 Boss 八个房间组成。入口“潮蚀庭院”使用 1280×820 单张组合图 `rooms/entrance_harbor.png`，以房间 JSON 中的多边形定义墙沿、21 处实体底座和前后门触发范围；其余七房仍使用分层贴图及逻辑碰撞 CSV。

入口图直接截取原图 `(0,15)-(1280,835)`，不加模糊背景、暗边或横向拉伸。JSON 使用这张裁切图的像素坐标；世界坐标为 `(x-640,410-y) × 0.4292683 / 16`。相机按实际 Sprite Bounds 覆盖窗口，宽高比变化时裁切上下或左右，并在贴图边界内跟随角色。碰撞对照图见 `docs/evidence/screenshots/entrance-collision-overlay.png`（仓库根目录）。Unity Game View 试玩使用 Free Aspect 和 Fit/1×，避免固定 QHD 预览产生编辑器留边。

入口组合图是高细节试玩参考，但仍是单层画面，未拆出可遮挡角色的前景层；其余七房 PNG 属于 `ENV-PROTOTYPE`。正式环境需按 Art Bible 的 ENV-01 至 ENV-06 补齐材质变化、结构细节、房间专属地标、道具簇、破损 / 潮湿叙事和前景遮挡层。

Unity 导入约定：

- 房间贴图：逻辑网格与导入基准 PPU `16`、Filter `Point`、Compression `None`、Mip Maps 关闭、Wrap `Clamp`；正式高密度组合件仍须按 16px 网格对齐
- 投影：2:1 斜俯视；逻辑格步长为 X `16px`、Y `8px`
- 碰撞：入口房由 `entrance_room.json` 的多边形和两扇门位运行时生成；其余房间由对应的 `_collision.csv` 生成
- 当前雾港敌人：`drowned`、`keeper`、`bishop` 使用 40×56、PPU 24、脚底 Pivot `(0.5,0.07)`；CA-01 使用独立的高精度 PPU 48 规格
- 房间 JSON 中的 `native` 字段为 `null`，因为可编辑 `.ase` 源文件不在本仓库；入口组合图与 JSON，以及其余房间的分层 PNG、CSV 和 JSON 是当前 Unity 导入输入
- 可玩场景：`Assets/_Project/Scenes/DrownedPortL01_25D/Playable.unity`

精度迁移目标（ADR-0016）：地图视觉资源统一 PPU 48。其余七房的高精度层按房间 `canvasPx` 的 3 倍宽高出图；入口图目标为 1648×1056 / PPU 48，入口碰撞和门位继续使用 JSON 的 1280×820 逻辑坐标。当前仓库 PNG 与 `.meta` 尚未完成替换，仍按上面的 PPU 16 运行；美术提示词见 `gdd/design/art/概念图与视觉锚点.md` §0.7。不要只改 `.meta`，否则房间会缩小。

地图构建和试玩入口：

- `Whisper > Levels > Build Drowned Port Previews`
- `Whisper > Levels > Build Entrance Room`
- `Whisper > Levels > Build Playable Drowned Port`

最新入口房和战斗房画面见 [`docs/evidence/drowned-port-playable/`](../../../../../docs/evidence/drowned-port-playable/)。
