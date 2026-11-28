# Boss 与 NPC 当前声线标准

> 开发记录署名：Shen Hanyang

更新：2026-10-28。中文角色采用用户B／B／A选择；英文主教另用获选英文B。试音前建议、暂停扩展状态及中途307条覆盖数已被当前完整目录取代。

| 角色 | 中文认可声线 | 后续表演要求 |
| --- | --- | --- |
| 潮蚀主教·葛哈斯特 | B「溺水后的空壳」 | 偏薄、沙哑、空冷，身体衰败而意识清醒；保留清楚人声与布道者重音，不追加怪物变声或水下滤音 |
| 骸 | B「疲惫而温和的医师」 | 中低、温润、有轻微年龄纹理；耐心而疲倦，关切藏在检查和叮嘱中，判断干脆，不慈祥说教 |
| 鸦 | A「粗粝的老船夫」 | 低音粗粝、沙哑松弛，熟悉潮汐与来去；略慢但句内自然流动，谈到失去的人收起闲散，不主动解释或安慰 |

中文获选参考、对应文本和SHA256见[认可记录](https://github.com/G0aT-Shen/4122_GroupProject/blob/67889d918b86311a437a171ee5157693e683c9e9/docs/evidence/current/boss-npc-voice-trial-2026-10-25/approval.json)。父亲不出场，不能据旧设定新增父亲或缄默合唱配音。

英文初版主教与骸过于相似，用户否决后明确选定B「空冷布道者」并授权扩展。正式32条英文主教以该英文原始干声和准确英文文本作Base ICL参考，中文主教B不变。不得恢复已否决的中文ICL英文声线，不通过变调、怪物或水下效果制造角色差异。英文认可、原音与哈希见[英文B记录](https://github.com/G0aT-Shen/4122_GroupProject/blob/67889d918b86311a437a171ee5157693e683c9e9/docs/evidence/current/english-voices-2026-10-25/bishop-revision/approval.json)。

正式扩展使用本地Qwen3-TTS Base和获选原音，原生24kHz单声道PCM24干声，不变调、不变速、不加缄夜空间效果。改词须同步更新精确角色／原文映射。医师记录话题已追加奈特、骸各7句；初页／压痕齐备时按8／14句呈现，来源为Narrative/doctor_records.json。

主教随剧情句切换；NPC立绘会面开始播放，进入详情、取消、关闭、禁用或离家清理。菜单遮挡暂停，会面不依赖战斗时间倍率；暂时打断的调查对白保留原位置再恢复。最新通路和混音要求见[角色配音标准](local-dialogue-voice-current-standards.md)。

声线选择授权不等于每条扩展听感均通过。内容、声纹和实际输出检查见[制作接入](https://github.com/G0aT-Shen/4122_GroupProject/blob/67889d918b86311a437a171ee5157693e683c9e9/docs/evidence/current/boss-npc-voice-production-2026-10-25/README.md)、[医师核对](https://github.com/G0aT-Shen/4122_GroupProject/blob/67889d918b86311a437a171ee5157693e683c9e9/docs/evidence/current/archive-documents-doctor-2026-10-25/README.md)及[完整英文制作](https://github.com/G0aT-Shen/4122_GroupProject/blob/67889d918b86311a437a171ee5157693e683c9e9/docs/evidence/current/english-voices-2026-10-25/README.md)；自然度、情绪、辨识度与读音仍需试听。
