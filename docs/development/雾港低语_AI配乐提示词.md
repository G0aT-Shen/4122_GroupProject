# 《雾港低语》AI 配乐提示词

开发记录署名：Shen Hanyang

日期：2026-10-18

配套角色配音见[AI神明语音提示词](雾港低语_AI神明语音提示词.md)，包含三神性别、声线、表演、台词与干声交付规格。

这份提示词包保留制作参考与验收规格。探索、战斗、Boss 初相和用户选定的真身参考曲已接入，当前实际曲目、速度和使用范围以[音乐接入记录](../evidence/current/game-music-2026-10-18/README.md)为准；下面的96 BPM共用主题为原提示词目标，不能替代实际成品属性。

2026-10-18 用户试听反馈已成为 Boss 配乐验收标准：必须同时具有**神性、压迫感与神秘感**。首版 MiniMax 候选缺少这三点，已淘汰并清理；后续先做一段可试听小样，以低音管风琴、克制的不协和和声、无词人声织体和仪式打击乐表现神明尺度，达到用户认可后再扩展。不要把此要求泛化到所有探索或普通战斗音乐。

## 先生成主题，再做三个状态

先用探索提示词生成主版本，选出旋律清楚、气质合适的一段，再以它作为战斗和 Boss 版本的音频参考，使用工具提供的延展、变奏、重混功能。工具若支持固定种子，保存并复用种子，但同种子不保证不同提示词仍能保持相同旋律。保存每次生成的提示词、模型版本、种子、参考音频和导出文件。

三个版本应当能听出同一个主题，但有不同的乐器配置、节奏密度和主题呈现：探索留下空间，战斗建立持续推动，Boss 增加压迫与和声厚度。不要把同一首完整歌曲仅靠加音量当作三个状态，也不要分别生成三首无关的歌曲。

如果工具有 “Instrumental” 开关，启用它；Boss 的低声合唱是无歌词的元音／哼鸣音色，可在风格描述中另行指定。若该开关会排除合唱，保留无歌词要求并使用工具支持的合唱音色设置。提示词中的时长、BPM、调性、分轨均是目标，不能代替导出后的核验。

## 短输入框版：直接复制

以下每段均少于 900 个英文字符，适合长度受限的风格输入框。先生成探索主题，再将选定音频作为战斗与 Boss 的共同参考；支持长输入的工具可改用下方三套完整提示词。通用负面提示词另列在文末附近，有独立负面输入框时单独粘贴。

探索短版：

```text
Original exploration loop for Whisper of the Drowned Port, dark maritime fantasy with worn brass machinery and fragile sanity. Lonely, curious, intimate. Fixed 96 BPM, 4/4, D Aeolian, half-time feel. Target 32 bars / 80 seconds. Repeat an 8-bar cycle: Dm(add9), Bbmaj7, Gm(add9), Asus4, 2 bars each; no C-sharp. Optional motif D4-F4-E4-A3 with rests. Sparse low strings, dark pads, soft felted keys, muted pitched clockwork percussion. Subtle evolving voicings, no big build. Seamless return to the opening, no intro, final cadence or fade-out. Leave room at 1.5-5 kHz for attacks and whispers. Controlled bass, natural dynamics. No lyrics, speech, surf, wind, realistic bells or weapon SFX. Export stereo WAV 48 kHz/24-bit if supported; verify tempo, length and loop afterward.
```

战斗短版：

```text
Original combat variation for Whisper of the Drowned Port. Use the supplied exploration audio as reference; preserve its motif, palette and chord boundaries. Fixed 96 BPM, 4/4, D Aeolian. Target 32 bars / 80 seconds. Repeat Dm(add9), Bbmaj7, Gm(add9), Asus4, 2 bars each; no C-sharp. Optional motif D4-F4-E4-A3. Low strings, dark pads, felted keys and muted pitched clockwork percussion; add restrained low drums, bass pulse and small syncopations. Focused tension, distinct rhythmic variation, room between impacts. No heroic climax, trailer drop or cymbal wash. Seamless gameplay loop, no intro or fade-out. Leave room at 1.5-5 kHz; controlled sub bass, no brickwall limiting. No lyrics, speech, surf, wind, realistic bells or weapon SFX. Stereo WAV 48 kHz/24-bit if supported; verify the loop afterward.
```

Boss 短版：

