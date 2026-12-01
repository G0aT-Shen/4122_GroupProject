# 主角新精灵图选择性接入

> 开发记录署名：Shen Hanyang

2026-12-01 用户要求：“把能用的帧接进去，不行的就保留现有”。本轮按连续动作选择，不在每个旧中间帧之间交替塞入新稿，以免材质和轮廓闪动。

## 本轮接入

10 组移动动作，68 张提供的关键姿势，重采样到原有 132 个播放槽位：

| 新稿任务 | 现行资源 | 原槽位数 |
|---|---|---:|
| 01_walk_s | CA01VideoTrial/walk_f | 12 |
| 02_walk_e | CA01VideoTrial/walk_s | 12 |
| 04_run_s | CA01VideoTrial/run_f | 16 |
| 05_run_e | CA01VideoTrial/run_s | 16 |
| 07_run_se | MovementFerry/run_se | 17 |
| 08_run_sw | MovementFerry/run_sw | 15 |
| 11_dash_s | CA01VideoTrial/dash_f | 10 |
| 12_dash_e | CA01VideoTrial/dash_s | 10 |
| 14_dash_se | MovementFerry/dash_se | 12 |
| 15_dash_sw | MovementFerry/dash_sw | 12 |

左向继续按现有运行规则镜像侧向；本轮没有新增独立左向解剖。原有行走斜向复用关系也保留。

## 继续保留的动作

背面行走、背面跑步／冲刺、东北与西北移动、全部普攻、蓄力和释放，以及不在本任务里的受击、死亡、AP/M2 等动作继续使用原资源。10_run_nw 和 17_dash_nw 虽可作为候选，但整组持杖角度改变，本轮不采用。

22_attack2_e 与 24_attack3_s 通过了主要静态姿势审查，但新任务抽取原索引 `[0,2,4,7,9,11]`，缺少当前战斗采样固定使用的接触帧 6。新武器尖端也未经重新测量，因此这两组同样保留旧版，不能仅凭外观相似替换后继续套用旧刀光。

## 处理方式与限制

源稿按一条动作共享比例缩小；用现行资源中对应原关键帧的实际头部中心和脚底位置登记，不把所有帧强行锁地。使用帧索引的最近邻重采样，循环平局保留刚经过的姿势，避免末尾提前跳首帧。

原 256×160 画布、二值 alpha、48 PPU、Pivot `(128,28)`、Sprite GUID、帧槽数量、fps、动作时长和战斗代码均保持。新稿本身只有 6／8 个姿势，重复姿势补齐槽位后视觉更新频率低于原 12／16／17 个独立姿势；不能把“槽位和时长保持”描述成保留了原来的所有中间动作。

已认可的冲刺刀风、尘土与残影实现保持；残影自然采样当前新角色 Sprite。全部攻击图和武器轨迹原样保留。

## 复现与证据

- 原稿及任务索引：`gdd/design/art/source/protagonist_unify_2026_12_01/`。
- 接入脚本：`tools/integrate_reviewed_protagonist.py`。默认只生成候选；`--apply` 写入指定现行资源。依赖本机 Python 的 Pillow、NumPy、OpenCV。
- 独立验证：`tools/verify_reviewed_protagonist.py`，核对目标像素、非目标文件、导入元数据、清单、透明与未用格。
- 逐帧映射、哈希与验证：`docs/evidence/protagonist-unify-2026-12-01/`。
- 本机接入前工作字节备份、候选及对照图：`E:\4122Game\exports\protagonist-integration-2026-12-01/`。备份来自本轮修改前的工作目录，包含当时未提交的状态。

静态独立复核已覆盖全部 10 组关键帧；未发现新增裁切、双义肢、双武器或明显整体体量跳变。正式房间完成10组新移动、原北向回退、左向镜像及冲刺残影检查；原左右攻击54次实时采样的刀尖世界坐标误差为0。自动测试器本轮返回空用例集，未计为通过。详细结果与边界见[证据记录](../evidence/protagonist-unify-2026-12-01/README.md)；运行自检不代替用户试玩对降帧观感的判断。
