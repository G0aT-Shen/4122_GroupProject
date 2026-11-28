# M2角色斜向补齐与体型、色调修正

> 开发记录署名：Shen Hanyang

2026-11-15。用户只授权角色内容，重复项优先保留现有版本，明确选择保留正／背／左右侧，只补四斜向蓄力、释放、受击。新增12段，不覆盖待机、移动或旧战斗方向，不恢复已撤回的神明素材。

后续用户指出“人物大小色调变了”。当前已将这12段按旧CA01的体量及灰青衣料、暖金材质重新校准。先做并排代表样例，经内部视觉复核后批量应用；最终观感仍待用户试玩确认。

## 查看结果

- [对照与实机审阅页](https://github.com/G0aT-Shen/4122_GroupProject/blob/67889d918b86311a437a171ee5157693e683c9e9/docs/evidence/current/m2-character-diagonals-2026-11-15/review.html)：旧角色、修前、修后及四斜向动作。
- [修后对照图](https://github.com/G0aT-Shen/4122_GroupProject/blob/67889d918b86311a437a171ee5157693e683c9e9/docs/evidence/current/m2-character-diagonals-2026-11-15/appearance-corrected.png)、[正式房间实机录像](https://github.com/G0aT-Shen/4122_GroupProject/blob/67889d918b86311a437a171ee5157693e683c9e9/docs/evidence/current/m2-character-diagonals-2026-11-15/gameplay-corrected.mp4)。
- [资源与旧文件校验](https://github.com/G0aT-Shen/4122_GroupProject/blob/67889d918b86311a437a171ee5157693e683c9e9/docs/evidence/current/m2-character-diagonals-2026-11-15/asset-audit.json)、[更新后的5项PlayMode结果](https://github.com/G0aT-Shen/4122_GroupProject/blob/67889d918b86311a437a171ee5157693e683c9e9/docs/evidence/current/m2-character-diagonals-2026-11-15/appearance-playmode-results.json)。

## 当前制作基准

新增动作全程使用方向内固定变换，不逐帧缩放、重新居中或估计颜色。固定脚点(128,132，上原点)、256×160、PPU48、Point、无压缩。NE/NW横向×1.13，SW×1.08，SE×1.10，恢复帽肩和身体体量；纵向沿用112–116px站姿和原有固定配准，为举杖留出画布空间。尺寸数字仅是制作参数，不代表视觉验收通过。

衣料和肤色／金属分别使用固定亮度分位校色，再给衣料中高亮补旧版灰青色。暗帽、轮廓和暖色独立保留，避免全图提亮。参考为旧CA01 idle/walk，修正参数、参考哈希及原因记录在[identity-match.json](https://github.com/G0aT-Shen/4122_GroupProject/blob/67889d918b86311a437a171ee5157693e683c9e9/gdd/design/art/source/m2_character_diagonals_2026_11_15/identity-match.json)。本次没有重生成角色结构，因此斜向源片的衣摆收束、帽形和三分之四视角仍有造型差异。

灰底及局部烘焙残影先清理，再做整体固定变换。释放握点／杖尖按相同像素中心变换重算，轨迹重新按最终人物透明轮廓遮挡生成；只在接触及随动帧6–8显示短尾，不绘制独立大弧。`selection.json`武器点保留为外观修正前的测点，最终点以运行manifest及接入记录为准。

## 接入与保留

运行资源仅含120张人物帧、48张释放轨迹帧和清单。`M2CharacterDiagonals`只接受charge／charge_release／hit及NE/NW/SW/SE；四正向继续走旧CA01，左右侧保留原镜像。新库失效时回退既有姿势，不使旧库失效。采样沿用既有蓄力进度、出招时序、受击中断及命中顿帧；战斗参数、伤害、冷却和碰撞没有因本次接入而修改。

原MP4、选帧、来源SHA、去背记录、固定配准和输出像素哈希在[来源目录](https://github.com/G0aT-Shen/4122_GroupProject/tree/67889d918b86311a437a171ee5157693e683c9e9/gdd/design/art/source/m2_character_diagonals_2026_11_15)。可用`tools/prepare_m2_character_diagonals.py --install`从这些原片重建全部新增帧；不会写旧角色目录。

## 验证与边界

- 接入回归实际60/60通过，覆盖新M2、CA01轨迹及普通／义肢战斗相关测试；[原摘要](https://github.com/G0aT-Shen/4122_GroupProject/blob/67889d918b86311a437a171ee5157693e683c9e9/docs/evidence/current/m2-character-diagonals-2026-11-15/playmode-summary.json)与分页结果保留。新fixture最初4项失败因Awake前读取组件，已修复后完整通过。
- 外观更新后，M2专项重新实际5/5通过，包括资源规格、原正向身份与镜像、四斜向接触／顿帧、受击中断和蓄力转向。TestRunner缓存曾返回0项，未计通过；请求正常脚本重编译后实际执行5项。
- 旧8192个资产文件哈希完全相同；新增168 PNG规格、二值透明、人物非空和画布边界检查通过。全部源视频SHA重新验证，帧序和战斗事件未改。
- 最终正式房间录制800帧，包含四方向旧待机／行走／跑步切入新增蓄力、释放、受击，再冲刺取消。CSV核对四方向都实际出现新接触帧6及对应可见轨迹。使用固定60fps模拟步长，不是性能帧率测量。
- 主审查看四方向实机接触表和最终贴合图；独立复核结论见证据目录。受击瞬时红橙色为原有伤害反馈，不是新素材校色。

这次没有完整人工操控战斗或重新试听声音，不将抽帧、逻辑测试或内部复核表述为用户已认可。已退出PlayMode，正式场景无未保存改动；录制帧率、输入设置、临时手柄及叙事profile override已恢复。没有打包、提交、推送或PR。
