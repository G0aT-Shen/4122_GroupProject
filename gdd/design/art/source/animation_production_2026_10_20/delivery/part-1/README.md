# 第一份｜八向移动与渡船

> 开发记录署名：Shen Hanyang。2026-10-20。

**37条视频任务 + 8条静态前置提示词。** 八向行走/跑步/冲刺，以及苏醒、登船、渡海、抵达与换房。

按视频任务数量分装；同一任务如包含两段独立镜头，仍须按原提示词分别输出。定帧与徽章设计提示词是前置配套，不计入视频数。徽章仅写提示词并附现有立绘，本包不生成徽章或视频。

[图文清单与完整可复制提示词](index.html) · [视频任务JSON](tasks.json) · [静态前置JSON](prerequisites.json)

先用一个代表动作验证身份、握持、脚点及动画节奏，再批量扩展。各份共享已认可的八向定帧，不应分别重设计主角；主角机械左臂与持杖手归属保持一致。静态前置标记在多份中复用，不代表重复制作。

## 视频清单

| 序号 | 原编号 | 任务 | 提示词 |
| --- | --- | --- | --- |
| 01 | H-walk-e | 右向行走循环 | [完整提示词](prompts/H-walk-e.txt) |
| 02 | H-walk-ne | 右上向行走循环 | [完整提示词](prompts/H-walk-ne.txt) |
| 03 | H-walk-n | 上向行走循环 | [完整提示词](prompts/H-walk-n.txt) |
| 04 | H-walk-nw | 左上向行走循环 | [完整提示词](prompts/H-walk-nw.txt) |
| 05 | H-walk-w | 左向行走循环 | [完整提示词](prompts/H-walk-w.txt) |
| 06 | H-walk-sw | 左下向行走循环 | [完整提示词](prompts/H-walk-sw.txt) |
| 07 | H-walk-s | 下向行走循环 | [完整提示词](prompts/H-walk-s.txt) |
| 08 | H-walk-se | 右下向行走循环 | [完整提示词](prompts/H-walk-se.txt) |
| 09 | H-run-e | 右向跑步循环 | [完整提示词](prompts/H-run-e.txt) |
| 10 | H-run-ne | 右上向跑步循环 | [完整提示词](prompts/H-run-ne.txt) |
| 11 | H-run-n | 上向跑步循环 | [完整提示词](prompts/H-run-n.txt) |
| 12 | H-run-nw | 左上向跑步循环 | [完整提示词](prompts/H-run-nw.txt) |
| 13 | H-run-w | 左向跑步循环 | [完整提示词](prompts/H-run-w.txt) |
| 14 | H-run-sw | 左下向跑步循环 | [完整提示词](prompts/H-run-sw.txt) |
| 15 | H-run-s | 下向跑步循环 | [完整提示词](prompts/H-run-s.txt) |
| 16 | H-run-se | 右下向跑步循环 | [完整提示词](prompts/H-run-se.txt) |
| 17 | H-dash-e | 右向冲刺闪避 | [完整提示词](prompts/H-dash-e.txt) |
| 18 | H-dash-ne | 右上向冲刺闪避 | [完整提示词](prompts/H-dash-ne.txt) |
| 19 | H-dash-n | 上向冲刺闪避 | [完整提示词](prompts/H-dash-n.txt) |
| 20 | H-dash-nw | 左上向冲刺闪避 | [完整提示词](prompts/H-dash-nw.txt) |
| 21 | H-dash-w | 左向冲刺闪避 | [完整提示词](prompts/H-dash-w.txt) |
| 22 | H-dash-sw | 左下向冲刺闪避 | [完整提示词](prompts/H-dash-sw.txt) |
| 23 | H-dash-s | 下向冲刺闪避 | [完整提示词](prompts/H-dash-s.txt) |
| 24 | H-dash-se | 右下向冲刺闪避 | [完整提示词](prompts/H-dash-se.txt) |
| 25 | C01 | 归家苏醒 | [完整提示词](prompts/C01.txt) |
| 26 | C02 | 调查桌与钟楼草图 | [完整提示词](prompts/C02.txt) |
| 27 | C03 | 走向船舷并登船 | [完整提示词](prompts/C03.txt) |
| 28 | C04 | 落座与船上回应 | [完整提示词](prompts/C04.txt) |
| 29 | C05 | 撑离码头并驶入雾中 | [完整提示词](prompts/C05.txt) |
| 30 | C06 | 抵达潮蚀庭院并交还控制 | [完整提示词](prompts/C06.txt) |
| 31 | C10 | 死亡至归家 | [完整提示词](prompts/C10.txt) |
| 32 | N03 | 船夫招呼与让位 | [完整提示词](prompts/N03.txt) |
| 33 | N04 | 船夫撑桨完整循环 | [完整提示词](prompts/N04.txt) |
| 34 | N05 | 主角扶船登船 | [完整提示词](prompts/N05.txt) |
| 35 | N06 | 主角落座与起身 | [完整提示词](prompts/N06.txt) |
| 36 | T01 | 出口提示与目的地预览 | [完整提示词](prompts/T01.txt) |
| 37 | T02 | 房间离场→遮罩→下一房入场 | [完整提示词](prompts/T02.txt) |

## 静态前置（不计视频数）

| 原编号 | 内容 | 提示词 |
| --- | --- | --- |
| H01-e | 右向定帧 | [完整提示词](prompts/H01-e.txt) |
| H01-ne | 右上向定帧 | [完整提示词](prompts/H01-ne.txt) |
| H01-n | 上向定帧 | [完整提示词](prompts/H01-n.txt) |
| H01-nw | 左上向定帧 | [完整提示词](prompts/H01-nw.txt) |
| H01-w | 左向定帧 | [完整提示词](prompts/H01-w.txt) |
| H01-sw | 左下向定帧 | [完整提示词](prompts/H01-sw.txt) |
| H01-s | 下向定帧 | [完整提示词](prompts/H01-s.txt) |
| H01-se | 右下向定帧 | [完整提示词](prompts/H01-se.txt) |

## 交付检查

每个视频保留原编号命名，不将多个方向或多种动作拼成蒙太奇。按各条提示词处理透明素材、游戏镜头小样与分层效果；字幕和UI由游戏叠加，不能烘焙入角色/效果。正式Boss和新方向定帧目前待制作，现有占位图及身份参考不能当成新素材。

本包只重新分装现有制作任务；没有生成或接入动画，也没有进行实机动画验收。
