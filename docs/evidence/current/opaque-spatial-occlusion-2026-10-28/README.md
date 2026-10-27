# 全地图不透明前景遮挡验证

> 开发记录署名：Shen Hanyang

日期：2026-10-28，Asia/Shanghai。用户要求「不要做前景虚化，根据空间关系挡住角色」，随后明确全部地图适用。当前依据见[遮挡标准](../../../development/foreground-occlusion-current-standards.md)，覆盖此前0.42淡出及房型例外。

随后用户的渡口截图暴露本轮遗漏：不透明度已正确，但家园岸墙仍整片固定3000，外侧栈桥上的人物被错误盖住。此处的测试数与截图保留为当时记录，不能作为岸墙空间关系已正确的依据；最新分段深度排序、真实渲染回归和验证边界见[后续修正](../home-quay-depth-2026-10-28/README.md)。

## 最终行为

全部实体前景保持 `SpriteRenderer.color.a = 1`，不再因角色被覆盖而淡出。按原脚底位置、实际 SortingGroup、Sorting Layer 与排序值决定前后：人在物件后方被遮住，在前方正常显示。保留原PNG空洞、RGB、动画轮廓、翻转及视觉位移查询，未改美术、房间布局、碰撞、门位或角色脚底排序。

`ForegroundOccluder2D`保留类型和旧调用接口，旧淡出参数不会恢复透明。`EntranceLayerOccluder`继续报告实际空间覆盖，`IsOccluded`不再代表淡出；取消商店与休整房的差异开关。庭院兼容流程和旧伪3D构建器同步使用不透明参数。

## 真实Unity验证

使用 **Unity6000.6.2f1 Test Runner**，在 `E:/4122Game/room-import-validation-20261028` 隔离项目复制完整真实Assets及ProjectSettings，继续使用原项目的实际依赖。真实项目脚本编译通过，未使用Tilemap替代实现。测试命令使用 `-batchmode -runTests -testPlatform EditMode/PlayMode`；未加`-nographics`，渲染日志记录Direct3D12、RTX4070 Laptop GPU。

| 运行 | 结果 | 原始证据 |
| --- | --- | --- |
| 最终专项EditMode | 7/7通过，0失败／跳过 | [XML](editmode-results.xml)、[编辑器日志](editmode-editor.log.txt) |
| 最终相关PlayMode | 14/14通过，0失败／跳过 | [XML](playmode-results.xml)、[编辑器日志](playmode-editor.log.txt) |
| 截图输出目录修正后Boss单项复验 | 1/1通过；属于前14项的重叠复验 | [XML](render-recheck-results.xml)、[渲染日志](render-recheck-editor.log.txt) |

EditMode覆盖旧淡出配置、覆盖／离开后的不透明度与RGB保持、原图alpha取样／翻转、伪3D实体与碰撞分离。PlayMode覆盖：

- 家园及19个兼容／正式房间模板的所有SpriteRenderer保持不透明，已有遮挡组件即使收到旧淡出配置也不能改变此规则。旧六房没有淡出组件，按其原生图层检查。
- 真实CA01外层SortingGroup控制沉水广场柱前／后关系；入口冲刺、家中渡口、翻转／视觉位移、原生透明空洞与禁用后重启。
- 实际可走位置的干坞货物前／后、商店和休整房全部遮挡切片的真实像素覆盖。
- 正式座堂同一根柱子前后两处可走站位，两个站位均存在实际人物轮廓重叠；柱后`IsOccluded=true`且人物排序较低，柱前相反，前景alpha均1。
- 5项既有San幻视验证，含出生净空和拒绝被前景盖住的位置，确认保留的轮廓查询仍可用。

测试使用[隔离配置](validation-isolation.cs.txt)关闭剧情／开始菜单并指定临时进度路径和存档根目录，未写入玩家正式档案。未运行完整测试集或人工完整一局。

初次EditMode为6/7：[原始结果](editmode-initial-results.xml)。新增测试错误地在EditMode通过SetActive等待普通MonoBehaviour的OnEnable/OnDisable；已把启停验证移到真正PlayMode，EditMode只检查配置与RGB，最终两组全部通过。独立只读复核另发现全地图测试不能要求旧六房有遮挡组件，已在运行最终全地图测试前修正。复核未发现运行实现的其他明确缺陷。

## 实际画面

家园同站位修正前后，原始Game View均为757×678（不是请求的1280×720）。修正前祷室三段墙alpha为0.42，修正后45个实体前景均为1；位置保留 `(3.1210217, 5.5209632, 0)`。见[原始运行查询](live-home-policy.txt)、[修正前](home-before.png)、[修正后](home-after.png)。

座堂为永久修改后的源代码在隔离项目中的真实1280×720相机渲染：[人在柱后](column-player-behind.png)、[人在柱前](column-player-in-front.png)。下面仅对两张真实帧中同一根柱子裁切并最近邻放大2倍，没有重绘：

![同一根柱子的前后空间遮挡](column-depth-comparison.png)

当前主编辑器仍保持原Play进度和玩家站位，未强制退出或切换主场景。当前会话即时将实体前景设为不透明，并在渲染前对新进入房间应用同一规则；这个临时会话回调在域重载时移除，由永久源代码接管。主编辑器尚未热重载新脚本；上面的编译／测试结果来自隔离的真实Unity6项目。后台运行偏好已恢复原值false，两份原有字体脏文件SHA256与任务前一致。

## 边界

已检查代表性的家园墙和座堂柱前／后实际画面；全图层不透明度遍历覆盖家园与全部19模板。这不代表人工走遍每张地图的每个遮挡边缘，也不代表完整战斗、地图审美或整局体验已获用户验收。未重新打包。
