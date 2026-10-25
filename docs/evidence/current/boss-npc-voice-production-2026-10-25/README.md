# Boss与NPC正式配音及接入

> 开发记录署名：Shen Hanyang

日期：2026-10-25，Asia/Shanghai。用户先回复「bba」选定声线，随后授权「给他们的台词都配音然后接入吧」。本轮已制作并接入当前实际游戏中三位角色的全部42条独立对白；不改写字幕。声线认可记录见[approval.json](../boss-npc-voice-trial-2026-10-25/approval.json)，现行表演依据见[当前标准](../../../development/boss-npc-voice-current-directions.md)。

| 角色 | 用户所选声线 | 新录音 |
|---|---|---:|
| 潮蚀主教·葛哈斯特 | B「溺水后的空壳」 | 32 |
| 骸 · 鸟嘴医师 | B「疲惫而温和的医师」 | 5 |
| 鸦 · 摆渡人 | A「粗粝的老船夫」 | 5 |

合计112.04秒，覆盖当前剧情目录中所有主教发言及NPC实际分支（首遇／死亡后／首胜后／父亲死讯后／封窗后，含登船时的鸦）。依据为当前正式剧情目录与`NpcDialogue`，不把UI按钮、家具说明或档案正文视作新增口述。42个角色／文本组合对应42处发言，完整清单见[production-plan.json](production-plan.json)。

## 生成与资源保护

使用本机Qwen3-TTS-12Hz-1.7B-Base，以获选原始干声和对应准确文本进行ICL声纹延续；未把seed或提示词当作固定声纹。三位各先制作一条扩展小样，自动筛查后再完成其余39条。原始float WAV、制作参数、参考哈希、成品哈希、seed和合成输入分别保留在[raw](raw/)、[metadata](metadata/)与[prepared](prepared/)。未对本轮新增配音变调、变速、叠声或新增混响。

全部成品保持原生24 kHz单声道PCM24；活动语音RMS目标−22 dBFS，最大采样峰值−3.023 dBFS，4倍重采样估计真峰值最高−2.993 dBFS。参考声纹余弦相似度最低0.97092，仅作为筛查指标。42条经本机SenseVoice转写检查，其中3条另以faster-whisper medium复核；无预填预期文本提示。转写以无声调拼音距离辅助比对，不能证明声调或表演合格。逐条记录见[asr](asr/)与[技术检查](technical-verification.json)。

正式资源位于`Assets/_Project/Resources/Audio/Dialogue/`，精确绑定角色与当前台词。原有265个映射完整保留，合并后307个。原对白WAV、三神原音和获选参考原音保持原哈希，获选试听版也再次校验。旧manifest以[原快照](previous-manifest.json)对照[保护清单](protected-originals.json)；正式manifest的变化来自新增42个映射。[发布记录](publication.json)和[最终审计](integration-verification.json)记录本轮结果。

制作工具为`Tools/dialogue_voices/boss_npc.py`（盘点／发布）、既有`generate.py`（合成）和`verify_boss_npc.py`（转写筛查）。已发布项目不要直接重复执行`prepare`或`publish`：原始清单保护用于防止覆盖既有制作。可单独运行本目录[最终审计脚本](recipe/final_audit.py)复查当前资源。

## 播放接入

主教沿用现有剧情对白播放，切句即切换对应录音，死亡和重开清理。NPC打开专属立绘会面时开始配音，使用现有单一语音源和对白音量；独立NPC播放状态避免被家中调查字幕的隐藏暂停误伤。战斗时间暂停时可正常讲话，菜单遮挡暂停；进入详情、取消、关闭、禁用或离家会清理。NPC暂时打断的调查对白保留播放位置，结束后依据字幕可见状态恢复。

本轮修改`HarborSoundscape.cs`、`HomeFacilityController.NpcConversation.cs`和`HomeFacilityController.cs`，并补充资源及相关运行测试；不新增并行语音源。主教立绘依照之前要求继续留空。

## 验证与实际输出

Unity 6000.6.2f1，CLI实测结果：

| 检查 | 最终结果 | 范围与原始记录 |
|---|---:|---|
| EditMode | 5/5，0失败／跳过／未定 | 精确查找、冲突、307个映射加载、主角／缄夜及主教分支覆盖；[结果](unity-editmode.json) |
| PlayMode | 20/20，0失败／跳过／未定 | `DialogueVoicePlayModeTests`、`HomeNpcConversationPlayModeTests`、`BossModalDialoguePlayModeTests`；[结果](unity-playmode.json) |
| 最终文件审计 | 通过 | 当前台词盘点、42份原音／成品／发布／转写哈希、原265映射与271项保护记录；[结果](integration-verification.json) |

运行测试包括NPC五种剧情状态与登船台词精确匹配、正式医师交互和鸦登船会面、NPC抢占与恢复调查句、静音、遮挡及详情／关闭／禁用清理，主教→主角→主教换句与死亡清理。以上为针对性测试，不作为全量项目测试或与历史轮次累计。

另使用隔离临时档案，从正式医师交互、实际登船与Boss进房触发录音，采样`AudioListener.GetOutputData`最终输出；临时静音其他音源以识别对白信号，并在`finally`恢复。Boss通过脚本跳转进房，并非人工逐房游玩。采样窗口仍处于对白暂停战斗时间，音频采样位置持续推进。

| 正式触发窗口 | AudioListener窗口RMS最大值 | 结果 |
|---|---:|---|
| 骸：改造前会面 | 0.108614 | 有实际最终输出 |
| 鸦：登船会面 | 0.090440 | 有实际最终输出 |
| 鸦：对白音量0对照 | 0 | 静音生效 |
| 主教：进房首句 | 0.057817 | 有实际最终输出 |

上述量值为线性RMS窗口读数，不是响度评分或主观试听。非静音时对白设置1、源增益0.707946、Listener增益1。详见[输出汇总](runtime-output-probe.json)、[逐窗口数据](runtime-output-windows.json)及[采样脚本](recipe/runtime-output-probe.cs.txt)。

画面检查：[医师](doctor-runtime.png)、[实际登船的鸦](ferryman-runtime.png)、[测试中完整淡入的主教对白](bishop-dialogue-runtime.png)。`bishop-runtime.png`为早于对白面板完成淡入的采样，仅保留过程，不作为对白布局证据。

独立只读复核由`/root/review_boss_npc_voice`完成，独立盘点与计划一致，未发现明确NPC生命周期缺陷；提出的部分发布失败后不能续跑、旧测试仍限于两位角色的问题均已修正。发布现在允许复用同哈希成品并保留`.meta`，遇到不同内容仍拒绝覆盖；旧测试已扩展并在上述最终运行中通过。

## 恢复与验收边界

采样前后实际对白音量与总音量均为100%；保留本机当前偏好，不将10月24日历史80%设置重新写回。本轮临时音量0对照已恢复，默认档案路径、叙事启用／开始菜单开关与Listener状态恢复；已退出Play Mode，Playable场景无脏改动、无编译中状态。原始最终状态见[final-editor-state.json](final-editor-state.json)。

已完成资源、文本覆盖、自动语音筛查、针对性运行、实际最终混音信号和上述画面检查。未逐句人工试听、未人工完成正常一局、未重新打包Windows Player。用户已认可三条参考声线；新增42条的自然度、情绪、读音与在游戏中的混音体验仍需听感验收，自动转写与声纹相似度不能代替这项判断。
