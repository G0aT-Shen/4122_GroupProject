# 长刀光、应声者弹体与打击层次

> 开发记录署名：Shen Hanyang

- `runtime-long-sword.png`：正式 Playable 场景真实普通攻击，接触帧 6，512×352 刀光 Pivot=(256,124)，包含真实 UI 和遮挡。
- `runtime-echo-wave.png`：调用应声者原释放路径，声波实际飞行约 .17 秒后的正式场景截图。
- `runtime-detail.png`：上述两张实机截图的最近邻放大裁切。
- `long-sword-motion.gif`：角色和刀光源帧的合成动作预览；用于看弧尾衔接，属于素材预览，不是实机录像。
- `sword-contact-sheet.png`：四组代表动作的接触帧合成。
- `projectile-impact-comparison.png`：本轮前后术弹、声波及命中效果同尺度对比。
- `art-regressions.json`：35 个 CA01 与 12 个 M2 可见刀光帧边缘、长尾、非接触帧无残留检查，弹体逐帧亮核与原版冲刺字节核对。
- `registration-verification.json`：Boss 角色遮罩／前摇与潮汐范围检查。
- `combat-regressions.json`：按每项最新实际结果合并，103 项 PlayMode 通过。
- `combat-first-pass.json`：保留初跑的 57 通过／4 失败；`remaining-regressions.json` 为重载域后的斜向＋Boss 三阶段＋赐福组 47 通过，`mother-retest.json` 为母体产卵单项通过。复跑没有修改产品代码或放宽断言；偶发失败根因尚未定位。
- `asset-regressions.json`：3 项 EditMode 资产检查通过。

实机检查未进行完整通关或音效试听。具体实现、独立复核范围与取舍见 [追加记录](../../development/pixelfx-polish-2026-12-01.md)。
