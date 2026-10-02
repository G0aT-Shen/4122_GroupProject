# 雾港低语 · 潮蚀教区

> 开发记录署名：Shen Hanyang

这是项目当前的 2.5D 房间地图资源。地图由入口、战斗、赐福、精英、休整、商店、宝箱和 Boss 八个房间组成。入口“潮蚀庭院”使用 1280×820 单张组合图 `rooms/entrance_harbor.png`，以房间 JSON 中的多边形定义墙沿、21 处实体底座和前后门触发范围；其余七房仍使用分层贴图及逻辑碰撞 CSV。

入口图直接截取原图 `(0,15)-(1280,835)`，不加模糊背景、暗边或横向拉伸。JSON 使用这张裁切图的像素坐标；世界坐标为 `(x-640,410-y) × 0.4292683 / 16`。相机按实际 Sprite Bounds 覆盖窗口，宽高比变化时裁切上下或左右，并在贴图边界内跟随角色。碰撞对照图见 `docs/evidence/screenshots/entrance-collision-overlay.png`（仓库根目录）。Unity Game View 试玩使用 Free Aspect 和 Fit/1×，避免固定 QHD 预览产生编辑器留边。

2026-10-03 补上庭院视觉层：`Assets/_Project/Resources/Courtyard/` 包含由原图生成的锐化底图、7 个独立墙体 / 高道具遮挡切片、灯焰、水波、静态光池、互动标记及加粗战斗特效。`CourtyardPresentation` 在可玩场景按原 JSON 坐标创建这些层；人物受遮挡时切片降至 42% 透明度。其余七房 PNG 仍属于 `ENV-PROTOTYPE`。本次增强没有增加原图分辨率或补画新材质细节，不代表正式高精度环境交付完成。

庭院 E 交互：中央祭印、货箱、灯芯、港口入口与后门。首次赐福自动显示；取消后走近中央祭印重新打开。调查货箱提供叙事，调灯芯稳定局部暖光，后门提示随领取赐福的状态变化。水波缓慢轮换，灯焰只改变轮廓，未开启 Bloom 或周期性亮度闪烁。

重建增强资源：安装了 Pillow 的 Python 运行 `python tools/polish_courtyard_art.py`，再执行 `Whisper > Levels > Import Courtyard Polish`。源文件 `entrance_harbor.png` 保留不覆盖，裁切和碰撞使用同一原图坐标。Game View 的宽高比模式关闭 Low Resolution Aspect Ratios；桌面 DPI 下预览倍率下限 1.25 不等于资源被额外放大生成细节。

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
