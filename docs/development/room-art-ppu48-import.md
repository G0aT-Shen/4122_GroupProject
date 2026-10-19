# 六房 PPU48 图层接入

> 开发记录署名：Shen Hanyang

日期：2026-10-19。基于主分支 `193958acad7a0959d1a775c9b9e7b48442bf37fa`。

## 本次解决的问题

`DrownedPortImportBuilder` 原先递归将关卡目录内所有 PNG 导入为 PPU16 / Max Size2048。
正式新图的目标宽度中，精英房2112、Boss房2496均超过该上限。

现在普通分层房间使用 `DrownedPortRoomArtImporter`：

- 按四层源 PNG 尺寸判断兼容配置，读取的是源图尺寸，不是可能已经被2048限制缩小的导入贴图。
- 四层全部为原 `canvasPx`：保留 PPU16；四层全部为原画布宽高3倍：使用 PPU48。
- 四层混用尺寸、缺层或尺寸不符时，在修改该房间任何导入参数前报错。全房预览构建也先检查所有普通分层房间，再开始修改。
- 房间层统一使用 Max Size4096、Point、无压缩、关闭 Mip Maps、Clamp、NPOT None、中心 Pivot、Full Rect。
- 已启用的 Standalone、Android、iPhone、WebGL 平台覆盖同步使用4096和无压缩RGBA32；关闭Crunch及Alpha拆分。导入后还会核对实际贴图分辨率，没有保持源尺寸则停止重建。
- 只处理明确列出的运行层和两张既有总览图，不再递归重设参考图、指南和样片。总览图保持原PPU16相机比例。
- 入口和战斗房已有的专用Tilemap构建流程保留，不将其视作待迁移六房。

尺寸识别仅用于保持世界比例，不能证明图像经过原生像素重制或通过美术验收；禁止简单放大旧图冒充正式资源。

## 美术交付规格

路径：`Assets/_Project/Art/Levels/DrownedPortL01_25D/rooms/`。
每房四层文件名为 `{id}_ground.png`、`{id}_architecture.png`、`{id}_props.png`、`{id}_foreground.png`。
四层应完整保留共同画布与透明留白，不裁成不同大小；已存在文件替换时保留原 `.meta` GUID。

| 房间ID | 保留的逻辑画布 canvasPx | PPU48新图每层画布 |
| --- | --- | --- |
| blessing | 640×448 | 1920×1344 |
| elite | 704×480 | 2112×1440 |
| rest | 640×448 | 1920×1344 |
| shop | 544×400 | 1632×1200 |
| treasure | 544×400 | 1632×1200 |
| boss | 832×544 | 2496×1632 |

保留 `_room.json` 的原始 `canvasPx`、逻辑网格、门位、出生点及 `_collision.csv`。
美术层中的门口、边界和底座位置按原图对应到3倍画布，归一化位置保持一致。
运行时 `/16` 坐标和相机 `/32` 换算仍基于逻辑画布，不能改成视觉PPU48。

例如 blessing：640/16 = 1920/48 = 40世界单位，448/16 = 1344/48 = 28世界单位。

## 先接入 blessing

使用项目目标版本 Unity6000.6.2f1。先准备符合上述规格的四层新图和源稿，完成美术预审。

1. 替换 blessing 四层PNG，保留原 `.meta`，不要修改JSON或CSV。
2. 执行 `Whisper > Levels > Validate Blessing PPU48 Sources`。这是严格尺寸预检；当前旧640×448图会报错，不能用旧图假装验收通过。
3. 预检通过后执行 `Whisper > Levels > Build Blessing PPU48 Room`，重新导入四层并保存 blessing 预制体和预览场景。
4. 检查Sprite参数与实际贴图1920×1344、中心锚点和世界尺寸40×28。重复构建，确认参数不会恢复成16/2048。
5. 打开已有 `Playable.unity`，验证赐福房：到达点、门口、行走碰撞、四层对齐、人物比例、遮挡及领取/取消奖励。该菜单保留现有预制体路径和GUID，不重建整局场景。
6. 后续逐房替换；全房重建使用 `Build Drowned Port Previews`，允许不同房间分别处于旧/新阶段，但单个房间的四层必须一致。

blessing宽度未超过2048，不能仅凭它证明大图限制已解决。精英/Boss新图到位后，必须检查实际导入分别为2112×1440、2496×1632及对应Playable对齐。
超过4096的未来画布会明确拒绝，需要另行设计拆层/分块方案。

## 本次验证边界

新增19个EditMode用例：14个尺寸/比例/错误配置用例，5个实际AssetDatabase导入用例（旧图、blessing大小、Boss大小、混用失败不改参数、缺层）。

本机仅安装Unity2022.3.62f3c1，未发现项目要求的6000.6.2f1。
尝试在独立临时工程运行真实Unity测试，因无有效编辑器许可证在运行用例前退出。
已使用Unity2022真实托管程序集完成两个导入脚本和测试文件的兼容编译；未替换正式代码中的API。
通过Mono调用编译后测试中的14个尺寸规则用例，14通过、0失败；这不是Unity Test Runner结果。
涉及Tilemap的编译依赖由临时适配类提供，未验证Tilemap构建实现。

5个真实导入用例、Unity6000编译与相关EditMode/PlayMode、正式图实机验收仍待执行。
未改写现有PNG/贴图meta、房间JSON/CSV、运行时代码、预制体或场景；目前六房仍是旧美术。
上述验证在本地实现阶段完成，当时未暂存、未创建提交、未推送；随后按用户要求通过独立分支和草稿PR交付。发布不改变尚待目标Unity验收的状态。原始结果和限制见[验证记录](../evidence/current/room-art-import-validation-2026-10-19.md)。
