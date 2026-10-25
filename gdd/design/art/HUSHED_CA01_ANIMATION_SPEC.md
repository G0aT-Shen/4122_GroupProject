# CA-01 缄默者动画交付规范

> 开发记录署名：Shen Hanyang

更新：2026-10-20。用户已确认采用当前视频整理动作，主角使用高精度像素，**不制作32×32版**。旧手杖、撬棍及旧潮钩杖分层动作源包已移出当前工程，历史通过Git追溯。

## 对白立绘（2026-10-24 用户更新）

主角在神明会面、组合领取与Boss对白中发言时，立绘使用与对方相同的左侧位置，随发言者切换。用户反馈旧待机帧的细节精度与神明不一致，并明确要求用生图重做。对白立绘目标为与现有神明同等细节密度的高精完整角色图，保留宽檐帽、青灰高领长衣、黄铜机械左臂和潮钩杖；手臂连接与持杖手保持自然。

本轮代表性源稿为 [1024×1536 透明立绘](source/player_dialogue_portrait_2026_10_24/player-portrait-generated-v1.png)，生成参考与来源见 [provenance.json](source/player_dialogue_portrait_2026_10_24/provenance.json)。运行资源为 `Resources/UI/Dialogue/player-portrait.png`，整图UV与2:3比例，Point／无压缩／无Mip。该图用于对白UI；下文动作图集的画布、PPU与二值透明规格仍用于玩法Sprite。新图的最终审美认可仍待用户体验反馈。

## 八向与完整过渡待制作（2026-10-20）

用户本轮明确要求补齐真正八向移动、剧情过场，以及借鉴《哈迪斯》节奏的关间过渡、神明标志与选取、新怪刷新提示。当前输入支持斜向并限幅，但角色仅f/b/s三套实画方向；左侧镜像、斜向借用现有方向，不算八向动作完成。以下“三方向镜像”描述仅记录当前运行素材，新制作目标为八个独立屏幕方向，保持机械左臂与持杖手的身份归属。

采用现有燧日v1、缄夜v2、噬渊v2立绘设计神徽，不重做立绘。缄夜保持已认可的女性轮廓及空白面纱；噬渊保持无眼暗腔、不规则利齿与潮纹；燧日提取日轮与灯杖。神徽显现、选中、接受为不同状态，接受成功才表现获得。

[动画制作包](source/animation_production_2026_10_20/README.md)含162条任务、逐条提示词与现有参考图，及基于现有立绘的三神徽记设计提示词（用户要求不生成徽记）。先验证右下定帧与一次行走，再在一个完整战斗房间串联换房、预告刷怪、波次、清场开门、奖励和选取，作为后续扩展基准。登船、落座、撑桨、Boss登场与真身转化另有专用任务。所有建议时长须按实机调整。

本轮仅整理制作包、神徽设计提示词与已有参考图，不生成徽记；新八向动作、过场视频与系统动画尚未生成或接入，未进行对应Unity运行验收。新动作接入还要更新固定36段manifest校验、方向采样、武器轨迹和轮廓遮挡；鼠标瞄准与移动方向不同的侧移/后退另行评估。

## 当前素材与身份

当前动作清单及运行图集位于 `Assets/_Project/Resources/CA01VideoTrial/`，共 **36 clips / 387帧**。保留破宽檐帽、青灰高领／围巾、破损长衣、分段黄铜机械左臂、黄铜靴尖和黄铜机械潮钩杖。造型概念图仍位于 `concepts/`；武器部件和生成提示保留于[武器源稿](source/weapon_tidehook/README.md)，当前视频输入参考及提示见[生成包](source/ca01_video_generation/README.md)。

实画正面 `f`、背面 `b`、右侧 `s`，左侧镜像右侧。镜像也会翻转机械臂和武器的视觉左右关系，属于已采用的制作取舍。

## 技术规格

| 项目 | 当前规格 |
| --- | --- |
| 造型基准 | 96×128；保留原角色与环境、碰撞的比例 |
| 动作画布 | 256×160，完整容纳帽子、脚与武器 |
| 脚底锚点 | 左上(128,132)，Unity归一化Pivot(0.5,0.175) |
| PPU | 48 |
| 格式 | PNG RGBA，二值透明；4列图集，空白格不导入 |
| 导入 | Point、无压缩、无Mip、Clamp、Full Rect、Multiple |
| 动作 | 每方向idle、walk、run、attack、attack2、attack3、charge、charge_release、dash、hit、death、interact |
| 移动与判定 | 动画原地播放，位移、无敌和伤害由玩法代码负责 |

待机保持静帧，不添加循环呼吸、衣摆摆动、常驻辉光或Bloom。死亡保持最后一帧；单次动作不由预览视频的循环决定运行方式。

攻击按玩法阶段采样，接触帧对齐有效判定；独立蓄力持姿由状态维持。三段为横扫／回钩／展钩重砸，技能按住蓄力后释放。时序、取消和伤害以[战斗流程](../gdd/09_潮钩杖战斗流程.md)为准。

## 特效、遮挡与验收

武器拖尾使用与当前Sprite一致的画布、PPU、Pivot、翻转和视觉位移，仅第6–8帧显示；技能、重击爆点跟随当前武器端点。当前拖尾12 clips / 144帧，背面第二段第7帧不新增拖尾。特效应贴合真实武器轨迹，手臂与身体连接自然。

前景遮挡按当前动作导入轮廓采样，并跟随朝向、翻转与视觉位移；玩家根SortingGroup按脚底更新。技术检查不能替代逐帧轮廓、握持、武器长度和实际战斗读法的检查。

当前视频仍有部分武器伸缩、形变与背面出招读法限制，见[动作接入](../../../docs/evidence/current/ca01-video-trial-2026-10-18.md)及[轨迹修正](../../../docs/evidence/current/weapon-trace-fix-2026-10-18.md)。修订时先验证一个方向的一次攻击，确认质量后再扩展；新反馈更新本规范及对应项目记录。

## Unity接入与重建

`tools/prepare_ca01_video_trial.py`整理用户源视频；Unity通过 `CA01VideoTrialBuilder.Build()` 导入。`Whisper > CA01 > Rebuild Animation Assets`从当前视频清单重建共享Clips、Controller和Prefab，位于 `Assets/_Project/Art/Sprites/chr_hushed_ca01/`。`CA01CharacterVisual`与 `CA01VideoMotionTrial`驱动当前播放，不再提供F9比较或旧版回退。

拖尾通过 `tools/prepare_ca01_weapon_trails.py`与 `CA01WeaponTrailBuilder.Build()`重建。像素特效通过 `tools/prepare_pixel_vfx.py`与 `PixelVfxTrialBuilder.Build()`重建。工具依赖和运行方式见[工具说明](../../../tools/README.md)。

当前可玩入口为 `DrownedPortL01_25D/Playable.unity`；`Week2CombatRoom`和角色预览场景仍保留技术用途。跨项目交付应包含当前运行图集、清单、`.meta`、共享Clips、Controller、Prefab及运行脚本。
