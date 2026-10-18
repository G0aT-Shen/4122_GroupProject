# 早期免费视觉资源来源记录

> 开发记录署名：Shen Hanyang

收集日期：2026-10-03。两份压缩包均通过作者的免费入口下载，支付金额为零。旧动作和特效方案于2026-10-18退役，原始压缩包已随废案清理；需要追溯时查阅Git历史。以下保留当时来源、许可与散列。

| 原件 | 作者与来源 | 授权 | SHA-256 |
| --- | --- | --- | --- |
| `hormelz_melee-character.zip` | [Hormelz 八方向近战角色](https://hormelz.itch.io/8-directional-melee-character) | CC0，作者页面明确允许任意用途、无需署名 | `38d888e304c2f8c7ee71cea6dd06a998813bf6239243230ab0b95c0aa79a1c22` |
| `kenney_particle-pack.zip` | [Kenney Particle Pack](https://kenney.nl/assets/particle-pack) | 包内 License.txt：CC0，允许个人与商业项目 | `b631d4b07f7002549fdcf155f01141ad482f79f3440e4e301eed49ce5f1d8958` |

2026-10-18 用户确认采用当前动作和像素特效，旧运行图集、专用生成器及参考压缩包已删除。本目录仅保存来源说明，当前状态见[清理记录](../../docs/evidence/current/legacy-visual-cleanup-2026-10-18.md)。当时 Unity 只导入规范化 PNG 和自写的接入代码，没有导入下载包里的 Unity 示例包。

Hormelz 只作为动作测量参考，适配到工程原 CA-01 的分层像素，武器按撬棍重新制作持握与三段攻击姿势；输出仍为原主角前 / 后 / 侧三方向及左侧镜像，30 clips / 339 帧，没有接入下载角色的外观。Kenney 掩膜生成 18 组 / 206 帧特效与 18 条赐福表现映射。

早期重建脚本与 `Import CC0 Visual Library` 菜单已移除；当前制作流程见[项目工具](../../tools/README.md)。

查阅过的 BDragon1727 大包免费版要求商业使用付费且限制素材再分发，因此没有下载或接入它。上述两套历史素材均为 CC0，当前运行时已不再使用。
