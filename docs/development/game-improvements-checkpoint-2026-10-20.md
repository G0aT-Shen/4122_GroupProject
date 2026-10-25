# 玩法与幻视修复开发检查点

首次保存：2026-10-20。最新核对：2026-10-21。开发记录署名：Shen Hanyang。

状态：用户于 2026-10-20 要求“暂停，保存进度”，2026-10-21 已明确“继续”。本轮编译、全量回归、图形标识实际画面检查、独立视觉复核及编辑器清理已完成；代码、素材、测试修改和原始证据均保留在工作区，未提交或推送。人工正常整局、实体手柄、声音试听、新独立构建及用户最终体验验收仍未进行。

## 最新要求与已保存修改

- 用户不接受地图上的文字提示牌，要求箭头或闪光。`CampaignInteractionMarkers.cs` 已取消悬浮文字牌，改为小箭头、靠近星光、灰色完成／锁定图形，保留模态隐藏、无射线阻挡与避让逻辑。
- `CampaignProgressionPlayModeTests.cs` 对应测试已更新，覆盖无文字、箭头可见、靠近放大变亮、远离关闭星光与模态隐藏。2026-10-21 图形版已在 Unity 加载，全量 EditMode 205/205、PlayMode 138/138 通过，零失败／跳过／未定；1280×720／640×480 的新图形版画面已检查。
- 新增画面不再强制像素风。幻视通过浏览器 Sunburst 生成，为暗黑手绘半写实，两种各八向独立透明图，不镜像；不是主角八向动画。
- 隐形怪应周期显现，潜伏仍可辨轮廓。用户于 2026-10-21 进一步澄清：潜伏时也应移动追踪；“不会动”是在报告当前问题，并非要求静止。商店与休整中央物件不虚化。San 低时实现渐强视觉影响及克苏鲁幽灵／异形幻视。
- 正式小怪与 Boss 美术按用户“先搁置”保持暂停；神明徽章仅交付提示词，不生成。既有四个动画压缩包及交付清单保留。

## 已实现内容

- 低 San 回稳仅确认进入 Boss 才消费；继续探索、取消选房不消耗，最终房保留 Boss 出口。
- 战斗 HUD 增加冲刺储备／回充、Q 蓄力／冷却、C 冷却、Boss 血条／持续阶段与局内铜币。
- 正常再出发更换 seed，调试 seed 可复现；后段战斗波次及出生组合变化。
- 清房铜币、商店与宝箱互斥选择及独立供应界面；真实交互与线索位置固定，不随玩家漂移。
- 商店 `trade_counter`、休整 `stone_basin`／`lamp_table` 保持不透明；其他遮挡沿用淡出策略。
- 义肢 Lv3 环周攻击效果贴合命中阶段，Lv2 保持前向撕裂，取消／受击清理。
- 普通战斗每房最多一只疑影：4 秒可见轮廓潜伏（alpha .72）与 2.6 秒显形循环，显形初始 .8 秒安全窗；潜伏时保持移动追踪、可命中、无接触伤害，仅显形安全窗暂停追击与接触伤害。破雾永久解除该房循环并清局部柔雾，安全房／Boss 不生成此内容。该移动修正与新增真实速度回归已写入，待本轮 Unity 验证；上文历史测试结果不能证明本次修改。
- San ≥75 清明，50–74 轻暗角，<50 战斗房间歇幻视，<25 增强，0 保留最重；幻视无伤害和碰撞，朝玩家八向切换，安全房／菜单／过场／死亡隐藏，设置可降强或关闭。完整 San 崩溃传送仍未实现。
- 手柄全局交互及主要面板焦点、确认、返回、滚动与防穿透；未完成实体手柄人工验收。

## 验证边界

互动标识改图形之前，全量 EditMode 205/205、PlayMode 138/138，零失败／跳过／未定。2026-10-21 新图形版全量 EditMode 205/205、PlayMode 138/138，零失败／跳过／未定，结果为 `editmode-graphics-final.json` 与 `playmode-graphics-final.json`。原始结果统一位于 `docs/evidence/current/game-improvements-implementation-2026-10-20/`，旧结果不与新结果累计。

已有真实运行探针检查：低 San 继续探索至最终 Boss 入口后才使用回稳；商店柜台与休整中央物件实际遮挡玩家时仍 alpha1；Boss 第一／第三阶段血条、小屏 HUD；疑影自然潜伏→显形→潜伏及幻视方向切换。运行使用调试定位、清敌与冻结，不等于人工正常整局。

`san-staged-1280.png` 是强制显示两族并延寿冻结的素材展示帧，不证明自然出现频率。`whirl-640.png`／`whirl-runtime.json` 是早期未成功捕捉第三连击环周的诊断记录；2026-10-21 已补成功的 `graphics-whirl-640.png`／`graphics-whirl-runtime.json`，由真实 `TryAttack` 三连到 combo2／STRIKE 后降速展示，完整环周可见，OuterRadius2.25。仍使用调试清敌／定位和禁玩家物理，不代表正常整局战斗验收；相关命中范围与取消清理另有自动测试。旧 shop/rest 截图带用户拒绝的文字牌，已由2026-10-21的 `graphics-*.png` 补充最终图形版画面。

独立静态复核未发现新的确定性阻断；无完整人工通关、实体手柄、声音试听、新独立构建或最终审美验收。

## 素材与交付位置

