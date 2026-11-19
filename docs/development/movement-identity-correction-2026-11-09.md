# 移动人物一致性修正与最终审片

> 开发记录署名：Shen Hanyang
>
> 2026-11-09。当前六项替换已接入并通过本轮内部复核和运行验证；最终人物观感待用户审阅。

已按用户指出的“动作对了、人物却变了”重新制作。身份母版改回真正旧主角 CA01VideoTrial；左下／右下跑步与冲刺、左上冲刺重做，右上跑步沿用原片修正固定尺度。向下跑步保留旧版，已认可右上冲刺逐字节保留。此前被否决的图和视频只留在历史制作目录，已不在这六项正式映射中。

## 直接查看

- [可播放的八向审片页](../evidence/current/movement-identity-correction-2026-11-09/review.html)：八方向单独切换、原地对比、原速实机、过场入口。
- [八方向逐个文件及原资源](../evidence/current/movement-identity-correction-2026-11-09/eight-directions/README.md)：每向独立 GIF、MP4、实机冲刺与资源映射。
- [完整实机录像](../evidence/current/movement-identity-correction-2026-11-09/movement-runtime-review.mp4)及[北向空地补录](../evidence/current/movement-identity-correction-2026-11-09/northern-runtime-review.mp4)。
- [八条过场剪辑](../evidence/current/movement-ferry-revision-2026-11-09/README.md)：沿用已完成剪辑及原过场实机记录，本次影片字节未变。

## 本次动作

| 动作 | 当前处理 | 游戏帧与时序 |
| --- | --- | --- |
| 右上跑步 NE | 保留原视频与获认可单方向参考，只修正100px误配准至旧主角116px | 14帧，24fps，源54–67 |
| 右下跑步 SE | 旧侧面定向，局部恢复旧领口／内搭，再生成动作 | 17帧，24fps，源51–67 |
| 右下冲刺 SE | 与跑步使用同一修正参考 | 12帧，0.21秒 |
| 左下跑步 SW | 旧正面定向，局部恢复原机械拳／武器，再生成动作 | 15帧，24fps，源30–44 |
| 左下冲刺 SW | 与跑步使用同一修正参考 | 12帧，0.21秒 |
| 左上冲刺 NW | 真正旧背面定向，保留原右手武器遮挡关系 | 12帧，0.21秒 |

方向图改用 GPT-Image-2，视频仍为 MiniMax H3 Highspeed。每条新原片均完整解码90帧；SW跑步舍弃模型自行放大的起步段，采用稳定跑步段，并用同一个固定变换整理全片。没有逐帧缩放或重居中，也没有镜像斜向冒充新方向。全部正式帧为256×160、PPU48、Point、无压缩、脚点(128,28)。具体帧映射、来源和哈希见[接入记录](../../gdd/design/art/source/movement_ferry_redo_2026_11_09/identity_correction_2026_11_09/integration.json)。

斜向行走仍复用旧正面／背面，左上跑步仍复用旧背面；旧左右侧向的既有镜像保留。八向索引如实列出这些映射，没有声称已新做24套动作。

## 过场与保留项

八条剪辑继续有效：C01起身2.375秒、C02调查2.333秒、C03登船3.667秒、C04落座2.25秒、C05离港4.333秒、C06抵达2.792秒、T02游戏运行约0.7秒、C10死亡归家接同版起身4.167秒。落座末帧供真实对白保持，C06/C10末尾淡回游戏；死亡归家只起身一次。配音按实际音频长度保留字幕／末帧，支持跳过，切场在实心遮罩内至多提交一次。

本轮没有重剪或替换这些影片，16个影片／meta文件与接入前指纹一致。另核对已认可NE冲刺24个文件、旧CA01VideoTrial76个文件完全一致。M2撤回、32–35停用及其他32段主角动作保持既有决定。

## 验证与限制

新一轮相关PlayMode实际 **18/18通过**，runId `90c68d7b-38e7-407b-839b-e8a2b2b63afe`。7条正式覆盖的全部帧通过导入检查；六项82个替换PNG逐帧哈希等于选帧来源，存续meta与备份一致，退役4帧及meta已归档。测试工具曾因禁用domain reload时的包内缓存问题返回0项，空套未计通过；正常脚本重编译后实际跑完18项，未改包或项目设置。见[测试结果](../evidence/current/movement-identity-correction-2026-11-09/playmode-final-results.json)及[诊断](../evidence/current/movement-identity-correction-2026-11-09/independent-review/test-discovery-review.md)。

实际GameView录制 **2088帧**：首轮1631帧含八向run/dash、四斜向切换与碰墙；北向路线遇生产场景障碍后，另补457帧空地长跑／完整切换／碰墙。八向独立冲刺位移均约2.8单位，残影峰值4层；补录真实碰墙零位移、零残影堆积。这是固定60fps模拟步长的截图录像，不能当作性能帧率。

主审查看实际切换和冲刺接触表；独立复核进一步抽查源分辨率及旧walk→新run边界、完整冲刺主姿／结束帧，未发现持续放大、断肢或明显白色晕圈。浏览器原速循环播放有画面抽查；这不等于完整人工操控战斗或逐帧连续目测。左上冲刺俯身较轻、局部有细亮边，按现有效果与成本取舍保留，最终动作质感仍由用户体验判断。见[独立复核](../evidence/current/movement-identity-correction-2026-11-09/independent-review/final-runtime-visual-review.md)。

已退出PlayMode，正式Playable场景无未保存改动；临时输入、墙体、录制帧率及profile override已清理。没有新打包、提交、推送或PR，没有逐句重新试听；过场人工动态审片沿用上一轮423帧记录，本轮测试覆盖相关时序行为，不冒称新过场录制。

## 费用与追溯

本次身份修正共6张方向图尝试（含3张否决）与5条新动作视频；NE跑步无新生成费用。记录起点$4.26540749，最终可见余额 **$2.97094649**，差额$1.29446100。差额包含图片及视频，逐项账单未核实。按用户最新授权换了图片模型；没有充值或增加订阅。

所有原片、方向图原生文件、失败记录、提示词、局部修正、固定配准参数、逐帧映射和接入前备份保存在[本轮制作目录](../../gdd/design/art/source/movement_ferry_redo_2026_11_09/identity_correction_2026_11_09/)。

![定向与原主角对照](../evidence/current/movement-identity-correction-2026-11-09/identity-final-comparison.png)

![生成结果网页凭据](../evidence/current/movement-identity-correction-2026-11-09/generation-result-proof.png)
