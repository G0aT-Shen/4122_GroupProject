# 当前验证记录

> 开发记录署名：Shen Hanyang

核对日期：2026-10-05。Unity 6000.6.2f1；工程入口为 `Assets/_Project/Scenes/DrownedPortL01_25D/Playable.unity`。

最新[沉水广场战斗房Tilemap与降噪](combat-tilemap-rebuild-2026-10-05.md)：1920×1344 / PPU48、1120格、11处独立遮挡、16层2帧ASE已接入当前Playable。低噪点地面上补8类18处可编辑地表Tile，覆盖14.56%，池底潮位盘与成组损耗增加层次；原布局/碰撞哈希未变，确认战后奖励才开门。补细节后完整EditMode83/83、PlayMode23/23通过，材质及视差正式验收仍待完成。

最新[CA-01重新抠图与潮钩杖攻击流程](ca01-tidehook-2026-10-05.md)：三视图原精度RGBA、当前30 clips / 339帧八图层ASE、横扫/回钩/重砸与Q蓄力已接入。EditMode83/83、PlayMode22/22通过；原攻击帧断言已按本次新动作接触帧修正。LibreSprite侧面113帧回导与运行图集逐帧一致，实际入口记录命中2+2+4+9，独立临时固定练习目标不纳入房间进度。

最新[入口Tilemap重构](entrance-tilemap-rebuild-2026-10-04.md)：已接入1648×1056 / PPU48分层重绘、770地面切片、三类47规则Tile Palette、6种独立潮湿/破损材质和7处透明像素遮挡。EditMode83/83通过，PlayMode15/16通过，仍为既有攻击帧断言失败。材质与工作色板正式验收、其余七房环境待补。

最新[项目、MCP与六人分工核查](project-audit-2026-10-04.md)：Unity MCP和CLI实测连通；EditMode80/80通过，完整PlayMode15/16通过、1项攻击帧断言失败。两个窄筛选返回0项，不作为通过证据；完整结果保存在 `audit-2026-10-04/`。下周待交付物与完整Demo缺口在报告中分开记录，现有未提交内容保留。

最新动作修正：[CA-01 侧面撬棍握持修复](ca01-grip-repair.md)，包含三段攻击全 36 帧与实际运行姿势；原主角外观保留。

## 最新自动测试

| 套件 | 结果 | 原始记录 |
| --- | --- | --- |
| EditMode战斗房地表细节（2026-10-05，最新） | 83/83通过，0失败、0跳过 | [完整JSON](combat-tilemap-2026-10-05/surface-editmode-results.json) |
| PlayMode战斗房地表细节完整项目组（2026-10-05，最新） | 23/23通过，0失败、0跳过 | [完整JSON](combat-tilemap-2026-10-05/surface-playmode-results.json) |
| EditMode潮钩杖（2026-10-05） | 83/83通过，0失败、0跳过 | [完整JSON](ca01-tidehook-2026-10-05/editmode-results.json) |
| PlayMode潮钩杖完整项目组（2026-10-05） | 22/22通过，0失败、0跳过 | [完整JSON](ca01-tidehook-2026-10-05/playmode-results.json) |
| EditMode入口重构后（2026-10-04） | 83/83通过，0失败、0跳过 | [最新完整JSON](entrance-tilemap-2026-10-04/editmode-results.json) |
| PlayMode入口重构后完整项目组（2026-10-04） | 15/16通过，1失败、0跳过；旧攻击帧断言与新版素材不同，待确认 | [最新完整JSON](entrance-tilemap-2026-10-04/playmode-results.json) |
| EditMode（2026-10-01，历史） | 80/80 通过，0 失败、0 跳过 | [Unity CLI JSON](week3-editmode-results.json) |
| PlayMode 原流程（2026-10-01） | 14/14 通过，0 失败、0 跳过 | [Unity CLI JSON](week3-playmode-results.json) |
| 庭院完善（2026-10-03） | 原 14 项通过；新增 2 项单独筛选通过 | [专项执行与画面记录](courtyard-polish-review.md) |

上述历史自动测试通过已连接编辑器的 Test Runner 执行。EditMode 覆盖 24 种子的房图约束、18 配置、同神三候选、三神共存、持有权重 ×1.5、取消/重复确认及选择/主动成本分离。PlayMode 包含原 10 项及新增 4 项实际 Playable 流程：入口与战后领奖、取消重开、回溯、San=39/40 快照、休整、一次回稳、死亡 R 重开和 RunStarted 通知。

2026-10-03 后续撬棍动作、CC0特效、赐福获取防重和战斗触发修改在当时未新增或重跑自动测试。2026-10-04已重跑现有套件，结果见上表；仍未发现18条战斗效果逐项、卡池耗尽/获取防重和完整叠加互斥的专门回归，不能用历史结果或现有80项通过替代这些验收。Unity导入与运行画面检查见[撬棍与素材接入记录](free-visuals-review.md)及[赐福触发记录](blessing-trigger-review.md)。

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
