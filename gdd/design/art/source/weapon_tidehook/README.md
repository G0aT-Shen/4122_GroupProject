# 黄铜机械潮钩杖源图

> 开发记录署名：Shen Hanyang

`generated/weapon_sheet.png` 与 `generated/prompt.json` 是 image_gen 原稿和完整提示词。`weapon_sheet.ase` / PNG 是LibreSprite原生二值透明稿；六张 `folded/deployed_{f,b,s}.png` 为64×96、握点(32,64)的武器参考；当前 `ca01_video_generation/prepare_video_inputs.py` 仍使用这些文件生成视频参考。

当前角色为 `Assets/_Project/Resources/CA01VideoTrial/` 的36段/387帧，旧角色分层ASE源包已清理，可通过Git历史追溯。`weapon_review.png` 是固定底色放大预览，游戏PNG与ASE保持透明。`manifest.json` 记录杆轴配准与裁切。

原生清理脚本为 `../../tools/clean_tidehook_alpha.js`；标准化脚本为项目 `tools/prepare_tidehook_weapon.py`。完整[武器规格](../../WEAPON_TIDEHOOK_SPEC.md)与[攻击流程](../../../gdd/09_潮钩杖战斗流程.md)记录当前状态。
