# 本轮仓库同步与废案清理验证

> 开发记录署名：Shen Hanyang

日期：2026-10-18（Asia/Shanghai）。Unity 6000.6.2f1；入口 `Assets/_Project/Scenes/DrownedPortL01_25D/Playable.unity`。

## GitHub状态与同步范围

通过现有Git凭据访问GitHub API并执行SSH fetch，确认仓库为 `G0aT-Shen/4122_GroupProject`、私有、默认分支main，无未合并PR。同步前main为 `903426518a0f14460602fa993c0e2af99b846bd6`，现有目录检查成功。

本轮汇总此前未提交的战斗、当前角色动作、武器拖尾、像素特效、遮挡、UI样式、声景、神明低语、四首音乐及Boss真身回血，更新README、基线、文档索引和开发记录。历史制作测试与本轮复验分别记录。

已清理远端4个旧功能分支：`codex/week1-acceptance-follow-up`、`feat/combat-room-artwork-and-character-polish`、`feat/unify-playable-san-flow`、`feature/role6-ui-qa`。删除前逐一确认已合并main、独有提交为0；本地三个同名旧分支也已清理。

## 完整Unity复验

在现有编辑器内刷新程序集后顺序执行两套全量测试，未另开或关闭编辑器。

| 套件 | 结果 | 耗时 | 原始结果 |
| --- | --- | --- | --- |
| EditMode | 111通过、0失败、0跳过、0不确定 | 2.09秒 | [JSON](editmode-results.json) |
| PlayMode | 74通过、0失败、0跳过、0不确定 | 60.68秒 | [JSON](playmode-results.json) |

共185项通过。刷新后generation=7，最终状态为ready/EditMode，未编译、未刷新，见[编辑器状态](editor-final.json)。测试UTC开始时间02:17对应北京时间10:17。

工具的`wait-ready`有旧Unity2022版本诊断限制，实际通过editor/status确认6000.6.2f1刷新完成。PlayMode便利命令在60秒超时后读取同一runId，确认该轮finished及All tests passed；未将超时当作通过，也未另跑一轮混合计数。

## 废案与制作工具

按用户追加要求，从活动工程及GitHub当前版本移除旧企划原件、旧角色287个分层源稿／帧／GIF、专用旧角色生成器、两个旧免费素材压缩包，以及已淘汰语音、未采用MiniMax试作资料、重复对比GIF、测点中间图和真身回血前的计时结果。旧运行图集、旧播放分支与F9/F10还原入口同批提交移除。

有效武器参考、视频输入、地图源稿与用户认可的噬渊B声线继续保留。未提交的废案先可恢复移至忽略的`Temp/retired-2026-10-18/`；旧提交通过Git历史追溯。当前仍被构建器和测试使用的技术场景保留。

战斗房原构建器借用了旧角色生成器的ASE写入函数。本轮提取独立`ase_writer.py`，使战斗房重建不再创建或依赖旧角色目录。旧／新生成器与正式ASE逐字节一致：1920×1344、16层、2帧、30 cels，RGBA像素与标签一致，见[重建验证](ase-writer-validation.json)。

独立复核确认：当前动作36段／387帧、拖尾12段／144帧、像素特效55组／385帧，清单与PNG及meta切片匹配；删除的118个资源GUID无残留引用，4556处贴图子资源fileID匹配。目录检查器改为禁止废案重新进入仓库；8条退休路径、2个旧企划同名文件、缺失meta／孤立meta／缺失权威文件的负面用例均正确拒绝。

## 验证边界

本轮没有重新打包Windows构建，没有人工混音试听、走位实战、完整分辨率或手柄验收。先前两档UI与鼠标、遮挡实机、固定靶Boss计时均保留原日期与范围，不冒充本轮人工试玩。全量测试不代表完整六周Demo、美术质量或战斗平衡已经验收。

## 提交前检查

[仓库检查](layout-check.json)与[UI资源检查](ui-asset-check.json)通过，覆盖目录、493个本地链接、69份开发署名、Unity资产与meta配对、30处UXML绑定和8条废案禁入路径。源码及文档差异检查通过；检查跳过Unity自动序列化文件的惯例尾空格。406份变更文本中的常见凭据格式扫描无命中。
