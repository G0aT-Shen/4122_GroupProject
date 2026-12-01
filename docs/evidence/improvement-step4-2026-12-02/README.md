# 第四阶段验证记录

> 开发记录署名：Shen Hanyang

2026-12-02，当前候选工作区，Unity 6000.6.2f1。阶段内容见[开发记录](../../development/stage4-experience-progress-2026-12-02.md)。

## 编辑器验证

[全量 EditMode：354/354](all-editmode-354.xml)，0 跳过。[路线与遭遇专项：45 项](content-editmode-45.xml)包含 1,024 种子的全路线结构与同长度战斗/补给分支检查，已包含在全量中。

| PlayMode 运行 | 通过 / 总数 | 说明 |
| --- | ---: | --- |
| [首轮全量](all-playmode-initial-412.xml) | 406 / 412 | 6 项失败保留原始记录 |
| [受影响分组复验](affected-regression-75.xml) | 71 / 75 | 包含新增死亡页 F10 重绑检查；4 项继续修复 |
| [问题最终复验](final-fixes-playmode-4.xml) | 4 / 4 | 英文布局、遮挡翻转、音乐循环恢复、胜利归岸 |
| [设置 / 家中 / UI](settings-home-ui-final-61.xml) | 61 / 61 | 改键、手柄模拟、存档菜单、赐福与家中设施 |
| [最后 HUD / 胜利页](hud-victory-final-2.xml) | 2 / 2 | 补齐动态快捷键提示后复验 |
| [档案字号与滚动](large-archive-final-2.xml) | 2 / 2 | 换条目保持字号、两比例与两档字号的末尾可达 |

以上有重叠，不相加。[按完整测试名取最新结果](playmode-latest-results.json)：413 个独立 PlayMode 用例全部为通过，0 跳过。不是一次最终全量 413/413 运行。首轮失败分别由主教转场保护等待、旧剪影测试点、胜利模态所有权、旧证据输出目录、开场片与英文长文布局、隐藏字幕网格更新等问题造成；修复后均已复验。实际音乐恢复检查另暴露了 Streaming 停止后的加载状态门禁，已改为正常 Play 重启流。

[档案正文布局报告](large-archive-content-fit.json)覆盖 88 个状态、5,016 次标签检查和 84 次末尾滚动检查，0 失败。修复了选择条目时原有 `fontSize=27/29` 覆盖 120% 设置的问题；显式更新未缩放基础字号，避免首次创建时二次放大。

最终候选输入按 Assets / Packages / ProjectSettings / Vendor 内容记录为[源码指纹](candidate-inputs.json)，包含既有与本轮未提交工作，不代表某个 Git 提交。

## 独立客户端

[最终 Windows x64 增量构建](candidate-build.json)成功，正式 Playable 场景、非 Development，0 错误、1 条警告，输出约 3.40 GB。[最终警告](candidate-build-warnings.txt)为未配置 `com.unity.pipeline` 开发工具的 Player 入口，不是 URP 渲染配置缺失。同一运行时代码的[前一重编译构建](candidate-recompile-build.json)有[13 条警告](candidate-recompile-warnings.txt)，包含既有 Unity API / 开发编译宏弃用；最终增量构建没有重复编译这些文件，不表示已消除弃用项。一次编译后端互斥失败及后续残留状态已通过编辑器重新编译解决，最终构建成功。

构建前后 17,266 个输入的总指纹均为 `917203742cedc1b9f36aee06422c692e15118cec26dc55838f88672bd8a347c8`；[构建后指纹](candidate-post-build-inputs.json)与[差异清单](build-input-delta.json)确认无变化。[实际 Managed 输出](candidate-assemblies.json)有 169 个 DLL，没有 MCP、SignalR、Roslyn / CodeAnalysis 或 CSharp Console 工具程序集。[依赖检查](portable-dependencies.json)通过，45 个工具 DLL 仍只供编辑器使用。构建收尾只清理构建处理器留下的空 `Assets/Resources` 根目录，保留含内容的目录，避免孤立 `.meta` 进入源门禁。本阶段使用第三阶段已验证的可移植工程，未重复声称进行一次新的空 Library 构建。

[新客户端流程报告](client/experience.json)：非编辑器 / 非 Development；真实窗口模式切换、12 秒未确认自动还原、返回撤销均通过。检查 1280×720、1280×960、1920×823 三种比例的三页设置，以及英文 120% 设置、档案、赐福卡。共 15 张运行截图，所有受测控件均在屏幕内，报告无文字溢出。档案重新选择后仍为 120%，末尾字形可滚动到视口，见档案末尾（过程附件已清理）。已查看代表性运行静帧，滚动视口内截断的正文为正常遮罩。

探针完成实际登船 / 启程、进入首战、两波结束、回家结算：出航与归岸的 run ID 相同，结算 1 次，得到 1 页。[第二个独立进程](client/experience-resume.json)从磁盘恢复同一 run ID、结算次数和残页，未捕获 Unity Error / Exception。重启探针只做恢复校验，因此显示预览 / 字号字段为默认 false，不表示首轮检查失败。

客户端：`C:/Users/Lenovo/WhisperValidation/stage4/candidate/Whisper.exe`。常规启动无需验证参数。测试存档独立位于 `C:/Users/Lenovo/WhisperValidation/stage4/qa-delivery/isolated-experience-save/`，没有改用户叙事存档；临时语言与字号已还原。

[编辑器最终状态](final-editor-state.txt)：音乐 0.85、环境声 0.7、音效 0.8、总音量 1；已退出测试，原快速进入播放设置恢复，无待恢复的测试覆盖。既有未提交工作保留，没有暂存或提交。

## 循环小样

《Veil》循环接缝音频（过程附件已清理）为原曲尾部 6 秒与头部 6 秒，重叠 1.2 秒，总长 10.8 秒。由可重现脚本（过程附件已清理）生成，等功率曲线与运行代码一致；[波形报告](veil-loop-preview.json)峰值 −8.75 dBFS，削波样本 0。原曲 SHA256 保持不变。尚未主观试听，淡化接缝的听感由用户判断。

## 当前边界

自动流程探针只在显式 `-whisperExperienceProbe` 参数下运行，使用独立叙事存档目录，临时字号与语言在结束时还原。它通过反射进入首战、直接伤害结束两波，并跳过影片，验证出航、波次、结算与新进程恢复；不将其称为手动全流程通关或真实战斗手感验收。手柄导航使用 Input System 模拟验证，未试实体手柄。音乐只做运行交接与波形分析，尚未主观试听。没有录制视频，也没有据 HUD 分配优化承诺 FPS 提升。
