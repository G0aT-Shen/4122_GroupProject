# W2-05 CA-01 高精度素材核对

日期：2026-09-27。CA-01 仅保留 chr_hushed_ca01 当前方案，旧试作素材、脚本和说明已移除。原始概念参考保留用于编辑追溯。

- 3 个方向、10 种动作、192 帧、30 个 GIF；每方向 ASE 文件有 8 层、64 帧、10 个动作标签。
- 动作画布 256×160，PPU 48，脚部轴心 (0.5,0.175)；Point、无压缩、无 Mip Maps。
- Week2CombatRoom.unity 的玩家使用当前 ca01_character.prefab，移动、攻击、受击和死亡由 CA01CharacterVisual 连接现有玩法事件。
- 战斗房 Pixel Perfect Camera 使用 PPU 48、参考分辨率 960×540，保持原视野尺寸。
- 素材验证见 gdd/design/art/source/chr_hushed_ca01/ase_roundtrip_validation.json 与 unity_validation.json：LibreSprite 导出 192 帧一致；30 动画状态、帧引用、持续时间、单次动作恢复、死亡末帧保持及左向镜像检查通过。
- 当前 CA-01 的 Unity 接入以工程内 prefab、controller、动画 clips 和本报告中的运行证据为准。
- 可运行 Assets/_Project/Scenes/CA01AnimationPreview.unity 查看全部动作。战斗房已实现 Space 冲刺位移/无敌判定、三段连击与 Q 主动重击；最新验证见 combat-upgrade-playmode.json。

当前规范：gdd/design/art/HUSHED_CA01_ANIMATION_SPEC.md。
当前 Unity 渲染截图：gdd/design/art/source/chr_hushed_ca01/previews/unity/unity-attack.png。
