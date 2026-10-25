# 主角与幻视的场景辨识度

> 开发记录署名：Shen Hanyang

用户查看完整房间后指出主角、幻视与地面色调接近，授权优化。本轮保留主角与两类幻视的尺寸，使用同一 SpriteRenderer 的轻量材质提高中间调，并加入不足一屏幕像素的细内轮廓。主角偏暖骨白／黄铜，幻视偏冷灰，保留衣料暗部与怪物纹理。主角从 Sprite-Lit-Default 改为专用 Unlit，不再被房间 Light2D 压暗。

运行管线读回为 URP，Linear 色彩空间。着色器沿用项目所用 Unity 6 URP 的 Core2D / 2DCommon 路径，保留 SpriteSkin、flip 与 unity_SpriteColor；顶点和原图 alpha 不扩展，玩法受击色和隐身透明度最后相乘。没有额外精灵、Bloom、碰撞或排序更改。两类幻视继续 alpha=1、追近和无伤害攻击。

## 图片

- [优化后完整场景，1280×720](after-full.png)、[同站位优化前](before-full.png)、[上下对比](before-after-full.png)。场景与角色在同一次运行中冻结，仅切换原材质和新材质；主角原材质从正式 prefab 读取，幻视原材质为此前的 Sprite-Unlit-Default。新材质截图先拍，随后切原材质补前图；不使用图像后期模拟效果。两只幻视均为 Approach、alpha=1，San24，定位读数见[状态](scene-state.txt)。
- [两类各八向×行走／蓄力／挥击](all-directions-contact.png)，原帧位于 `frames/`。为检查细肢而放大相机、脚本采样姿势，不能用这组图判断实际大小；实际比例以上述全景为准。[SpriteSkin 读数](gallery-result.txt)确认24骨、实际变形、alpha1。
- [主角正／后／侧、受击和隐身](player-states-contact.png)。受击通过真实 Health.TryApplyDamage(1) 触发，HP20→19；隐身通过调试延长既有隐藏状态触发。颜色读回为受击(1,.62,.48,1)、隐身(.65,.88,1,.42)，见[状态](player-states.txt)。截图后恢复HP与显示。
- [柱后](player-behind-pillar.png)、[柱前](player-front-pillar.png)，覆盖时柱alpha=.42，离开恢复1，见[状态](occlusion-state.txt)。[家图](home-full.png)用于检查主角材质在局外房间的效果。

独立复核已检查源码与以上图片：主角和长袍怪从地面中分离，多臂怪细肢更易读，暗部与纹理保留；未见新增裂口、扇形拉伸或粗白圈。受击色和隐身透明度作用于边缘，柱前后与家图表现正常。保持当前强度，不继续加粗。

## 验证范围

相关 **PlayMode 39/39 通过，0失败／跳过／未定**，runId `7295f34a-977a-4b0b-8fd6-23990b6ec3f0`，覆盖 SanVisualFeedback、SanApparitionActor、ForegroundOcclusion、InteractionMarkerAnchor、CA01WeaponTrail、BlessingCombatRuntime 六套测试，见[原始结果](playmode-related.json)。本轮只修改显示材质和绑定；不把此前全量227/174作为本轮复验。编译和着色器检查通过，实机图无丢失材质或粉色错误。

已恢复 EditMode、Playable场景、Free Aspect、默认档案与开始菜单、键鼠和原San视觉设置，见[恢复状态](editor-restored.txt)。[最终源码指纹](source-hashes.json)记录本轮渲染文件与相关测试文件；测试后只补文档与证据。

运行采样使用独立临时剧情档案、固定 seed、脚本定位、禁用真敌追逐／接触伤害和局部冻结；未人工整局、未试听、未新打包。没有修改用户的正式存档。全景之外的部分辅助检查由 GameView 当前尺寸拍摄，图片保留原始分辨率。`make_contacts.py`只裁切、拼版和近邻放大实际截图，不改变色调。
