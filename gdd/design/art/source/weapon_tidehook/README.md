# 黄铜机械潮钩杖源图

> 开发记录署名：Shen Hanyang

`generated/weapon_sheet.png` 与 `generated/prompt.json` 是 image_gen 原稿和完整提示词。`weapon_sheet.ase` / PNG 是LibreSprite原生二值透明稿；六张 `folded/deployed_{f,b,s}.png` 为64×96、握点(32,64)的游戏部件，已合成到当前角色动画。

角色动作的当前八图层ASE在相邻 `chr_hushed_ca01/ca01_tidehook_{f,b,s}.ase`。`weapon_review.png` 是固定底色放大预览，游戏PNG与ASE保持透明。`manifest.json` 记录杆轴配准与裁切。

原生清理脚本为 `../../tools/clean_tidehook_alpha.js`；标准化脚本为项目 `tools/prepare_tidehook_weapon.py`。完整[武器规格](../../WEAPON_TIDEHOOK_SPEC.md)与[攻击流程](../../../gdd/09_潮钩杖战斗流程.md)记录当前状态。
