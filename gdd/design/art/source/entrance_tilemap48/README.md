# 入口庭院分层源稿（2026-10-04）

> 开发记录署名：Shen Hanyang

由内置 image_gen 生成参考重绘稿与 ground / architecture / props / foreground 四层原始 PNG，完整提示词见 [prompts.json](prompts.json)。原始输出保存在 `generated/`，没有覆盖原庭院素材。生成结果并未严格保持要求的尺寸与位置，不能直接作为正式分层导入。

[registration.json](registration.json) 记录原始层到参考稿、参考稿到原 1280×820 逻辑布局的仿射配准矩阵。参考稿配准有效点303个，中位误差1.273逻辑像素；道具层有效点仅9个，仍需美术人工审查局部构形与叙事细节。

执行 `python tools/prepare_entrance_tilemap.py` 可用 Pillow / NumPy 重现导出：直接最近邻配准到1648×1056，二值透明，24色，不经过低分辨率中间图。输出位于 `Assets/_Project/Art/Environment/EntranceTilemap48/`。这是重绘素材的配准结果，不能以更改PPU或输出尺寸宣称全套原生手绘环境验收完成。

色板保留风格圣经12个锚点，另增加12个石材、木材与水色明暗阶，总计24色；具体HEX见产物 `manifest.json`。新增明暗阶属于本次入口工作色板，尚未提升为全项目正式共享色板；未修改美术权威文档。

石 / 水 / 木各47个邻接形态、4种表面变体及3×3重复预览已输出。另用image_gen独立绘制3列×2行潮湿/破损材质稿，保留为 `generated/material_states.png`，提示词见 [material_state_prompt.json](material_state_prompt.json)。每格原始512×512，最近邻归一化至48×48并限色、对齐重复边缘；六种状态各自有Tile资产。四种表面变体为湿材质的确定性相位偏移，并非四张分别生成的源稿。环境ENV正式验收仍需材质轮廓、地标与三组叙事物件审核，以及其他七房正式素材。

四层192×192样片见 [入口PPU48样片](../entrance_ppu48_sample/README.md)。工程接入与验证见 [入口Tilemap重构记录](../../../../../docs/evidence/current/entrance-tilemap-rebuild-2026-10-04.md)。
