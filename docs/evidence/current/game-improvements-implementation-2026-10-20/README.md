# 玩法、图形互动标识与 San 幻视修复证据

核对日期：2026-10-21。开发记录署名：Shen Hanyang。Unity 6000.6.2f1，入口为 `Assets/_Project/Scenes/DrownedPortL01_25D/Playable.unity`。用户于 2026-10-20 要求暂停，2026-10-21 明确继续；本页在原证据目录更新，未另建交付副本。续接与清理状态见[开发检查点](../../../development/gameplay-presentation-current-standards.md)。

## 当前实现

- **推进与战斗信息**：末路回稳仅在确认进入 Boss 时消费；继续探索或取消选房不消费，最终房保留 Boss 出口。HUD 显示冲刺储备／回充、Q 蓄力／冷却、C 冷却、Boss 血条与持续阶段、局内铜币。
- **局内变化与供应**：正常再次出发更换 seed，显式调试 seed 可复现；后段波次和出生组合随房间变化。清房获铜币，商店提供以 3 币换 12HP／15San 或离开，宝箱在免费 6HP 与支付 6San 换 6 币中互斥选择。这些仍为可调原型参数。
- **地图互动**：按用户最新反馈去掉世界空间文字牌，改为小箭头、靠近时局部星光及完成／锁定图形；模态隐藏，避让玩家、HUD 与字幕，不拦截射线。商店柜台、休整石盆和灯桌在遮挡玩家时保持不透明。
- **义肢与破雾**：Lv3 义肢表现改为角色周围完整环周，Lv2 为前向撕裂，效果跟随命中阶段并在取消／受击后清理。普通战斗每房最多一只疑影，4 秒可见轮廓潜伏（alpha .72）与 2.6 秒显形循环，显形时 .8 秒留安全窗；**2026-10-20 当时版本**的潜伏可击中但无追击和接触伤害。**2026-10-21 已更新为潜伏追击、无接触伤害**，显形安全窗暂停移动与威胁，见[当前验收记录](../home-npc-proximity-2026-10-21/README.md)。破雾解除本房疑影循环并清除局部柔雾，安全房与 Boss 不生成此内容。
- **San 与输入**：San≥75 清明，50–74 轻度边缘影响，<50 战斗房出现间歇幻视，<25 增强，San0 保留最强表现。两族幻视各八向朝向玩家，无碰撞、伤害或生命组件；安全房／菜单／过场／死亡隐藏，设置可降强或关闭。主要面板和全局交互补手柄映射、焦点、确认／返回及防穿透；实体手柄仍待人工验收。

## 本轮自动验证

2026-10-21 图形标识代码已在 Unity 加载，最新全量 **EditMode 205/205、PlayMode 138/138 通过，0 失败、0 跳过、0 未定**。原始结果为 [EditMode](editmode-graphics-final.json)（runId `0584bbca-88ef-4741-ba2f-81239d6141e1`）和 [PlayMode](playmode-graphics-final.json)（runId `099bf514-fd48-41f2-bf74-95bceda9ef8a`）。新图形版运行画面已检查，具体方法及边界见下表；自动测试和静态画面不代替用户实际体验验收。

2026-10-20 图形标识改动前的 [EditMode 205/205](editmode-full.json)及 [PlayMode 138/138](playmode-full.json)均为旧轮次，零失败／跳过／未定，不与新轮次累计，也不能代替图形版的最终验证。

首轮失败资料保留于 `editmode-first-failure.json`、`playmode-first-failure.json`。修复涉及 Input System 的 EditMode 边沿验证方式、旧固定波次数断言、供应面板出现后的叙事测试辅助流程及疑影测试的世界坐标夹具。`editmode-stale-assembly.json` 是编译失败时误跑旧程序集的诊断结果，不计为最终通过。

## 运行证据及适用范围

### 最终图形互动标识（2026-10-21）

| 检查 | 最终画面与结果 |
| --- | --- |
| 商店近处／远处 | [近处1280×720](graphics-shop-near-1280.png)、[远处1280×720](graphics-shop-far-1280.png)：近处金箭头与局部星光，远处较小、较暗且不显示星光；[近处状态](graphics-shop-near-runtime.json)、[远处状态](graphics-shop-far-1280-runtime.json)记录世界文字数0、无射线阻挡 |
| 休整房 | [1280×720](graphics-rest-near-1280.png)、[状态](graphics-rest-near-1280-runtime.json)：中央石盆附近图形提示和锁定出口，无悬浮文字牌 |
| 小屏商店 | [640×480](graphics-shop-near-640.png)：箭头与局部星光保留；`graphics-shop-near-640-runtime.json` 是切换分辨率时旧布局读数，**不可用于最终精确坐标或分辨率布局证明**，以最终 PNG 为准 |
| 入口互动／出口解锁 | [未完成](graphics-entrance-1280.png)、[完成后](graphics-entrance-complete-1280.png)：五处互动位置与锁定出口；实际调整灯芯、领取赐福后，出口变为双箭头 |
| 模态隐藏 | [640×480交易面板](graphics-shop-modal-640.png)、[状态](graphics-shop-modal-640-runtime.json)：供应模态打开时图形提示全部隐藏，VisibleCount0 |

