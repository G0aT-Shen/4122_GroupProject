# 潮蚀主教转阶段过场接入

> 开发记录署名：Shen Hanyang

Shen Hanyang · 2026-11-18

用户生成的两段视频已接入正式 Playable 的 Boss 房。P1→P2、P2→P3各播放一次，保持原片约5秒及首尾停留；保留1280×720的画面比例，宽屏补黑边，不拉伸或裁切。支持Esc／手柄B跳过当前一段。

后续已按用户要求加入短暗场并将小样配色应用到Boss所有阶段，见[当前配色与暗场标准](../bishop-dark-transition-2026-11-18/README.md)。本页保留此前原片接入验证记录。

![正式房间实录](runtime-preview.jpg)

## 当前行为与音乐要求

- 到P2阈值播放 `p1_to_p2`；真身阈值播放 `p2_to_p3`。一次重击跨两阶段时顺序播放两段，持续冻结战斗，不在中间恢复操作。
- 用户2026-11-18明确要求：**三阶段独立战斗曲在开始切阶段时播放**。当前在P2→P3过场开始准备播放时启动 `boss_transformed`，沿用1.2秒渐变；连播时第一段仍用 `boss_initial`。播完保持同一播放进度，不重新开始。
- 过场使用不受Time.timeScale影响的时钟；暂停移动、攻击与双方伤害。结束时由原有控制仲裁统一恢复，保留其他菜单、对白、SAN崩溃等暂停条件。
- 新阶段对白等待过场结束后再排入，先拿到对白暂停权再释放过场暂停权。旧阶段未说完的对白仍按原有规则被新阶段替代。
- 重开、换房、停用或销毁时停止解码，释放RenderTexture并解绑伤害保护；下一场可重新播放。不更改Boss原有血量阈值、真身一次性回血或死亡奖励规则。
- 三阶段N／S／E移动及W镜像规则保持。暂停时允许阶段静态形态更新，避免过场后对白期间仍显示旧阶段。

## 素材与实现

原件与SHA256保存在 `gdd/design/art/source/bishop_phase_transitions_2026_11_18/videos/` 及同级 `video-ingest.json`。两片均完整解码为121帧，末帧PTS为5秒。资源放在 `Assets/_Project/Resources/BishopPhaseTransitions/`，只去音轨、重封装faststart；压缩视频流的SHA256前后一致，没有重编码、抽帧或重画。Unity导入关闭音轨，运行时VideoPlayer静音，继续使用游戏配乐。

`BishopPhaseTransitions`拥有独立播放器和过场队列；复用已有 `MovementMoviePlayer` 的首帧遮盖、自然播完、跳过、超时与取消路径。`DrownedPortBoss.PhaseChanged`同步通知，避免同帧多次伤害绕过过场；`CampaignMusic`按当前正在呈现的阶段选择音乐。

## 验证记录

最新结果共有 **25个不同测试通过，0失败**，见 [汇总](test-summary.json)。专项6项覆盖两片真实解码至末帧、时间暂停／伤害保护／新形态、连跨两阶段及音乐时点、Esc和B跳过、重开取消、保留其他模态暂停、先过场后对白；另有移动7项、音乐6项及对白／HUD／SAN／共享播放器6项回归。

初次组合回归为17/19，两项旧测试在返家调用后只等1–2帧，早于已有的返家过场完成；已改为等待真实返家结束，专项复验2/2。原始失败结果保存在 [初次回归](combined-regressions-initial.json)，修复后的结果见 [返家复验](return-home-regressions.json)。这不代表所有项目测试均已运行。测试工具在无域重载时会缓存前一个筛选，若出现0 tests，应重新加载脚本后再运行；0 tests不计为通过。

正式房验证使用真实Boss（720生命），临时高生命玩家、隔离的叙事／存档开关，未改场景资产。两片均自然完成，保存了7张包含Overlay UI的Game View截图及 [运行状态](runtime-review.json)：过场时Time.timeScale=0、Controls=false、实际视频帧与音源采样推进；结束后阶段形态／HUD正确、Controls=true、Time.timeScale=1。已查看七张截图，检查主体完整、黑边比例、跳过提示及恢复P2／P3战斗画面。音乐已验证音源实际运行和采样推进，未进行新的人工听审；本轮也不是完整人工Boss战、全地图遮挡或全部攻击体验验收。

验证结束已退出Play，叙事／开始菜单与存档覆盖恢复原值，Time.timeScale=1，Playable场景无未保存改动，scriptCompilationFailed=false。见 [最终编辑器状态](final-editor-state.json) 与 [编译状态](final-compilation-state.json)。

## 保留的原片表现

P2→P3中间会膨胀成圆形躯体，后段再收向鱼蛙形态；片尾返回参考造型时存在细节跳变。原片整体像素细节也有变化。本轮按用户提供的成片接入，未修画或声称消除了这些差异，最终观感待用户试玩判断。完整视频抽样见 [P1→P2](p1_to_p2-contact.jpg) 和 [P2→P3](p2_to_p3-contact.jpg)。
