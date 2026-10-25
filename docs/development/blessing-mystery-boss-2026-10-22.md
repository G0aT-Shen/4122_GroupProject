# 赐福交锋、Boss 对白与本章谜底 · 2026-10-22

> 本文是多局分期前的制作记录。主线门槛、重复／死讯／封窗后对白以[多局实装稿](story-walkthrough-multirun-2026-10-22.md)为当前依据；首胜已不能补齐全部终章物证。

开发记录署名：Shen Hanyang。正式文本位于 `Assets/_Project/Resources/Narrative/catalog.json`，场景线索门槛位于 `investigation.json`。

## 当前验收标准

本局真正接受另一位神的首份赐福后，在获得反馈后追加专属对话。已有一神时有六种有方向的组合，已有两神时有三种最后加入者对白。初遇、命名和原有剧情会面仍发生在选卡前；只是浏览、取消、认识名字均不算接受。追加对话逐句继续或收起，不撤销赐福、不额外扣理智、不推进永久会面和名讳；同神重复领取不触发。San 归零、死亡、回家、切房、新局须清理呈现。

Boss 与奈特共五组二十句，按实际入场、已知死亡记录后的返场、P2、真身和临终触发。对白使用非模态字幕，不暂停战斗；逐句自动计时，也可点继续。菜单遮挡时冻结计时，新阶段清掉前阶段未读对白，归家或离开 Boss 房后清理。Boss 立绘专用 RawImage 留空且关闭渲染，边框保留；未制作或替用 Boss 立绘。新增对白均未制作配音，不挪用已有三神录音。

## 作者确定的谜底

手记作者埃利亚斯·沃德是奈特的父亲兼调查导师，已死于内侧听室。主教利用被征用港民持续聆听和接诵，维持通往现世的局部通道。父亲破坏征用名单，并从里面用义肢铆死人行门、锯断内柄，阻止后来人接替；外侧听窗却被主教座下卡件保持开启。奈特以家书、独立指导记录、教区封签、验视册和相同燕尾补焊确认身份、死亡和最后行为，战后抽开卡件，让坠铁带动铜片关闭听窗；人行门保持封死，管内残响停止。

这是明确的人类层答案。三段原残章、命名原句、父亲不出场与不可靠见闻仍保留；诸神本体、完整动机和死亡回归机制不由此解释。三神分别索取注视、声音与应答、身体，不写成共同计划或同一神。旧末段中“仍不知道书写者是谁”等否定调查结果的措辞已改为前后均成立的回望。

## 线索与现场动作

新增十二条物证，覆盖入口、普通/精英、休整、赐福、商店/宝箱及 Boss 房。漏掉的五种原记录和新增支路物证可在战后调查主教扣物区补齐，不要求先死亡读到残章。战胜并结算赐福后，可选“调查遗留物”继续走动；R 归岸，保留档案。调查点放在真实可走且连通的位置，互相及奖励、出口保持距离，出现后固定位置。

最终交互只在证据齐备和战后出现。保存失败时仍可重试，绝不进入后台补记队列。保存成功后先展示独立卡件抽离、坠铁落下、铜片位移和固定人行门；铜片落定时停止专用无词管腔声，之后才打开结果档案。已闭合状态重载恢复；物件为可替换的简易程序化像素表现，尚未制作完整最终美术。

### 旧案卷里的家书

`evidence_father_letter` · entrance / rest · 前置：home_clocktower_sketch

‘给奈特，我的儿子。’信封边缘磨白了。
落款是埃利亚斯·沃德，末笔向里收。

### 旧调查证的附页

`evidence_apprentice_record` · entrance / rest · 前置：evidence_father_letter

‘指导人：埃利亚斯·沃德。’骑缝印压住奈特的名字。
义肢拓片的指根，留着燕尾补焊。

### 账页下面的衬纸

`evidence_port_carbon` · entrance / combat / shop · 前置：evidence_catch_ledger

揭下的衬纸上，船员姓名还在。
姓名旁压着‘礼拜堂留听’，墨从上页透来。

### 名牌背面的铜印

`evidence_seat_tag` · combat / elite · 前置：evidence_missing_register

名牌背面，压着窄凳和钟的印。
皮绳夹着铜屑，刻痕比名字更深。

### 医师记录的压痕

`evidence_bell_case_sheet` · rest · 前置：evidence_medical_notes、evidence_port_carbon

‘港外来客’旁，也圈着同样的指缝。
登记日被划掉，纸背压着‘闻钟时’。

### 留听座席簿

`evidence_choir_roster` · elite / blessing · 前置：evidence_port_carbon、evidence_seat_tag

座席栏写着‘留听’、‘接诵’。
那些船员姓名，都压着名牌背面的铜印。

### 钟座下的铜管

`evidence_bell_manifold` · elite / boss · 前置：evidence_choir_roster

座下的铜管，汇进钟座的空腔。
钟舌停了，管口仍传来断续的复诵。

### 教区扣存的断刃

