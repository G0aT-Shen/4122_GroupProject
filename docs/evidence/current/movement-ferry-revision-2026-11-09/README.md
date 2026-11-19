# 本轮动作返工与过场剪辑证据

> **动作预览为历史。** 当前人物请看[修正结果](../movement-identity-correction-2026-11-09/README.md)；本页八条剪辑与过场实机证据继续有效。

> **最新状态：移动人物一致性被用户否决，返工未完成。** 本目录仍是上一轮实际输出的技术证据；不能再把它当人物身份通过依据。见[身份修正记录](../movement-identity-correction-2026-11-09/README.md)。

> 开发记录署名：Shen Hanyang

当前结果见[交付报告](../../../development/movement-ferry-revision-2026-11-09.md)。本目录为用户点名返工后的新证据，旧movement-ferry-redo目录保留历史。

- [八方向逐个预览](eight-directions/README.md)：每向行走／跑步／冲刺映射、GIF、MP4、实际冲刺原速×3。
- [移动实机](movement-runtime-review.mp4)、[跑步接触表](movement-run-game-contact.jpg)、[冲刺接触表](movement-dash-game-contact.jpg)、[1123帧采样CSV](movement-runtime-frames/capture.csv)、[位移与映射](movement-runtime-validation.json)。原始逐帧图片已按用户要求于2026-11-19清理。
- [最终过场实机](sequence-runtime-review.mp4)、[接触表](sequence-game-contact.jpg)、[423帧采样CSV](sequence-runtime-frames/capture.csv)、[切场／语音信号](sequence-runtime-validation.json)、[最后片尾实机核对](movie-tail-validation.json)、[边界接触表](sequence-boundaries.jpg)。无声录屏；不代替试听。
- [六动作单独预览](actions/)、[八条剪后影片](movies/)、[剪辑决定](../../../../gdd/design/art/source/movement_ferry_redo_2026_11_09/revision_2026_11_09/movie-edit/edit-decisions.json)。
- [最终18/18测试](playmode-final-results.json)、[测试请求](playmode-request.json)、[首轮17/18](playmode-first-results.json)、[边界补修前18/18](playmode-before-boundary-fix-results.json)、[片尾补修前18/18](playmode-before-tail-fix-results.json)、[边界断言首次17/18](playmode-boundary-first-results.json)。专项与重叠复跑不累计。
- [独立复核](independent-review.md)、[交付状态](delivery-state.json)、[运行清理状态](runtime-final-state.json)、[编辑器清理状态](editor-final-state.json)、[网站实际生成截图](generation-ui-proof.png)。

before-boundary-fix为坐姿回站姿与起身硬切时的417帧；before-tail-fix为片尾呈现修正前的417帧；recording-debug-inactive-canvas为录制器失败的无效35帧。最终录像重新录制，不混用这些历史帧。测试与录制均使用隔离进度路径，没有操作用户正式存档。模拟录制60fps不是性能FPS。未完整战斗、逐句试听或新打包。
