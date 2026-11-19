# P1攻击透明资源与帧映射

> 开发记录署名：Shen Hanyang · 2026-11-19

用户生成三片：4341横扫、7074突刺、9419施法。原片保存于上级videos目录；原始完整解码与时间戳见上级video-ingest.json。

此处9个目录保存168张透明PNG，配套source-map.json记录每张输出所用的原片帧号、透明边界与动作阶段。`null`帧号表示精确复用当前实机同向待机图，以固定母画布放置作为首尾种子。

512²、PPU96、母画布根点(256,364)，对应Unity自下而上的Pivot(256,148)。与原移动素材相同比例，扩大透明画布以保留伸展武器与原片刀光。Point、无压缩、无MipMap，W在运行时镜像E。

clips.json是运行时动作分段清单，副本安装到Assets/_Project/Resources/BishopP1Attacks。横扫每向19帧、突刺17帧、施法20帧；分别用约12fps的密度保留蓄力、有效动作和收势。源片动作已按实际时机重定时，不能把输出帧号简单除24作为游戏时间。

用户明确保留已有刀光，横扫源弧光随本体同步显示，不另叠刀光。祷弹由游戏独立产生。品红与饱和绿溢色已清理；骨杖和肢体的原始生成细节变化仍保留。

重建工具：tools/process_bishop_p1_attacks.py，先inspect完整解码，再process处理与复制。正式房实机证据见docs/evidence/current/bishop-p1-attacks-2026-11-19/README.md。
