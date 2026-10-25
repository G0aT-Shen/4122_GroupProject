# 剧情线索与神明赐福图标素材

**已按用户最新授权全部接入 Unity。** 2026-10-24 用户要求继续图标与主角声线两个会话，并将生成内容全部接入；此要求更新此前“先不接入”的阶段安排。

- [总览](contact-sheet.png)：39张图标，分别展示114px及54px。
- `icons/clues/`：18个剧情档案图标，透明PNG，512×512。
- `icons/deities/`：3枚神徽，透明PNG，512×512。
- `icons/blessings/`：18项赐福图标，透明PNG，512×512。
- `icons/mechanism/`：补充的六个机关分件，按原比例切分。
- `originals/`：40次内置image_gen生成的原图（39个图标加一张机关分件图）。
- [图标来源与逐条提示词](manifest.json)、[机关来源与提示词](mechanism-manifest.json)、[PNG检查结果](raster-qa.json)。

视觉方向：暗海港、旧黄铜与铜绿、陈旧纸张、封蜡；三神分别使用旧金余烬、冷银帷幕、深海青獠牙。运行副本保持全部源 PNG 字节不变；最终审美与体验仍以用户反馈为准。

39 张图标的运行副本在 `Assets/_Project/Resources/UI/ContentIcons/`，用于档案列表／阅读页、世界调查物、赐福卡面与领取反馈、世界神徽、HUD、已获赐福列表及祈愿页。档案图像依照原有收录门槛显示。6 个机关分件在 `Assets/_Project/Resources/Investigation/Mechanism/`，用于实际听窗闭合与存档重建；人行门保持固定，链节等比重复。接入与实际验证范围见 [整合记录](../../../../../docs/evidence/current/generated-content-integration-2026-10-24/README.md)。

`withdrawn-import/`保存此前撤回的临时导入副本及meta，仅为过程记录；正式美术源以上方`icons/`为准。
