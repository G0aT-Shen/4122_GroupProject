# 医生站点、贴地出口与调查桌实机证据

开发记录署名：Shen Hanyang · 2026-11-09

- [交互点及庭院地面出口近景](interaction-result.jpg)，由原始GameView裁切并最近邻放大。
- [调查桌自然播放实录](study-runtime.mp4)：35帧、15fps、2.33秒，无声；[播放与档案接续图](study-contact.jpg)。
- [原始医生位置截图](clinic-after.png)、[用户位置依据](user-clinic-position.png)。
- [庭院出口开启](exit-open-ground-clear.png)、[锁定](exit-locked-ground-clear.png)。未侧移前的原图中人物可覆盖地面标识。
- [商店原始图](shop-exit-ground-clear.png)：门位投影数值正确，但货物仍可能遮住地面环；不将此图当作清晰可见性的证明。
- [8项测试结果](tests-final.json)、[初访调查桌诊断](study-diagnosis.json)、[实机简表](runtime-summary.json)、[完整实机记录](runtime-audit.json)。
- `study-frames/` 为逐帧原始GameView；`processing/` 保存当轮定位、录制与媒体处理脚本及测试请求，临时进度留在Temp中，不复制正式存档。

本次已验证医生新点可触发对白；调查桌初访、已有草图重访均先播C02后开档案；书架／Tab快捷入口直接开档案。没有复现调查桌动画丢失，没有声称已定位用户当时的触发条件。全部检查在隔离进度下完成。

交付前[编辑器状态](delivery-state.json)：已退出PlayMode，正式Playable场景无未保存修改，编译／导入空闲；恢复正式进度选择、开始菜单、正常时间倍率，关闭录帧倍率。

实现、验证范围及限制见[开发记录](../../../development/interaction-ground-fix-2026-11-09.md)。
