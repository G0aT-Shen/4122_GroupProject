# 《雾港低语》动画制作清单、提示词与参考图

> 开发记录署名：Shen Hanyang。2026-10-20。当前代码与资源核对，不把制作规划写成已完成。

## 当前结论与本轮追加要求

- 主角能自由斜向移动，移动向量已限幅；视觉仍只有f/b/s三套，左侧镜像，45°斜向会套正/背/侧图。**八向移动功能存在，真正八向动作没有完成。**
- 现有12动作×3实画方向＝36 clips / 387帧。新方案以E/NE/N/NW/W/SW/S/SE独立方向定帧接入，保持机械左臂归属；先做右下行走样本，不把旧镜像当最终八向。
- 过场已有“登船→船上交谈→3.6秒离岸→黑场抵达”，并非完全没有；但专用登船/落座/撑桨动作、镜头连接和Boss形态转化还欠缺。
- 用户追加的关间过渡、神明徽记和选取、新怪刷新预告列入P0制作清单。现有静态标志、按钮变色、基础赐福VFX不等于这些完整演出。
- 借鉴《哈迪斯》的可读节奏：离场收束→遮罩切房→入场留白→预告开战，清场→奖励→选择→回场。视觉沿用雾港的潮雾、黄铜、垂幕与暗潮；本包参考图均来自本项目，未附《哈迪斯》原作截图。
- 三神立绘已存在并采用，**本包不重做立绘**。徽记以当前燧日v1、缄夜v2、噬渊v2为母题设计；缄夜v2的女性身份和空白面纱持续有效。

## 使用入口

- [分装交付入口](delivery/index.html)：Boss独立3条视频，其余分四份37／36／36／36条，每份包含提示词与所需参考图；静态前置不计视频数。
- [图文预览与可复制提示词](index.html)：按类别筛选，每条同时显示参考图、现状、交付、前置与验收。
- [机器可读完整任务表](tasks.json)、[参考图来源](reference-manifest.json)、[徽记设计说明](sigils/design.json)。
- 每条txt均有完整外观、动作、镜头与交付约束；不需要拼接公共提示。角色动作先上传已认可的目标方向定帧，当前正/背/侧图只作身份参考。
- 本包只交付制作清单、完整提示词和现有参考图；没有生成徽记、主角新八向视频、过场视频或正式特效，也没有接入Unity。

## 建议先做的完整体验样本

右下定帧→右下行走/跑步/冲刺→出口确认→潮雾遮罩换房→入场封门→真实点位预告刷怪→战斗→清场解锁→奖励徽记→神明显现→选卡→接受后徽记入HUD。先把一个房间往返拍完整，再扩展其他方向/房间/神系。

P0/P1表示制作先后，不等于软件缺陷等级。所有时长是建议起点；按真实试玩调整，不能把更长动画当作更高质量。

## 三神徽记：基于立绘的设计提示词

### 燧日｜日轮＋灯杖

从现有立绘的背后日轮提取八枚轮辐，中心采用炽白遮面形，向下延伸短灯杖和灯笼坠。圆形、纵轴、金色层级保持庄严；不使用普通太阳笑脸或火球。

![燧日当前立绘](references/sun-portrait.png)

[静态设计提示词](prompts/I-sun.txt) · [显现](prompts/I-sun-reveal.txt) · [选中](prompts/I-sun-focus.txt) · [确认](prompts/I-sun-accept.txt)

### 缄夜｜空白面纱＋垂幕

从认可v2立绘提取尖拱兜帽、完全空白面纱和两侧下垂帘带；用长而窄的轮廓区别于燧日圆轮，少量黄铜扣呼应衣饰。不画眼睛、鼻、嘴，不泛化成普通月牙；立绘女性身份保持。

![缄夜当前立绘](references/night-portrait.png)

[静态设计提示词](prompts/I-night.txt) · [显现](prompts/I-night-reveal.txt) · [选中](prompts/I-night-focus.txt) · [确认](prompts/I-night-accept.txt)

### 噬渊｜暗腔＋不对称齿弧＋潮纹

提取立绘的大暗腔、下缘长短不齐的六枚齿与底部暗潮卷边；左侧留一处黄铜扣。暗腔留空，拒绝补眼；轮廓有意不对称，不画通用骷髅、眼球或圆形怪脸。

![噬渊当前立绘](references/maw-portrait.png)

[静态设计提示词](prompts/I-maw.txt) · [显现](prompts/I-maw-reveal.txt) · [选中](prompts/I-maw-focus.txt) · [确认](prompts/I-maw-accept.txt)

按用户最新要求，徽记仅提供静态设计与显现/选中/确认动画提示词，参考图使用已有立绘，不生成徽记图。设计方向分别为轮辐凝定、帘幕展开、暗潮齿弧收束；后续制作者须先完成静态形状再扩展动画。

## 八向定义与参考

方向以屏幕为准，不用地图菱形网格的世界轴命名：E右、NE右上、N上、NW左上、W左、SW左下、S下、SE右下。保持现有摄影高度，只转角色；镜头不旋转。移动方向与鼠标瞄准方向需分别处理：八向移动不应强迫主角永远朝移动方向，必要时需要侧移/后退片段。现阶段先完成与朝向一致的移动，另将侧移/后退列为玩法评估项。

![现有三方向与八向缺口示意](references/direction-audit.png)

八向定帧和动作使用同一256×160画布、PPU48、Pivot(0.5,0.175)。8张定帧＋walk/run/dash各8条是首批；攻击/受击/死亡/交互/义肢动作按表继续补，不把仅能八向走路写成全套八向战斗完成。

## 全部制作任务

### 主角八向（32条）

