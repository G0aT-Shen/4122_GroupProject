# 庭院视觉与交互完善记录

> 开发记录署名：Shen Hanyang

日期：2026-10-03；Unity 6000.6.2f1；场景 `Assets/_Project/Scenes/DrownedPortL01_25D/Playable.unity`。

## 执行记录

本次实现过程中通过 Unity MCP Test Runner 执行原有 14 项 PlayMode，14 项通过，耗时 `00:00:07.4011392`。另单独筛选 `CourtyardInteractionPlayModeTests` 执行 2 项，均通过，耗时 `00:00:00.4511394`。筛选结果的 MCP 总数栏显示 16，但通过数为 2；这仅代表执行新增两项。未保存这两次工具返回的原始 JSON，本文记录观察结果，不能当作一次完整 16 项套件的原始报告。2026-10-01 的 EditMode 80 项结果未重跑。

新增检查覆盖取消赐福后远处 E 不重开、近处祭印重开、锁门不能跳过奖励，以及开门切房后旧庭院表现组件被移除。

## 画面与场景检查

- [庭院整体](../screenshots/courtyard-polished-gameview.png)、[攻击效果](../screenshots/courtyard-attack-polished.png)、[技能](../screenshots/courtyard-skill-polished.png)、[前景遮挡](../screenshots/courtyard-occlusion-polished.png)为 1920×1080 实际渲染截图。
- [640×480 HUD](../screenshots/courtyard-ui-640x480.png)检查文字和操作提示布局；大窗口也未发现重叠。
- 庭院加载 41 个 SpriteRenderer、7 个遮挡切片、21 个障碍多边形，无缺失 Sprite。角色位于原图 `(809,614)` 附近时，`front_east` 遮挡成立且透明度为 0.42。
- 关闭 Game View 的 Low Resolution Aspect Ratios；同一窗口渲染尺寸由 989×498 恢复到 1237×622。Windows DPI 1.25 缩放保留。
- 保留原 1280×820 图及坐标，使用局部对比和适度锐化；真实精度提升仍需高精度分层源图。

## 编辑器恢复

清理临时预览分辨率时，动态验证脚本误用 Unity 内部索引，导致编辑器卡住。项目代码、资源和截图已保存，场景未处于未保存状态。重启后用户选择 Keep Backups，备份保留于 `Assets/_Recovery/`；未覆盖 Playable 场景。

恢复后 MCP 可读取状态，Playable 已载入且不脏，编辑器处于非播放、非暂停、非编译状态。错误与异常日志查询为空。临时自定义分辨率没有残留，恢复 Free Aspect 并再次确认低分辨率预览关闭。异常期间完整日志压缩保存在忽略目录 `Logs/Editor-preview-loop-2026-10-03.log.gz`。

本次范围使用临时 Git index 加入 `Assets/_Project`、`docs`、`tools` 的新增资源后执行 `check_project_layout.py --tracked-only`：1250 文件、125 链接、2 份归档原件检查通过；真实暂存区未修改。包含全部未跟踪文件的检查会报告用户已有 `tmp/pdfs/` 临时材料，因此没有把整体仓库检查写成通过。本次范围 `git diff --check` 通过。
