# 旧版动作与特效清理（2026-10-18）

> 开发记录署名：Shen Hanyang

用户确认现版动作和特效效果后，移除旧版运行资源、播放分支与比较入口，当前版本成为唯一播放路径。Unity 版本为 6000.6.2f1。

- 主角使用 `Resources/CA01VideoTrial` 的 36 clips / 387 帧；共享 Clips、Controller 和 Prefab 改为引用当前图集，并保留 GUID。
- 武器拖尾仅保留当前动作对应的 12 clips / 144 帧及端点数据，删除旧动作拖尾和测量数据。
- 特效使用 `Resources/PixelVfxTrial` 的 55 clips / 385 帧；赐福映射移至同目录，点燃、护盾、吸血与其他赐福统一使用当前像素图。
- 删除 `FreeVisuals` 旧动作/特效、原主角三张图集、旧战斗特效图与庭院中的重复旧战斗特效，资源和 `.meta` 成对清理。
- 删除 F9/F10 比较、展示按钮、持久偏好开关、旧恢复脚本及专用生成器。历史偏好值不再影响当前播放。
- 保留环境、敌人、音频、原始视频和源稿资料；通用 ASE 写入工具仍供当前环境制作使用，已停止输出旧角色运行资源。

试装期间的新旧对比与制作过程继续见[动作接入](ca01-video-trial-2026-10-18.md)、[像素特效接入](pixel-vfx-trial-2026-10-18.md)和[武器轨迹修正](weapon-trace-fix-2026-10-18.md)，这些记录中的回退步骤属于当时的历史过程。

## 验证

- [资源审计](legacy-visual-cleanup-2026-10-18/asset-audit.json)：117 个旧视觉资源已删除；移除 GUID 零残留引用，文件 / 目录 `.meta` 零缺失、零孤立。最终 73 个动作与轨迹资源通过 Unity 资源接口逐项移除，147 个显式待删文件全部消失。
- [Unity 导入与编译](legacy-visual-cleanup-2026-10-18/unity-validation.json)：现版动作、拖尾、特效验证通过，原 Controller、Prefab 和 30 个既有 Clip 的 GUID 均保持；脚本重载完成，无编译错误。
- [EditMode](legacy-visual-cleanup-2026-10-18/editmode-results.json)：106/106 通过，零失败 / 跳过，覆盖当前像素资源、18 项赐福映射和既有规则。
- [PlayMode](legacy-visual-cleanup-2026-10-18/playmode-results.json)：61/61 通过，零失败 / 跳过，耗时 34.16 秒；覆盖当前动作蓄力与接触顿帧、武器轨迹对齐与取消、技能落点、像素特效及赐福战斗表现。摘要已逐项核对[原始测试结果](legacy-visual-cleanup-2026-10-18/playmode-results.xml)的 61 个测试用例，全部为 Passed。
- 测试使用当前工程的隔离副本，保留原编辑器的试玩现场。[159 个运行脚本及当前视觉文件哈希比对](legacy-visual-cleanup-2026-10-18/isolation-source-check.json)全部一致。
- [源码和文档检查](legacy-visual-cleanup-2026-10-18/source-audit.json)：当前制作脚本语法通过。本轮范围内 `git diff --check` 通过；整个工作区目录检查仍受本轮开始前的 `docs/archive/original-planning` 删除及未跟踪 `tmp` 材料影响，没有将其计作本次通过项。
