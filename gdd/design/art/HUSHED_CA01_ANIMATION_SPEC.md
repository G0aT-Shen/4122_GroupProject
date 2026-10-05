# CA-01 缄默者高精度动画交付规范

> 2026-09-27｜用户已确认：主角采用高精度，**不制作 32×32 版**。本规范替代主角 CA-01 的旧尺寸、帧数和全局 PPU 约束；敌人、场景、UI 规格不随之自动变化。

## 视觉与来源

2026-10-05 用户确认改用**黄铜机械潮钩杖**。当前运行时三段为横扫 / 回钩 / 展钩重砸，Q 增加蓄力。已通过 LibreSprite MCP 依据原画对应剪影重抠，恢复帽檐和衣料透明孔；保留原始高精度三视透明源图，游戏尺寸、PPU、脚底锚点保持不变。当前30 clips / 339帧八图层时间轴为 `source/chr_hushed_ca01/ca01_tidehook_{f,b,s}.ase`，武器原稿、提示词与六个状态方向图另存。见[武器规格](WEAPON_TIDEHOOK_SPEC.md)与[完整流程](../gdd/09_潮钩杖战斗流程.md)。下方2026-10-03撬棍及2026-09-27手杖说明为历史源包。

2026-10-03 用户指定主角使用撬棍。当前运行时保留原 CA-01 外观，使用三方向 30 clips / 339 帧的撬棍动作覆盖；原分层 ASE、部件 PNG 及下述 192 帧源包保留。免费 CC0 Hormelz 动作仅作为运动测量参考，武器持握及挥击 / 反挥 / 重砸按撬棍重新制作。画布、脚底锚点、PPU 和原状态名不变，详见[当前适配记录](../../../docs/development/免费角色与赐福特效.md)。下面的手杖和原帧数描述记录 2026-09-27 源包，不代表当前运行时武器。

- 造型以 `concepts/pixel_art_character_sprite_she_2026-09-26T12-28-54.png` 为基准：破宽檐帽、青灰高领/围巾、分段黄铜左臂、破损长衣、手杖、黄铜靴尖。
- 本次使用参考图的三方向像素整理、背景剥离、统一色表、手工部件遮罩、隐藏衣料补画和分部件关键姿势装配。并非从零逐帧重绘；不是旧 32×32 素材放大。原参考图保留不动。
- 实画正面 `f`、背面 `b`、右侧 `s`。左侧复用右侧水平翻转，因此机械臂/手杖的左右关系也镜像，属于本期明确的成本取舍。
- 图层包含底层补画、远靴、近靴、衣摆、躯干、头帽、持杖手臂、黄铜手臂；每帧可在 LibreSprite 中逐像素修订。
- 无外部角色或动作素材。本包不依赖第三方付费资产；参考图的权利来源沿用项目原始记录。

## 固定技术规格

| 项目 | 本版规格 |
|---|---|
| 造型细节基准 | 96×128 像素；站姿本体高约 116 px |
| 统一动作画布 | **256×160**，仅扩展透明边界，不放大人物；为长手杖挥击与横向倒地预留空间 |
| 脚底锚点 | 左上坐标 **(128,132)**；Unity 左下坐标 **(128,28)**；归一化 **(0.5,0.175)** |
| PPU | **48**；不再使用主角旧 PPU 16 或试作拼件 PPU 288 |
| 格式 | PNG RGBA，二值透明；LibreSprite `.ase` 分层时间轴；GIF 为有底色预览 |
| 导入 | Point、无压缩、无 Mip、Clamp、Full Rect、Multiple；Max Size 2048；NPOT 不缩放 |
| 色板 | 参考提取的 40 色及 2 个隐藏衣料色；无抖色、辉光、半透明抗锯齿 |
| 图集 | 每方向 2048×1600，8 列×10 行，空白格不导入；共 3 张 |
| 动画 | 10 动作×3 方向＝30 clips，共 192 帧 |
| 地面运动 | 动画原地播放；移动、冲刺距离、无敌帧、伤害判定由玩法代码负责 |

