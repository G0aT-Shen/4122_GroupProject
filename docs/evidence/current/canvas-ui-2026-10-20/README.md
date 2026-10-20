# Unity Canvas 与字体接入验证

> 开发记录署名：Shen Hanyang

日期：2026-10-20。Unity 6000.6.2f1；场景：`Assets/_Project/Scenes/DrownedPortL01_25D/Playable.unity`。

## 本轮实际交付

用户在既有美术小样之后明确要求“这次改为 Unity Canvas 并接入游戏”。战斗 HUD、神明赐福、设置、已持有赐福、选房及结束页现已使用 uGUI Canvas + TextMeshPro。家与剧情档案仍由原 UI Toolkit 呈现器负责；跨界面暂停、字幕避让和首见神名流程已适配。旧 OnGUI 仍为 HUD 禁用时的回退。

赐福使用已保存的三神立绘：燧日 v1、已认可的缄夜 v2、噬渊 v2。构图沿用已认可 SOP 的左侧大立绘、中间三候选、右侧细则、底部 San 预览与独立接受；4:3 窗口将细则放到卡片下方。首次会面先显示未知神名，继续后揭示名字并进入选卡。卡片点击、悬停和数字键只浏览；接受按钮、Enter/E 或手柄南键确认，Esc/手柄东键取消。确认与主动发动的 San 成本分别显示。

标题使用思源宋体，正文和数值使用 Noto Sans CJK SC；两套预烘焙 2048×2048 SDF 图集、1024×1024 动态后备。字体构建报告为 **862 字符、0 缺字**，正文不自动缩小。许可、来源及构建报告位于 `Assets/_Project/Resources/UI/Fonts/`。

## 自动验证

- 全量 EditMode **172/172**，0 失败、0 跳过，耗时 2.7449 秒；本轮 CLI 返回 runId `187a915a-ffb6-4916-9633-4606b572ac3f`。该轮在最后文字矩形及输入提示调整之前完成，未将它描述为最终逐文件全量复验。
- 最终相关 PlayMode **31/31**，0 失败、0 跳过、0 未定，耗时 36.6975 秒。原始 CLI 响应见 [playmode-final.json](playmode-final.json)。包含 UI 10、叙事 8、音乐 6、声景 7 项；不与同日旧版本的测试数量累加。
- UI 覆盖浏览不扣费、确认只一次、低 San、取消重开、旧服务回调、HUD 禁用/恢复、设置暂停、池耗尽、按住 Esc 不穿透、数字选择不触发战斗，以及通过 InputSystemUIInputModule 的鼠标命中与手柄方向/确认模拟。
- 已独立静态复核输入来源提示、首次对话推进、同帧重复确认、旧 offer/service、重开换绑和按键边沿；未发现新的确定问题。

## Editor 实际画面

使用独立的 `Temp/CanvasUiReview/` 剧情档案，未向玩家正式档案写入本轮检查进度。通过真实 `StartSeededRun` 流程检查三神：seed 0 噬渊、seed 2 缄夜、seed 12 燧日；各自先确认 `BlessingDialogue=True`，推进后确认立绘资源与 `BlessingDialogue=False`。

| 内容 | 截图 |
| --- | --- |
| 噬渊首次会面 / 选卡 | [会面](maw-dialogue.png)、[选卡](maw-choice.png) |
| 缄夜首次会面 / 选卡 | [会面](night-dialogue.png)、[选卡](night-choice.png) |
| 燧日首次会面 / 选卡 | [会面](sun-dialogue.png)、[选卡](sun-choice.png) |
| HUD / 设置 / 持有赐福 | [HUD](hud-1920x1080.png)、[设置](settings-1920x1080.png)、[持有](owned-1920x1080.png) |
| 选房 / 死亡与叙事字幕避让 | [选房](room-choice-1920x1080.png)、[死亡](death-1920x1080.png) |

噬渊 seed 227 用于较长文案与主动双成本样例（贪食、深渊回响、献祭）。以下六种尺寸逐一切换 Game View，检查活动 TMP 文本的 preferredHeight 与容器高度，均为 **0 溢出**；记录见对应 `layout-WxH.json`。已目视核对 1920×1080、1024×768 与 2560×1080 的布局与遮挡。

| 分辨率 | 最终截图 | 文字边界 |
| --- | --- | --- |
| 1920×1080 | [16:9](maw-choice-1920x1080.png) | [0 溢出](layout-1920x1080.json) |
| 1280×720 | [720p](maw-choice-1280x720.png) | [0 溢出](layout-1280x720.json) |
| 1280×800 | [16:10](maw-choice-1280x800.png) | [0 溢出](layout-1280x800.json) |
| 1024×768 | [4:3](maw-choice-1024x768.png) | [0 溢出](layout-1024x768.json) |
| 2560×1440 | [1440p](maw-choice-2560x1440.png) | [0 溢出](layout-2560x1440.json) |
| 2560×1080 | [超宽屏](maw-choice-2560x1080.png) | [0 溢出](layout-2560x1080.json) |

设置页另做活动文本高度检查，无溢出。选房调用生产 `TryOpenRoomChoice`，死亡使用 `Health.ApplyDamage(9999)` 加速检查，未将其描述为正常战斗通关。检查结束已退出 Play Mode、恢复原 Game View 尺寸、清理本轮自定义尺寸并重新打开 Playable 场景。

## 验收边界

本轮交付为源码、Unity 资源与 Editor 内验证，未生成新的 Windows 包；没有人工整局战斗、实体手柄试玩或音频试听。手柄和鼠标结果来自自动输入模拟。最终美术、背景压暗程度、长时间阅读舒适度及实战体验仍由用户体验判断；测试通过不代表审美已认可。原始参考 JPG 未留在当前桌面，本轮沿用此前基于参考图确定的 SOP 和已保存的 Canvas 美术小样。
