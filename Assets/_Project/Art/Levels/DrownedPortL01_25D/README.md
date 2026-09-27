# 雾港低语 · 潮蚀教区

这是项目当前的 2.5D 房间地图资源。地图由入口、战斗、赐福、精英、休整、商店、宝箱和 Boss 八个房间组成，每个房间包含地面、建筑、道具和前景分层贴图，同时提供逻辑碰撞 CSV、门位和落点元数据。

Unity 导入约定：

- 房间贴图：PPU `16`、Filter `Point`、Compression `None`、Mip Maps 关闭、Wrap `Clamp`
- 投影：2:1 斜俯视；逻辑格步长为 X `16px`、Y `8px`
- 碰撞：由对应的 `_collision.csv` 运行时生成，实体道具使用低矮菱形占地
- 可玩场景：`Assets/_Project/Scenes/DrownedPortL01_25D/Playable.unity`

地图构建和试玩入口：

- `Whisper > Levels > Build Drowned Port Previews`
- `Whisper > Levels > Build Playable Drowned Port`

最新入口房和战斗房画面见 [`docs/evidence/drowned-port-playable/`](../../../../../docs/evidence/drowned-port-playable/)。
