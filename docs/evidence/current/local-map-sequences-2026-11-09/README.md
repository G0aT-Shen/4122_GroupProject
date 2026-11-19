# 2026-11-09 摆渡与地图内归家验证

> 开发记录署名：Shen Hanyang

当前入口：[审片页](review.html)／[实现及验证报告](../../../development/local-map-sequences-2026-11-09.md)。用户认可地图内回家，摆渡按最新反馈恢复旧版C03→C04→真实对白→C05→C06。对白及音乐内容照旧，修正语音时机，启程继续探索BGM。

- `ferry-restored/`：最终314帧真实GameView、capture.csv、runtime-audit.json、21.26秒预览及单独归家。预览音轨依据日志同步原WAV，不是系统音轨录音，未混入环境音。
- `tests-restored-final.json`：最终26/26通过；此前tests-final.json为地图小样20项19过1失败，tests-recheck.json等0项结果不能计入通过。
- `door-before.png`／`door-after.png`、`door-comparison.jpg`：商店同位置遮挡对照；doorway-split.json为4594背景像素拆分记录，原切片备份object_07-before.png保留。
- `guide-single.png`／`guide-state.json`：庭院旧绿色出口环移除。
- `preserved-assets.json`：76个旧CA01文件及16个影片／meta文件保持原哈希。
- `delivery-state.json`：正式场景clean、退出运行、临时进度路径清空。
- `frames/`、`capture.csv`、`local-sequences.mp4`、`runtime-audit.json`等根目录影片／状态：已被用户指定替换的地图内摆渡历史小样，不能冒充最终摆渡方案；其归家样例获得认可。

鸟嘴医生现有C12的121帧已接入成功改造后的地图演出。见[医生接入报告](../../../development/doctor-animation-integration-2026-11-09.md)；`doctor/`保留140帧真实GameView、完整／放大无声预览、素材哈希、Unity导入核验、CSV和审计。`doctor/tests-final.json`为相关27/27，首轮两项旧调查桌等待问题已修，不与前轮摆渡测试重复累计。
