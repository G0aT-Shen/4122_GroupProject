# PR #6 审核修复与目标版本验证

> 开发记录署名：Shen Hanyang

日期：2026-10-18（Asia/Shanghai）。PR：G0aT-Shen/4122_GroupProject #6；修复代码：`51cbbce1b4649fb1f93d70b8f2bfcea48490c1b3`。

## 修复与复验

初次目标 Unity 实跑 146 项，144 通过、2 失败。修复 EditMode SanState 初始化，并以整数比例判断修正主分支既有的 30% San 浮点边界问题；同时补回 HUD 波次/敌人数。

修复后 Unity 6000.6.2f1 全量 EditMode **103/103**、PlayMode **43/43**，0 失败、0 跳过。新增 40 项全部通过，原有 106 项也全部通过。

- [EditMode 原始 XML](role6-editmode.xml)
- [PlayMode 原始 XML](role6-playmode.xml)
- [机器可读验证汇总](role6-review-validation.json)
- [Windows 构建来源](role6-windows-build-provenance.json)

Windows `StandaloneWindows64` / Mono 构建成功，代码来源为干净的修复提交；203 个文件、337223652 字节。无图形成品启动检查进入场景且保持运行，无未捕获异常；启动检查后终止测试进程。

静态资源/meta/GUID/UXML 绑定检查、目录文档检查和补丁空白检查通过。GitHub 的两个绿色检查是目录文档工作流的 push / pull_request 两次触发，Unity 测试证据为上述实际运行 XML。

## 待人工验收

人工视觉、多分辨率、真实键鼠和手柄验收尚未执行，由项目负责人负责。优先测试选卡/取消、输入穿透、重开、叠加暂停、导航、战斗进度、音量/震动/San 画面开关及中文布局。

成品启动有 ICU 数据提示：运行时创建的 PanelSettings 使用基础文字分段回退。尚未判定为显示故障；人工视觉验收需核对中文换行。无图形启动不能证明画面或实际输入正确。