- 幻视源稿、原始提示词、八向联系表和 QA：`gdd/design/art/source/san_visions_2026_10_20/`。
- 游戏幻视：`Assets/_Project/Resources/SanVisions/`，16 张 512×768 RGBA，PPU256，Bilinear，无压缩／mip，底部 pivot。
- 归一化工具：`tools/normalize_san_visions_20261020.py`。两张 sheet 使用原生 alpha，不可按透明像素中残留的灰底 RGB 重新抠图；每族统一尺度。已运行 `--turnarounds-only --strict`，16 图技术检查通过，联系表已目检。
- 动画清单：`gdd/design/art/source/animation_production_2026_10_20/`，162 项 = 148 视频 + 14 静态。Boss 3 项单列，其余 37／36／36／36。完整主角八向／正式过场仍待制作。
- 四个编号 ZIP：`tmp/animation-deliveries-2026-10-20/`，文件名依次为 `01_八向移动与渡船.zip`、`02_八向连击与战斗过渡.zip`、`03_蓄力受击与神明显现.zip`、`04_死亡交互义肢与选取.zip`。

## 2026-10-20 暂停时的编辑器状态（历史）

- 已退出 PlayMode，解除冻结；`Time.timeScale=1`。
- 幻视检查前的 San 设置已恢复为 Medium。
- `NarrativeRuntimeOptions.ProfilePathOverride=null`，`Enabled=true`；测试使用隔离档 `Temp/GameImprovementAudit/profile.json`，未写用户原档。
- GameView 恢复原 index0（FreeAspect），仅移除本轮新增的两个 `Codex audit` 临时尺寸；相关 SessionState 已清除。
- Unity 返回 `playing=False; profileOverride=<null>; narrativeEnabled=True; timeScale=1; viewRestored=True; auditSizesRemoved=2; sceneDirty=False`。
- `TimeManager.asset` 的 Unity 自动序列化格式变化已还原；其他工作区修改保留。
- 子代理已停止，未再启动测试、编译或生成素材。

## 2026-10-21 续作状态

图形版标识已完成新程序集加载，全量 EditMode 205/205、PlayMode 138/138 通过。`graphics-*.png` 已检查：商店近处金箭头和局部星光、远处小暗箭头无星光；休整房、入口五处互动位置和锁定出口；实际调整灯芯并领取赐福后双箭头解锁；640×480商店和交易模态全隐藏。方法为调试 seed／定位、暂禁玩家物理及控制固定站位，不代表正常人工通关。小屏 near-runtime JSON 是刚切换尺寸时旧布局读数，最终布局以 PNG 为准。

七张图形标识画面独立复核未发现明显遮挡／误导。入口灯芯的完成勾与背景灯火混合，辨识不够明确；只确认完成状态逻辑和出口解锁，不宣称完成勾已通过清晰视觉验收。义肢完整环周已成功补帧。

本轮验证和清理已完成，完整画面、测试原始结果及体验边界见[证据说明](../evidence/current/game-improvements-implementation-2026-10-20/README.md)。旧文字版画面不能作为新标识验收，旧轮次测试数量不累计。

## 2026-10-21 最终编辑器状态

- 已退出 PlayMode、解除降速和冻结；`Time.timeScale=1`。
- `NarrativeRuntimeOptions.ProfilePathOverride=null`、`Enabled=true`，隔离档为 `Temp/GameImprovementAudit20261021/profile.json`，未写用户原档。
- GameView 已恢复原选择，移除本轮新增的两个临时尺寸；场景未脏。
- [清理原始记录](../evidence/current/game-improvements-implementation-2026-10-20/graphics-final-cleanup.json)返回 `playing=False; profileOverride=<null>; narrativeEnabled=True; timeScale=1; viewRestored=True; auditSizesRemoved=2; sceneDirty=False`。
- `TimeManager.asset` 当前无差异，无需还原。未新建独立构建、未提交或推送。

最终交付须回应原两处批注并带 `:codex-annotation{index="1"}`、`:codex-annotation{index="2"}`，区分已实现、已验证与待用户体验判断；不把幻视八向说成主角八向已完成。

## 技术续接要点

Unity 6000.6.2f1。CLI 使用 `C:/Users/Lenovo/.cache/codex-runtimes/codex-primary-runtime/dependencies/python/python.exe -X utf8 C:/Users/Lenovo/.codex/skills/unity-cli-agent/scripts/cli/cs.py`，工作目录为项目，不传 `--project`。payload 仅写 `Temp/CSharpConsole/AgentScratch/`，不要写入 Assets。此前 editor/status、playmode、test、scene.open、GameView capture 的 discovery 已关闭；项目 custom catalog／相关 snippets 无对应状态探针，以 raw exec 补缺。没有需要重新打开 Unity 窗口的授权或理由。

编辑器日志为 `Logs/Editor.log`。`cs refresh --wait 0` 有时携带旧 Unity2022 错误，实际请求仍异步运行，必须结合真实日志及新程序集确认；勿用旧成功测试冒充新编译。所有测试顺序执行，不重叠。

临时恢复脚本：`improvement-visual-probe-restore.cs`、`improvement-pause-cleanup.cs`。运行 fixture／capture 文件仍位于 AgentScratch，证据命名和方法参见本记录及证据 README。2026-10-20 暂停恢复与2026-10-21最终清理均已完成，当前无需继续调用这些探针。
