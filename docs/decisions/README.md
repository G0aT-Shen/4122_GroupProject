# 项目决策记录

> 开发记录署名：Shen Hanyang

本目录保存影响六周 Demo 范围、技术基线和验收口径的架构决策记录（ADR）。

| ADR | 决策 | 状态 |
| --- | --- | --- |
| [ADR-0001](ADR-0001-boss-san-gate.md) | Boss 房 San 准入阈值 | 已采纳 |
| [ADR-0003](ADR-0003-six-week-scope.md) | 六周 Demo 核心范围 | 已采纳 |
| [ADR-0004](ADR-0004-extension-features.md) | 扩展功能后置 | 已采纳 |
| [ADR-0005](ADR-0005-run-structure.md) | 单层房间和路径规模 | 已采纳 |
| [ADR-0006](ADR-0006-enemy-roster.md) | 敌人数量与缩减规则 | 已采纳 |
| [ADR-0007](ADR-0007-numeric-validation.md) | 首版数值验证时点 | 已采纳 |
| [ADR-0008](ADR-0008-unity-version.md) | 继续使用 Unity 6000.6.2f1 | 已采纳 |
| [ADR-0009](ADR-0009-input-actions.md) | 输入收敛到 Input Actions 资产 | 已采纳 |
| [ADR-0010](ADR-0010-ui-toolkit.md) | 正式运行时 UI 采用 UI Toolkit | 已采纳 |
| [ADR-0011](ADR-0011-san-events.md) | San 使用独立变更事件 | 已采纳 |
| [ADR-0012](ADR-0012-pseudo-3d-map.md) | 二维物理的斜俯视伪 3D 地图 | 已采纳 |
| [ADR-0013](ADR-0013-art-asset-profiles.md) | 按资产类别执行像素规格 | 已采纳，PPU 表由 ADR-0016 更新 |
| [ADR-0014](ADR-0014-environment-art-fidelity.md) | 环境资产提升到正式角色同等级的细节门槛 | 已采纳，PPU 口径由 ADR-0016 更新 |
| [ADR-0015](ADR-0015-blessing-reward-selection.md) | 入口/战后领奖、同神三选一、三神共存与持有加权 | 已采纳 |
| [ADR-0016](ADR-0016-unified-gameplay-pixel-density.md) | 主角、敌人与地图统一为 PPU 48 | 已采纳；资源迁移待完成 |
| [ADR-0017](ADR-0017-responsive-player-combat.md) | 主角连击、提前取消、双冲刺和反馈预算；敌人后置 | 已实施 |
| [ADR-0018](ADR-0018-forward-only-rooms.md) | 删除房间回溯，所有导航只向前推进 | 已采纳 |

已采纳 ADR 是实现和验收的当前依据。需要修改时，不直接覆盖原文，而是提交新的 ADR，说明替代关系、排期影响、负责人和验收变化，并由项目主理/制作人确认。
