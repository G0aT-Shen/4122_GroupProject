# 入口房192×192四层样片

> 开发记录署名：Shen Hanyang

2026-10-20 整合5号成员交付包 `Member5_delivery.zip`。既有 ground、architecture、props、foreground 与 composite 五张 PNG 与交付包逐字节一致，保留原文件；本次补入可编辑 [OpenRaster 源稿](entrance_ppu48_sample.ora)、[22色记录](PALETTE.md)、[色板](palette.png)及两张说明预览。归档散列和复制关系见 [provenance.json](provenance.json)，提交时的原始说明保留在 [delivery_notes/DELIVERY.md](delivery_notes/DELIVERY.md) 和 [delivery_notes/README.md](delivery_notes/README.md)，其中的延期状态与“4×4逻辑格”说法属于交付原文，以本说明的整合状态及下述坐标定义为准。

## 尺度与来源

样区取自1648×1056入口配准导出稿，左上角为 `(1230,575)`，右下角不包含边界为 `(1422,767)`。纯裁切，没有新增绘制或缩放；它是 **4×4个48px视觉单元**，按 PPU48 显示为4×4世界单位，不能据此称作入口原坐标的4×4逻辑格。

入口仍保留1280×820原逻辑画布、16px逻辑格与 `artScale=0.4292683`。配准稿按 `x_visual=x_logical×1648/1280`、`y_visual=y_logical×1056/820` 映射，因此本裁片覆盖约149.126×149.091原逻辑像素，即约9.32×9.32原逻辑格；裁片起点也不是原逻辑格交点。入口例外和一般“16px逻辑格对应48px视觉单元”的标准需分别使用；本样片验证分层、材质和视觉密度，不作为原逻辑格对齐通过的证据。

原始生成图、完整提示词、配准矩阵与24色入口工作色板见 [入口源稿](../entrance_tilemap48/README.md)。这些图经过最近邻仿射配准及限色，192样片是配准产物的裁切，不应描述为新绘制的原生手绘像素稿。当前样区实际使用其中22色，记录在本目录的 PALETTE.md 中。

## 编辑与导入

`entrance_ppu48_sample.ora` 按 ground → architecture → props → foreground 自下向上叠合，四层均为192×192、同一原点、二值透明，mergedimage 与 composite.png 一致。修改源稿后需同步导出四层与合成图，再更新本目录、Unity预览副本及来源记录，避免源稿与交付PNG分离。

Unity复核副本位于 [Assets预览目录](../../../../../Assets/_Project/Art/Levels/DrownedPortL01_25D/preview/entrance_ppu48_sample/)：四层、合成图和色板，共六张PNG。副本配有独立 `.meta`，配置为 Single Sprite、PPU48、Point、无压缩、无 Mip Maps、Clamp、Max Size4096。它们仅供编辑器导入及样片验收，没有替换运行时房间层。大尺寸的 [样区定位图](entrance_sample_selection.png) 与 [材质密度预览](material_density_preview.png)仅留在源稿目录，避免把带框线或标注的整图当作玩法贴图。

`DrownedPortImportBuilder.Build()` 已跳过上述独立样片目录，正常重建房间预览时保留其PPU48与导入配置；其他房间和总览海报的原有导入规则不变。EditMode 的 `EntranceSampleAssetTests` 检查六张实际导入的 Sprite、原始尺寸、PPU48和过滤等设置，避免只凭 `.meta` 文本判定导入成功。此次整合未执行整个重建器；该测试的实际执行结果由集成记录提供。

从项目根目录执行 `python tools/validate_entrance_sample.py`（需要 Pillow）可只读复核散列、裁片来源、22色及二值Alpha、ORA四层/合成、预览副本和导入配置。该检查不代替 Unity 实际导入，也不代替6号对材质、通道可读性和游戏尺度的体验验收；这些实际验收结果应记入本次集成记录。本样片不代表入口整房或八房环境完成。
