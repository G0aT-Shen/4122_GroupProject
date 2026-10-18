# Campaign UI 样式丢失修复

> 开发记录署名：Shen Hanyang

验证日期：2026-10-18（Asia/Shanghai）；Unity 6000.6.2f1；入口 `Assets/_Project/Scenes/DrownedPortL01_25D/Playable.unity`。验证对象为当前工作区的修复，保留原有未提交改动。

## 根因与 PR 溯源

回查本地 PR #3–#6 的合并改动，故障由 [PR #6](https://github.com/G0aT-Shen/4122_GroupProject/pull/6) 引入。`a7bdfce` 新增 CampaignHudController，`6b1b308` 补入 UI 资源；后续 `51cbbce` 未修改样式加载。

`CampaignHud.uxml` 与 `CampaignHud.uss` 共用 Resources 路径 `UI/CampaignHud`。在实际运行的 Editor 中，`Resources.Load<StyleSheet>("UI/CampaignHud")` 返回的是 UXML 的 `inlineStyle` 子资源，来源为 `.uxml`，规则数 **0**；真正的 `.uss` 规则数为 **41**。运行时 UIDocument 根上只有这个空样式，导致面板、按钮、遮罩、字体颜色与定位一起退回默认值。当前控制器根与 UIDocument 根相同，本次故障不是文档重建导致。

原资源测试只判断 StyleSheet 非空，空的 inlineStyle 同样能通过；原交互测试没有检查实际样式。PR #6 验证记录也明确未执行人工视觉验收。

修复：UXML 直接引用相邻的 `CampaignHud.uss`，删除控制器两处有歧义的 StyleSheet 加载和手动挂载。样式随 UXML 克隆及构建依赖加载，沿用本项目其他 UXML 的方式。

## 验证结果

- Unity 刷新及程序集重载完成，operation `c7c77d99eda2414b95b562f826885f69`，generation 1。
- EditMode `CampaignHudAssetTests`：**1/1** 通过，0 失败、0 跳过；run `3645174c-0499-41bf-8e11-32a8becf26ad`。断言克隆树实际包含精确 `.uss` 资产。
- PlayMode `CampaignUiPlayModeTests`：**6/6** 通过，0 失败、0 跳过；run `fdb3b675-2faf-475d-bc5c-a243b3f2ee52`。新增真实帧布局检查，覆盖定位、工具栏方向、背景、弹窗尺寸、居中及视口边界，保留既有交互回归。本次运行范围为这两个 UI 测试组。
- 通过 Computer Use 操作实际 Unity 窗口：1470×684 宽屏及 640×480 下样式均正常，三张赐福与描述、取消按钮均在屏内；取消、设置打开/关闭、设置下拉展开/收起均完成真实鼠标检查。
- 在 640×480 中真实鼠标选择消耗 10 理智的第二张赐福；运行时读回 `owned=1; san=90; choiceOpen=False; menuOpen=False; modalDisplay=None; timeScale=1`。
- `tools/check_role6_changes.py` 与四个改动文件的 `git diff --check` 通过。

截图为 Unity Game View 原生输出，无后期处理：

- [宽屏赐福界面，1470×684](campaign-ui-stylesheet-fix-2026-10-18/reward-wide.png)
- [小窗口赐福界面，640×480](campaign-ui-stylesheet-fix-2026-10-18/reward-640x480.png)
