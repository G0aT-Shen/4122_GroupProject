# 入口房 PPU48 美术流程样片（最终本地交付）

开发记录署名：Shen Hanyang

## 规格

- 样区来源：入口房 1648×1056 PPU48 配准合成图
- 样区左上角：`(1230,575)`
- 逻辑范围：4×4 格
- 视觉单元：48×48 px
- 样片画布：192×192 px
- 制作方式：从PPU48配准图原生裁切，没有低分辨率中间缩放
- 图层顺序：ground → architecture → props → foreground

## 文件说明

- `entrance_ppu48_sample.ora`：192×192可编辑OpenRaster源稿，含四个命名图层；可由Krita、GIMP等打开，也可导入Aseprite后另存为 `.aseprite`
- `ground.png`：石砌、潮湿表面与浅水痕迹
- `architecture.png`：固定建筑结构
- `props.png`：湿木箱、石块与管链道具
- `foreground.png`：前景墙体和管线遮挡
- `composite.png`：四层合成预览
- `palette.png` / `PALETTE.md`：22色工作色板及Hex记录
- `entrance_sample_selection.png`：完整入口图中的4×4样区位置
- `material_density_preview.png`：4倍最近邻预览及48×48单元网格

## 技术检查

- 四个样片图层均为192×192
- architecture、props、foreground具有透明通道
- 透明层Alpha仅包含0和255，不含半透明脏像素
- 合成图使用22色工作色板
- 样片没有修改门位、碰撞、房间JSON或世界坐标
- 样片只用于流程和像素密度验证，不代表入口整图或八房环境全部完成

## 本次不包含

按当前要求，本地交付不执行指定项目目录放置、Unity导入检查或6号验收。
