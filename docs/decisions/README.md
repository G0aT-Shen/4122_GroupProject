# 项目有效决策

> 开发记录署名：Shen Hanyang

核对：2026-10-28。只列仍有效且有独立约束作用的决策；过期周计划、旧UI总栈和旧像素密度方案已移出当前版本。历史演进与用户反馈集中在[完整开发时间线](../handoffs/DEVELOPMENT.md)，旧版本通过Git追溯。

| ADR | 当前约束 |
| --- | --- |
| [ADR-0001](ADR-0001-boss-san-gate.md) | 三房后按绝对San≥40判断Boss准入；末路回稳确认／取消边界 |
| [ADR-0006](ADR-0006-enemy-roster.md) | 目标为五种正式小怪与一种精英；数量不能用换色或脚本占位充数 |
| [ADR-0008](ADR-0008-unity-version.md) | 使用Unity6000.6.2f1，版本以工程配置为准 |
| [ADR-0009](ADR-0009-input-actions.md) | Input Actions统一输入与生命周期 |
| [ADR-0011](ADR-0011-san-events.md) | San变更事件与单一状态源 |
| [ADR-0012](ADR-0012-pseudo-3d-map.md) | 二维物理、斜俯视和脚底排序；实体前景按最新标准保持不透明 |
| [ADR-0015](ADR-0015-blessing-reward-selection.md) | 入口／战后领奖、先抽神再抽卡、三神共存、持有加权和防重 |
| [ADR-0016](ADR-0016-unified-gameplay-pixel-density.md) | 正式玩法资源PPU48；旧敌人／兼容资产须按实际迁移状态区分 |
| [ADR-0017](ADR-0017-responsive-player-combat.md) | 连击、提前取消、双冲刺和每挥反馈预算 |
| [ADR-0018](ADR-0018-forward-only-rooms.md) | 单向分支汇合，删除返回旧房 |

范围与扩展边界统一见[Demo必做清单](../../gdd/production/Demo必做清单.md)，数值验收见[任务板与San契约](../../gdd/production/Must任务板与接口收口.md)。UI现状见[当前基线](../current-baseline.md)及[Canvas接入证据](https://github.com/G0aT-Shen/4122_GroupProject/blob/67889d918b86311a437a171ee5157693e683c9e9/docs/evidence/current/canvas-ui-2026-10-20/README.md)，像素质量见[Art Bible](../../gdd/design/art/像素美术与UI风格圣经.md)。更新规则时同步真源、实现与验收，避免保留互相矛盾的现行入口。