`evidence_confiscated_blade` · shop / treasure · 前置：evidence_apprentice_record、evidence_catch_ledger、evidence_missing_register、evidence_choir_roster

封签记着‘埃利亚斯·沃德毁册’，教区印还在。
岔口断刃贴上旧页，刮痕里正缺那一点。

### 灯后的窄听窗

`evidence_listening_lamp` · boss · 前置：evidence_chapel_margin、evidence_bell_manifold

灯托后面，没有供人穿过的门。
窄窗里伸出铜管，管口朝着礼拜堂。

### 听室验视册

`evidence_listening_death_register` · boss · 前置：evidence_father_letter、evidence_apprentice_record、evidence_port_carbon、evidence_bell_case_sheet、evidence_confiscated_blade

船员名后都是‘亡’字。埃利亚斯·沃德：呼吸、脉息皆止。
检验人另有笔迹，封蜡里的断腕模痕缺着燕尾补焊的一角。

### 门内的义肢横闩

`evidence_inner_bolt` · boss · 前置：evidence_apprentice_record、evidence_listening_death_register、evidence_listening_lamp

门闩从内铆死。断腕上的燕尾补焊，贴得上验册蜡模。
外侧没有锁孔。内柄被锯断，碎屑积在门里。

### 外侧的闭听铜片

`evidence_listening_seal` · boss · 前置：evidence_inner_bolt、evidence_bell_manifold、evidence_confiscated_blade

卡件抽开，坠铁沿槽落下。
窗内的尾音断了，人行门的闩纹丝不动。

## 第二与第三神交锋全文

### `sun_after_night` · 已持有 MutedNight

- **KindledSun**：这层冷，贴得倒紧。
- **奈特**：我借祂的东西，没答应归祂。
- **KindledSun**：祂也用了那个“借”字？

### `sun_after_maw` · 已持有 DevouringMaw

- **KindledSun**：那股腥气，先你一步到了。
- **奈特**：你认得祂。祂想拿的，你也想拿？
- **KindledSun**：你已经走到我面前了。

### `night_after_sun` · 已持有 KindledSun

- **MutedNight**：有点烫。那位把光留得太近。
- **奈特**：你也要看我的手？我没有替祂藏着。
- **MutedNight**：我听的是你，不是祂的火。

### `night_after_maw` · 已持有 DevouringMaw

- **MutedNight**：你喉咙里，像是还压着一声低吟。
- **奈特**：低吟在耳边。喉咙还是我的。
- **MutedNight**：祂留的痕迹，比你说话还响。

### `maw_after_sun` · 已持有 KindledSun

- **DevouringMaw**：热气挡着。下面还是肉。
- **奈特**：那道光没把我交给你。
- **DevouringMaw**：你已经到我嘴边了。

### `maw_after_night` · 已持有 MutedNight

- **DevouringMaw**：皮上那点冷，遮不住腥味。
- **奈特**：我没藏。也没打算给你。
- **DevouringMaw**：脚步倒没停。

### `sun_after_both` · 已持有 MutedNight / DevouringMaw

- **KindledSun**：这层冷里，还有没散的腥气。
- **奈特**：你都认得。我也没把自己许给谁。
- **KindledSun**：你手上，倒没给自己留块干净地方。

### `night_after_both` · 已持有 KindledSun / DevouringMaw

- **MutedNight**：火声底下，还压着那阵低吟。
- **奈特**：我听着。可这张嘴，还不归祂们。
- **MutedNight**：那句“不归”，你说得很轻。

### `maw_after_both` · 已持有 KindledSun / MutedNight

- **DevouringMaw**：冷的裹着烫的。里面还是肉。
- **奈特**：我不是祂们推到你嘴边的东西。
- **DevouringMaw**：你自己来的。

## Boss 与奈特对白全文

### BossDialogueArrival

- **潮蚀主教**：手记带来了。人没有回来。
- **奈特·沃德**：字在你座前。写字的人呢？
- **潮蚀主教**：这里坐过的人，不再点名。
- **奈特·沃德**：那我就从空行查起。

### BossDialogueDefeated

- **潮蚀主教**：别……停下。
- **奈特·沃德**：钟舌已经不动了。
- **潮蚀主教**：还在……听。
- **奈特·沃德**：那就查管口。

### BossDialoguePhase2

- **潮蚀主教**：钟还没停。你已经喘了。
- **奈特·沃德**：这些空凳，原先坐的是谁？
- **潮蚀主教**：他们有过自己的声音。
- **奈特·沃德**：现在只剩你替他们说。

### BossDialogueReturn

- **潮蚀主教**：你还攥着那几页。
- **奈特·沃德**：验视册上有他的名字。别再让我等他开口。
- **潮蚀主教**：你听得见的，可不只活人。
- **奈特·沃德**：我听的是管口。

### BossDialogueTrueForm

- **潮蚀主教**：别看我的嘴。
- **奈特·沃德**：嘴停了。声音还在。
- **潮蚀主教**：你不是也在听。
- **奈特·沃德**：听见，不算答应。


