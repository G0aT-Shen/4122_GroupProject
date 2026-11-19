# 当前游戏缺项核查证据

> 开发记录署名：Shen Hanyang

2026-11-17。结论与优先级见[缺项报告](../../../development/game-gap-audit-2026-11-17.md)。对象为本机当前工作区的正式 `Playable.unity`，不是旧Windows Player。

| 文件 | 证明范围 |
| --- | --- |
| [combat.json](combat.json) | 首战第一波200个物理步：旧怪静图与PPU24、幼体动作／出招计数与PPU48；疑影暂禁碰撞伤害 |
| [elite.json](elite.json) | 精英房150个物理步：敲钟者与普通敌人的实际组件、静图、血量、移动 |
| [boss.json](boss.json) | Boss150个物理步、前摇位移、碰撞伤害启用状态、阶段阈值、隔墙伤害隔离复现 |
| [restored.json](restored.json) | 退出后编辑器、正式场景、叙事override及时间设置读回 |
| [combat.png](combat.png)／[elite.png](elite.png) | 已保存并实际查看的游戏视图，1207×524；图上10000HP为受控采样用临时值 |
| [source-hashes.json](source-hashes.json) | 核查后关键运行源码的SHA256，供定位所检查版本 |
| `probe-combat.cs.txt`／`probe-elite.cs.txt`／`probe-boss.cs.txt` | 实际运行的一次性C#采样载荷，保留作复现依据；须按Unity CLI流程在隔离叙事后执行，不直接放进Assets |

所有抽查禁用了叙事安装与永久进度加载，未使用用户存档，玩家输入／移动受控且临时提高生命。直接进入房间不证明导航和整局流程；固定物理步不证明FPS。Boss隔墙检查关闭碰撞伤害、临时放墙并直接调用既有Strike，证明该结算路径不做遮挡检查；不代表自然战斗中的伤害时序测试。

普通／精英／Boss共500个物理步，没有执行TestRunner用例、人工完整通关、试听或Windows构建。Boss截图请求未产生可用落盘文件，不列作截图证据。恢复读回确认场景未脏、无编译失败、PlayMode退出及各override恢复。
