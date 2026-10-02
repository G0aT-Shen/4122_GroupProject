# 原主角撬棍动作与免费特效接入记录

> 开发记录署名：Shen Hanyang

日期：2026-10-03。Unity 6000.6.2f1，场景 `Assets/_Project/Scenes/DrownedPortL01_25D/Playable.unity`。

本页运行截图为最初接入阶段；之后的侧面脱手修正、全 36 帧握持表及最新运行姿势见[握持修复记录](ca01-grip-repair.md)。关键帧总览已更新为修复版。

## 导入与运行画面

- Unity MCP 连接正常，执行 AssetDatabase 刷新及 `FreeVisualsBuilder.Build()` 成功；导入后无编译 Error 或 Exception。
- 原 Animator 的 30 个 clip 全部被撬棍覆盖资源替换。轻击 / 反挥时长 0.5 秒，重砸 0.5714286 秒，保持现有打击帧与玩法时长。
- 播放时只有一个 `CA01CharacterVisual`，对象仍为 `ca01_character`，Animator 为 `ca01_motion`；原 Player 保留移动、攻击、Health、San 和脚底碰撞组件，没有额外人物组件或外观切换。
- 运行中由 `PlayerAttack.TryAttack` 发起攻击，`ActiveWindowOpened` 触发挥击特效；[打击姿势截图](../screenshots/ca01-crowbar-strike.png)随后固定在 normalized `.5` 的第 7 帧，用于查看撬棍姿势与特效。固定姿势截图不证明逐帧时序或战斗平衡。
- 入口实际选择成功，原主角的 `FreeBlessingEffects.PreparedCount` 为 18，获得燧日赐福时播放日环 / 火焰反馈。
- 画面见[原主角关键帧](../screenshots/ca01-crowbar-motion-transfer.png)、[庭院运行画面](../screenshots/ca01-crowbar-courtyard.png)与[三神特效序列](../screenshots/free-vfx-families.png)。当前 Game View 截图为 731×678，随窗口布局变化；没有改动窗口分辨率配置。

下载与适配详见[资源记录](../../../Vendor/FreeVisuals/README.md)和[接入说明](../../development/免费角色与赐福特效.md)。两份原件免费 / CC0；原 CA-01 的 ASE 与部件源图保留，动作适配为三方向 30 clips / 339 帧；特效为 18 组 / 206 帧。

## 防重修复与验证边界

赐福候选及确认层排除本轮已获得 ID，耗尽神明不再参与抽取，候选不足三张时保留实际数量；全部耗尽后 Campaign 完成奖励房。取消重开保留仍可用的旧候选，死亡重开创建新服务。

该阶段只做导入、编译、代码检查与运行画面检查，未新增或执行自动测试；之前 80 / 14 / 2 项结果是修改前的历史证据。该阶段只准备素材；随后按用户要求连接描述触发，最新状态见[赐福触发记录](blessing-trigger-review.md)。

播放中脚本热重载曾清空非序列化服务 / 特效字段，旧会话及一次临时检查脚本出现空引用。退出后重新播放恢复，最终新会话的运行与退出没有新增 Error / Exception；未将热重载兼容作为本次完成项。检查后恢复 `Application.runInBackground=false`、退出播放，主场景无未保存修改。

临时 Git 索引纳入本轮新增资源后，目录 / meta 配对 / 文档链接检查通过：1440 文件、143 条本地链接、2 份归档原件，0 错误。真实暂存区未改变；未修改用户其他企划和临时材料。
