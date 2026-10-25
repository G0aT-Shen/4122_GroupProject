# 噬渊废案清理

开发记录署名：Shen Hanyang。日期：2026-10-25。

用户最终认可卡戎版并要求：“我觉得效果比我自己生成的号，你删除掉废案吧”。已直接删除 1956 个废弃文件，共 1,923,046,271 字节，约 1.791 GiB；没有创建重复音频备份。

| 清理类别 | 文件数 | MiB |
| --- | ---: | ---: |
| Qwen/AudioLDM初始试音 | 12 | 5.24 |
| 被否决Base扩展、重试、旧源备份与交付包 | 289 | 115.55 |
| 修正试音 | 11 | 1.98 |
| 当前批次previous中的旧Qwen音频 | 79 | 12.46 |
| ElevenLabs猫感供稿副本与剪辑 | 87 | 53.20 |
| 更早噬渊独立音源 | 3 | 1.89 |
| 退役的三个生成脚本 | 3 | 0.04 |
| 退役脚本缓存 | 2 | 0.05 |
| 专用AudioLDM模型与依赖 | 1470 | 1643.55 |

保留当前卡戎111条原始录音、111条增益整理稿及其元数据、26段采用来源、79处游戏资源和当前交付ZIP。全部480条运行时映射与WAV/meta，以及燧日/缄夜认可来源和Sun供稿目录，纳入删除前后哈希核对。

共享Qwen、ASR模型及运行环境仍用于其他角色，保持保留。原Hades安装目录和用户桌面文件不在删除范围。少量历史JSON/MD/CSV/meta保留：当前卡戎prepare仍读取旧production-plan.json，verify仍读取previous/maw/*.wav.meta；保留这些依赖避免破坏重建与GUID验证。

旧音频已经删除，因此旧试听与音频回滚不再可用；历史README已标明。清理按deletion-plan.json逐文件校验绝对路径、目录边界、重解析点、大小与SHA256后，以PowerShell LiteralPath删除。

详细文件清单与哈希见 `deletion-plan.json`，删除结果见 `deletion-result.json`，保留文件哈希见 `protected-files.json`，最终验证见 `verification.json`。