| 编号 | 任务 | 先后 | 现状 | 交付与提示词 |
| --- | --- | --- | --- | --- |
| H01-e | 右向定帧 | P0 | 现有正面/背面/右侧可作身份参考，缺独立八向映射；不能沿用水平镜像冒充机械左臂正确的左向动作 | [keyframe_e.png；256×160](prompts/H01-e.txt) |
| H-walk-e | 右向行走循环 | P0 | 有旧三方向动作可复用节奏，但八向独立素材与接入尚未完成 | [walk_e独立RGBA序列；最终时长服从玩法](prompts/H-walk-e.txt) |
| H-run-e | 右向跑步循环 | P0 | 有旧三方向动作可复用节奏，但八向独立素材与接入尚未完成 | [run_e独立RGBA序列；最终时长服从玩法](prompts/H-run-e.txt) |
| H-dash-e | 右向冲刺闪避 | P0 | 有旧三方向动作可复用节奏，但八向独立素材与接入尚未完成 | [dash_e独立RGBA序列；最终时长服从玩法](prompts/H-dash-e.txt) |
| H01-ne | 右上向定帧 | P0 | 现有正面/背面/右侧可作身份参考，缺独立八向映射；不能沿用水平镜像冒充机械左臂正确的左向动作 | [keyframe_ne.png；256×160](prompts/H01-ne.txt) |
| H-walk-ne | 右上向行走循环 | P0 | 有旧三方向动作可复用节奏，但八向独立素材与接入尚未完成 | [walk_ne独立RGBA序列；最终时长服从玩法](prompts/H-walk-ne.txt) |
| H-run-ne | 右上向跑步循环 | P0 | 有旧三方向动作可复用节奏，但八向独立素材与接入尚未完成 | [run_ne独立RGBA序列；最终时长服从玩法](prompts/H-run-ne.txt) |
| H-dash-ne | 右上向冲刺闪避 | P0 | 有旧三方向动作可复用节奏，但八向独立素材与接入尚未完成 | [dash_ne独立RGBA序列；最终时长服从玩法](prompts/H-dash-ne.txt) |
| H01-n | 上向定帧 | P0 | 现有正面/背面/右侧可作身份参考，缺独立八向映射；不能沿用水平镜像冒充机械左臂正确的左向动作 | [keyframe_n.png；256×160](prompts/H01-n.txt) |
| H-walk-n | 上向行走循环 | P0 | 有旧三方向动作可复用节奏，但八向独立素材与接入尚未完成 | [walk_n独立RGBA序列；最终时长服从玩法](prompts/H-walk-n.txt) |
| H-run-n | 上向跑步循环 | P0 | 有旧三方向动作可复用节奏，但八向独立素材与接入尚未完成 | [run_n独立RGBA序列；最终时长服从玩法](prompts/H-run-n.txt) |
| H-dash-n | 上向冲刺闪避 | P0 | 有旧三方向动作可复用节奏，但八向独立素材与接入尚未完成 | [dash_n独立RGBA序列；最终时长服从玩法](prompts/H-dash-n.txt) |
| H01-nw | 左上向定帧 | P0 | 现有正面/背面/右侧可作身份参考，缺独立八向映射；不能沿用水平镜像冒充机械左臂正确的左向动作 | [keyframe_nw.png；256×160](prompts/H01-nw.txt) |
| H-walk-nw | 左上向行走循环 | P0 | 有旧三方向动作可复用节奏，但八向独立素材与接入尚未完成 | [walk_nw独立RGBA序列；最终时长服从玩法](prompts/H-walk-nw.txt) |
| H-run-nw | 左上向跑步循环 | P0 | 有旧三方向动作可复用节奏，但八向独立素材与接入尚未完成 | [run_nw独立RGBA序列；最终时长服从玩法](prompts/H-run-nw.txt) |
| H-dash-nw | 左上向冲刺闪避 | P0 | 有旧三方向动作可复用节奏，但八向独立素材与接入尚未完成 | [dash_nw独立RGBA序列；最终时长服从玩法](prompts/H-dash-nw.txt) |
| H01-w | 左向定帧 | P0 | 现有正面/背面/右侧可作身份参考，缺独立八向映射；不能沿用水平镜像冒充机械左臂正确的左向动作 | [keyframe_w.png；256×160](prompts/H01-w.txt) |
| H-walk-w | 左向行走循环 | P0 | 有旧三方向动作可复用节奏，但八向独立素材与接入尚未完成 | [walk_w独立RGBA序列；最终时长服从玩法](prompts/H-walk-w.txt) |
| H-run-w | 左向跑步循环 | P0 | 有旧三方向动作可复用节奏，但八向独立素材与接入尚未完成 | [run_w独立RGBA序列；最终时长服从玩法](prompts/H-run-w.txt) |
| H-dash-w | 左向冲刺闪避 | P0 | 有旧三方向动作可复用节奏，但八向独立素材与接入尚未完成 | [dash_w独立RGBA序列；最终时长服从玩法](prompts/H-dash-w.txt) |
| H01-sw | 左下向定帧 | P0 | 现有正面/背面/右侧可作身份参考，缺独立八向映射；不能沿用水平镜像冒充机械左臂正确的左向动作 | [keyframe_sw.png；256×160](prompts/H01-sw.txt) |
| H-walk-sw | 左下向行走循环 | P0 | 有旧三方向动作可复用节奏，但八向独立素材与接入尚未完成 | [walk_sw独立RGBA序列；最终时长服从玩法](prompts/H-walk-sw.txt) |
| H-run-sw | 左下向跑步循环 | P0 | 有旧三方向动作可复用节奏，但八向独立素材与接入尚未完成 | [run_sw独立RGBA序列；最终时长服从玩法](prompts/H-run-sw.txt) |
| H-dash-sw | 左下向冲刺闪避 | P0 | 有旧三方向动作可复用节奏，但八向独立素材与接入尚未完成 | [dash_sw独立RGBA序列；最终时长服从玩法](prompts/H-dash-sw.txt) |
| H01-s | 下向定帧 | P0 | 现有正面/背面/右侧可作身份参考，缺独立八向映射；不能沿用水平镜像冒充机械左臂正确的左向动作 | [keyframe_s.png；256×160](prompts/H01-s.txt) |
| H-walk-s | 下向行走循环 | P0 | 有旧三方向动作可复用节奏，但八向独立素材与接入尚未完成 | [walk_s独立RGBA序列；最终时长服从玩法](prompts/H-walk-s.txt) |
| H-run-s | 下向跑步循环 | P0 | 有旧三方向动作可复用节奏，但八向独立素材与接入尚未完成 | [run_s独立RGBA序列；最终时长服从玩法](prompts/H-run-s.txt) |
| H-dash-s | 下向冲刺闪避 | P0 | 有旧三方向动作可复用节奏，但八向独立素材与接入尚未完成 | [dash_s独立RGBA序列；最终时长服从玩法](prompts/H-dash-s.txt) |
| H01-se | 右下向定帧 | P0 | 现有正面/背面/右侧可作身份参考，缺独立八向映射；不能沿用水平镜像冒充机械左臂正确的左向动作 | [keyframe_se.png；256×160](prompts/H01-se.txt) |
| H-walk-se | 右下向行走循环 | P0 | 有旧三方向动作可复用节奏，但八向独立素材与接入尚未完成 | [walk_se独立RGBA序列；最终时长服从玩法](prompts/H-walk-se.txt) |
| H-run-se | 右下向跑步循环 | P0 | 有旧三方向动作可复用节奏，但八向独立素材与接入尚未完成 | [run_se独立RGBA序列；最终时长服从玩法](prompts/H-run-se.txt) |
| H-dash-se | 右下向冲刺闪避 | P0 | 有旧三方向动作可复用节奏，但八向独立素材与接入尚未完成 | [dash_se独立RGBA序列；最终时长服从玩法](prompts/H-dash-se.txt) |