```text
Original boss variation for Whisper of the Drowned Port. Use the same main-theme audio reference; preserve motif and harmonic landmarks. Fixed 96 BPM, 4/4, D Aeolian. Target 32 bars / 80 seconds. Repeat Dm(add9), Bbmaj7, Gm(add9), Asus4, 2 bars each; no C-sharp. Optional motif D4-F4-E4-A3, sometimes an octave lower. Low strings, dark pads, controlled bass, restrained low drums, muted pitched clockwork percussion. Add low wordless humming/vowel choir. Tide-like swells and rhythmic tension, sustainable pressure, distinct arrangement. No intelligible words, speech, trailer drops, shrill strings or harsh jumps. Seamless loop, no fade-out. Leave room at 1.5-5 kHz. No surf, wind, realistic bells or weapon SFX. Natural dynamics. Stereo WAV 48 kHz/24-bit if supported; verify tempo, duration and seam afterward.
```

## 三个版本共用的音乐规格

| 项目 | 目标 |
| --- | --- |
| 速度与拍号 | 固定 96 BPM，4/4；探索采用半拍感，不把实际速度改为 48 BPM |
| 调性 | D natural minor / D Aeolian；避免把 C 升为 C♯ 的属和弦走向 |
| 可选主题动机 | D4–F4–E4–A3，短小、留白，可作节奏变形、移低八度或片段引用 |
| 8 小节和声周期 | Dm(add9) 2 小节 → B♭maj7 2 小节 → Gm(add9) 2 小节 → Asus4 2 小节；最后回到 Dm(add9) |
| 循环目标 | 32 小节；四次 8 小节周期，各有轻微配器变化；理论长度 80 秒 |
| 音色关系 | 低弦、暗色持续音、柔和机械感的有调打击乐构成共同语言 |
| 音效留白 | 1.5–5 kHz 控制持续能量，为攻击提示和神明低语留空间；不要求把这个频段完全挖空 |
| 源文件 | 优先原生立体声 WAV、48 kHz、24-bit PCM，保留动态，不做激进限幅 |
| 可选分轨 | pad+bass、theme、percussion、choir；全部同起点、同长度、同 BPM、同调性 |

Asus4 使用 A–D–E，提供悬置张力而不引入 C♯。如果生成工具难以遵守精确和弦和音高，优先保留同一参考主题、固定速度、低密度编配与自然循环，随后在音频软件中整理和声与小节结构。

## 1. 探索：雾港中的孤独与好奇

用途：入口、行走、观察与休整。让人感到港口深处有秘密，但仍愿意向前。旋律可以记住，存在感保持克制。

可直接复制的英文提示词：

```text
Create an original instrumental exploration music loop for "Whisper of the Drowned Port", a dark maritime fantasy action game with worn brass machinery, quiet faith, and fragile sanity. The mood is lonely, curious, intimate, and quietly unsettling, with a small trace of human warmth.

Use a constant 96 BPM, 4/4, D natural minor / D Aeolian. Keep a half-time feeling without changing the actual tempo. Target 32 bars, approximately 80 seconds at this exact tempo, arranged as four connected 8-bar harmonic cycles: Dm(add9) for 2 bars, Bbmaj7 for 2 bars, Gm(add9) for 2 bars, Asus4 for 2 bars. Return naturally to Dm(add9). Keep Asus4 unresolved until the loop returns; do not introduce C-sharp or a major A dominant chord.

Optionally use a restrained four-note identity motif, D4-F4-E4-A3, with generous rests and subtle rhythmic variation. Introduce it in muted low strings or soft felted keys. Use sparse low strings, warm dark pads, a restrained bass line, and occasional soft pitched percussion with a felted, clockwork-like tone. This is musical percussion, not realistic machine sound effects. No drum groove is needed beyond a very quiet pulse. Keep the arrangement sparse and evolving through register and voicing, not through a dramatic build.

Compose as a seamless gameplay loop, not a verse-chorus song. Start inside the musical texture, without a cinematic introduction. Let the final suspended harmony flow back to the opening tonic; no final cadence, fade-out, silence, or ending crash. Preserve reverb continuity across the loop boundary.

Leave generous spectral space around 1.5-5 kHz for gameplay attacks and spoken whispers. Use controlled low end, restrained upper strings, natural dynamics, and no brickwall limiting. No lyrics, spoken lines, vocal whispers, ocean surf, wind, realistic distant bells, weapon sounds, or other baked-in environmental sound effects. No imitation of existing music or named artists.

If supported, deliver stereo WAV at native 48 kHz / 24-bit, plus optional aligned stems named pad_bass, theme, percussion, and choir if present. All stems must share the exact start, duration, tempo, and key. The 32-bar duration and seamless boundary are production targets to verify after generation, not reasons to add silence or truncate a musical phrase.
```

## 2. 战斗：机械节律推动玩家行动

用途：普通战与精英战。基于已选探索主版本增加脉冲和低鼓，保留攻击反馈的辨识度；不要用整段高频弦乐或连续大鼓填满空间。

