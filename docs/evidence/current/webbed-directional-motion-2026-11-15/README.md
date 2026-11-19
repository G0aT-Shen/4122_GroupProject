# 蹼裔幼体方向动作证据

开发记录署名：Shen Hanyang · 2026-11-15

[打开审阅页](review.html) · [制作与接入记录](../../../development/webbed-directional-motion-2026-11-15.md)

| 证据 | 内容与边界 |
| --- | --- |
| [总览动图](overview.gif) | 八向移动、四向攻击；已有像素分层，上／下新增，E原攻击、W镜像复用；独立背景预览 |
| [正常游戏比例录像](runtime-game.mp4)／[近景录像](runtime-close.mp4) | 修后正式Playable房间，每镜头672帧、28秒；固定24fps模拟，不是性能测量；相机渲染不含Canvas HUD |
| [实机接触表](runtime-contact.jpg)／[正常游戏比例静帧](runtime-game-scale.jpg) | 八向真实追击与四向有效攻击，显示同一实际房间的角色遮挡 |
| [运行结果](runtime-result.json)／[逐帧采样](runtime-capture.csv)／[断言](runtime-assertions.txt) | 八向行进→停止，四向各一次1伤，上下闪避0伤，上下真实武器打断各5伤 |
| [最终PlayMode](playmode-results.json) | 修后14/14实际通过；新7项＋原7项，不与早先或重复轮次累计 |
| [素材审计](asset-audit.json) | 192新PNG规格正确、alpha单主体；旧65文件SHA不变；无新模型调用 |
| [编辑器最终状态](editor-final-state.json) | 全192实际Sprite注册正确；退出Play，场景clean，录制参数／一次性profile恢复 |
| [最终独立复核](independent-review.md) | E／W脚程不对称已修；修后抽帧未见新断肢／方向错误／停止后空踩；分层步态局部僵硬和N／S残余滑步仍是体验边界 |
| [首次导入失败](playmode-first-import-failure.json) | 历史7过／7败，紧裁与PPU错误导致回退；已修复，不是最终结果 |

八向各有 `walk_{n,ne,e,se,s,sw,w,nw}.png/.gif` 全帧接触表与循环。新增攻击见 `attack_n.png/.gif`、`attack_s.png/.gif`。原E／W攻击文件不改。

录像时间线：0–16秒依次北、东北、东、东南、南、西南、西、西北，每向2秒（前32帧追击、后16帧停止）；16–22秒北／东／南／西攻击，各1.5秒；22–25秒北／南攻击的真实冲刺闪避；25–28秒北／南攻击的真实武器反击。

录制为受控运行检查：正式首波仍生成3敌／1幼体，另两敌临时隐藏，玩家／幼体临时100HP，镜头位置固定，使用一次性叙事profile。原始双镜头逐帧JPG保留在 `Temp/WebbedDirectionalMotion/runtime-final-gait/`；录制脚本副本见[录制协程](capture-source.cs.txt)。这不是完整人工操作的一局，也不代表用户已认可最终美术。完整全图遮挡／碰撞、主观动作手感及Windows构建尚未检查。
