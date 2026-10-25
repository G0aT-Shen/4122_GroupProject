# 第四份｜死亡交互、义肢与选取

> 开发记录署名：Shen Hanyang。2026-10-20。

**36条视频任务 + 11条静态前置提示词。** 八向死亡/交互/义肢回旋/撕裂、医生装配、赐福卡和选房界面的过渡。

按视频任务数量分装；同一任务如包含两段独立镜头，仍须按原提示词分别输出。定帧与徽章设计提示词是前置配套，不计入视频数。徽章仅写提示词并附现有立绘，本包不生成徽章或视频。

[图文清单与完整可复制提示词](index.html) · [视频任务JSON](tasks.json) · [静态前置JSON](prerequisites.json)

先用一个代表动作验证身份、握持、脚点及动画节奏，再批量扩展。各份共享已认可的八向定帧，不应分别重设计主角；主角机械左臂与持杖手归属保持一致。静态前置标记在多份中复用，不代表重复制作。

## 视频清单

| 序号 | 原编号 | 任务 | 提示词 |
| --- | --- | --- | --- |
| 01 | H-death-e | 右向倒地死亡 | [完整提示词](prompts/H-death-e.txt) |
| 02 | H-death-ne | 右上向倒地死亡 | [完整提示词](prompts/H-death-ne.txt) |
| 03 | H-death-n | 上向倒地死亡 | [完整提示词](prompts/H-death-n.txt) |
| 04 | H-death-nw | 左上向倒地死亡 | [完整提示词](prompts/H-death-nw.txt) |
| 05 | H-death-w | 左向倒地死亡 | [完整提示词](prompts/H-death-w.txt) |
| 06 | H-death-sw | 左下向倒地死亡 | [完整提示词](prompts/H-death-sw.txt) |
| 07 | H-death-s | 下向倒地死亡 | [完整提示词](prompts/H-death-s.txt) |
| 08 | H-death-se | 右下向倒地死亡 | [完整提示词](prompts/H-death-se.txt) |
| 09 | H-interact-e | 右向短交互 | [完整提示词](prompts/H-interact-e.txt) |
| 10 | H-interact-ne | 右上向短交互 | [完整提示词](prompts/H-interact-ne.txt) |
| 11 | H-interact-n | 上向短交互 | [完整提示词](prompts/H-interact-n.txt) |
| 12 | H-interact-nw | 左上向短交互 | [完整提示词](prompts/H-interact-nw.txt) |
| 13 | H-interact-w | 左向短交互 | [完整提示词](prompts/H-interact-w.txt) |
| 14 | H-interact-sw | 左下向短交互 | [完整提示词](prompts/H-interact-sw.txt) |
| 15 | H-interact-s | 下向短交互 | [完整提示词](prompts/H-interact-s.txt) |
| 16 | H-interact-se | 右下向短交互 | [完整提示词](prompts/H-interact-se.txt) |
| 17 | H-whirl-e | 右向义肢回旋终结 | [完整提示词](prompts/H-whirl-e.txt) |
| 18 | H-whirl-ne | 右上向义肢回旋终结 | [完整提示词](prompts/H-whirl-ne.txt) |
| 19 | H-whirl-n | 上向义肢回旋终结 | [完整提示词](prompts/H-whirl-n.txt) |
| 20 | H-whirl-nw | 左上向义肢回旋终结 | [完整提示词](prompts/H-whirl-nw.txt) |
| 21 | H-whirl-w | 左向义肢回旋终结 | [完整提示词](prompts/H-whirl-w.txt) |
| 22 | H-whirl-sw | 左下向义肢回旋终结 | [完整提示词](prompts/H-whirl-sw.txt) |
| 23 | H-whirl-s | 下向义肢回旋终结 | [完整提示词](prompts/H-whirl-s.txt) |
| 24 | H-whirl-se | 右下向义肢回旋终结 | [完整提示词](prompts/H-whirl-se.txt) |
| 25 | H-rend-e | 右向义肢撕裂 | [完整提示词](prompts/H-rend-e.txt) |
| 26 | H-rend-ne | 右上向义肢撕裂 | [完整提示词](prompts/H-rend-ne.txt) |
| 27 | H-rend-n | 上向义肢撕裂 | [完整提示词](prompts/H-rend-n.txt) |
| 28 | H-rend-nw | 左上向义肢撕裂 | [完整提示词](prompts/H-rend-nw.txt) |
| 29 | H-rend-w | 左向义肢撕裂 | [完整提示词](prompts/H-rend-w.txt) |
| 30 | H-rend-sw | 左下向义肢撕裂 | [完整提示词](prompts/H-rend-sw.txt) |
| 31 | H-rend-s | 下向义肢撕裂 | [完整提示词](prompts/H-rend-s.txt) |
| 32 | H-rend-se | 右下向义肢撕裂 | [完整提示词](prompts/H-rend-se.txt) |
| 33 | C12 | 医生装配义肢 | [完整提示词](prompts/C12.txt) |
| 34 | T10 | 赐福卡入场与逐张展开 | [完整提示词](prompts/T10.txt) |
| 35 | T11 | 选卡焦点→接受成功→回到战场 | [完整提示词](prompts/T11.txt) |
| 36 | T12 | 选房页面打开/选中/确认/退回 | [完整提示词](prompts/T12.txt) |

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
