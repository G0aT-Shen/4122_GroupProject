# 雾港三神立绘与 Canvas 界面美术小样

日期：2026-10-20。本目录保存先前“美术预览、接入后置”阶段的源稿与验收记录，该阶段未修改运行时代码、Unity 场景或正式资源引用。

后续用户已明确要求“这次改为 Unity Canvas 并接入游戏”。三神当前采用稿已接入赐福 Canvas，中文标题与正文采用 TMP 字体；最终游戏画面与检查结果见 [Unity Canvas 接入验证](../../../../../docs/evidence/current/canvas-ui-2026-10-20/README.md)。以下记录仍说明美术阶段当时的授权与认可范围。

## 当前采用的立绘

| 神明 | 当前原图 | 遮面与轮廓 |
| --- | --- | --- |
| 燧日 | [sun-portrait-v1.png](sun-portrait-v1.png) | 炽白面部、熔金袍、日轮与灯杖 |
| 缄夜 | [night-portrait-v2.png](night-portrait-v2.png) | 空白面纱、窄肩、收腰长裙与丧仪垂幕 |
| 噬渊 | [maw-portrait-v2.png](maw-portrait-v2.png) | 暗腔遮面、非对称利齿、覆鳞身形与暗潮 |

三张均为内置 image_gen 生成的 1024×1536 RGBA PNG。原图保留生成结果；预览中使用缩小编码的 WebP，不改变原图。

## 本轮明确反馈，后续持续验收

用户要求三神立绘本轮一次做齐，并明确“接入游戏不急，先把美术做完”。

缄夜具有已确定的女性声线，立绘必须有明确的成熟女性神祇气质。用户指出 v1 “女性特征不够……像个老头”。后续不能仅靠覆面长袍表达缄夜；须通过修长颈肩、较窄肩背、自然女性躯干与腰身、长裙轮廓建立女性身份，避免佝偻老年男性或宽厚僧袍的剪影。同时继续保持不露五官、面纱不透出鼻眼口、不露手足的既定要求。

v2 按这条反馈重做了缄夜的体态与衣袍，随后用户明确回复“这版可以”，已认可缄夜 v2。本版的窄肩背、明确腰身、长裙与空白面纱组合成为缄夜后续制作基准。v1 保留作版本记录，不作为当前采用稿。该认可不扩大为游戏接入或局内效果验收。

## 美术依据与提示词

依据《神明赐福界面方案》及《概念图与视觉锚点》CA-02 / CA-03 / CA-04；新方案要求大 UI 立绘，原概念卡的 64×64 祭坛尺寸没有直接放大作为正式立绘。

- 燧日：[sun-prompt.txt](sun-prompt.txt)
- 缄夜初稿：[night-prompt.txt](night-prompt.txt)；女性轮廓修订：[night-feminine-edit-prompt.txt](night-feminine-edit-prompt.txt)
- 噬渊初稿：[maw-prompt.txt](maw-prompt.txt)；背景与边缘修订：[maw-transparency-edit-prompt.txt](maw-transparency-edit-prompt.txt)
- 文件信息：[manifest.json](manifest.json)

## 预览与验证

`canvas-source.html` 是绘制界面与三神对照的可编辑片段，`preview.html` 是浏览器检查用包裹页。三神立绘、神明会面与赐福选择可切换；会面和选卡的交互只用于本地视觉预览。预览沿用已有房间图作为压暗背景，图标与神徽仍为 Canvas 绘制的小样。

原图已检查主体、遮面方式、服装轮廓及 RGBA 通道；界面进行浏览器实际渲染与鼠标交互检查，详细结果见 `validation.json`。不据此声称已完成 Unity 接入、局内输入或声音检查。生成稿也未宣称已严格量化到 24 色、完成像素级手工修整或通过用户最终美术验收。
