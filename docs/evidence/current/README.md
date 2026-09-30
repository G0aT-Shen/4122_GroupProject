# 当前验证记录

> 开发记录署名：Shen Hanyang

核对日期：2026-10-01。Unity 6000.6.2f1；工程入口为 `Assets/_Project/Scenes/DrownedPortL01_25D/Playable.unity`。

## 最新自动测试

| 套件 | 结果 | 原始记录 |
| --- | --- | --- |
| EditMode | 80/80 通过，0 失败、0 跳过 | [Unity CLI JSON](week3-editmode-results.json) |
| PlayMode | 14/14 通过，0 失败、0 跳过 | [Unity CLI JSON](week3-playmode-results.json) |

本次通过已连接编辑器的 Test Runner 执行。EditMode 覆盖 24 种子的房图约束、18 配置、同神三候选、三神共存、持有权重 ×1.5、取消/重复确认及选择/主动成本分离。PlayMode 包含原 10 项及新增 4 项实际 Playable 流程：入口与战后领奖、取消重开、回溯、San=39/40 快照、休整、一次回稳、死亡 R 重开和 RunStarted 通知。

最终 PlayMode 使用 `cs test playmode --group 'Whisper.Tests' --wait 60 --json`。此前一次无筛选运行在脚本导入后返回 0 项，不作为通过证据；明确指定项目测试组后实际运行 14 项通过。CLI 时间为 UTC，换算北京时间均为 2026-10-01。旧 XML 的 41/10 项仅是历史基线，未改写为这次结果。

无编辑器打开时，可使用批处理复验（Unity.exe 路径按本机安装位置替换）：

```powershell
Unity.exe -batchmode -projectPath <工程绝对路径> -runTests -testPlatform EditMode -testResults <结果绝对路径>/editmode-results.xml -logFile <日志绝对路径>
Unity.exe -batchmode -projectPath <工程绝对路径> -runTests -testPlatform PlayMode -testResults <结果绝对路径>/playmode-results.xml -logFile <日志绝对路径>
```

两套测试顺序执行，不同时打开同一项目的两个 Editor；不附加会提前终止测试的 `-quit`。

## 当前实机与范围

已打开 Playable、进入播放并检查 [入口三选一截图](week3-entrance-blessing.png)。实际 Game View 为 989×498，中文名称、描述、稀有度、选择成本和取消按钮可读。当前为临时 OnGUI，正式 UI 由6号集成；截图后退出播放。

新增 PlayMode 使用开发联调按钮击败遭遇，证明流程衔接，不等于人工实战平衡或精确 San=39 教学脚本验收。18 条赐福当前为配置、候选和交易接口，具体效果及叠加互斥未接入。

入口房最新物理和窗口检查见 [专项记录](../entrance-alignment-2026-09-29.md)：36 组走路冲撞、36 组冲刺、后门切房、6 种比例 × 4 个位置的视口边界检查。入口画面见 [当前截图](../screenshots/entrance-fullscreen-gameview.png)，其余七房的原型风格见 [战斗房参考](../drowned-port-playable/playable-combat-refined.png)。

自动测试通过不代表完成 Windows 打包、干净机性能、所有房间人工实玩或完整六周 Demo 验收。入口仍缺独立前景遮挡；完整地图候选策略、构筑、正式 Boss 和存档仍为待办。当前文件夹保留本次 JSON 和此前 XML 基线，范围与时间分别标明。
