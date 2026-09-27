# CA-01 战斗升级验证

日期：2026-09-27。战斗房已保存并接入项目自有 2D 战斗模块。

## 结果

- Unity 编译通过。修复退出场景时特效池已销毁引起的 MissingReferenceException；重新进入并退出 Play Mode 后，当前 Console 为 0 错误、0 警告。
- PlayMode：9/9 通过，见 `combat-upgrade-playmode.json`。覆盖前摇禁止伤害、多碰撞体去重、三段缓存连击与重置、冲刺碰墙及无敌有效期、墙体遮挡、主动技独立冷却、受伤/死亡/UI 取消、模拟键盘 Space、真实 CA-01 预制体第 5 帧和伤害窗口同步，以及特效池先于角色销毁时的安全清理。
- EditMode：41/41 通过，见 `combat-upgrade-editmode.json`。包括原有生命、输入、房间进度、Boss 入口与展示相关回归。
- 战斗房运行时确认引用当前 CombatProfile、CombatEffects 和 CA-01 预制体，HUD 减少动态反馈开关能更新设置并恢复。
- 检查结束时退出 Play Mode，Time.timeScale 恢复 1，战斗房保持保存状态。演示时临时放置的敌人、血量和相机调整未保存到场景。

## 操作与调参

- WASD/方向键移动；左键按鼠标方向攻击，J 按移动朝向攻击。连续按键打出三段。
- Space 冲刺；Q 机械重击。手柄：RB 普攻、A 闪避、LB 重击、右摇杆瞄准。
- HUD 显示连段阶段、冲刺及技能冷却，可关闭震屏/残影。
- 参数：`Assets/_Project/Combat/ca01_combat.asset`。
- 策划：`gdd/design/gdd/08_战斗操作与手感实现.md`，已同步到策划工作区。

## 视觉检查边界

`combat-upgrade-captures/combat-skill.png` 是运行场景中人工定格命中姿势的渲染检查图，不作为连续实玩证据；功能验收以自动测试与场景检查为准。敌人仍沿用白盒占位图。4 套像素特效和 4 段合成短音效均由项目脚本生成，没有第三方下载素材。

本次实现三段普攻、闪避、一个主动技与反馈基础；未实现商业插件的通用 Buff 编辑器、完整武器库、所有 AI 能力或义肢解锁系统。
