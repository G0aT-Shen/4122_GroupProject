# 第二份｜八向连击与战斗过渡

> 开发记录署名：Shen Hanyang。2026-10-20。

**36条视频任务 + 11条静态前置提示词。** 三段连击、刷怪预告、波次、清场开门、奖励出现、医生动作与常规界面反馈。

按视频任务数量分装；同一任务如包含两段独立镜头，仍须按原提示词分别输出。定帧与徽章设计提示词是前置配套，不计入视频数。徽章仅写提示词并附现有立绘，本包不生成徽章或视频。

[图文清单与完整可复制提示词](index.html) · [视频任务JSON](tasks.json) · [静态前置JSON](prerequisites.json)

先用一个代表动作验证身份、握持、脚点及动画节奏，再批量扩展。各份共享已认可的八向定帧，不应分别重设计主角；主角机械左臂与持杖手归属保持一致。静态前置标记在多份中复用，不代表重复制作。

## 视频清单

| 序号 | 原编号 | 任务 | 提示词 |
| --- | --- | --- | --- |
| 01 | H-attack-e | 右向第一击横扫 | [完整提示词](prompts/H-attack-e.txt) |
| 02 | H-attack-ne | 右上向第一击横扫 | [完整提示词](prompts/H-attack-ne.txt) |
| 03 | H-attack-n | 上向第一击横扫 | [完整提示词](prompts/H-attack-n.txt) |
| 04 | H-attack-nw | 左上向第一击横扫 | [完整提示词](prompts/H-attack-nw.txt) |
| 05 | H-attack-w | 左向第一击横扫 | [完整提示词](prompts/H-attack-w.txt) |
| 06 | H-attack-sw | 左下向第一击横扫 | [完整提示词](prompts/H-attack-sw.txt) |
| 07 | H-attack-s | 下向第一击横扫 | [完整提示词](prompts/H-attack-s.txt) |
| 08 | H-attack-se | 右下向第一击横扫 | [完整提示词](prompts/H-attack-se.txt) |
| 09 | H-attack2-e | 右向第二击回钩 | [完整提示词](prompts/H-attack2-e.txt) |
| 10 | H-attack2-ne | 右上向第二击回钩 | [完整提示词](prompts/H-attack2-ne.txt) |
| 11 | H-attack2-n | 上向第二击回钩 | [完整提示词](prompts/H-attack2-n.txt) |
| 12 | H-attack2-nw | 左上向第二击回钩 | [完整提示词](prompts/H-attack2-nw.txt) |
| 13 | H-attack2-w | 左向第二击回钩 | [完整提示词](prompts/H-attack2-w.txt) |
| 14 | H-attack2-sw | 左下向第二击回钩 | [完整提示词](prompts/H-attack2-sw.txt) |
| 15 | H-attack2-s | 下向第二击回钩 | [完整提示词](prompts/H-attack2-s.txt) |
| 16 | H-attack2-se | 右下向第二击回钩 | [完整提示词](prompts/H-attack2-se.txt) |
| 17 | H-attack3-e | 右向第三击重砸 | [完整提示词](prompts/H-attack3-e.txt) |
| 18 | H-attack3-ne | 右上向第三击重砸 | [完整提示词](prompts/H-attack3-ne.txt) |
| 19 | H-attack3-n | 上向第三击重砸 | [完整提示词](prompts/H-attack3-n.txt) |
| 20 | H-attack3-nw | 左上向第三击重砸 | [完整提示词](prompts/H-attack3-nw.txt) |
| 21 | H-attack3-w | 左向第三击重砸 | [完整提示词](prompts/H-attack3-w.txt) |
| 22 | H-attack3-sw | 左下向第三击重砸 | [完整提示词](prompts/H-attack3-sw.txt) |
| 23 | H-attack3-s | 下向第三击重砸 | [完整提示词](prompts/H-attack3-s.txt) |
| 24 | H-attack3-se | 右下向第三击重砸 | [完整提示词](prompts/H-attack3-se.txt) |
| 25 | T03 | 入场短停与战斗封门 | [完整提示词](prompts/T03.txt) |
| 26 | T04 | 普通敌人刷新预告→实体显现 | [完整提示词](prompts/T04.txt) |
| 27 | T05 | 精英/召唤/屏外刷怪提示 | [完整提示词](prompts/T05.txt) |
| 28 | T06 | 波次清理→下一波刷新 | [完整提示词](prompts/T06.txt) |
| 29 | T07 | 最终清场与安全感建立 | [完整提示词](prompts/T07.txt) |
| 30 | T08 | 门解锁与出口开放 | [完整提示词](prompts/T08.txt) |
| 31 | T09 | 战后奖励出现与领取引导 | [完整提示词](prompts/T09.txt) |
| 32 | T13 | 宝箱/商店/休整交互反馈 | [完整提示词](prompts/T13.txt) |
| 33 | T14 | HUD获得/冷却完成/数值变化 | [完整提示词](prompts/T14.txt) |
| 34 | T15 | 暂停/档案/设施页面与输入焦点 | [完整提示词](prompts/T15.txt) |
| 35 | N01 | 医生转头回应 | [完整提示词](prompts/N01.txt) |
| 36 | N02 | 医生检查与装配 | [完整提示词](prompts/N02.txt) |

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
| I-sun | 燧日徽记设计 | [完整提示词](prompts/I-sun.txt) |
| I-night | 缄夜徽记设计 | [完整提示词](prompts/I-night.txt) |
| I-maw | 噬渊徽记设计 | [完整提示词](prompts/I-maw.txt) |

## 交付检查

每个视频保留原编号命名，不将多个方向或多种动作拼成蒙太奇。按各条提示词处理透明素材、游戏镜头小样与分层效果；字幕和UI由游戏叠加，不能烘焙入角色/效果。正式Boss和新方向定帧目前待制作，现有占位图及身份参考不能当成新素材。

本包只重新分装现有制作任务；没有生成或接入动画，也没有进行实机动画验收。