可直接复制的英文提示词；上传探索参考音频后使用：

```text
Create an original combat variation of the supplied exploration theme for "Whisper of the Drowned Port", a dark maritime fantasy action game with worn brass machinery and fragile sanity. Preserve the reference theme's melodic identity, tonal palette, and harmonic landmarks. The mood is focused, tense, physical, and controlled rather than heroic. If no audio reference is available, use D4-F4-E4-A3 as a short recurring identity motif with clear rests.

Use a constant 96 BPM, 4/4, D natural minor / D Aeolian. Target a 32-bar gameplay loop, approximately 80 seconds at this exact tempo. Use four connected 8-bar cycles: Dm(add9) for 2 bars, Bbmaj7 for 2 bars, Gm(add9) for 2 bars, Asus4 for 2 bars, returning to Dm(add9). Retain the same chord-boundary positions as the reference. Do not introduce C-sharp or replace Asus4 with a major A dominant chord.

Retain dark low strings, warm restrained pads, soft felted keys, and pitched percussion with a muted clockwork character. Add restrained low toms, dry soft-edged drums, and a measured bass pulse. Use small syncopations and short low-string answers to create forward motion. Develop the shared theme in fragments and rhythmic variation instead of repeating the exploration arrangement unchanged. Keep percussion controlled, with rests that let individual combat impacts speak. Avoid continuous high-string ostinatos, cymbal wash, huge sub drops, and trailer-style drums. No choir is necessary.

Compose a stable combat loop with subtle orchestration changes across the four cycles. No verse-chorus form, long introduction, breakdown into silence, giant drop, victory fanfare, final crash, or fade-out. The final Asus4 should connect smoothly to the opening Dm(add9), with natural reverb continuity at the loop boundary.

Leave space around 1.5-5 kHz for weapon attacks and spoken whispers. Keep the low end controlled, preserve natural dynamics, and avoid brickwall limiting. No sung lyrics, spoken lines, vocal whispers, surf, wind, realistic distant bells, weapon sound effects, or baked-in environmental ambience. Create original music without imitating named artists or existing game scores.

If supported, deliver native stereo WAV at 48 kHz / 24-bit and optional aligned pad_bass, theme, and percussion stems. Every stem must share the exact start, duration, tempo, and key. Treat 32 bars, exact tempo, and a seamless loop as targets requiring verification after generation; do not pad with silence or cut through a phrase to force the duration.
```

## 3. Boss：潮汐般的压迫与失控边缘

用途：Boss 战。增加低音区的无词合唱和节奏张力，让危险感变大；不要变成另一首史诗预告片音乐。

可直接复制的英文提示词；上传同一主题参考音频后使用：

```text
Create an original boss-battle variation of the supplied main theme for "Whisper of the Drowned Port", a dark maritime fantasy action game about worn brass machinery, unsettling gods, and fragile sanity. Preserve the reference's recognizable melodic identity, harmonic landmarks, and intimate dark tone. Convey immense pressure and ritual tension, not triumphant spectacle. If no reference audio is available, use D4-F4-E4-A3 as a short recurring motif, sometimes displaced into a lower octave.

Use a constant 96 BPM, 4/4, D natural minor / D Aeolian. Target a 32-bar loop, approximately 80 seconds at this exact tempo. Use four 8-bar harmonic cycles: Dm(add9) for 2 bars, Bbmaj7 for 2 bars, Gm(add9) for 2 bars, Asus4 for 2 bars, then return to Dm(add9). Keep the chord changes aligned with the exploration and combat versions. Maintain the suspended A-D-E chord without C-sharp or a major A dominant chord. Create tension through voicing, register, pedal tones, and rhythm rather than changing the mode.

Use low strings, dark pads, controlled bass, restrained low drums, and felted pitched mechanical-style percussion. Add a low nonverbal choir using wordless hums or open vowels only: no lyrics, intelligible language, chanting text, or spoken whispers. Let the choir support the harmony without becoming a lead vocal. Build tide-like rhythmic tension through slowly swelling layers, measured accents, and small changes in density while keeping the pulse fixed. Quote and reshape the shared theme clearly enough to connect this boss to the same world. Make this a distinct boss arrangement, not just a louder copy of the combat loop.

Keep intensity sustainable for repeated gameplay. No enormous trailer drops, shrill string clusters, aggressive cymbal wash, abrupt loudness jumps, ending crash, fade-out, or long intro. Arrange the final suspended harmony and reverb tails so they flow naturally back to the opening tonic at a bar boundary.

Preserve space around 1.5-5 kHz for combat warnings and spoken god whispers. Control sub bass, leave dynamic headroom, and avoid brickwall limiting. Do not include ocean surf, wind, realistic distant bells, weapon effects, or any baked-in environmental ambience. All music must be original, without copying existing scores or named artists.

If supported, export native stereo WAV at 48 kHz / 24-bit plus aligned pad_bass, theme, percussion, and choir stems. Use identical start points, duration, BPM, and key across stems. Treat the exact 32-bar length and seamless loop as production targets to check and edit afterward, not guarantees produced by this prompt.
```

