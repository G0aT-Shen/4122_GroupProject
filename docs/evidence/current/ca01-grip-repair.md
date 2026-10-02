# CA-01 侧面撬棍握持修复

> 开发记录署名：Shen Hanyang

日期：2026-10-03；Unity 6000.6.2f1；场景 `Assets/_Project/Scenes/DrownedPortL01_25D/Playable.unity`。

用户指出侧面反挥 / 重砸时撬棍脱手。原因是适配脚本把武器层绕 `(25,63)` 旋转 `weapon × 0.6`，可见握持臂却绕 `(55,60)` 旋转 `weapon × -0.36`。修正为两层共用 `(55,60)`、`-weapon` 的变换；杆身对齐原掌心 `(41,99)`，手指在杆身上方合成。所有侧面动作共用该约束，左向由镜像保持握持。

重新生成 30 clips / 339 帧，保留原 CA-01 外观、撬棍、脚底锚点与攻击第 7 帧的时序。未覆盖原 ASE 或分层源图。人工查看三段侧面攻击的[全部 36 帧](../screenshots/ca01-crowbar-grip-frames.png)，并更新[关键帧总览](../screenshots/ca01-crowbar-motion-transfer.png)。

Unity MCP 连接正常；刷新资源并执行 `FreeVisualsBuilder.Build()` 后 30 个动画覆盖仍完整。在新的播放会话中，原人物加载 `ca01_motion`，赐福运行组件初始化成功；临时拉近相机并固定 normalized `.5` 的[反挥姿势](../screenshots/ca01-crowbar-grip-gameview.png)和[重砸姿势](../screenshots/ca01-crowbar-grip-heavy-gameview.png)，实际 SpriteRenderer 的手掌和杆身相连。固定姿势画面不证明战斗平衡或逐帧玩法时序。

导入与画面检查期间 Console 无新增 Error / Exception。未新增或运行自动测试。检查后退出播放，恢复 `Application.runInBackground=false`；临时相机、姿势与组件开关未保存到场景，场景无未保存修改。

目录 / meta 配对 / 本地链接检查使用临时 Git 索引，通过 1454 文件、62 份 Markdown、162 条本地链接和 2 份素材归档原件，0 错误。真实暂存区未改变；本轮范围的 `git diff --check` 通过。

先前的赐福联调截图与庭院攻击截图属于修复握持前的记录；最新动作以本页及更新后的关键帧总览为准。赐福描述接入状态见[赐福触发记录](blessing-trigger-review.md)。
