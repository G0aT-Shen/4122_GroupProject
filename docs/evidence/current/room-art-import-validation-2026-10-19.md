# 房间导入兼容验证

> 开发记录署名：Shen Hanyang

日期：2026-10-19。同步基线：`193958acad7a0959d1a775c9b9e7b48442bf37fa`。
实现、操作和未完成项见[接入说明](../../development/room-art-ppu48-import.md)。

| 检查 | 结果 | 边界 |
| --- | --- | --- |
| GitHub main同步 | 本机HEAD与origin/main均为193958a | 快进到已有提交，无新提交或推送 |
| C#兼容编译 | 通过，0错误 | Unity2022.3.62f3c1托管程序集、Roslyn；两份导入脚本和测试源码；Tilemap引用使用临时编译适配类 |
| 独立尺寸规则测试 | 14通过、0失败 | Mono直接调用生产程序集中的测试，使用真实Unity Vector2Int/NUnit；未运行Unity编辑器 |
| Unity真实导入测试 | 未执行 | 独立临时工程启动时因无有效许可证退出，未发现目标Unity6000 |
| 实际blessing及Boss接入 | 未执行 | 当前六房仍为旧图；正式三倍尺寸图尚未交付 |

兼容编译的CS0649提示来自JsonUtility反序列化字段，与原构建器使用方式一致。
此次结果不覆盖既有全量111/74项测试，也不能用以宣称6000.6.2f1编译或美术迁移完成。

[机器可读汇总与六房尺寸](room-art-import-validation-2026-10-19.json)、[14项独立测试原始输出](room-art-import-policy-tests.txt)。
对照同步基线逐一校验了184份既有房间资源、预制体、场景和运行时文件，内容一致（文本比较规范化换行）。机器汇总中的暂存/提交/推送状态记录本地验证检查点，早于后续用户授权的分支与草稿PR发布。

独立规则测试覆盖：旧图保世界尺寸、三倍画布采用PPU48、精英/Boss目标尺寸、混用层拒绝、非三倍/错误高度/零尺寸拒绝、无效逻辑画布/缺层数组拒绝、严格PPU48预检拒绝旧图。

仍待在目标Unity运行的5项真实导入用例覆盖：旧图、blessing大小和Boss大小的源分辨率/世界边界、导入设置、Standalone压缩与2048覆盖修复、重复导入保GUID和meta、预览/JSON/CSV不变，以及失败前不改任何层和缺层拒绝。

本机可复查的临时材料位于工程外层 `tmp/room-art-import-tests/`：`compile.rsp`、`RoomArt.CompileValidation.dll`、`policy-results.txt`、`PolicyTestRunner.cs`、`editor.log`。
临时工程没有打开正式Unity6000项目，不作为需提交的交付文件。Unity日志明确记录 `No valid Unity Editor license found`，没有生成成功的Test Runner结果。
