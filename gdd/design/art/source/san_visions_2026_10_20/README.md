# 低 San 幻视素材 · 2026-10-20

> 开发记录署名：Shen Hanyang

用户当前要求：不再以像素风限制新增画面；使用浏览器中的 **gpt-image-2.5-sunburst** 制作克苏鲁风格幽灵、丑怪与不可描述之物。正式小怪/Boss美术继续搁置；本目录仅为无伤害幻视素材，不生成神徽。

## 八向补齐（用户最新反馈）

“只有正面不够”已落实为每种8个独立角度，共16张方向图；顺序为S／SW／W／NW／N／NE／E／SE。两张1536×1024的4×2原图由同一Sunburst高质量页面生成；实际提示词见[八向提示词](turnaround_prompts.md)。未使用图像上传功能，不声称以参考图编辑。

幽灵的兜帽、长短臂与腹腔触肢，以及异形的六臂、肩部块体与背部螺壳在各角度保留可识别特征；正侧背面已目检，未用镜像生成方向。生成图仍有局部组织褶皱差异，不能作为精确建模转面图。幻视不会播放行走或攻击动画。

脚本识别源图原生Alpha（透明像素RGB含灰色底色，不能据RGB直接抠图），仅清除Alpha≤3的噪点，每族统一缩放、脚底752、512×768 RGBA。两族严格技术检查均通过：无实质形体触格边、无输出边界裁切、方向输出互异。联系表附方向与脚底线；这些辅助标记不进入游戏图。

- [幽灵八向联系表](drowned_ghost_turnaround_contactsheet.png)
- [异形八向联系表](impossible_witness_turnaround_contactsheet.png)
- `*_turnaround_qa.json`：逐方向源/输出Alpha、边界、共用缩放及SHA256。

游戏加载`{drowned_ghost,impossible_witness}_{s,sw,w,nw,n,ne,e,se}.png`，首次出现即朝向玩家，每0.2秒更新；方向边界保留7.5度滞回，保持固定位置，禁止flipX/flipY。此前两张base图保留为参考及资源缺失时的降级路径。

## 首轮单张生成与导入（保留来源）

- 工具：用户指定的 https://sotaai.org/image-studio，页面显示模型 gpt-image-2.5-sunburst，质量“高 · 精细成图”。首轮每种各生成一张，随后追加上文八向图。最初 gpt-image-2 的像素风试稿已弃用，未接入。
- 幽灵原图：1024×1536；异形原图：1145×1374。网站均未遵循所请求的1024正方形尺寸，以返回文件实际尺寸记录。
- 页面“下载PNG”写入本地后，用Pillow完整解码校验并无损重存为本目录的 `*_sunburst_source.png`；保留成图像素，原浏览器下载的临时后缀文件未被更名或删除。
- 规范化脚本：`tools/normalize_san_visions_20261020.py`。去纯黑底、保留柔边与暗部，归一为512×768 RGBA，脚底留16px透明边。原图不覆盖。
- 游戏文件：`Assets/_Project/Resources/SanVisions/drowned_ghost.png`、`impossible_witness.png`。Bilinear、无mipmap、无压缩、256PPU、脚底锚点；实际世界高度由表现组件统一。
- QA：`raster_qa.json` 记录尺寸、Alpha范围、可见边界与来源SHA256。素材是生成内容，未声称第三方授权或人工美术审核完成。

## 运行标准

San 75及以上画面清明；50–74轻度暗角与既有色偏；低于50，在战斗、精英和Boss房间歇出现幻影；低于25提高频率与不透明度。0仍属于最重表现档，当前原型没有完成GDD中完整的崩溃传送流程。

幻影无碰撞、无Health、无伤害组件，不计敌人数；只短暂出现约3.2秒，淡入0.4秒、淡出0.65秒，避开主角、奖励点和出口。安全房、家、过场和菜单不显示幻影。设置“低”降低强度，“关闭”移除全部San视觉覆盖。无频闪、无全屏发光。

这套内容与真实的疑影敌人不同：真实疑影保留明显轮廓，4秒潜伏/2.6秒显形循环，显形先有0.8秒安全窗；破雾可永久解除本房敌人的潜伏并清雾。

## 完整提示词

### drowned_ghost

Production game asset: ONE full-body spectral hallucination creature for a dark hand-painted 2.5D cosmic-horror port game. A drowned faceless shrouded ghost, elongated unequal arms with impossible joints, torn wet burial cloth and seaweed-like strands, hollow chest with an unsettling knot of slender eel-like tentacles. Uncanny, ugly, solemn and indescribable; not a friendly fantasy ghost. High-detail painterly semi-realism, natural organic brush texture, convincing volume and anatomy distortion, soft cool gray-green highlights and restrained dark violet shadows, subtle damp translucent material, no pixel art or voxel shapes. Three-quarter orthographic game view, the entire creature centered and fully within frame, isolated on perfectly flat pure black #000000 background, no shadow or scenery, generous clear padding on all sides. Strong readable silhouette for brief peripheral apparitions in low sanity, not a boss portrait or poster. No glow halo, no bloom, no gore splatter, no words, no labels, no frame, no UI, no watermark.

### impossible_witness

Production game asset: ONE full-body impossible apparition for the SAME dark hand-painted semi-realistic cosmic-horror port game. A hideous eyeless asymmetrical witness: hunched swollen torso folded into a spiral, an empty vertical facial cavity, six long mismatched jointed arms bending inward, dangling tendrils and fused mollusk folds, suspended over two thin bent legs. Alien anatomy that almost resembles a person but never resolves into one, solemn cosmic dread, grotesque and indescribable, not a cute monster, not a familiar animal. Match a drowned shrouded ghost palette: cold desaturated gray-green, damp ivory skin, muted violet cavities, sparse soft highlights. Organic hand-painted illustration with convincing volume and fine painterly texture; no pixel art, no voxel or blocky edges. Three-quarter orthographic gameplay view, full body centered, every appendage visible inside frame. Isolated on perfectly flat pure black #000000, ample padding, no cast shadow, no scenery. A fleeting harmless low-sanity hallucination asset, strong silhouette at small game scale. No glowing aura or bloom, no blood spray, no lettering, no labels, no frame, no UI, no watermark.
