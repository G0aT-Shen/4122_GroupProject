# 鸟嘴医生动画实机证据

> 开发记录署名：Shen Hanyang

[实现报告](../../../../development/doctor-animation-integration-2026-11-09.md)、[审片页](../review.html)、[独立复核](../independent-review.md)。

- `doctor-runtime.mp4`：140张真实GameView帧的9.33秒无声预览，包含交谈、制作、自动返回、装配、跳过、关闭。
- `doctor-closeup.mp4`：同一次实录中4秒医生动作的局部放大，不是游戏相机改变。
- `frames/`、`capture.csv`、`runtime-audit.json`、`runtime-final.json`：实机帧、状态及独立可重算审计。
- `source-contact.png`、`asset-manifest.json`、`unity-import-audit.json`：121帧旧C12来源、逐文件哈希及Unity规格。只复用医生，不导入旧主角姿势。
- `tests-final.json`：相关27/27通过；`tests-initial.json`保留首轮25/27和两项旧调查桌测试等待问题，不重复累计。
- `review-page.png`：浏览器实测完整播放、放大、倍速及暂停后保存的页面截图。
- `delivery-state.json`：退出运行、正式场景clean、隔离进度路径清空，开始菜单设置恢复。
- `processing/`：本次记录器、媒体脚本与准确测试请求，便于重现；不自动覆盖已完成证据。
