# 免费视觉资源原件

> 开发记录署名：Shen Hanyang

收集日期：2026-10-03。两份压缩包均通过作者的免费入口下载，支付金额为零。

| 原件 | 作者与来源 | 授权 | SHA-256 |
| --- | --- | --- | --- |
| `hormelz_melee-character.zip` | [Hormelz 八方向近战角色](https://hormelz.itch.io/8-directional-melee-character) | CC0，作者页面明确允许任意用途、无需署名 | `38d888e304c2f8c7ee71cea6dd06a998813bf6239243230ab0b95c0aa79a1c22` |
| `kenney_particle-pack.zip` | [Kenney Particle Pack](https://kenney.nl/assets/particle-pack) | 包内 License.txt：CC0，允许个人与商业项目 | `b631d4b07f7002549fdcf155f01141ad482f79f3440e4e301eed49ce5f1d8958` |

Unity 只导入规范化 PNG 和自写的接入代码，没有导入下载包里的 Unity 示例包。许可记录随 [生成资源](../../Assets/_Project/Resources/FreeVisuals) 保存。

Hormelz 只作为动作测量参考，适配到工程原 CA-01 的分层像素，武器按撬棍重新制作持握与三段攻击姿势；输出仍为原主角前 / 后 / 侧三方向及左侧镜像，30 clips / 339 帧，没有接入下载角色的外观。Kenney 掩膜生成 18 组 / 206 帧特效与 18 条赐福表现映射。

重建：在工程根目录运行 `python tools/prepare_free_visuals.py`（Pillow、numpy），再运行 Unity 菜单 `Whisper > Art > Import CC0 Visual Library`。脚本优先读取此目录已有原件；首次缺失时读取本机 Downloads 中同名下载包。

查阅过的 BDragon1727 大包免费版要求商业使用付费且限制素材再分发，因此没有下载或接入它。当前实际使用的两套素材均为 CC0。