以上为真实 Game View，采用调试 seed、定位玩家、暂禁玩家物理与控制器以固定站位；部分捕获暂恢复 timeScale1 并推进 PlayerLoop，保证 EndOfFrame 截图落盘。画面已目检，不代表自然移动或完整人工通关。

七张图形标识画面已做独立视觉复核，未发现明显的玩家／HUD／模态遮挡或误导。入口灯芯完成勾与灯火背景混合，截图中辨识不够明确，本轮只确认完成状态逻辑与出口解锁，不宣称该勾形已达到清晰视觉验收。

### 玩法、HUD 与幻视运行检查（2026-10-20）

| 内容 | 原始证据与实际方法 |
| --- | --- |
| 低 San 路线 | [状态记录](low-san-runtime.json)：使用隔离存档和调试推进，San 下降后继续探索至最终 Boss 入口，确认进入时才回稳；不是人工正常整局 |
| 中央物件不虚化 | [商店](shop-runtime.json)、[休整](rest-runtime.json)：将真实玩家放在中央物件遮挡位置，`coversPlayer=True` 且 alpha1 |
| Boss 血条与阶段 | [第一阶段](boss-phase1-runtime.json)、[第三阶段](boss-phase3-runtime.json)：真伤害事件触发 240→480 回血并进入 P3，720 与 480/720 读数对应画面；采用调试定位与冻结 |
| 小屏技能状态 | [HUD 读数](hud-cooldowns-runtime.json)、[640×480 画面](hud-cooldowns-640.png)：真实冲刺／Q／C API 后冻结，储备 1/2、回充 .74 秒、Q 3 秒和 C 6 秒与 HUD 一致 |
| 义肢环周实际帧（2026-10-21） | [640×480画面](graphics-whirl-640.png)、[状态](graphics-whirl-runtime.json)：真实 `TryAttack` 三连到 combo2／STRIKE 后降速至 timeScale .001，`captured=True`、`visible=True`、`IsWhirl=True`、OuterRadius2.25，已目检完整环周；使用调试清敌／定位和禁玩家物理的展示帧，不代表正常整局战斗体验 |
| 疑影自然循环 | `mist-natural-00.json` 至 `mist-natural-05.json`、`mist-natural-a.json`：实时采样见潜伏→显形→潜伏，轮廓 alpha .72、接触伤害状态随显形切换；时间未冻结 |
| 幻视朝向与无实体伤害 | 同组自然采样记录了 w／se／sw 方向切换，无 Collider／Health／Rigidbody；[素材及完整提示词](../../../../gdd/design/art/source/san_visions_2026_10_20/README.md)保存 16 张独立方向来源与 QA |
| 两族幻视画面 | [展示帧](san-staged-1280.png)、[状态](san-staged-runtime.json)：强制显示两族、延长寿命并冻结，供检查透明背景、比例和朝向，**不代表自然出现频率** |

本目录 `shop-733.png`、`shop-1280.png`、`rest-1280.png` 是用户否定的文字牌版本，仅作历史诊断，不作为最终互动设计。`boss-phase1-1280.png`、`boss-phase3-640.png`、`hud-cooldowns-640.png` 也早于图形标识改动，其血条／HUD 证据仍有效，不能据此验收最终标识。

`whirl-640.png`／`whirl-runtime.json` 是较早未成功捕捉第三连击环周的失败诊断，不能与本轮成功的 `graphics-whirl-640.png` 混淆。环周命中范围、背后伤害及取消清理有自动测试；成功画面由真实攻击事件触发，未直接调用绘制函数，但仍非用户正常操作的完整动画体验验收。

## 幻视素材与剩余范围

用户指定通过浏览器 Sunburst 制作，采用暗黑手绘半写实，不再强制像素风。两族各八向透明图共 16 张，不以镜像补方向；512×768 RGBA、PPU256、Bilinear、无压缩／mip、脚底 pivot。原生透明源稿、联系表、实际完整提示词、技术 QA 和归一化说明见[素材交付](../../../../gdd/design/art/source/san_visions_2026_10_20/README.md)。`--turnarounds-only --strict` 技术检查通过，联系表已目检；这不等于三维模型级别的精确转面。

完整 San 崩溃传送、正式小怪／Boss 美术、主角完整八向动画和正式过场尚未完成。小怪／Boss 美术按用户“先搁置”继续暂停；三神徽记仅保留提示词及既有立绘参考，不生成成图。既有动画清单与四个编号压缩包保持原交付范围，幻视八向不代表主角八向动画已完成。

所有运行检查在 Editor 中使用隔离存档、调试定位／清敌和局部冻结等探针。未完成一次人工正常通关、实体手柄试玩、声音试听、新独立构建或用户最终审美验收。

2026-10-21 运行检查已结束并完成清理，[原始状态](graphics-final-cleanup.json)为 `playing=False; profileOverride=<null>; narrativeEnabled=True; timeScale=1; viewRestored=True; auditSizesRemoved=2; sceneDirty=False`。本轮隔离档位于 `Temp/GameImprovementAudit20261021/profile.json`，未写用户原档；GameView 恢复原选择并移除本轮两个临时尺寸。`TimeManager.asset` 当前无差异，无需还原。代码、素材、测试和证据保留在工作区，未提交或推送。
