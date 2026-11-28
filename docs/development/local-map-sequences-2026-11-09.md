# 摆渡顺序、地图内回家与遮挡修正

> 开发记录署名：Shen Hanyang
>
> 2026-11-09，Unity 6000.6.2f1，feature/taskpack04-actions-integration。改动保留在工作区，未提交、推送或重新生成付费素材。

用户认可回家的地图内局部效果；摆渡人按最新反馈恢复旧版影片，顺序为 **登船 → 入座 → 对白 → 启程 → 抵达**。台词及录音内容沿用，对白窗口出现后才播放语音。登船、入座和启程不额外插入旧电影对白，启程正常播放探索 BGM。普通／精英战斗和 Boss 专属音乐保留，对白及菜单原来的 −5dB 混音保留。

## 直接查看

- [最终审片页](https://github.com/G0aT-Shen/4122_GroupProject/blob/67889d918b86311a437a171ee5157693e683c9e9/docs/evidence/current/local-map-sequences-2026-11-09/review.html)，可切换完整流程、单独回家、倍速和暂停入座。当前本机播放入口为 http://127.0.0.1:8873/review.html 。
- [最终实机流程，21.26秒](https://github.com/G0aT-Shen/4122_GroupProject/blob/67889d918b86311a437a171ee5157693e683c9e9/docs/evidence/current/local-map-sequences-2026-11-09/ferry-restored/restored-sequences.mp4)、[单独回家](https://github.com/G0aT-Shen/4122_GroupProject/blob/67889d918b86311a437a171ee5157693e683c9e9/docs/evidence/current/local-map-sequences-2026-11-09/ferry-restored/homecoming-sample.mp4)、[六阶段实机接触表](https://github.com/G0aT-Shen/4122_GroupProject/blob/67889d918b86311a437a171ee5157693e683c9e9/docs/evidence/current/local-map-sequences-2026-11-09/ferry-restored/contact.jpg)。
- [商店后门修复前后](https://github.com/G0aT-Shen/4122_GroupProject/blob/67889d918b86311a437a171ee5157693e683c9e9/docs/evidence/current/local-map-sequences-2026-11-09/door-comparison.jpg)、[庭院单套引导](https://github.com/G0aT-Shen/4122_GroupProject/blob/67889d918b86311a437a171ee5157693e683c9e9/docs/evidence/current/local-map-sequences-2026-11-09/guide-single.png)。

画面来自314张实际 GameView 帧。预览音轨按实机日志中的播放时间和增益，同步原探索 BGM 与 NPC WAV；它不是系统音轨或 AudioListener 现场录音，未加入环境音，不能代替游戏混音试听。实机另记录音乐源和最终输出 RMS，启程阶段有非零信号。

## 最终接入

| 内容 | 当前行为 |
| --- | --- |
| 摆渡人 | C03登船、C04入座播放完成后，保持入座末帧作为真实NPC窗口背景；窗口呈现一帧后开始原语音。点击准备／启程时取消待播任务并停掉当前对白，C05离港接C06抵达；存档提交仍在实心盖黑后完成一次。 |
| 回家 | 保留用户认可的地图内起身，换图仅短暂盖黑，主角在归来点播放1.1秒起身后交还控制。使用旧CA01的16帧倒地反向采样，人物素材保持一致；没有制作专用新起身片。 |
| 音乐 | 渡船影片本身无内嵌语音，独立音乐源继续探索曲；普通／精英战斗、Boss两阶段曲及对白压低规则照旧。Boss结束战斗和胜利后属于非战斗，恢复探索曲，修复原本停在None的情况。 |
| 重复引导 | 移除庭院旧绿色出口地面环，仅保留金色交互出口标识。不同交互点仍可各有自己的提示，不把全地图标识压成一个。 |
| 商店穿模 | 用户截图来自shop_01_manifest_exchange后门。right_wall_goods切片误含门槛地砖，随货物压住人物脸和腰。将4594个不透明背景像素拆回后层，货物仍按原脚点排序；墙、柱、家具、货物alpha保持1。两层复合可逐像素重建原图，原object_07 GUID保留。 |
| 鸟嘴医生 | 后续按用户提醒找到并接入现有C12医生121帧：制作／升级或装配保存成功后地图内播放，再返回改造页；不改主角、对白或相机。详见[医生接入与本轮验证](doctor-animation-integration-2026-11-09.md)。 |

局部登船曾做过并保留了204帧历史小样，用户随后指定恢复旧版。根目录的local-sequences.mp4、runtime-audit.json及local-contact.jpg只记录该历史小样；当前摆渡证据以ferry-restored子目录为准，归家和门槛／引导证据仍有效。

## 验证

最终相关PlayMode **26通过、0失败、0跳过**，runId `915344ef-4f18-4689-b27e-30a40564c2aa`，88.97秒，覆盖HomeDeparture、MovementFerry和CampaignMusic三组。[原始结果](https://github.com/G0aT-Shen/4122_GroupProject/blob/67889d918b86311a437a171ee5157693e683c9e9/docs/evidence/current/local-map-sequences-2026-11-09/tests-restored-final.json)。不是全项目重跑，也不与以前的19／20项相加。

测试验证了登船／入座顺序及全程无NPC语音、窗口后开声、窗口首帧前关闭不会迟到开声、入座背景在菜单下、离港与抵达BGM、真实出航存档一次、重复请求拒绝、取消／禁用恢复物理输入、保存失败后重试，以及地图归家结算一次／取消切场不迟到提交。音乐测试还覆盖普通战斗波次、两阶段Boss音乐、战后探索、菜单音量与双音轨资源回收。

先前地图版20项运行中有1项旧Esc合成输入测试失败；两个不匹配的筛选请求实际执行0项，未计作通过。本次26项使用真实反射得到的完整方法列表，包含该Esc测试并通过。

[最终实机审计](https://github.com/G0aT-Shen/4122_GroupProject/blob/67889d918b86311a437a171ee5157693e683c9e9/docs/evidence/current/local-map-sequences-2026-11-09/ferry-restored/runtime-audit.json)中：登船／入座87帧没有配音；对白50个活动语音帧全部已有可见窗口；启程110帧全部为探索音乐活动状态，0帧NPC语音，音乐源峰值RMS0.151711、最终混合输出峰值RMS0.155184。末尾恢复家园、一次crossing、物理及输入正常。记录器使用隔离进度路径，没有写用户正式存档。

[旧资源校验](https://github.com/G0aT-Shen/4122_GroupProject/blob/67889d918b86311a437a171ee5157693e683c9e9/docs/evidence/current/local-map-sequences-2026-11-09/preserved-assets.json)：CA01旧资源76个文件、过场影片及meta共16个文件SHA256全部与先前快照一致。原片和剪辑资源保留。

浏览器已实际验证完整播放、单独归家、0.5倍／正常倍速与5.2秒入座定位；[页面截图](https://github.com/G0aT-Shen/4122_GroupProject/blob/67889d918b86311a437a171ee5157693e683c9e9/docs/evidence/current/local-map-sequences-2026-11-09/review-page.png)。本机播放器支持HTTP Range，避免拖动视频回到0秒。

独立只读复核见[复核记录](https://github.com/G0aT-Shen/4122_GroupProject/blob/67889d918b86311a437a171ee5157693e683c9e9/docs/evidence/current/local-map-sequences-2026-11-09/independent-review.md)。此前发现出航淡出前过早切Idle的重入问题已修复；最终等待淡出结束且清空协程后才恢复Idle。

## 交付边界

用户已经认可地图内回家效果；本次摆渡恢复和声音时序仍以用户当前体验为准。没有声称逐句试听、完整战斗整局或全部地图逐门走查；医生复用已有素材接入，没有制作新的医生素材或新版Windows构建。

[交付状态](https://github.com/G0aT-Shen/4122_GroupProject/blob/67889d918b86311a437a171ee5157693e683c9e9/docs/evidence/current/local-map-sequences-2026-11-09/delivery-state.json)：已退出PlayMode，正式Playable场景clean，编译／导入空闲，timeScale=1、captureFramerate=0，临时ProfilePathOverride已清空；未改用户保存音量。
