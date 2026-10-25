# 实体幻视与无伤害攻击

2026-10-22，Unity 6000.6.2f1。开发记录署名：Shen Hanyang。

用户最新验收标准：幻视不透明，具备移动和攻击动作，攻击不造成伤害。此条覆盖此前的静止、透明幻影规则。

两种已有八向素材使用项目已安装的 Unity 官方 `com.unity.2d.animation` 16.0.1，接入 `SpriteSkin` CPU 蒙皮。每个视角使用 24 根骨骼，常规网格 1,421 顶点，异形 E/W 局部加密为 4,161 顶点，局部驱动头、肩肘腕、腿、衣摆、触须和第二对手臂；原 PNG 和共享 Sprite 不改写。无需安装额外插件，未建立 Remotion 项目。

行为为导航追近、锁定方向蓄力、前冲挥击、收招，单次显现 13 秒。25–49 San 同时最多一只，1–24 最多两只；降低画面影响时仍不透明。无碰撞、刚体、生命或真实敌人组件，不调用伤害、San、击退、波次与奖励链路。菜单、视觉关闭、切房、崩溃等状态立即停止 Actor 和 SpriteSkin。

## 验证方法

自动回归包含隔墙绕路、锁向、长帧不穿墙、复用／隐藏清理、16 个独立视角的蒙皮、原 Sprite 不变、真实变形顶点变化，以及正常 Host.Update 完成攻击后生命／San／敌人数／金币不变。零伤害检查先移除主角无敌并禁用真实敌人的移动与接触伤害，避免其他敌人或无敌遮蔽结果。

Unity GameView 原帧录制使用隔离档案、固定主角站位、禁用真实敌人与 Boss 行为；幻视由生产 Host 自动生成并正常更新。第 8 帧将主角移入出招距离以缩短观察等待。录制未启用无敌；HUD 和关卡保留。GIF 仅裁剪放大原帧，不补画动画。`*-samples.tsv` 保存每帧实际游戏时间、状态、次数、位置、透明度与生命／San，`*-result.txt` 保存前后数值。

八向 Gallery 使用 Unity 实际蒙皮渲染，但位置、相机及姿势由脚本控制，用于检查接缝和关节；不将该画面视为正常游玩流程。自动测试、调试定位及局部运行检查不等于完整人工通关或最终主观动作验收；本轮未试听或新打包。

## 当前验证产物

最终普通房与 Boss 房各取 56 个实际 GameView 帧，约 4.68 秒，均覆盖追近／蓄力／挥击／收招及两次出招。无敌为 false，两段均为 HP 20→20、San 49→49、金币 0→0，普通房真实敌人数 3→3、Boss 房 1→1；每个样本均 alpha=1 且 SpriteSkin 具有当前变形顶点。原始数值及源码 SHA-256 见[采样核对](runtime-evidence-validation.json)。San24 的[两只并存画面](san24-two-opaque.png)及[状态](san24-two-result.txt)显示两种素材同时追近、alpha 均为 1。

- [普通房幽灵动态预览](drowned-ghost-runtime.gif)、[四阶段联系表](drowned-ghost-action-contact.png)、[逐帧状态](ghost-samples.tsv)、[前后数值](ghost-result.txt)。
- [Boss 房异形动态预览](witness-runtime.gif)、[四阶段联系表](witness-action-contact.png)、[逐帧状态](witness-samples.tsv)、[前后数值](witness-result.txt)。
- [正／斜／侧面蒙皮检查](rig-front-diagonal-contact.png)、[最终 Gallery 状态](gallery-result.txt)。完整八向三姿势原始截图保存在 `frames/`，均经放大图检查和独立复核。
- 最终全量 [EditMode 227/227](editmode-final.json)、[PlayMode 174/174](playmode-final.json)，均 0 失败／跳过／未定，包含本轮全部动画、追逐、零伤害、无敌排除、菜单／Low／Off、San 崩溃和导航回归。早期专项及修复前结果仅作为过程记录，不累计、不代替最终结果。

独立复核检查了导航、无伤害隔离、隐藏／销毁、材质、NativeArray 释放和克隆 Sprite 缓存；发现的新波次动态敌人缓存风险已修复。放大 GameView 曾发现长爪被腿权重覆盖、手臂扇状拉伸和异形窄脚步态失真，因此补充腕骨末端真实顶点检查、侧向爪部完整权重及加密网格，并收小多关节动作幅度。平移追逐和实际前冲保留，单层原画采用轻幅关节动作，避免强行大幅摆动造成裂口。修前侧向画面单独保存在 `witness-side-before-refinement.png`；最终复拍以 `frames/` 最新文件为准。

收尾已退出 PlayMode，活动场景为未改脏的 Playable；默认剧情与开始菜单配置、键鼠、正常时间、Free Aspect 和非后台运行均已恢复，隔离档案不再覆盖默认档案路径。[恢复记录](editor-restored.json)。
