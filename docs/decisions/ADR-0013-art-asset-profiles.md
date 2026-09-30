# ADR-0013：按资产类别执行像素规格

> 开发记录署名：Shen Hanyang

- 状态：已采纳
- 日期：2026-09-29
- 决策负责人：项目主理/制作人、角色像素美术、场景/UI 美术
- 替代：ADR-0002（像素资源统一采用 PPU 16）
- 来源：当前 Unity 导入设置、`Assets/_Project/Art/Sprites/drowned_port/manifest.json`、Art Bible v1.5

## 背景

当前工程已经不再是“所有像素资源同一尺寸、同一 PPU”的状态。实际可玩的 CA-01 与雾港敌人使用不同的画布密度；环境房间仍以 16×16 逻辑瓦片为基准。继续沿用全局 PPU 16 会把已接入资源错误地标成废案，也会误导后续美术交付。

## 决策

像素规格按资产类别登记，具体资源以 Art Bible、manifest 和 Unity Importer 三者核对结果为准。

| 资产类别 | 画布 / 基准 | PPU | Pivot / 备注 |
| --- | --- | --- | --- |
| 房间与环境 | 16×16 源瓦片；2:1 dimetric 房间图 | 16 | 地面、建筑、道具、前景按分层导入 |
| 当前及规划中的普通敌人 | 40×56 默认画布 | 24 | 脚底 Pivot `(0.5,0.07)`；当前 `drowned`、`keeper`、`bishop` 已按此导入 |
| CA-01 缄默者 | 96×128 造型基准；256×160 动作画布 | 48 | Pivot `(0.5,0.175)`；3 个实画方向，左侧镜像 |
| 正式 Boss | 跨格资产，按最终档案登记 | 以资产档案为准 | 当前切片中的 `bishop` 仍使用 40×56 敌人规格；正式三阶段 Boss 尚未完成 |
| UI / 道具 / 特效 | 以具体资产清单登记 | 以显示用途为准 | 不得套用角色或环境的默认 PPU |

共同导入要求为 Point、关闭 Mip Maps、Wrap Clamp、Max Size 至少 2048、像素资源无压缩。Pixel Perfect Camera 保持环境逻辑网格基准 PPU 16；混用 PPU 24/48 时，必须检查世界尺寸、脚底锚点和碰撞体，不按透明画布放大碰撞。

## 后果与验收

- 现行 Art Bible、当前基线、房间 manifest、敌人 manifest 和 Unity `.meta` 必须使用同一分类表。
- 新角色、敌人、Boss、环境或 UI 资源进入工程前，必须在对应 manifest 或交付说明中登记画布、PPU、Pivot 和导入设置。
- “全局统一 PPU 16”只能作为历史记录出现，不能再作为当前计划、验收或美术生成提示词。
- 复核时检查实际 `.meta`：Filter=Point、Mip Maps=off、Compression=None、Wrap=Clamp，并通过运行截图确认像素颗粒和脚底落点。
