# 像素特效制作与接入（2026-10-18）

> 开发记录署名：Shen Hanyang
>
> 当前状态：用户已确认采用现版像素特效，当前像素资源是唯一播放路径；旧版素材与比较/回退入口已删除。最终资源清理与回归见[旧版视觉清理](legacy-visual-cleanup-2026-10-18.md)。

把主角和赐福的软缩放特效替换为原生像素序列帧。沿用当前视频主角动作、战斗参数、伤害与碰撞；制作时先完成新旧对比，用户认可后采用当前资源。

## 工具调查与实际制作

- [Pixel Composer](https://github.com/Ttanasart-pt/Pixel-Composer)：最贴近像素特效制作需求，支持 PNG 动画导出与指定色板。源码 MIT，成品编辑器另售；GitHub release 不是免费安装包。
- [Effekseer](https://github.com/effekseer/Effekseer)：MIT 免费工具，可离线导出二维帧；Unity 插件的开发分支和推荐发布仓库存在版本差异，本次没有安装原生插件。
- [Pixelpart Unity 插件](https://github.com/soeren-m/pixelpart-plugin-unity)：插件 MIT，桌面编辑器另售；未验证本项目 Unity 6000.6 / URP 17.6 / Renderer2D 兼容性。

详见[研究来源与兼容性证据](pixel-vfx-trial-2026-10-18/tool-research.md)。本次图形实际由仓库内 `tools/prepare_pixel_vfx.py` 在原生整数栅格上绘制；没有使用付费编辑器、下载第三方特效图或把整幅游戏画面套像素滤镜。素材是可复现的原创遮罩、折线、色块与逐帧碎屑。

## 接入内容

当前资源位于 `Resources/PixelVfxTrial`，55 clips / 385 帧：三段攻击和冲刺各八向、Q 潮环重击、命中、受伤、尘土、14 种赐福及 5 种静态状态。每张图使用圣经 12 色子集和二值透明；固定 48 PPU、Point、无压缩 / Mip Maps、Clamp、中心整数锚点。

三段攻击分别使用黄铜宽弧、青绿回钩和纵向重劈；方向预先绘制到八向贴图。新路径固定原始尺寸、零旋转和白色不透明，消散通过帧内形状收缩与碎屑表达。位置和追踪轨迹按 1/48 世界单位对齐，常驻护盾保持空心轮廓，没有循环呼吸或光晕。沿用 32 个 SpriteRenderer 池、既有事件、停顿、音效与 ReducedMotion。

三段攻击的当前武器拖尾已进一步改为跟随角色实际 Sprite 的短尾，Q 和重击爆点也跟随真实武器端点，详见[武器轨迹修正](weapon-trace-fix-2026-10-18.md)。旧特效资源与播放分支已经移除。

## 当前安装与重建

1. Unity 打开 `Assets/_Project/Scenes/DrownedPortL01_25D/Playable.unity` 并运行，即使用当前像素特效，无需开启试装开关。
2. 修改像素图形生成逻辑后，运行 `python tools/prepare_pixel_vfx.py` 重建完整资源，随后执行 `Whisper > Art > Import Pixel Effects`。
3. 使用 `Whisper > Art > Validate Pixel Effects` 核对序列数量、PPU、尺寸、采样设置和清单；赐福映射位于同一资源目录。

早期比较与回退只用于确定是否采用；相关旧操作通过 Git 历史追溯。

## 制作对比

- [实际关卡新旧对比视频](pixel-vfx-trial-2026-10-18/gameplay-comparison.mp4)：相同输入日程的两次独立运行，包含连击、冲刺、蓄力和三神赐福。临时录像相机按 48 屏幕像素 / 世界单位捕获，未保存修改关卡相机。
- [像素图形总览](pixel-vfx-trial-2026-10-18/overview.png)、[序列帧预览](pixel-vfx-trial-2026-10-18/preview.gif)。

## 验证边界

首次像素特效接入时，EditMode 2/2、PlayMode 26/26 通过，0 失败 / 跳过，见[测试结果](pixel-vfx-trial-2026-10-18/test-results.json)。前者检查全部原始 PNG 与运行资源；后者包括原有 24 项战斗回归、实际攻击命中特效、当时的比较功能及移动吸血轨迹，同时核对真实伤害、原始尺寸、零旋转、白色不透明与世界像素网格。这是旧路径清理之前的历史测试范围；采用后完整回归见[最终清理记录](legacy-visual-cleanup-2026-10-18.md)。

`gameplay-hashes.json` 确认特效接入阶段没有改动主角攻击、控制、战斗 Profile 和视频动作脚本。实际录屏来自现有关卡，新旧使用相同玩法。该阶段未导出新的 Windows 游戏包，现有环境素材的像素规格验收也不属于这次特效验证。