## 通用负面提示词

支持独立 Negative Prompt 的工具可粘贴以下内容；不支持时，将其作为主提示词末尾的限制说明。Boss 允许无词低声合唱，因此这里不使用笼统的 “no vocals”。

```text
Sung lyrics, intelligible words, spoken dialogue, vocal whispers, chanting text, lead vocals, verse-chorus pop song structure, dramatic cinematic intro, long breakdown, victory fanfare, trailer drop, massive impact hit, harsh loudness jump, piercing high strings, bright cymbal wash, excessive sub bass, distorted bass wall, brickwall limiting, clipping, constant busy orchestration, tempo drift, meter changes, C-sharp leading tone, major A dominant cadence, unrelated new theme, abrupt ending, fade-out, silent padding, baked-in surf, wind, realistic distant bells, weapon sounds, chain rattles, footsteps, environmental sound effects, imitation of named artists or existing game music.
```

## 导出与循环整理

1. 优先下载工具可提供的最高质量源文件。原生 48 kHz／24-bit WAV 最合适；如果只支持较低规格，保留原始文件，工程内转换只能统一格式，不能恢复已经损失的细节。
2. 在音频软件中确认实际为 96 BPM、4/4，检查 D Aeolian 的主音与和声。32 小节 × 4 拍 × 60 ÷ 96 = 80 秒；48 kHz 下对应 3,840,000 个采样帧。生成文件不一定刚好达到这个长度，按真实小节整理，必要时重新生成或制作统一工程，不要为凑秒数截断尾音。
3. 选定 32 小节后，在小节边界制作真正的循环。持续音和混响需要将尾部绕回起点或作短交叉淡化；可额外保存带自然尾音的非循环源文件。至少连续试听三次循环，确认没有点击、掉拍、突然变薄或音量抽动。
4. 需要状态切换时，以同一工程的共同小节线为准。分轨全部从第 1 小节起导出，静音段也保留占位；起点、总长度和节拍必须一致。不要单独裁切每条分轨到第一处有声的位置。
5. 建议文件名：`whisper_harbor_explore_96_Dm_loop.wav`、`whisper_harbor_combat_96_Dm_loop.wav`、`whisper_harbor_boss_96_Dm_loop.wav`。分轨在末尾追加 `_pad_bass`、`_theme`、`_percussion`、`_choir`。工具不支持分轨时，先交付立体声版本，后续分离质量需重新试听。

## 验收目标

| 检查项 | 合理的验收标准 |
| --- | --- |
| 共同主题 | 不看文件名，也能听出三个版本来自同一个主题；状态之间的配器和节奏差异明显 |
| 固定速度 | 96 BPM 节拍网格覆盖整段；开头、中间、结尾都不持续漂移 |
| 循环结构 | 整理后的 32 小节循环为 80 秒，至少连播三轮无点击、突兀接缝和多余静音 |
| 调性与和声 | 主音为 D，共用和声边界基本对齐；无意外 C♯ 属和弦破坏自然小调语气 |
| 音量与动态 | 建议初始交付约 −20 至 −16 LUFS-I，真峰值不高于 −3 dBTP；这是便于混音的起点，不靠重限幅硬凑数值 |
| 状态切换 | 在相同播放增益下，版本间整体响度差先控制在约 2 LU 内；Boss 的压迫主要由编配产生，最终以实际游戏混音为准 |
| 游戏信息清晰 | 与挥击、命中、钩锁及三神低语同时试听，能辨认攻击起点和低语内容；需要时降低音乐或局部 EQ |
| 内容干净 | 无歌词、说话或直接复制的作品；无烘焙进 BGM 的海潮、风声、远钟、钩锁等游戏音效 |
| 分轨一致 | 若交付分轨，全部同起点、同长度、同 BPM、同调性；相加后没有明显缺失、重复乐器或分离伪影 |

海潮、远钟、机械钩锁与三神短低语由 Unity 中独立的声音系统控制，BGM 留出空间即可。生成工具若无法保持节拍、主题、和声或分轨一致性，先保留最好的主主题，再通过同源变奏和音频编辑整理，不将提示词里的目标写成已经完成的验证结果。