### 战斗与交互动作（80条）

| 编号 | 任务 | 先后 | 现状 | 交付与提示词 |
| --- | --- | --- | --- | --- |
| H-attack-e | 右向第一击横扫 | P1 | 有旧三方向动作可复用节奏，但八向独立素材与接入尚未完成 | [attack_e独立RGBA序列；最终时长服从玩法](prompts/H-attack-e.txt) |
| H-attack2-e | 右向第二击回钩 | P1 | 有旧三方向动作可复用节奏，但八向独立素材与接入尚未完成 | [attack2_e独立RGBA序列；最终时长服从玩法](prompts/H-attack2-e.txt) |
| H-attack3-e | 右向第三击重砸 | P1 | 有旧三方向动作可复用节奏，但八向独立素材与接入尚未完成 | [attack3_e独立RGBA序列；最终时长服从玩法](prompts/H-attack3-e.txt) |
| H-charge-e | 右向蓄力举杖持姿 | P1 | 有旧三方向动作可复用节奏，但八向独立素材与接入尚未完成 | [charge_e独立RGBA序列；最终时长服从玩法](prompts/H-charge-e.txt) |
| H-charge_release-e | 右向蓄力释放 | P1 | 有旧三方向动作可复用节奏，但八向独立素材与接入尚未完成 | [charge_release_e独立RGBA序列；最终时长服从玩法](prompts/H-charge_release-e.txt) |
| H-hit-e | 右向受击 | P1 | 有旧三方向动作可复用节奏，但八向独立素材与接入尚未完成 | [hit_e独立RGBA序列；最终时长服从玩法](prompts/H-hit-e.txt) |
| H-death-e | 右向倒地死亡 | P1 | 有旧三方向动作可复用节奏，但八向独立素材与接入尚未完成 | [death_e独立RGBA序列；最终时长服从玩法](prompts/H-death-e.txt) |
| H-interact-e | 右向短交互 | P1 | 有旧三方向动作可复用节奏，但八向独立素材与接入尚未完成 | [interact_e独立RGBA序列；最终时长服从玩法](prompts/H-interact-e.txt) |
| H-whirl-e | 右向义肢回旋终结 | P1 | 当前仅f/b/s三方向动作，左向镜像；义肢专用动作未独立制作 | [whirl_e独立RGBA序列；最终时长服从玩法](prompts/H-whirl-e.txt) |
| H-rend-e | 右向义肢撕裂 | P1 | 当前仅f/b/s三方向动作，左向镜像；义肢专用动作未独立制作 | [rend_e独立RGBA序列；最终时长服从玩法](prompts/H-rend-e.txt) |
| H-attack-ne | 右上向第一击横扫 | P1 | 有旧三方向动作可复用节奏，但八向独立素材与接入尚未完成 | [attack_ne独立RGBA序列；最终时长服从玩法](prompts/H-attack-ne.txt) |
| H-attack2-ne | 右上向第二击回钩 | P1 | 有旧三方向动作可复用节奏，但八向独立素材与接入尚未完成 | [attack2_ne独立RGBA序列；最终时长服从玩法](prompts/H-attack2-ne.txt) |
| H-attack3-ne | 右上向第三击重砸 | P1 | 有旧三方向动作可复用节奏，但八向独立素材与接入尚未完成 | [attack3_ne独立RGBA序列；最终时长服从玩法](prompts/H-attack3-ne.txt) |
| H-charge-ne | 右上向蓄力举杖持姿 | P1 | 有旧三方向动作可复用节奏，但八向独立素材与接入尚未完成 | [charge_ne独立RGBA序列；最终时长服从玩法](prompts/H-charge-ne.txt) |
| H-charge_release-ne | 右上向蓄力释放 | P1 | 有旧三方向动作可复用节奏，但八向独立素材与接入尚未完成 | [charge_release_ne独立RGBA序列；最终时长服从玩法](prompts/H-charge_release-ne.txt) |
| H-hit-ne | 右上向受击 | P1 | 有旧三方向动作可复用节奏，但八向独立素材与接入尚未完成 | [hit_ne独立RGBA序列；最终时长服从玩法](prompts/H-hit-ne.txt) |
| H-death-ne | 右上向倒地死亡 | P1 | 有旧三方向动作可复用节奏，但八向独立素材与接入尚未完成 | [death_ne独立RGBA序列；最终时长服从玩法](prompts/H-death-ne.txt) |
| H-interact-ne | 右上向短交互 | P1 | 有旧三方向动作可复用节奏，但八向独立素材与接入尚未完成 | [interact_ne独立RGBA序列；最终时长服从玩法](prompts/H-interact-ne.txt) |
| H-whirl-ne | 右上向义肢回旋终结 | P1 | 当前仅f/b/s三方向动作，左向镜像；义肢专用动作未独立制作 | [whirl_ne独立RGBA序列；最终时长服从玩法](prompts/H-whirl-ne.txt) |
| H-rend-ne | 右上向义肢撕裂 | P1 | 当前仅f/b/s三方向动作，左向镜像；义肢专用动作未独立制作 | [rend_ne独立RGBA序列；最终时长服从玩法](prompts/H-rend-ne.txt) |
| H-attack-n | 上向第一击横扫 | P1 | 有旧三方向动作可复用节奏，但八向独立素材与接入尚未完成 | [attack_n独立RGBA序列；最终时长服从玩法](prompts/H-attack-n.txt) |
| H-attack2-n | 上向第二击回钩 | P1 | 有旧三方向动作可复用节奏，但八向独立素材与接入尚未完成 | [attack2_n独立RGBA序列；最终时长服从玩法](prompts/H-attack2-n.txt) |
| H-attack3-n | 上向第三击重砸 | P1 | 有旧三方向动作可复用节奏，但八向独立素材与接入尚未完成 | [attack3_n独立RGBA序列；最终时长服从玩法](prompts/H-attack3-n.txt) |
| H-charge-n | 上向蓄力举杖持姿 | P1 | 有旧三方向动作可复用节奏，但八向独立素材与接入尚未完成 | [charge_n独立RGBA序列；最终时长服从玩法](prompts/H-charge-n.txt) |
| H-charge_release-n | 上向蓄力释放 | P1 | 有旧三方向动作可复用节奏，但八向独立素材与接入尚未完成 | [charge_release_n独立RGBA序列；最终时长服从玩法](prompts/H-charge_release-n.txt) |
| H-hit-n | 上向受击 | P1 | 有旧三方向动作可复用节奏，但八向独立素材与接入尚未完成 | [hit_n独立RGBA序列；最终时长服从玩法](prompts/H-hit-n.txt) |
| H-death-n | 上向倒地死亡 | P1 | 有旧三方向动作可复用节奏，但八向独立素材与接入尚未完成 | [death_n独立RGBA序列；最终时长服从玩法](prompts/H-death-n.txt) |
| H-interact-n | 上向短交互 | P1 | 有旧三方向动作可复用节奏，但八向独立素材与接入尚未完成 | [interact_n独立RGBA序列；最终时长服从玩法](prompts/H-interact-n.txt) |
| H-whirl-n | 上向义肢回旋终结 | P1 | 当前仅f/b/s三方向动作，左向镜像；义肢专用动作未独立制作 | [whirl_n独立RGBA序列；最终时长服从玩法](prompts/H-whirl-n.txt) |
| H-rend-n | 上向义肢撕裂 | P1 | 当前仅f/b/s三方向动作，左向镜像；义肢专用动作未独立制作 | [rend_n独立RGBA序列；最终时长服从玩法](prompts/H-rend-n.txt) |
| H-attack-nw | 左上向第一击横扫 | P1 | 有旧三方向动作可复用节奏，但八向独立素材与接入尚未完成 | [attack_nw独立RGBA序列；最终时长服从玩法](prompts/H-attack-nw.txt) |
| H-attack2-nw | 左上向第二击回钩 | P1 | 有旧三方向动作可复用节奏，但八向独立素材与接入尚未完成 | [attack2_nw独立RGBA序列；最终时长服从玩法](prompts/H-attack2-nw.txt) |
| H-attack3-nw | 左上向第三击重砸 | P1 | 有旧三方向动作可复用节奏，但八向独立素材与接入尚未完成 | [attack3_nw独立RGBA序列；最终时长服从玩法](prompts/H-attack3-nw.txt) |
| H-charge-nw | 左上向蓄力举杖持姿 | P1 | 有旧三方向动作可复用节奏，但八向独立素材与接入尚未完成 | [charge_nw独立RGBA序列；最终时长服从玩法](prompts/H-charge-nw.txt) |
| H-charge_release-nw | 左上向蓄力释放 | P1 | 有旧三方向动作可复用节奏，但八向独立素材与接入尚未完成 | [charge_release_nw独立RGBA序列；最终时长服从玩法](prompts/H-charge_release-nw.txt) |
| H-hit-nw | 左上向受击 | P1 | 有旧三方向动作可复用节奏，但八向独立素材与接入尚未完成 | [hit_nw独立RGBA序列；最终时长服从玩法](prompts/H-hit-nw.txt) |
| H-death-nw | 左上向倒地死亡 | P1 | 有旧三方向动作可复用节奏，但八向独立素材与接入尚未完成 | [death_nw独立RGBA序列；最终时长服从玩法](prompts/H-death-nw.txt) |
| H-interact-nw | 左上向短交互 | P1 | 有旧三方向动作可复用节奏，但八向独立素材与接入尚未完成 | [interact_nw独立RGBA序列；最终时长服从玩法](prompts/H-interact-nw.txt) |
| H-whirl-nw | 左上向义肢回旋终结 | P1 | 当前仅f/b/s三方向动作，左向镜像；义肢专用动作未独立制作 | [whirl_nw独立RGBA序列；最终时长服从玩法](prompts/H-whirl-nw.txt) |
| H-rend-nw | 左上向义肢撕裂 | P1 | 当前仅f/b/s三方向动作，左向镜像；义肢专用动作未独立制作 | [rend_nw独立RGBA序列；最终时长服从玩法](prompts/H-rend-nw.txt) |
| H-attack-w | 左向第一击横扫 | P1 | 有旧三方向动作可复用节奏，但八向独立素材与接入尚未完成 | [attack_w独立RGBA序列；最终时长服从玩法](prompts/H-attack-w.txt) |
| H-attack2-w | 左向第二击回钩 | P1 | 有旧三方向动作可复用节奏，但八向独立素材与接入尚未完成 | [attack2_w独立RGBA序列；最终时长服从玩法](prompts/H-attack2-w.txt) |
| H-attack3-w | 左向第三击重砸 | P1 | 有旧三方向动作可复用节奏，但八向独立素材与接入尚未完成 | [attack3_w独立RGBA序列；最终时长服从玩法](prompts/H-attack3-w.txt) |
| H-charge-w | 左向蓄力举杖持姿 | P1 | 有旧三方向动作可复用节奏，但八向独立素材与接入尚未完成 | [charge_w独立RGBA序列；最终时长服从玩法](prompts/H-charge-w.txt) |
| H-charge_release-w | 左向蓄力释放 | P1 | 有旧三方向动作可复用节奏，但八向独立素材与接入尚未完成 | [charge_release_w独立RGBA序列；最终时长服从玩法](prompts/H-charge_release-w.txt) |
| H-hit-w | 左向受击 | P1 | 有旧三方向动作可复用节奏，但八向独立素材与接入尚未完成 | [hit_w独立RGBA序列；最终时长服从玩法](prompts/H-hit-w.txt) |
| H-death-w | 左向倒地死亡 | P1 | 有旧三方向动作可复用节奏，但八向独立素材与接入尚未完成 | [death_w独立RGBA序列；最终时长服从玩法](prompts/H-death-w.txt) |
| H-interact-w | 左向短交互 | P1 | 有旧三方向动作可复用节奏，但八向独立素材与接入尚未完成 | [interact_w独立RGBA序列；最终时长服从玩法](prompts/H-interact-w.txt) |
| H-whirl-w | 左向义肢回旋终结 | P1 | 当前仅f/b/s三方向动作，左向镜像；义肢专用动作未独立制作 | [whirl_w独立RGBA序列；最终时长服从玩法](prompts/H-whirl-w.txt) |
| H-rend-w | 左向义肢撕裂 | P1 | 当前仅f/b/s三方向动作，左向镜像；义肢专用动作未独立制作 | [rend_w独立RGBA序列；最终时长服从玩法](prompts/H-rend-w.txt) |
| H-attack-sw | 左下向第一击横扫 | P1 | 有旧三方向动作可复用节奏，但八向独立素材与接入尚未完成 | [attack_sw独立RGBA序列；最终时长服从玩法](prompts/H-attack-sw.txt) |
| H-attack2-sw | 左下向第二击回钩 | P1 | 有旧三方向动作可复用节奏，但八向独立素材与接入尚未完成 | [attack2_sw独立RGBA序列；最终时长服从玩法](prompts/H-attack2-sw.txt) |
| H-attack3-sw | 左下向第三击重砸 | P1 | 有旧三方向动作可复用节奏，但八向独立素材与接入尚未完成 | [attack3_sw独立RGBA序列；最终时长服从玩法](prompts/H-attack3-sw.txt) |
| H-charge-sw | 左下向蓄力举杖持姿 | P1 | 有旧三方向动作可复用节奏，但八向独立素材与接入尚未完成 | [charge_sw独立RGBA序列；最终时长服从玩法](prompts/H-charge-sw.txt) |
| H-charge_release-sw | 左下向蓄力释放 | P1 | 有旧三方向动作可复用节奏，但八向独立素材与接入尚未完成 | [charge_release_sw独立RGBA序列；最终时长服从玩法](prompts/H-charge_release-sw.txt) |
| H-hit-sw | 左下向受击 | P1 | 有旧三方向动作可复用节奏，但八向独立素材与接入尚未完成 | [hit_sw独立RGBA序列；最终时长服从玩法](prompts/H-hit-sw.txt) |
| H-death-sw | 左下向倒地死亡 | P1 | 有旧三方向动作可复用节奏，但八向独立素材与接入尚未完成 | [death_sw独立RGBA序列；最终时长服从玩法](prompts/H-death-sw.txt) |
| H-interact-sw | 左下向短交互 | P1 | 有旧三方向动作可复用节奏，但八向独立素材与接入尚未完成 | [interact_sw独立RGBA序列；最终时长服从玩法](prompts/H-interact-sw.txt) |
| H-whirl-sw | 左下向义肢回旋终结 | P1 | 当前仅f/b/s三方向动作，左向镜像；义肢专用动作未独立制作 | [whirl_sw独立RGBA序列；最终时长服从玩法](prompts/H-whirl-sw.txt) |
| H-rend-sw | 左下向义肢撕裂 | P1 | 当前仅f/b/s三方向动作，左向镜像；义肢专用动作未独立制作 | [rend_sw独立RGBA序列；最终时长服从玩法](prompts/H-rend-sw.txt) |
| H-attack-s | 下向第一击横扫 | P1 | 有旧三方向动作可复用节奏，但八向独立素材与接入尚未完成 | [attack_s独立RGBA序列；最终时长服从玩法](prompts/H-attack-s.txt) |
| H-attack2-s | 下向第二击回钩 | P1 | 有旧三方向动作可复用节奏，但八向独立素材与接入尚未完成 | [attack2_s独立RGBA序列；最终时长服从玩法](prompts/H-attack2-s.txt) |
| H-attack3-s | 下向第三击重砸 | P1 | 有旧三方向动作可复用节奏，但八向独立素材与接入尚未完成 | [attack3_s独立RGBA序列；最终时长服从玩法](prompts/H-attack3-s.txt) |
| H-charge-s | 下向蓄力举杖持姿 | P1 | 有旧三方向动作可复用节奏，但八向独立素材与接入尚未完成 | [charge_s独立RGBA序列；最终时长服从玩法](prompts/H-charge-s.txt) |
| H-charge_release-s | 下向蓄力释放 | P1 | 有旧三方向动作可复用节奏，但八向独立素材与接入尚未完成 | [charge_release_s独立RGBA序列；最终时长服从玩法](prompts/H-charge_release-s.txt) |
| H-hit-s | 下向受击 | P1 | 有旧三方向动作可复用节奏，但八向独立素材与接入尚未完成 | [hit_s独立RGBA序列；最终时长服从玩法](prompts/H-hit-s.txt) |
| H-death-s | 下向倒地死亡 | P1 | 有旧三方向动作可复用节奏，但八向独立素材与接入尚未完成 | [death_s独立RGBA序列；最终时长服从玩法](prompts/H-death-s.txt) |
| H-interact-s | 下向短交互 | P1 | 有旧三方向动作可复用节奏，但八向独立素材与接入尚未完成 | [interact_s独立RGBA序列；最终时长服从玩法](prompts/H-interact-s.txt) |
| H-whirl-s | 下向义肢回旋终结 | P1 | 当前仅f/b/s三方向动作，左向镜像；义肢专用动作未独立制作 | [whirl_s独立RGBA序列；最终时长服从玩法](prompts/H-whirl-s.txt) |
| H-rend-s | 下向义肢撕裂 | P1 | 当前仅f/b/s三方向动作，左向镜像；义肢专用动作未独立制作 | [rend_s独立RGBA序列；最终时长服从玩法](prompts/H-rend-s.txt) |
| H-attack-se | 右下向第一击横扫 | P1 | 有旧三方向动作可复用节奏，但八向独立素材与接入尚未完成 | [attack_se独立RGBA序列；最终时长服从玩法](prompts/H-attack-se.txt) |
| H-attack2-se | 右下向第二击回钩 | P1 | 有旧三方向动作可复用节奏，但八向独立素材与接入尚未完成 | [attack2_se独立RGBA序列；最终时长服从玩法](prompts/H-attack2-se.txt) |
| H-attack3-se | 右下向第三击重砸 | P1 | 有旧三方向动作可复用节奏，但八向独立素材与接入尚未完成 | [attack3_se独立RGBA序列；最终时长服从玩法](prompts/H-attack3-se.txt) |
| H-charge-se | 右下向蓄力举杖持姿 | P1 | 有旧三方向动作可复用节奏，但八向独立素材与接入尚未完成 | [charge_se独立RGBA序列；最终时长服从玩法](prompts/H-charge-se.txt) |
| H-charge_release-se | 右下向蓄力释放 | P1 | 有旧三方向动作可复用节奏，但八向独立素材与接入尚未完成 | [charge_release_se独立RGBA序列；最终时长服从玩法](prompts/H-charge_release-se.txt) |
| H-hit-se | 右下向受击 | P1 | 有旧三方向动作可复用节奏，但八向独立素材与接入尚未完成 | [hit_se独立RGBA序列；最终时长服从玩法](prompts/H-hit-se.txt) |
| H-death-se | 右下向倒地死亡 | P1 | 有旧三方向动作可复用节奏，但八向独立素材与接入尚未完成 | [death_se独立RGBA序列；最终时长服从玩法](prompts/H-death-se.txt) |
| H-interact-se | 右下向短交互 | P1 | 有旧三方向动作可复用节奏，但八向独立素材与接入尚未完成 | [interact_se独立RGBA序列；最终时长服从玩法](prompts/H-interact-se.txt) |
| H-whirl-se | 右下向义肢回旋终结 | P1 | 当前仅f/b/s三方向动作，左向镜像；义肢专用动作未独立制作 | [whirl_se独立RGBA序列；最终时长服从玩法](prompts/H-whirl-se.txt) |
| H-rend-se | 右下向义肢撕裂 | P1 | 当前仅f/b/s三方向动作，左向镜像；义肢专用动作未独立制作 | [rend_se独立RGBA序列；最终时长服从玩法](prompts/H-rend-se.txt) |

