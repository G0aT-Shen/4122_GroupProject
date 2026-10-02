# 当前验证记录

> 开发记录署名：Shen Hanyang

核对日期：2026-10-03。Unity 6000.6.2f1；工程入口为 `Assets/_Project/Scenes/DrownedPortL01_25D/Playable.unity`。

最新动作修正：[CA-01 侧面撬棍握持修复](ca01-grip-repair.md)，包含三段攻击全 36 帧与实际运行姿势；原主角外观保留。

## 最新自动测试

| 套件 | 结果 | 原始记录 |
| --- | --- | --- |
| EditMode（2026-10-01，未重跑） | 80/80 通过，0 失败、0 跳过 | [Unity CLI JSON](week3-editmode-results.json) |
| PlayMode 原流程（2026-10-01） | 14/14 通过，0 失败、0 跳过 | [Unity CLI JSON](week3-playmode-results.json) |
| 庭院完善（2026-10-03） | 原 14 项通过；新增 2 项单独筛选通过 | [专项执行与画面记录](courtyard-polish-review.md) |

上述历史自动测试通过已连接编辑器的 Test Runner 执行。EditMode 覆盖 24 种子的房图约束、18 配置、同神三候选、三神共存、持有权重 ×1.5、取消/重复确认及选择/主动成本分离。PlayMode 包含原 10 项及新增 4 项实际 Playable 流程：入口与战后领奖、取消重开、回溯、San=39/40 快照、休整、一次回稳、死亡 R 重开和 RunStarted 通知。

2026-10-03 后续撬棍动作、CC0 特效、赐福获取防重和战斗触发修改未新增或重跑自动测试；以上结果不能证明本轮修改。Unity 导入与运行画面检查见[撬棍与素材接入记录](free-visuals-review.md)及[最新赐福触发记录](blessing-trigger-review.md)。

最终 PlayMode 使用 `cs test playmode --group 'Whisper.Tests' --wait 60 --json`。此前一次无筛选运行在脚本导入后返回 0 项，不作为通过证据；明确指定项目测试组后实际运行 14 项通过。CLI 时间为 UTC，换算北京时间均为 2026-10-01。旧 XML 的 41/10 项仅是历史基线，未改写为这次结果。

无编辑器打开时，可使用批处理复验（Unity.exe 路径按本机安装位置替换）：

```powershell
Unity.exe -batchmode -projectPath <工程绝对路径> -runTests -testPlatform EditMode -testResults <结果绝对路径>/editmode-results.xml -logFile <日志绝对路径>
Unity.exe -batchmode -projectPath <工程绝对路径> -runTests -testPlatform PlayMode -testResults <结果绝对路径>/playmode-results.xml -logFile <日志绝对路径>
```

两套测试顺序执行，不同时打开同一项目的两个 Editor；不附加会提前终止测试的 `-quit`。

## 当前实机与范围

已打开 Playable、进入播放并检查 [入口三选一截图](week3-entrance-blessing.png)。实际 Game View 为 989×498，中文名称、描述、稀有度、选择成本和取消按钮可读。当前为临时 OnGUI，正式 UI 由6号集成；截图后退出播放。

当时新增 PlayMode 使用开发联调按钮击败遭遇，证明流程衔接，不等于人工实战平衡或精确 San=39 教学脚本验收。当时 18 条赐福仅有配置、候选和交易接口；后续战斗触发改动不在这些历史测试覆盖中。

入口房最新物理和窗口检查见 [专项记录](../entrance-alignment-2026-09-29.md)：36 组走路冲撞、36 组冲刺、后门切房、6 种比例 × 4 个位置的视口边界检查。入口画面见 [当前截图](../screenshots/entrance-fullscreen-gameview.png)，其余七房的原型风格见 [战斗房参考](../drowned-port-playable/playable-combat-refined.png)。

2026-10-03 庭院已补上独立前景遮挡、碰撞细节、门反馈、环境互动、水波与灯火；HUD 原生字号绘制及 Game View 关闭低分辨率预览的记录见上述专项。自动测试通过不代表完成 Windows 打包、干净机性能、所有房间人工实玩或完整六周 Demo 验收。完整地图候选策略、构筑、正式 Boss 和存档仍为待办。旧 JSON 和 XML 基线保留并分别标明时间。
