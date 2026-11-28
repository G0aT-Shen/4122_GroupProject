# 鸟嘴医生现有动画接入与遗漏复查

> 开发记录署名：Shen Hanyang
>
> 2026-11-09，Unity 6000.6.2f1。工作区改动，未提交／推送，未新增付费生成。

用户指出“我记得有素材”，要求接入鸟嘴医生动画并细查遗漏。找到组员 `7f65d217` 的C12医生121帧；先前32段主角动作合入没有包含这组素材。现已接到真实医生改造流程，原有对白和设施功能沿用。

从家中“与骸交谈 → 义体改造”进入，制作／升级或装配保存成功后，收起改造菜单，在完整地图内播放约4.03秒医生动作。结束或Esc／手柄B／跳过按钮返回同一义体与分类。模板解锁、卸下和保存失败不播；关闭、停用、死亡或换家立即取消，恢复原静态医生，不迟到弹回菜单。保存先完成一次，演出与跳过都不再扣料或写入进度。

- [本机审片页](https://github.com/G0aT-Shen/4122_GroupProject/blob/67889d918b86311a437a171ee5157693e683c9e9/docs/evidence/current/local-map-sequences-2026-11-09/review.html)；服务入口 http://127.0.0.1:8873/review.html 。
- [9.33秒真实GameView流程](https://github.com/G0aT-Shen/4122_GroupProject/blob/67889d918b86311a437a171ee5157693e683c9e9/docs/evidence/current/local-map-sequences-2026-11-09/doctor/doctor-runtime.mp4)、[单独医生局部放大](https://github.com/G0aT-Shen/4122_GroupProject/blob/67889d918b86311a437a171ee5157693e683c9e9/docs/evidence/current/local-map-sequences-2026-11-09/doctor/doctor-closeup.mp4)、[实机接触表](https://github.com/G0aT-Shen/4122_GroupProject/blob/67889d918b86311a437a171ee5157693e683c9e9/docs/evidence/current/local-map-sequences-2026-11-09/doctor/runtime-contact.jpg)。医生预览未录制声音，没有合成新配音。
- [素材来源和逐帧哈希](https://github.com/G0aT-Shen/4122_GroupProject/blob/67889d918b86311a437a171ee5157693e683c9e9/docs/evidence/current/local-map-sequences-2026-11-09/doctor/asset-manifest.json)、[Unity导入核验](https://github.com/G0aT-Shen/4122_GroupProject/blob/67889d918b86311a437a171ee5157693e683c9e9/docs/evidence/current/local-map-sequences-2026-11-09/doctor/unity-import-audit.json)、[实机审计](https://github.com/G0aT-Shen/4122_GroupProject/blob/67889d918b86311a437a171ee5157693e683c9e9/docs/evidence/current/local-map-sequences-2026-11-09/doctor/runtime-audit.json)。

121张PNG及meta逐字节复用，160×192、PPU48、脚点(80,20)、Point／Clamp、无Mip与压缩、二值alpha。原医生站位与0.78缩放保留；主角使用当前认可素材，相机继续显示完整地图。不导入旧C12的8张另一套主角姿势，也不照搬旧版双人手术镜头。此次是医生已有动作的正式触发；未声称新增主角坐姿、工具准确接触腕部，或完成只有提示词的N01／N02动画。

相关PlayMode **27通过、0失败、0跳过**，runId `d39152c2-7ba8-4277-9457-9f5ee28b6d41`，65.17秒，覆盖HomeFacilityCanvas、HomeNpcConversation、HomeWhitebox三组。[原始结果](https://github.com/G0aT-Shen/4122_GroupProject/blob/67889d918b86311a437a171ee5157693e683c9e9/docs/evidence/current/local-map-sequences-2026-11-09/doctor/tests-final.json)。新增五项验证：制作后地图播放／自然完成、重复点击只扣一次、升级与装卸／Esc跳过、保存失败不播、关闭／禁用／换家／死亡取消，以及暂停、输入锁和原Sprite恢复。

首轮25通过2失败保留在[原记录](https://github.com/G0aT-Shen/4122_GroupProject/blob/67889d918b86311a437a171ee5157693e683c9e9/docs/evidence/current/local-map-sequences-2026-11-09/doctor/tests-initial.json)：两项旧测试仍假设调查桌立即打开档案，未等待已接入的C02；现补上跳过、等待与界面断言后复跑27项全过。不把两轮或前轮摆渡26项重叠累计。

实录140帧、实际日志9.3844秒，覆盖原对白、模板解锁、制作后完整播放、自动返回、装配、跳过及关闭。78个播放采样帧中，改造页遮挡0帧、NPC配音0帧、玩家控制开放0帧；医生脚点／比例、主角位置与相机大小保持稳定。材料只从3减到1，装配不再扣费；结尾恢复静态医生、控制、timeScale=1。录制采用隔离进度文件。

浏览器已验证完整9.33秒播放结束、4秒局部动作播放、正常／0.5倍速控制及3.6秒动作定位。[当前审片页截图](https://github.com/G0aT-Shen/4122_GroupProject/blob/67889d918b86311a437a171ee5157693e683c9e9/docs/evidence/current/local-map-sequences-2026-11-09/doctor/review-page.png)保留完整地图中的医生演出。独立复核记录见[本轮增量](https://github.com/G0aT-Shen/4122_GroupProject/blob/67889d918b86311a437a171ee5157693e683c9e9/docs/evidence/current/local-map-sequences-2026-11-09/independent-review.md)。

遗漏复查还修正了：缺失的摆渡[独立复核记录](https://github.com/G0aT-Shen/4122_GroupProject/blob/67889d918b86311a437a171ee5157693e683c9e9/docs/evidence/current/local-map-sequences-2026-11-09/independent-review.md)、总索引仍指旧摆渡报告的入口、当前标准中“医生未接”的状态，以及新提示的英文映射。摆渡顺序／语音时机、原对白混音、探索BGM、地图归家、门槛和单套引导沿用[当前过场报告](local-map-sequences-2026-11-09.md)。

本轮验证不等于全项目和全关卡验收；未新建Windows包、未逐句试听、未增加医生新动画。旧C12原完整双人镜头的腕部接触问题不作为本轮已完成内容。

[交付状态](https://github.com/G0aT-Shen/4122_GroupProject/blob/67889d918b86311a437a171ee5157693e683c9e9/docs/evidence/current/local-map-sequences-2026-11-09/doctor/delivery-state.json)：退出PlayMode，正式Playable场景保持clean，临时进度路径和开始菜单设置恢复；未改用户保存音量。
