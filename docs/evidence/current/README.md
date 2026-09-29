# 当前验证记录

核对日期：2026-09-29。Unity 6000.6.2f1；工程入口为 `Assets/_Project/Scenes/DrownedPortL01_25D/Playable.unity`。

## 最新自动测试

| 套件 | 结果 | 原始记录 |
| --- | --- | --- |
| EditMode | 41/41 通过，0 失败、0 跳过 | [XML](editmode-results.xml) |
| PlayMode | 10/10 通过，0 失败、0 跳过 | [XML](playmode-results.xml) |

本次使用 Unity 批处理 Test Runner 重新执行现有测试，编译及测试完成。批处理首轮键盘注入用例因无 Game View 焦点失败；该用例现在临时将模拟输入路由至游戏，并在 finally 中恢复设置。修正后完整 PlayMode 套件通过，游戏输入行为和项目设置未为测试放宽。

复验命令（Unity.exe 路径按本机安装位置替换）：

```powershell
Unity.exe -batchmode -projectPath <工程绝对路径> -runTests -testPlatform EditMode -testResults <结果绝对路径>/editmode-results.xml -logFile <日志绝对路径>
Unity.exe -batchmode -projectPath <工程绝对路径> -runTests -testPlatform PlayMode -testResults <结果绝对路径>/playmode-results.xml -logFile <日志绝对路径>
```

两套测试顺序执行，不同时打开同一项目的两个 Editor；不附加会提前终止测试的 `-quit`。

## 当前实机与范围

入口房最新物理和窗口检查见 [专项记录](../entrance-alignment-2026-09-29.md)：36 组走路冲撞、36 组冲刺、后门切房、6 种比例 × 4 个位置的视口边界检查。入口画面见 [当前截图](../../../outputs/entrance-fullscreen-gameview.png)，其余七房的原型风格见 [战斗房参考](../drowned-port-playable/playable-combat-refined.png)。

自动测试通过不代表完成 Windows 打包、干净机性能、所有房间人工实玩或完整六周 Demo 验收。入口仍缺独立前景遮挡；完整随机图、构筑、正式 Boss 和存档仍为待办。当前文件夹只保留最新测试结果；旧记录由 Git 历史追溯。
