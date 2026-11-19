# M2角色四斜向：当前修正结果

> 开发记录署名：Shen Hanyang

2026-11-15。仅新增NE／NW／SW／SE的蓄力、释放、受击，共12段。正、背、侧与既有镜像继续使用旧资源。新增动作已按旧角色校准体型、灰青衣料及暖金材质，最终观感待用户体验。

[打开审阅页](review.html) · [对照图](appearance-corrected.png) · [正式房间录像](gameplay-corrected.mp4) · [实现与边界](../../../development/m2-character-diagonals-2026-11-15.md)

四方向实机抽帧：[NE](gameplay-ne-contact.png)、[NW](gameplay-nw-contact.png)、[SW](gameplay-sw-contact.png)、[SE](gameplay-se-contact.png)。录像共800帧、固定60fps模拟步长，并非性能测量。记录覆盖真实移动、战斗和受击调用；完整采样见[runtime-capture.csv](runtime-capture.csv)及[状态摘要](runtime-summary.json)。

更新后M2专项[5/5实际通过](appearance-playmode-results.json)。接入逻辑先前[60/60实际通过](playmode-summary.json)，逐项在[前50项](playmode-results.json)和[后10项](playmode-results-tail.json)；两轮含重叠，不相加。0项空运行不计通过。旧8192文件SHA全不变、168新图规格检查通过，见[asset-audit.json](asset-audit.json)。

`appearance-before.png`是用户反馈前版本，`appearance-corrected.png`是当前版本。`*-frames.png`、`*.gif`、`charge_release_*-registered.png`均已重建为当前修后图。受击时实机红橙色是既有反馈；帧图展示未受伤染色的源材质。[独立视觉复核](independent-visual-review.md)未见阻断问题，但不能代替用户试玩。