### 剧情与据点过场（14条）

| 编号 | 任务 | 先后 | 现状 | 交付与提示词 |
| --- | --- | --- | --- | --- |
| C01 | 归家苏醒 | P1 | 已可归家，缺专门苏醒/起身镜头 | [4–6秒；16:9镜头小样＋分层/角色序列交付](prompts/C01.txt) |
| C02 | 调查桌与钟楼草图 | P1 | 已有调查与档案文字，缺短调查演出 | [3–4秒；16:9镜头小样＋分层/角色序列交付](prompts/C02.txt) |
| C03 | 走向船舷并登船 | P1 | 有程序位移，主角仍复用行走/交互 | [3–4秒；16:9镜头小样＋分层/角色序列交付](prompts/C03.txt) |
| C04 | 落座与船上回应 | P1 | 船上交谈已存在，缺专用落座与回应动作 | [3秒；16:9镜头小样＋分层/角色序列交付](prompts/C04.txt) |
| C05 | 撑离码头并驶入雾中 | P1 | 已有3.6秒程序离岸，桨为分件绕握点摆动 | [4–5秒；16:9镜头小样＋分层/角色序列交付](prompts/C05.txt) |
| C06 | 抵达潮蚀庭院并交还控制 | P1 | 已有黑场抵达，缺抵达动作与入场节奏 | [2–3秒；16:9镜头小样＋分层/角色序列交付](prompts/C06.txt) |
| C07-sun | 燧日首次显现 | P1 | 已有立绘会面和文字，缺徽记至立绘的完整显现演出 | [3–4秒；16:9镜头小样＋分层/角色序列交付](prompts/C07-sun.txt) |
| C07-night | 缄夜首次显现 | P1 | 已有认可女性立绘与文字，缺垂幕式显现演出 | [3–4秒；16:9镜头小样＋分层/角色序列交付](prompts/C07-night.txt) |
| C07-maw | 噬渊首次显现 | P1 | 已有立绘会面和声音，缺暗腔/潮纹式显现演出 | [3–4秒；16:9镜头小样＋分层/角色序列交付](prompts/C07-maw.txt) |
| C08 | Boss入场 | P1 | 有出场文字，正式Boss造型与登场镜头未完成 | [4–5秒；16:9镜头小样＋分层/角色序列交付](prompts/C08.txt) |
| C09 | Boss真身转化 | P1 | 已有一次240→480回血、P3锁定和音乐切换，缺正式形态转化 | [2–3秒；16:9镜头小样＋分层/角色序列交付](prompts/C09.txt) |
| C10 | 死亡至归家 | P1 | 死亡帧与回家流程存在，缺连续镜头连接 | [两个镜头各2–3秒；16:9镜头小样＋分层/角色序列交付](prompts/C10.txt) |
| C11 | Boss落幕与胜利归程 | P1 | 已有胜利文字和回家，缺落幕视觉 | [4–5秒；16:9镜头小样＋分层/角色序列交付](prompts/C11.txt) |
| C12 | 医生装配义肢 | P1 | 装配功能已接，医生为单方向静态 | [3–4秒；16:9镜头小样＋分层/角色序列交付](prompts/C12.txt) |

