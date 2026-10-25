# 英文数据文本翻译

> 开发记录署名：Shen Hanyang

日期：2026-10-25。

`Assets/_Project/Resources/Localization/en_narrative.json` 包含 596 个精确中文原文到英文的映射。保留原始中文数据、剧情 ID、条件与语音身份，不重写已有剧情内容。

覆盖范围：当前 `Narrative/catalog.json` 的完整档案、对白与说话者；`doctor_records.json` 的医师记录话题；`Week3Blessings.json` 的 18 个赐福名与效果；当前对白目录的全部 480 条文本映射，其中 401 条有词对白、79 条噬渊无词配音字幕。`investigation.json` 仅包含 ID、坐标与条件，无须翻译。音频资源中的历史授权原话、来源说明和生产参数属于制作记录，不作为玩家英文文本改写。

英文专名沿用现行 GDD：`The Kindled Sun`、`The Muted Night`、`The Devouring Maw`、`The Drowned Bishop`、`Nate Ward` / `Nathaniel Elias Ward`。NPC 名字使用 `Husk` 与 `Raven`。对白中按英语句法使用不带冠词的神名；专名显示映射保留 `The`。游戏标题由 UI 表采用 `Whisper of the Drowned Port`。

调查文本保留证据边界：病案不等于死亡证明，管声不等于活人答话；断腕蜡模对应腕箍，旧拓片的指根部分另对门闩；人行门与听窗分别记录，封窗不等于开门或代替父亲。档案的段落和换行数量与中文原文一致，语音字幕精确对应英文合成计划。

六条配音代表小样与语音制作脚本采用相同英文稿。全量语音计划读取完毕后未再修改其对白译文。UI 表中重复的 NPC 对白已同步到同一译文，避免显示与配音不一致。

复验命令：`py tools/localization/audit_data_translations.py --report docs/evidence/current/english-localization-2026-10-25/data-translation-audit.json`。当前结果为 596/596 数据字符串、480/480 语音文本与说话者覆盖；无重复源键、跨表译文冲突、英文残留汉字或占位符差异，数据长文换行一致。

该检查确认数据覆盖与格式，不等于实机排版、逐句配音听感或人工完整通关通过；实机和音频结果由本轮对应验证记录说明。
