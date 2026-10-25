# 第四包：攻击帧标定与主角动作接入

> 开发记录署名：Shen Hanyang。2026-10-25。

用户授权完成第2项（16段攻击标定）和第3项（32段主角动作接入）。本轮把3872张当前候选帧及.meta、运行清单写入ActionPack04，接到死亡、交互、义肢回旋第三击和C/LB撕裂。无Git提交/推送。美术认可与目标Unity验收未完成；没有将approved/keyframesApproved伪改为true。

## 接入状态

运行清单为 `Assets/_Project/Resources/ActionPack04/manifest.json`。version1仍只接受已批准素材；新增version2用显式integrationReady表示本次获授权的技术接入，每段也需integrationReady。批准字段继续为false，因此“已在本机接线”不等于“美术已批准”。后续认可应如实更新审批字段，不用技术标记替代美术决定。

32段均采用PPU48、Point、Clamp、无Mip、无压缩、单张FullRect、Pivot(0.5,0.175)。资源与当前交付帧逐字节一致；C12医生资源保留。动作首次使用时按需加载方向，避免启动时一次加载全部3872张纹理；使用过的方向仍会缓存，累计显存/内存需要实机观察。

16段攻击以观察到的首个进攻姿态/回旋动作作为contactFrame，按现有PlayerAttack前摇/有效/后摇映射；实际碰撞与伤害仍只由PlayerAttack负责。ActiveWindowOpened回调立即显示接触帧，暂停/命中停顿沿用现有冻结行为。没有修改战斗profile、伤害、范围、位移或冷却。现配置第三击与撕裂均为0.16/0.11/0.20秒；运行时读取真实CurrentMove，攻速变化通过Elapsed自然对齐。

startFrame/endFrame排除攻击源视频冗长的待机/收尾，帧号仍指未经改写的121帧序列。非攻击保持旧播放时长：死亡0.7秒，交互0.4秒，死亡停在最终帧；不把源视频约5秒变成实际交互时长。其他旧动作继续使用现有动作库。

## 标定表（零起算）

| 动作 | 开始 | 接触 | 有效结束 | 收势结束 |
| --- | ---: | ---: | ---: | ---: |
| whirl_e | 31 | 39 | 88 | 100 |
| whirl_ne | 40 | 46 | 90 | 100 |
| whirl_n | 31 | 38 | 90 | 100 |
| whirl_nw | 27 | 36 | 86 | 96 |
| whirl_w | 42 | 50 | 86 | 100 |
| whirl_sw | 41 | 46 | 98 | 112 |
| whirl_s | 33 | 40 | 70 | 82 |
| whirl_se | 43 | 54 | 86 | 104 |
| rend_e | 32 | 46 | 94 | 108 |
| rend_ne | 44 | 66 | 84 | 100 |
| rend_n | 32 | 66 | 94 | 110 |
| rend_nw | 32 | 54 | 72 | 96 |
| rend_w | 38 | 48 | 94 | 108 |
| rend_sw | 33 | 44 | 90 | 104 |
| rend_s | 50 | 70 | 92 | 108 |
| rend_se | 36 | 54 | 84 | 100 |

对应画面与理由见[标定数据](attack-landmarks.json)及[详情一](landmark-detail-01.png)、[详情二](landmark-detail-02.png)、[详情三](landmark-detail-03.png)、[详情四](landmark-detail-04.png)。whirl_w/s/se的横扫表达偏弱，多段回旋还有重复转身，部分撕裂有长停顿或钩爪体量变化；这些均是待认可的源动作问题。数值是视觉时序标定，不是敌人实际碰撞录像，也不宣称这些动作已通过美术验收。

## 验证

- [检查汇总](checks.json)、[安装与源散列](installation.json)、[运行清单](runtime-manifest.json)。
- [独立纯逻辑](standalone-results.txt)：31通过、0失败，包含原19项及本轮12项，不能与旧结果累加。
- [源目录路径检查](importer-path-results.txt)：3项通过。
- [实际已安装JSON探针](integration-probe-results.txt)：验证32段，16段命中窗口边界和16段非攻击时长；艺术批准字段仍为false。
- 83份运行时/纯测试源码及8份补充源码通过临时兼容编译。使用Unity2022引用、Unity6/TMP临时API适配和Input/TestTools编译替身，未执行Unity原生对象或目标Unity6运行测试。
- 新增资源PlayMode测试，以及真实PlayerAttack命中窗口验证撕裂/回旋接触帧的2条PlayMode测试，均已编译但尚未执行。PNG原生导入检查也仍待目标Unity。

目标Unity6000.6.2f1未安装。本轮不能证明原生Sprite导入、真实输入、画面衔接、命中停顿和设备性能已经通过。目标环境就绪后先运行ActionPack04ResourcesPlayModeTests、ProstheticCombatPlayModeTests，再回归现有CA01/战斗流程。

## 后续导入

仓库外任务包中的delivery.integration-2026-10-25.json保留相对sourceFrames，指向当前版本的候选帧；Unity菜单Whisper > Characters > Import Integrated Action Pack 04 Candidate可重新预检并导入。导入器阻止源路径逃出交付根目录。正式运行清单无需访问仓库外文件。

第1项美术认可、第4项C12最终表现、第5项目标Unity验收不属于本轮完成声明。