### 正式Boss前置（3条）

| 编号 | 任务 | 先后 | 现状 | 交付与提示词 |
| --- | --- | --- | --- | --- |
| BOSS-p1 | 正式Boss P1定帧 | P1 | 旧bishop仅40×56/PPU24占位；正式分层造型未完成 | [每层256×256 RGBA，PPU48，共用Pivot(0.5,0.08)](prompts/BOSS-p1.txt) |
| BOSS-p2 | 正式Boss P2定帧 | P1 | 旧bishop仅40×56/PPU24占位；正式分层造型未完成 | [每层256×256 RGBA，PPU48，共用Pivot(0.5,0.08)](prompts/BOSS-p2.txt) |
| BOSS-p3 | 正式Boss P3定帧 | P1 | 旧bishop仅40×56/PPU24占位；正式分层造型未完成 | [每层256×256 RGBA，PPU48，共用Pivot(0.5,0.08)](prompts/BOSS-p3.txt) |

### 神明徽记与UI（12条）

| 编号 | 任务 | 先后 | 现状 | 交付与提示词 |
| --- | --- | --- | --- | --- |
| I-sun | 燧日徽记设计 | P0 | 立绘已有；目前卡面神徽主要用文字符号，本包仅提供设计提示词与立绘参考，不生成徽记 | [后续制作目标：分层SVG/透明PNG；静态/显现/选中/确认状态，本包仅交付提示词](prompts/I-sun.txt) |
| I-sun-reveal | 燧日徽记显现 | P0 | 现有基础按钮变色/静态选中条，不等于专属徽记过渡动画 | [0.45–0.70秒；分层遮罩/短序列＋Unity时序](prompts/I-sun-reveal.txt) |
| I-sun-focus | 燧日徽记选中 | P0 | 现有基础按钮变色/静态选中条，不等于专属徽记过渡动画 | [0.10–0.16秒；分层遮罩/短序列＋Unity时序](prompts/I-sun-focus.txt) |
| I-sun-accept | 燧日徽记接受确认 | P0 | 现有基础按钮变色/静态选中条，不等于专属徽记过渡动画 | [0.40–0.60秒；分层遮罩/短序列＋Unity时序](prompts/I-sun-accept.txt) |
| I-night | 缄夜徽记设计 | P0 | 立绘已有；目前卡面神徽主要用文字符号，本包仅提供设计提示词与立绘参考，不生成徽记 | [后续制作目标：分层SVG/透明PNG；静态/显现/选中/确认状态，本包仅交付提示词](prompts/I-night.txt) |
| I-night-reveal | 缄夜徽记显现 | P0 | 现有基础按钮变色/静态选中条，不等于专属徽记过渡动画 | [0.45–0.70秒；分层遮罩/短序列＋Unity时序](prompts/I-night-reveal.txt) |
| I-night-focus | 缄夜徽记选中 | P0 | 现有基础按钮变色/静态选中条，不等于专属徽记过渡动画 | [0.10–0.16秒；分层遮罩/短序列＋Unity时序](prompts/I-night-focus.txt) |
| I-night-accept | 缄夜徽记接受确认 | P0 | 现有基础按钮变色/静态选中条，不等于专属徽记过渡动画 | [0.40–0.60秒；分层遮罩/短序列＋Unity时序](prompts/I-night-accept.txt) |
| I-maw | 噬渊徽记设计 | P0 | 立绘已有；目前卡面神徽主要用文字符号，本包仅提供设计提示词与立绘参考，不生成徽记 | [后续制作目标：分层SVG/透明PNG；静态/显现/选中/确认状态，本包仅交付提示词](prompts/I-maw.txt) |
| I-maw-reveal | 噬渊徽记显现 | P0 | 现有基础按钮变色/静态选中条，不等于专属徽记过渡动画 | [0.45–0.70秒；分层遮罩/短序列＋Unity时序](prompts/I-maw-reveal.txt) |
| I-maw-focus | 噬渊徽记选中 | P0 | 现有基础按钮变色/静态选中条，不等于专属徽记过渡动画 | [0.10–0.16秒；分层遮罩/短序列＋Unity时序](prompts/I-maw-focus.txt) |
| I-maw-accept | 噬渊徽记接受确认 | P0 | 现有基础按钮变色/静态选中条，不等于专属徽记过渡动画 | [0.40–0.60秒；分层遮罩/短序列＋Unity时序](prompts/I-maw-accept.txt) |

