# 第四包：死亡、交互、义肢与选取的本机实施

> 开发记录署名：Shen Hanyang。2026-10-21。

2026-10-25美术代审已完成检查和筛选：32条动作建议保留7、修整8、重做17；定帧和C12另外逐项记录。详见[代审结论](../evidence/current/taskpack04-art-screening/README.md)。此前技术接入不代表素材正式批准；运行资源未按此建议自动替换。

2026-10-25最新C12更新：专用主角8姿势已接入，替代通用交互复用；医生同步、双人站位、诊室镜头和3.4秒干净离线预览已完成。跳过/取消恢复逻辑与测试同步补齐，详见[C12专项记录](../evidence/current/c12-assembly/README.md)。目标Unity运行和美术认可仍待完成；下面旧表为此前阶段记录。

2026-10-25更新：第2、3项已完成本机技术标定与接入，32段主角动作/3872帧已有运行清单，16段攻击已标定；美术批准仍为false，目标Unity验收未做。详见[当前专项证据](../evidence/current/taskpack04-integration/README.md)。下面未接入/尚无素材的描述为此前阶段记录。

同步基线为 main `a8a5ea9b78ebd4079a7028ab18a79d98590f4595`。本轮源码尚未提交，视频服务暂不能连接。以下说明描述程序实现和素材接入口，不代表整包美术或 Unity 运行验收完成。

| 任务 | 本机代码 | 待验收或缺少素材 |
| --- | --- | --- |
| T10 入场 | 三卡0.06秒错峰，0.36秒内完成位移、透明度与边框展开；详情随后出现；提前接受不领取；ReducedMotion最终布局 | 目标Unity、不同分辨率、少于三卡、真实输入与视觉 |
| T11 焦点/接受 | 焦点0.12秒，服务确认真实领取后0.45秒徽记入HUD；取消不播放领取；反馈保留暂停，重开/禁用取消旧回调 | 暂停恢复、双击/返回、重开、真实手柄/鼠标与画面 |
| T12 选房 | 只使用现有合法后继；房型文字徽记、分支线展开、焦点与确认收拢；0.18秒打开、0.22秒确认、0.15秒取消；读取真实物理出口作屏幕指示，黑色遮罩衔接换房 | 目标Unity验证指示位置、遮罩覆盖、键盘/手柄/鼠标、旧节点不重入；徽记目前是程序文字标识 |
| C12 装配 | 成功保存后播放3.4秒；同会话重复1.2秒；家具菜单暂时收起、提供跳过；取消恢复交互与角色姿态；动画不再次写交易 | 医生调臂/锁合和主角配套帧、最终双人站位与镜头；首次标记未持久化，缺素材时医生保持静态 |
| 32条主角动作 | 新清单/导入器/播放接口；独立八方向不镜像；回旋、撕裂对齐真实前摇/有效/后摇；无新资源时继续现有动作 | 8个认可H01方向定帧、32段源视频、去背/整理、正式帧及实机验收 |

代码没有修改战斗伤害、冷却、地图图像、碰撞JSON、门坐标、场景或资源规格。`TryGetNavigationExit` 只读取与原交互相同的出口位置，不改变可走路径。T10/T11/T12由Canvas实时实现，没有导出视频样片；C12当前是等待素材的程序演出框架。

## 素材导入约定

菜单 `Whisper > Characters > Import Approved Action Pack 04` 读取交付目录的 `delivery.json`，帧放在同级 `frames/death_e/` 等目录，按补零文件名排序。清单 `version=1`、`keyframesApproved=true`；每段包含 action、direction、resource、count、fps、approved、contactFrame、activeEndFrame。只接受 death/interact/whirl/rend，每个提供的动作需齐全8方向。批准标记必须来自实际审核，程序校验不能判断机械左臂归属或动作质量。

主角帧必须原生256×160、RGBA二值透明且既有可见主体又有透明区域。导入器在复制前检查全部文件，统一设为 PPU48、Point、无压缩、无Mip、Clamp、Max4096、FullRect、Pivot(0.5,0.175)。攻击标记为整理后帧号；动画按现有战斗时序重定时，不根据源视频秒数改变判定。运行时另查切片数、尺寸、PPU和脚点。

每次导入替换整个可选清单；补交动作时应提供累计认可清单和对应帧，避免先前动作从当前清单退出。复制/Unity导入不是磁盘事务，预检后若磁盘写入失败，应修复后重导并检查资源。导入器只清理其拥有的 `frame_*.png` 过期帧。

C12预留 `Resources/ActionPack04/C12/doctor` Sprite序列，按名称排序，尚无医生专用导入器。不能套用主角256×160规格冒充医生验收，也不能直接把整幅镜头作为NPC帧。

## 本地材料

仓库外任务包 `G:\Learnings\COMP4122\Project\04_死亡交互义肢与选取` 中的 `LOCAL_IMPLEMENTATION.md`、`deliverables/delivery-status.json`、`video-request-queue.json` 和 `delivery.example.json` 分别记录交接、47项状态、33项尚未发送的视频任务及未批准清单模板。原始 tasks/prerequisites 保留。三神徽记仅需原有设计提示词和立绘参考。

H01-sw生成了一张审阅候选，实际1586×992、含半透明像素，未通过256×160/二值透明要求，未导入正式资源；8张H01均未认可。32条主角视频与C12视频尚未生成。

## 验证与提交前要求

本轮证据见[独立检查与边界](../evidence/current/taskpack04-local/README.md)。独立纯逻辑19项通过；Unity2022引用的临时兼容编译通过，使用了API适配及Input/TestTools编译替身。项目目标Unity6000.6.2f1未安装，未运行本轮Unity EditMode/PlayMode及视觉验收。

在目标版本运行 PresentationSequenceTests、ActionPack04LibraryTests、ActionPack04ImporterTests、CanvasTransitionPlayModeTests、CampaignUiPlayModeTests、HomeFacilityCanvasPlayModeTests，并回归 CA01 动作、义肢战斗与全量测试。检查重开/关闭/死亡/换场中断、少于三卡、ReducedMotion中途开启、真实输入与多分辨率。此前main的183/116结果仅适用于原基线。

本轮未暂存、提交、推送。后续应先建功能分支，完成目标Unity检查，按范围选择源码/测试及.meta/文档。仓库外任务包不会随repo-review上传。原有异常未跟踪文件 `sion coverage…` 不属于本轮。