## 动作表

| 动作 / 标识 | 每方向帧数 | fps | 游戏内循环 |
|---|---:|---:|---|
| 待机 `idle` | 1 | 8 | 静帧 |
| 行走 `walk` | 8 | 12 | 是 |
| 跑步 `run` | 8 | 12 | 是 |
| 挥击 `attack` | 8 | 16 | 否 |
| 反挥 `attack2` | 8 | 16 | 否 |
| 重击 `attack3` | 8 | 14 | 否 |
| 冲刺 `dash` | 6 | 20 | 否 |
| 受击 `hit` | 3 | 12 | 否 |
| 死亡 `death` | 8 | 8 | 否，保持最后一帧 |
| 交互 `interact` | 6 | 10 | 否 |

GIF 为便于审阅会循环并停留末帧；不据 GIF 循环次数决定 Unity 动画。静止待机禁止加入无限呼吸、闪光和衣摆摆动。

## Unity 接入

- 资源目录：`Assets/_Project/Art/Sprites/chr_hushed_ca01/`。
- 直接拖入 `ca01_character.prefab` 可播放 Animator；控制器参数为 `Facing`（0前/1后/2侧）、`Speed`、`Dead`，以及 `Attack/Attack2/Attack3/Dash/Hit/Death/Interact` Trigger。
- `CA01CharacterVisual` 提供 `SetLocomotion`、`PlayAttack`、`PlayDash`、`PlayHit`、`PlayDeath`、`PlayInteract`。作为现有 Player 的子对象时自动监听移动朝向、刚体速度、攻击和生命事件。
- 菜单 `Whisper > CA01 > Attach Visual To Selected Player` 给所选 Player 挂载本素材并清理占位显示；支持 Undo，不修改伤害或碰撞逻辑。
- 战斗房已实现 Space 冲刺位移、短暂无敌、碰墙停止与冷却；三段普攻和 Q 主动重击驱动当前动画。参数与操作见 ../gdd/08_战斗操作与手感实现.md。
- 当前可玩切片 `DrownedPortL01_25D/Playable.unity` 已接入当前角色；`Week2CombatRoom.unity` 保留为独立战斗回归场景。相机使用 PPU 48、960×540 参考分辨率，以保持原视野并保留角色细节。
- 预览场景：`Assets/_Project/Scenes/CA01AnimationPreview.unity`。WASD 切方向/行走，Shift 跑步，J/K/L 三段攻击，Space 冲刺，H 受击，X 死亡，E 交互，R 复位。
- 本期采用 SpriteRenderer 逐帧动画，不需要 2D 骨骼/PSB 导入器。工程的 Unity Pipeline 仅用于编辑器验证，运行时不依赖该工具。

## 修改与重建

当前潮钩杖：编辑 `ca01_tidehook_{f,b,s}.ase`，运行 `tools/export_tidehook_from_ase.py` 导出当前运行图集，再执行 `Whisper > Art > Import Tide Hook Character Motion`。`--verify-only` 可验证原生回导不覆盖图集。下面步骤对应旧手杖192帧包。

1. 直接修改 `source/chr_hushed_ca01/chr_hushed_f.ase`、`chr_hushed_b.ase`、`chr_hushed_s.ase`。标签与帧顺序保持不变。
2. 用 `tools/export_ca01_from_ase.py` 从编辑后的 ASE 导出图集、单帧与 GIF，防止源文件与 Unity PNG 不一致。
3. Unity 执行 `Whisper > CA01 > Rebuild Animation Assets` 重切片、重建 clips/controller/prefab。
4. `tools/build_ca01_libresprite.py` 是**从原参考重新生成**的脚本，会覆盖本包源文件；做过手工修图后不要用它代替导出工具。

CA-01 仅保留当前 `chr_hushed_ca01` 高精度方案；旧试作素材、生成工具与交付规范已移除。跨项目交付需要同时包含纹理、`.meta`、Clips、Controller、Prefab 和上述脚本；不要只复制 GIF。
