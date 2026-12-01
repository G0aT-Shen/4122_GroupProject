# 全局检查证据

> 开发记录署名：Shen Hanyang

2026-12-01。本轮检查没有修改游戏代码、资源或存档。报告见 [全局检查与优化建议](../../development/full-game-audit-2026-12-01.md)。

| 文件 | 内容与限制 |
| --- | --- |
| current-game.png（过程附件已清理） | 首次连接时正式 Playable 的休整房画面，1208×553。 |
| boss-sample-context.png（过程附件已清理） | 检查结束时座堂战后现场；不是由检查脚本驱动打败 Boss。 |
| [runtime-memory.txt](runtime-memory.txt) | 正在运行的 Editor 中已加载 Texture2D 按资源目录汇总；编辑器口径，不是发布版显存。全局内存与各对象内存不应简单相加。 |
| [live-frame-long-sample.csv](live-frame-long-sample.csv) | 1,800 个唯一游戏帧的时间与 GC 计数，预分配数组收集，回调中不做字符串格式化或场景搜索；不包含逐帧敌人／战斗活动记录。 |
| [frame-summary.json](frame-summary.json) | 排除启动后 30 个样本的汇总，1,770 个有效样本均位于 boss 类型房间。短采样约 6 秒，不能外推整局性能。 |
| frame-sampler.cs.txt（过程附件已清理） | 一次性 REPL 采样源码。采集结束自动注销 Editor 回调并 Dispose ProfilerRecorder；未导入 Assets。 |
| [shield-san-reproduction.txt](shield-san-reproduction.txt) | 隔离对象全量吸收伤害后调用当前应声者回调：HP 10→10，San 100→98。 |
| shield-reproducer.cs.txt（过程附件已清理） | 上述探针。全量吸收由 DamageResolving 模拟，不代表完整赐福装备测试；临时对象在 finally 中销毁，未连接玩家／战役／存档。 |
| [layout-check.txt](layout-check.txt) | 本轮目录检查实际结果，4 个失败项，其中 Schema5 为过期门禁误报。 |

最初尝试的 Profiler 文件捕获未记录有效帧（结果仅 4 字节），没有用于结论。随后改用实际可用的 ProfilerRecorder 计数器；开始的两轮 300 帧探索采样留在本机 exports，不作为正式统计。长采样开始的 30 帧排除以降低 REPL 启动干扰。

本轮没有执行项目全量 Unity 测试、打包、完整人工战斗、逐句试听或实体手柄整局；不将已有专项证据重复计数，也不将测试接口的空用例集计为通过。
