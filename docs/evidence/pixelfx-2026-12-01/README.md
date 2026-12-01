# PixelFX 替换验证 · 2026-12-01

> 开发记录署名：Shen Hanyang

用户最新验收要求：冲刺使用原版。脚本、八方向冲刺图及尘土的原始字节对照见 [original-dash-verification.json](original-dash-verification.json)。当前图集共 68 段 / 591 帧，其中 9 段 / 56 帧为保留的冲刺内容；另外有 16 段 / 192 帧角色锁帧刀光，以及 Boss 独立特效和按原遮罩改制的烘入特效。完整规格见 [scope.json](scope.json)。

| 验证 | 最终结果 | 证据 |
| --- | --- | --- |
| 战斗回归 | 99 通过 / 0 失败；每项使用最新结果 | [合并结果](combat-regressions.json) |
| 资产规格与运行时读取 | 3 通过 / 0 失败 | [EditMode 结果](asset-regressions.json) |
| 独立复核后定向复测 | 39 通过 / 0 失败 | [复测结果](review-fix-retest.json) |
| PixelFX 上游模块 | 28 通过 / 0 警告 | [上游检查](upstream-check.txt) |
| 重复生成 | 456 个输出字节一致 | [重建结果](rebuild-verification.json) |
| 角色与伤害范围配准 | 188 个非凝视输入 alpha 一致；49 个登记前摇字节一致；潮汐可见高度 0.63235 ≤ 判定 0.65 | [配准验证](registration-verification.json) |

独立复核最初指出：烘入效果的筛选会误改角色，以及潮汐水床超过判定高度。这两项均已修复并独立复查通过。治疗、诅咒和吸血导出也显式去除上游示意人的 mask/pixels，避免灰色假人混入游戏。当前 Unity 无编译错误，PixelFX 范围线 shader 在本机受支持。

静态拼图在 contact（过程附件已清理），原图与烘入特效改制对照见 embedded-comparison.png（过程附件已清理）。烘入近战的暗边、动作和覆盖遮罩来自原素材，亮能量组件使用 PixelFX 色阶/纹理；不是重新绘制的 Boss 动作。

实机场景截图：入口（过程附件已清理）、普通攻击（过程附件已清理）、Boss 凝视（过程附件已清理）。这些来自正式 Playable 场景，用运行时接口触发并停在关键帧检查 UI、遮挡和注册关系；不是完整通关录像，也不代表用户已认可全部效果的审美或手感。

初次 99 项回归的 5 个失败及其修复后结果保留在 [首轮](combat-regressions-first-pass.json)、[定向复测](combat-regressions-retest.json) 和 [原版冲刺复测](dash-and-shared-retest.json)。工具返回 0 项的尝试未计入通过数。
