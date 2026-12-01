# 第三阶段验证记录

> 开发记录署名：Shen Hanyang

本阶段处理资源生命周期、依赖可移植性与候选构建。用户已自行完成录像，并明确要求恢复音乐；当前音乐 0.85、环境声默认 0.7、音效 0.8、总音量 1。没有重新录制视频。

## 动作资源

- Rend 与 Whirl 共 16 组从每组 121 帧精简到实际采样区间，合计移除 877 帧，保留 1,059 帧；整个 ActionPack04 从 3,872 帧变为 2,995 帧。
- 保留 PNG 内容和导入 GUID，帧序号与接触标记同步平移，fps、播放时长、枢轴、PPU 和点过滤保持不变。
- 原始 PNG/meta 已归档在仓库内 `gdd/design/art/source/actionpack04-runtime-compaction-2026-12-01/`，逐帧映射及 SHA256 在本目录 `actionpack04/`。
- 理论减少 137.03125 MiB RGBA 展开量；不是发布版显存实测，也不能直接当作安装包减少量。
- [全量资源 EditMode：27 项通过](actionpack04-all-editmode-27.xml)，含全部保留帧字节、导入锚点及多个速度下的采样一致性检查。
- [资源与战斗 PlayMode：96 项通过](resource-regression-96.xml)，覆盖动作、主教三阶段、水面、转场及资源回收；[San 与转场补充：16 项通过](transitions-san-16.xml)。两组存在重叠，不累加为独立用例数。[最终转场与 San 回归：17 项通过](transitions-san-final-17.xml)，包含准备阶段单次跳过输入的新增检查。

## 依赖与构建

12 个原绝对路径包按原版本收进 Vendor；已有 CSharp Console 保持。许可证及来源校验清单保留，项目级修改见 `Vendor/project-tool-policy.md`。MCP 工具程序集仅供编辑器使用，重复 Roslyn 停用。

[运行中的包来源与编译器核对](tool-package-state.txt)确认全部解析到工程内；[干净副本路径检查](clean-portable-dependencies.json)通过。44 个固定 NuGet 包的 45 个 DLL 与原始包逐字节核验后随工程提供，导入设置限定编辑器；许可证和来源记录保留。首开仍需联网恢复 Unity 注册包。修正了本机排除规则遮蔽整个依赖目录、通用 Logs 规则误排除工具源码的问题；副本工具会校验所有上游源文件、固定 DLL 和许可证，缺失时直接失败。

[基线构建](baseline-build.json)为 Unity 6000.6.2f1、Windows x64、非 Development 的 Playable 场景构建；成功，0 错误、14 警告。实际 Managed 输出没有 MCP、SignalR、Roslyn 或 CSharp Console 工具 DLL。

[基线输入指纹](baseline-inputs.json)记录构建前 Assets、Packages、ProjectSettings、Vendor 内容。[干净副本源清单](clean-source-inputs.json)只复制 Git 已跟踪及未忽略候选源文件，不复制 Library、用户设置或本机隐藏工具目录。它包含尚未提交的本轮及既有工作，不代表某个 Git 提交。

## 独立客户端基线

[基线测量](baseline-probe.json)：1280×720、RTX 4070 Laptop、非编辑器/非 Development。两次循环均走正式房间、真实阶段切换与归岸；为隔离资源成本，关闭主教自动出招，并跳过影片，不属于激烈战斗帧率测试。

第一次入主教房间同步操作 959.742 ms，观测最大帧 967.292 ms；P1 即持有 P1/P2/P3 攻击帧 168/456/476。归岸和第二次开始后仍持有这些缓存。

报告的 `allocatedBytes` 是 Unity 原生分配统计；`textureBytes` 是该发布配置下 Profiler API 对 Texture2D 的报告值，未完整体现所有非可读纹理的 GPU 分配，不能当成显存。主教缓存计数、Texture2D 对象数和操作时间是此次直接对照指标。

## 优化后的独立客户端

[候选构建](candidate-build.json)成功，0 错误、14 警告；[候选输入指纹](candidate-inputs.json)、[实际程序集清单](candidate-assemblies.json)、[测量原始记录](candidate-probe.json)和[结构化前后对照](resource-comparison.json)均已保存。两次循环均完成，未捕获运行时 Error/Exception。[14 条构建警告](candidate-build-warnings.txt)主要为 Unity API / 开发编译宏弃用提示、TMP 着色器旧 pragma，以及未配置 `com.unity.pipeline` 开发工具的 Player 入口（不是 URP 渲染配置缺失）。

| 同机同分辨率单次对照 | 原加载方式 | 改进后 |
| --- | ---: | ---: |
| 首次进入主教房间同步操作 | 959.742 ms | 200.934 ms |
| 首次入场最大观测帧 | 967.292 ms | 207.112 ms |
| P1 持有的三阶段攻击帧合计 | 1,100 | 168 |
| 第一次归岸后攻击缓存 | 1,100 | 0 |
| 第一次归岸后 Texture2D 对象数 | 1,880 | 513 |
| 第二次入场同步操作 | 7.158 ms | 133.339 ms |
| 第一次归岸采样最大帧 | 16.667 ms | 102.481 ms |

P2、P3 资源在转场黑屏覆盖下按动作分批准备，首次跳过转场耗时从 248/262 ms 变为 659/705 ms，期间最大帧从 49/63 ms 变为 39/44 ms。缓存回收换来了再次入场的重新加载成本和约 102 ms 的离场整理帧；不是所有路径都更快。真实剧情流程通常在归岸过场中更换世界，此处探针直接切换，以暴露整理成本。

本改动没有承诺 60 FPS，也没有改变攻击图片、动作时序、水波几何或主教伤害。战斗规则由运行测试覆盖，主观手感、音效试听仍需要用户体验。

## 干净目录验收与交付

[空 Library 构建结果](clean-build.json)：成功，0 错误、14 警告。源目录为 `C:/WhisperStage3Clean`，未复制原 Library 或本机隐藏工具配置；先校验固定依赖及 2,126 个上游包源文件，再从零解析、编译、导入和构建。

[干净客户端运行记录](clean-probe.json)完成两轮十个采样点，无运行时 Error/Exception；第一次入主教房间 240.885 ms，P1 仅载入 168 张攻击帧，两个归岸采样的三阶段缓存均为 0。结合前一候选实测，首次入场约 0.20–0.24 秒，原方式约 0.96 秒。不是统计平均值。

[源码校验](clean-source-verification.json)和[发布程序集清单](clean-assemblies.json)已保存。候选来源为当前未提交工作区快照，包含此前已有成果；没有替用户暂存或提交。完整仓库内的测试和归档证据保留，干净副本用于构建验证。

交付客户端：`C:/Users/Lenovo/WhisperValidation/stage3/clean-candidate/Whisper.exe`。源快照、构建和原始测量保留。尝试清理本次验证副本的四个可再生 Library 缓存时，自动审批以“blocked by policy”拒绝执行，未删除这些目录；它们仍位于 `C:/WhisperStage3Clean/`。既有正式构建不受影响。

第三阶段已完成，第四阶段尚未启动。音乐仍为 0.85，环境声 0.7、音效 0.8、总音量 1；临时 PlayMode 测试设置已恢复，没有待恢复的背景运行或播放重载覆盖。