### 关卡与系统过渡（15条）

| 编号 | 任务 | 先后 | 现状 | 交付与提示词 |
| --- | --- | --- | --- | --- |
| T01 | 出口提示与目的地预览 | P0 | 现有出口标志/文字和选房页；缺统一靠近/可用/拒绝动效 | [0.12–0.25秒；世界Sprite＋Canvas焦点](prompts/T01.txt) |
| T02 | 房间离场→遮罩→下一房入场 | P0 | TryTravelTo直接EnterRoom，缺完整换房过渡 | [离场0.18秒＋遮罩0.12秒＋入场0.22秒；可随加载延长中间持帧；方向遮罩/实机时序](prompts/T02.txt) |
| T03 | 入场短停与战斗封门 | P0 | 新房立即生成敌人；没有统一安全入场拍点 | [0.25–0.50秒；门体分层Sprite＋事件时序](prompts/T03.txt) |
| T04 | 普通敌人刷新预告→实体显现 | P0 | SpawnWave同帧实例化并启用；缺专属预告阶段 | [预告0.65秒＋实体0.18秒；128×64地面透视VFX＋透明Sprite显现遮罩](prompts/T04.txt) |
| T05 | 精英/召唤/屏外刷怪提示 | P1 | 精英换图放大，缺独立出生强度和屏外提醒 | [精英0.9秒；召唤0.5秒；地面VFX＋边缘Canvas](prompts/T05.txt) |
| T06 | 波次清理→下一波刷新 | P0 | 最后敌人死亡时立刻SpawnWave下一波 | [留白0.30秒＋出生预告0.65秒；事件编排＋HUD过渡](prompts/T06.txt) |
| T07 | 最终清场与安全感建立 | P0 | 清场后直接进入赐福奖励；缺专属清场拍点 | [0.35–0.60秒；封印退场＋短VFX＋音乐过渡](prompts/T07.txt) |
| T08 | 门解锁与出口开放 | P0 | 已有静态开门图，缺开门/解锁过程 | [0.25–0.45秒；门体序列/遮罩](prompts/T08.txt) |
| T09 | 战后奖励出现与领取引导 | P0 | 目前清敌直接弹赐福选择；奖励世界过渡薄弱 | [0.4–0.7秒；世界徽记＋一次性VFX＋UI衔接](prompts/T09.txt) |
| T10 | 赐福卡入场与逐张展开 | P0 | 已有三卡和静态状态，无完整逐卡展开 | [0.25–0.40秒；Canvas位移/透明度/Mask](prompts/T10.txt) |
| T11 | 选卡焦点→接受成功→回到战场 | P0 | 已有静态选中条及按钮色淡变，缺完整确认衔接 | [焦点0.12秒；确认0.45秒；Canvas＋事务回调](prompts/T11.txt) |
| T12 | 选房页面打开/选中/确认/退回 | P1 | 已有静态选房页，缺目的地反馈时序 | [0.15–0.30秒；Canvas路径/徽记](prompts/T12.txt) |
| T13 | 宝箱/商店/休整交互反馈 | P1 | 休整/宝箱已有基础结算，缺对应视觉拍点；商店购买机制待实现，成交动画依赖其完成 | [每种0.4–1.0秒；物件序列＋Canvas数值](prompts/T13.txt) |
| T14 | HUD获得/冷却完成/数值变化 | P1 | 已有HP/San条、伤害数与赐福特效，缺统一状态动效及部分HUD信息 | [0.12–0.35秒；Canvas材质/补间](prompts/T14.txt) |
| T15 | 暂停/档案/设施页面与输入焦点 | P1 | 菜单能开关，有基础按钮色变，缺跨页面一致的进入退出 | [0.10–0.18秒；Canvas/UI Toolkit统一时序](prompts/T15.txt) |

