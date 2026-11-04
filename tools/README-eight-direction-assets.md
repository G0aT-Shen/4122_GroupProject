# 八向三连击素材检查与打包

> 开发记录署名：Shen Hanyang

本工具只检查并排列已有的真实 RGBA 帧，不生成、补画、镜像、缩放、去背或伪造动画。通过检查表示文件结构和像素规格合格，不能代替身份、机械左臂归属、脚底稳定、握点和攻击接触帧的目视验收，也不等于 Unity 实机验收通过。

工具可复制到项目的 `tools/` 下使用。依赖 `pngjs`；优先使用项目安装的依赖，也可使用当前 Codex 捆绑运行库，或通过 `CODEX_NODE_MODULES` 指定已有 `node_modules`。

## 输入

输入目录必须包含以下 24 个独立任务目录：

- `H-attack-e`、`H-attack-ne`、`H-attack-n`、`H-attack-nw`、`H-attack-w`、`H-attack-sw`、`H-attack-s`、`H-attack-se`。
- `H-attack2-e` 到 `H-attack2-se`，同样八方向。
- `H-attack3-e` 到 `H-attack3-se`，同样八方向。

每个任务目录包含 `metadata.json`，以及从 `frame_000.png` 起连续编号的单帧序列。帧必须是 **256×160、RGBA8、alpha 仅 0/255**，每帧有可见内容和透明区域，最外一圈像素完全透明。脚底锚点为 `(128,132)`，不能靠此脚本平移角色掩盖滑步。4 列图集需落在 4096 像素限制内，所以最终游戏序列应为 4–100 帧；源视频不是直接照搬的游戏攻击时长，应先按真实动作选取和审核最终帧。

`metadata.json` 的字段形式如下；这里的数值仅解释格式，**不是已制作素材或可用的生产时序**：

```json
{
  "taskId": "H-attack-e",
  "fps": 24,
  "contactFrame": 1,
  "followThroughFrame": 3,
  "tipX": [128, 129, 130, 131, 132],
  "tipY": [80, 80, 80, 80, 80]
}
```

数组长度必须等于该动作实际帧数。索引从 0 开始，要求 `0 < contactFrame < followThroughFrame < count-1`。尖端坐标来自每一真实帧中潮钩杖的实际尖端，以左上角为原点，X 在 `[0,256)`、Y 在 `[0,160)`，不能填入虚构的统一位置。运行时会将像素坐标转为以脚底 Pivot 为原点的世界单位。同一种攻击的八方向必须拥有相同帧数、fps、contactFrame 和 followThroughFrame；不同攻击可以有不同节奏。

如需保留已有文件名，可增加 `frames` 数组明确每帧顺序。仅允许当前任务目录下的 PNG 文件名；禁止路径、符号链接、重复引用或遗漏目录中的 PNG。

## 运行

```powershell
node work/tools/prepare_eight_direction_assets.cjs --input "真实最终帧目录" --check-only
node work/tools/prepare_eight_direction_assets.cjs --input "真实最终帧目录" --check-only --task H-attack-e
node work/tools/prepare_eight_direction_assets.cjs --input "真实最终帧目录" --output "新的导出目录/CA01EightDirection"
node work/tools/prepare_eight_direction_assets.test.cjs
```

`--check-only` 不生成图集。单任务检查始终报告 `complete: false`；单任务不能打包成正式库。无素材或部分素材不会生成占位清单。`--report 新的报告.json` 可将结果另存为新文件，不覆盖已有报告。

打包仅在 24 项全部通过后写入新目录，以四列、从左上开始的逐行顺序排列原始像素，空网格保持透明。输出是 24 张图集、manifest 和稳定 GUID 的最小 `.meta`，附带原帧 SHA-256 用于追溯。工具拒绝覆盖已有输出，也拒绝输出目录与原帧目录互相包含。

## Unity 接入

将输出目录连同相邻的文件夹 `.meta` 放入 `Assets/_Project/Resources/CA01EightDirection`。最小 `.meta` 只保留稳定 GUID，**尚未生成 Unity 切片**。用项目新增的八向导入菜单执行实际导入及校验，确认 PPU48、Pivot `(0.5,0.175)`、Point、无压缩、无 Mip；然后运行相关 EditMode、PlayMode 测试和逐方向连击、命中停顿、打断及实机验收，再提交所有变更的 `.meta`。

测试脚本的少量合成像素只保存在系统临时目录，并在退出时删除；不会写入正式素材目录，也不能作为角色动画交付。
