# CA01 八向攻击素材导入

> 开发记录署名：Shen Hanyang

本说明对应八向攻击导入器及可选运行时素材库。当前补丁没有提供新动画素材，也没有放置会被误识别为成品的资源清单；不代表素材制作或实机验收完成。

## 素材目录与命名

完整素材交付后，在 `Assets/_Project/Resources/CA01EightDirection/` 内放置 `manifest.json` 和 24 张独立 PNG spritesheet。动作名为 `attack`、`attack2`、`attack3`，每种动作必须具有 `e`、`ne`、`n`、`nw`、`w`、`sw`、`s`、`se` 八个独立方向。例：`attack_ne.png` 对应清单的 `name: "attack_ne"`、`resource: "CA01EightDirection/attack_ne"`；资源字段没有扩展名和额外子目录。

主角单帧为 256×160 像素，PPU 48。脚底锚点的左上坐标为 `(128,132)`，Unity 自定义 Pivot 为 `(0.5,0.175)`。每张 sheet 自左向右、自上向下排列；`columns` 声明每行列数，行数严格等于 `ceil(count / columns)`，末行未使用的网格必须全透明。源图尺寸不得超过 4096×4096；导入器拒绝缩放适配。

源文件必须是 8-bit RGBA PNG，alpha 仅为 0 或 255。每一帧同时具有可见像素和真正的透明像素；纯灰工作背景、RGB 文件、整帧透明或不透明背景均不算有效成品。独立斜向和机械左臂归属需要美术审查，导入器无法用像素几何检查替代这项验收。

## manifest v1 协议

顶层字段：`version: 1`、`frameWidth: 256`、`frameHeight: 160`、`pixelsPerUnit: 48`、`clips`（恰好 24 条，所有动作和方向完整且唯一）。每条必须提供：

| 字段 | 含义与约束 |
| --- | --- |
| `name` / `resource` | 精确匹配上面的动作与方向；路径必须为 `CA01EightDirection/{name}` |
| `width` / `height` | 单帧尺寸，固定 256 / 160 |
| `columns` / `count` | 实际 sheet 列数、有效帧数；至少 4 帧；完整 sheet 不超过 4096×4096 |
| `fps` | 正的有限帧率，用于描述素材；不能代替游戏判定时长 |
| `pivotX` / `pivotY` | 固定 0.5 / 0.175 |
| `contactFrame` | 从 0 开始的接触帧，必须大于 0 |
| `followThroughFrame` | 接触后的跟随帧，大于接触帧且小于最后一帧；最后保留收势帧 |
| `tipX` / `tipY` | 各有 `count` 个有限数值，记录每帧武器尖端的左上像素坐标；范围为帧内 X `[0,256)`、Y `[0,160)` |

同一个动作的八个方向必须具有一致的 `count`、`fps`、`contactFrame` 和 `followThroughFrame`，以保持相同节奏。武器尖端轨迹必须来自实际每帧，不能用统一假轨迹代替；角色根节点固定，世界位移由玩法处理。

## 导入与检查

在 Unity 6000.6.2f1、非 Play Mode 状态，执行 `Whisper > CA01 > Import Eight Direction Attacks`。导入器先检查完整清单和所有原始 PNG，再设置 Multiple Sprite 切片、PPU、Pivot、Point、Clamp、Full Rect、无压缩、无 Mipmap、无 NPOT 缩放、RGBA32 和源 alpha，并清除平台覆盖，防止其他目标平台重新压缩或缩小纹理。执行 `Whisper > CA01 > Validate Eight Direction Attacks` 可独立重查原文件和实际导入结果。

运行时会再次校验整套素材及其像素，全部 24 段通过后才启用素材库；缺失或无效时保留现有视觉路径。为支持运行时的二值 alpha 和空帧检查，纹理保留 `Read/Write` CPU 副本，会增加内存占用；当前不能直接关闭可读性来节省内存，否则素材校验会拒绝启用。

导入成功只证明资源协议和切片有效。仍需在 Play Mode 验证八向轮廓、机械左臂、握持、脚底、进入／退出／受击衔接、暂停与命中停顿，以及三段攻击的真实有效帧。不得用缺少上述验证的导入日志声明任务已经完成。