### 过场角色动作（6条）

| 编号 | 任务 | 先后 | 现状 | 交付与提示词 |
| --- | --- | --- | --- | --- |
| N01 | 医生转头回应 | P1 | 当前医生静态、船夫分件摆动、主角复用行走/交互；这些专用片段未完成 | [透明角色序列，NPC沿160×192/PPU48基准，主角256×160/PPU48](prompts/N01.txt) |
| N02 | 医生检查与装配 | P1 | 当前医生静态、船夫分件摆动、主角复用行走/交互；这些专用片段未完成 | [透明角色序列，NPC沿160×192/PPU48基准，主角256×160/PPU48](prompts/N02.txt) |
| N03 | 船夫招呼与让位 | P1 | 当前医生静态、船夫分件摆动、主角复用行走/交互；这些专用片段未完成 | [透明角色序列，NPC沿160×192/PPU48基准，主角256×160/PPU48](prompts/N03.txt) |
| N04 | 船夫撑桨完整循环 | P1 | 当前医生静态、船夫分件摆动、主角复用行走/交互；这些专用片段未完成 | [透明角色序列，NPC沿160×192/PPU48基准，主角256×160/PPU48](prompts/N04.txt) |
| N05 | 主角扶船登船 | P1 | 当前医生静态、船夫分件摆动、主角复用行走/交互；这些专用片段未完成 | [透明角色序列，NPC沿160×192/PPU48基准，主角256×160/PPU48](prompts/N05.txt) |
| N06 | 主角落座与起身 | P1 | 当前医生静态、船夫分件摆动、主角复用行走/交互；这些专用片段未完成 | [透明角色序列，NPC沿160×192/PPU48基准，主角256×160/PPU48](prompts/N06.txt) |

