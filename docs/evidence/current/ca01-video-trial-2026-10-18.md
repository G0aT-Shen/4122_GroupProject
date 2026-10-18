# CA-01 视频动作接入（2026-10-18）

> 当前状态：用户已确认采用现版动作，当前视频动作是唯一播放路径；旧版资源与比较/回退入口已删除。最终资源清理与回归见[旧版视觉清理](legacy-visual-cleanup-2026-10-18.md)。

> 开发记录署名：Shen Hanyang

日期：2026-10-18。工程：`E:\4122Game\4122_GroupProject`。

## 目的与范围

把用户提供的 `ca01_output.zip` 主角视频处理为游戏动作，结合 Hades 1 报告的短起手、分阶段重定时和轻重节奏。制作时先进行新旧对比，用户认可后将当前动作确定为唯一播放路径；已有战斗参数继续生效。

本次保留横扫→回钩→重砸的玩法，前摇为 85/100/160ms，第一、二段接段为 225/245ms，冲刺取消为 45/55/110ms。冲刺仍为双储备、0.21 秒位移、2.8 单位距离、0.24 秒保护、逐次 0.74 秒回复。视频原片的播放速度、武器外观长度和地面痕迹不参与伤害或碰撞判定。

视频关键姿势须随战斗阶段重定时，接触帧与伤害窗口对齐；蓄力持姿由状态保持。Hades 报告中的动画播放帧数不能视为伤害有效帧，也不能把世界减速数值直接当作本项目的局部顿帧参数。

## 当前安装与重建

1. Unity 打开 `Assets/_Project/Scenes/DrownedPortL01_25D/Playable.unity` 并运行，即使用当前 36 段 / 387 帧动作，无需开启试装开关。
2. 修改 `Assets/_Project/Resources/CA01VideoTrial` 图集或清单后，执行 `Whisper > CA01 > Import Current Frames`，再执行 `Validate Current Frames` 检查切片、PPU、Pivot 和数量。
3. 需要同步共享 AnimationClip、Controller 与角色 Prefab 时，执行 `Whisper > CA01 > Rebuild Animation Assets`；独立预览使用 `Whisper > CA01 > Open Animation Preview`。
4. 从原视频重新抽帧时，先准备本地 `tmp/ca01-video-review/batch_input` 的源片及脚本所需 Python 依赖，再运行 `python tools/prepare_ca01_video_trial.py`，随后执行以上 Unity 导入与重建。每帧来源时间与素材局限保存在 `Resources/CA01VideoTrial/manifest.json`。

早期比较与回退只用于决定是否采用；相关旧操作通过 Git 历史追溯。

## 源视频限制与后续检查

2026-10-15 的逐片审核为 9 段 A、14 段 B、7 段 C，A 仅表示可进入后处理试装。30 段原片均为灰底压缩视频，不能等同已验收的透明精灵序列。

- 横扫三方向出现长弯刃、巨大拖尾或突刺读法；回钩三方向存在夹爪变形、杖杆伸缩，动作可能偏向侧面。
- 背面重砸与 Q 释放落点偏向人物脚后或右下，不能只因人物背对镜头就视为向上攻击。背面 Q 的持姿可作参考，释放段需单独检查。
- 侧面跑步钩头应保持折叠；受击、交互存在握点漂移；侧面死亡夹带额外阴影。
- 原片含大量待机与持姿；走跑需选完整左右步周期，闪避只保留一轮蹬地、掠行、落地。死亡末帧保持，不逐帧按最低像素贴底。

后续修订动作继续检查武器刚性、三方向出招、握点与遮挡、缩放、脚底稳定和透明边缘；用户采用当前版本后，这些源片局限仍作为修订依据保留。

## 制作阶段验证与当前证据

Unity 6000.6.2f1 实际运行 `DrownedPortL01_25D/Playable.unity`，资源检查通过 36 段 / 387 帧；Point 过滤、无压缩、无 mipmap、PPU48、固定 256×160 / Pivot(0.5,0.175) 均经 Unity 切片读回验证。处理工具另验证了每帧非空、二值透明及未碰画布边界。蓄力和释放各有独立动画，不再挤在同一重砸片段。

首次视频动作接入时，`Whisper.Tests.PlayMode.CombatPlayModeTests` 24/24 项通过，覆盖蓄力持姿、独立释放、接触帧停顿与既有战斗回归；当时也检查了比较功能和输入隔离。这是清理旧路径之前的历史测试范围；采用后仅当前播放路径的完整验证见[最终清理记录](legacy-visual-cleanup-2026-10-18.md)。

视频接入阶段的战斗配置与接入前 SHA256 相同，动作视觉重定时不改变伤害、控制和碰撞。

实机关卡录制覆盖走跑、正/背/侧姿态、三段连击、冲刺攻击、Q 持姿与释放、交互、受击、死亡末帧。左右画面使用相同角色状态、战斗时序和场景；为便于观察，仅录制相机放大，场景相机与角色逻辑未修改。保留 MP4 作为当时的选择与动作检查依据，重复 GIF 已清理。

- [实机新旧对比 MP4](ca01-video-trial-2026-10-18/gameplay-comparison.mp4)
- [全部动作三向预览](ca01-video-trial-2026-10-18/all-directions.gif)
- [关键姿势总览](ca01-video-trial-2026-10-18/action-overview.png)
- [逐帧透明与边界检查](ca01-video-trial-2026-10-18/qa.json)

生成工具：`tools/prepare_ca01_video_trial.py`；导入入口：`Whisper.Editor.CA01VideoTrialBuilder.Build()`；每帧原视频时间点和局限随 `Resources/CA01VideoTrial/manifest.json` 保存。个别高举武器动作整段固定缩小约 1–3%，用于给顶部留白，不逐帧改变尺度。背面出招方向、短 J 杖和部分握点形变仍属于源片限制。
