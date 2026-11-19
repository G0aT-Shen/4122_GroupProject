# 肩肘参考标注与停止使用的切片候选

开发记录署名：Shen Hanyang · 2026-11-15

本目录是参考分析及失败方案诊断，不是已通过美术验收的角色更新。用户最新指定三渲二，当前方案与硬性标准见[制作记录](../../../development/webbed-three-d-to-sprite-2026-11-15.md)。

- `reference-ew-bones.gif`：原视频124帧及左右镜像骨点；30个人工近似二维锚点，其余帧插值。39–57帧掌爪受原特效遮挡。
- `reference-edit-00.png`、`reference-edit-14.png`：映射原28帧剪辑的参考板。肘／腕误标经独立复核修正。
- `spatial-attack.gif`、`spatial-bones.gif`：未安装的2.5D像素切片试验。S13肘部缺口和相邻轮廓突变未通过，不作为新三维模型或最终效果。
- `reference-guided.gif`、`before-after.gif`：更早的平面FK试验，已停止使用。

参考人工点与完整124帧数据位于 `gdd/design/art/source/webbed_arm_reference_2026_11_15/`。这里没有本轮Unity运行通过证据。