## 系统接入和统一验收

- 八向映射需要同时修改当前动画manifest的固定36段校验、方向采样、Animator预览、武器轨迹、攻击特效和轮廓遮挡；只加PNG不算接入完成。新方向与现有特效方向序一致性也须核对。
- 刷怪状态建议分为预告→显现→可战斗；预告期间不能造成接触伤害，出生点避开主角，精英与屏外威胁有独立识别。波次队列可取消，不因切房后残留协程生成敌人。
- 换房为离场→完全遮罩→加载/定位→入场→恢复；用真实加载完成事件，不用固定延迟猜完成。不能露出相机复位或旧房销毁；连按确认只执行一次。
- 选中只改变候选，接受成功才扣费/领取并播获得动画；失败不播成功，取消不留下卡牌/徽记残影。三神未知名讳不被标志文本和字幕提前泄露。
- 菜单/过场使用非缩放时钟；暂停、死亡、场景停用、读档、跳过时恢复输入、相机、碰撞、音频和正确事务状态。重复入场走短版，首见才播完整版本。
- ReducedMotion直接呈现关键最终状态或短淡变；无周期闪光、无常驻辉光、无强制长震动。与攻击预警、受击反馈使用不同层级和色形，不能互相遮挡。
- 世界VFX输出透明RGBA，地面效果按2:1斜俯视；UI按屏幕像素尺寸制作，不把所有素材一律设PPU48。透明帧、Mask、场景底图与文字分开。
- 音频清单：门封锁/解锁、潮雾换房、普通/精英出生、波次、清场、神徽显现、焦点、接受、取消、徽记落槽各一条事件；沿用现有音色体系，音效和音乐/台词不互相盖住。提示词只准备画面，音频后续独立制作与试听。
- 主角手臂连接自然、武器不伸缩；特效贴合武器轨迹。家与船上主角保持当前0.8倍可见比例，NPC维持既定尺寸，战斗回原比例。

## 当前实现依据

- `PlayerController.Update / MovementMath.Normalize`：允许斜向移动并限制输入长度。
- `CA01VideoMotionTrial.GetDirection`与`CA01CharacterVisual.SetLocomotion`：仅f/b/s与左右翻转；manifest硬校验36段。
- `HomeDepartureSequence`：既有登船、船上交谈、3.6秒离岸、黑场抵达；主角复用walk/interact/idle。
- `DrownedPortCampaign.EnterRoom / SpawnWave / OnEnemyDied / TryTravelTo`：同步换房/启用敌人；下一波可在死亡回调中直接生成。
- `DivineBlessingCanvasView.Show / Button`：已有静态卡边框、选中条与0.08秒按钮色淡变；神徽目前用文本符号。
- 三神当前采用立绘及缄夜v2用户反馈见原目录README，来源逐张记录在本包reference-manifest.json。

本轮未进行Unity新接入、人工整局、声音试听或新增游戏构建；此处列的是当前缺口、具体制作指令与后续验收标准。
