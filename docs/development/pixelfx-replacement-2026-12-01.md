# PixelFX 特效替换与当前制作标准

> 开发记录署名：Shen Hanyang

署名：Shen Hanyang。日期：2026-12-01。

用户目标是用 PixelFX 替换已有特效；最新明确例外是**冲刺保留原版**。保留 CA01DashTrail 角色残影及 DashEcho shader、`dash_0..7` 和原冲刺尘土。冲刺尘土独立为 `dash_dust`；重击等用途的 `dust` 使用 PixelFX。正式冲刺资源保留在 `Assets/_Project/Resources/PixelVfxTrial`；提交清理已移除重复的 `dash_original` 备份。

PixelFX 固定为 patch-gg/pixelfx 的 `5294518ce7c72e48b6100a744596e0acf57f2826`，源码放在 `Vendor/PixelFX`。已用 Git blob 哈希逐一核对 303 个上游文件，全部匹配；版本证明在 `Vendor/PixelFX/UPSTREAM.json`。MIT 许可及 NOTICE 同时放入 `Assets/StreamingAssets/ThirdPartyNotices/PixelFX.txt`，随构建分发。

## 替换范围

- 通用斩击、命中、受伤、蓄力落点、尘土，三神赐福的取得、触发、燃烧、护盾、吸血和状态标志。
- CA01 的 12 段逐帧武器轨迹，以及 M2 四个斜向蓄力释放的轨迹。保留原来的握点、武器尖端、可见帧、脚点和镜像；后续长刀光增加对称透明画布边距及等量 Pivot 位移，保持源像素世界位置；不引入独立计时器。
- 义肢旋转攻击与前向撕裂。旋转攻击在生效帧显示完整圆周；撕裂保留前向扇形范围，使用 PixelFX 刀痕及圆周轮廓。
- 敌人术弹与声波，Boss 的触手、潮汐、钟声、落点预警、落地冲击，以及运行时范围线的 PixelFX 纹理。
- 房间和局部雾、显形提醒、奖励粒子、San 周边遮罩。角色立绘、神明图标、幻视实体及 UI 文本继续使用对应的角色/UI 资源。
- Boss 动画图片中烘入的刀弧、爪痕和凝视。登记 228 份原始输入，135 帧实际改制；无特效的前摇等帧恢复原图。刀弧/爪痕仅替换经筛选的亮能量连通组件，保留原 alpha 和暗边注册遮罩，**属于按原遮罩改制，并非全新重画动作**；凝视按现行判定的三组射线注册 PixelFX 光束。输入原帧放在 `gdd/design/art/source/pixelfx_registration`，重复生成不读取已经处理过的输出。

## 导出与导入

在项目根目录执行：

```powershell
node tools/render_pixelfx_sources.mjs
py -3.12 tools/prepare_pixelfx_embedded.py
py -3.12 tools/check_pixelfx_registration.py
```

上述命令用于登记源帧的嵌入特效改制；通用特效使用已提交的正式资源，不再提供旧的小样烘焙入口。`prepare_pixelfx.py` 仅保留现行制作工具所需的共享函数。Node 18+ 无需 npm 安装；Python 需要 Pillow、numpy、OpenCV。生成完成后在 Unity 执行菜单 `Whisper/Art/Import Pixel Effects` 与 `Whisper/CA01/Weapon Trails/Import Frame Traces`。M2 与 Boss 的逐帧目录由各自已有导入器处理。

通用资源沿用 `PixelVfxLibrary`、既有事件和 `Resources` 路径，48 PPU、Point、无压缩、无 mipmap、FullRect。Boss 逐帧资源沿用 96 PPU 和原脚点。PixelFX 的 light buffer 烘入 RGBA，所以允许透明辉光；不再要求所有源像素只有 0/255 两种 alpha。

导出时保留上游 actor 的坐标信息，但清空其 mask 与 pixels，避免治疗、诅咒和吸血等效果把上游灰色示意人烘入游戏。潮汐水床以 204×44 源像素注册 3×0.65 的减速矩形，水花不向外夸大判定；触手预警与圆形命中范围配准。

统一使用灰青、暖黄铜、暗红紫的有限色阶。刀光先对准真实武器接触帧，预警先符合伤害范围；不能用漂移的大斩击、竖直光柱或全屏泛光代替这些要求。保留命中冻结、伤害、冷却、墙体阻挡、San 阈值和已认可的冲刺表现。

## 复核入口

追加的长轨迹刀光、弹体可读性与打击层次强化见 [12 月 1 日追加记录](pixelfx-polish-2026-12-01.md)，该轮使用独立证据目录，不把下列初次替换的测试数量当成追加改动的验证结果。

测试记录在 `docs/evidence/pixelfx-2026-12-01`。`combat-regressions.json` 合并初次回归与修复后的定向复测，每项测试以最后一次结果为准；两份原始结果同时保留。提交清理仅保留测试记录，已移除测试代码、回归菜单与截图。历史测试结果不能替代用户对最终观感的判断。

本轮最终为 **99 项 PlayMode 战斗回归、3 项 EditMode 资产检查通过**。独立复核发现的角色遮罩误判和潮汐范围问题均已修复，再由独立复核确认；修复后定向复跑的 39 项也全部通过。另有 28 个上游模块检查通过、456 个生成输出重复构建字节一致、188 个非凝视登记源帧 alpha 一致、49 个登记前摇帧与输入字节一致。原版冲刺脚本、八方向 PNG 及原尘土均与替换前字节一致。

已在正式 Playable 场景检查普通战斗攻击关键帧与 Boss 凝视关键帧、UI 和遮挡，并保留截图；预览关闭了叙事存档写入，退出后恢复编辑器播放设置、音量和全局叙事选项。没有进行完整通关或对所有效果逐一人工试玩。最终审美与手感以用户试玩反馈继续校准。

若当前 Unity Test Runner 连续运行后返回 0 项，不能算通过；先重载脚本域，再重新运行目标组。本轮记录只采纳实际执行的非零结果。
