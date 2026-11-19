# 本轮主角一致性修正证据

> 开发记录署名：Shen Hanyang · 2026-11-09

右上换旧主角纹理母版重做，左下等移动素材逐片校色，左上独立跑步补齐；32条AP统一比例与衣料色。技术接入已验证，AP部分机械臂仍偏银灰，整套美术未获用户认可。

- [八向审片页](review.html)与[逐方向索引](eight-directions/README.md)：每向行走／跑步／冲刺、原速和慢放、真实冲刺录像。
- [完整报告与限制](../../../development/movement-cohesion-fix-2026-11-09.md)、[最终技术核验](delivery-audit.json)、[两项PlayMode结果](playmode-results.json)、[导入核对](import-audit.json)。
- [八向实际录像](movement-runtime-review.mp4)、[1631帧验证](movement-runtime-validation.json)、[四斜向切换](transition-validation.json)。
- [右上／左下细节](candidate-ne-sw-detail.png)、[全部移动对照](candidate-movement-native.png)、[AP尺寸与材质对照](candidate-ap-detail.png)。
- [240张动作族采样](action-family-validation.json)、[游戏内对照](action-family-game-contact.jpg)。family-*-game-contact.jpg包含每组五个实际渲染时间点，非战斗输入录像。
- [新增方向源帧复核](independent-review/final-ne-nw-candidate-review.md)、[实际运行独立复核](independent-review/final-runtime-review.md)、[银灰归因与无效实验](independent-review/ap-silver-origin-and-spatial-trial.md)。
- [交付编辑器状态](editor-final-state.json)：Play已退出、场景未脏、临时内容清理。

八条已剪辑过场沿用前轮[影片](../movement-ferry-revision-2026-11-09/movies)与[报告](../../../development/movement-ferry-revision-2026-11-09.md)，字节未改；本轮未重新逐句试听或连续看完过场。新生成原片与失败尝试全部保留，旧CA01 76文件SHA一致。
