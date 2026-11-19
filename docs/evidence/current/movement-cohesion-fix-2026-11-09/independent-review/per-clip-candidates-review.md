# 逐clip校准候选独立复核

开发记录署名：Shen Hanyang。2026-11-09。仅候选复核，未改正式Assets、未运行Unity。NE movement正在替换，本记录不认可旧NE后处理候选为最终素材。

## 复核结果

**SW/SE/NW的材质校准与AP整族基础缩放有实际改善；固定参数/原帧顺序已通过数据核对。但AP交互、死亡和部分回旋仍有银灰机械臂/灰脸，不能宣布全动作材质一致。**

已查看父目录 `candidate-ap-legacy-native.png`、`candidate-ap-detail.png`、`candidate-movement-native.png`；另以候选真实文件生成并查看 `candidate-interact-three-samples.png`、`candidate-death-three-samples.png`、`candidate-rend-three-samples.png`、`candidate-whirl-three-samples.png`，覆盖AP32条各运行起始、动作中段/接触、末帧，共96样本。

| 范围 | 静态判断 |
| --- | --- |
| SW run/dash | 色调较修前收敛，黄铜不再是第一版那样突出；母版与斜向动作之间仍有透视/姿态差，未见支持继续全体缩小的依据。不复用混入杖钩的帽宽误判。 |
| SE run/dash | 保持接近旧侧面主角，低饱和灰蓝衣料、暖金属关系可读，基础体型没有明显新跳变；动作俯身仍自然降低bbox。 |
| NW run/dash | 灰蓝衣、灰绿围领和旧back接近，跑步不再用正背回退作代替。新run的脚部伸展与dash俯身属于动作变化，不能按高度统一压缩。此处是代表图静态判断，不是循环播放通过。 |
| AP体型 | 32条统一×0.90625后，直立回到约116px，旧idle/attack/hit与AP之间原先明显的“大一号”跳变已消除。动作伸展、倒伏保持原样。 |
| AP颜色 | 同向衣料亮度与冷暖较接近旧人物，rend多方向更接近旧黄铜；interact/death/部分whirl仍偏银灰，正面肤色也比旧front灰。不能仅凭整图均值接近就认可材质。 |

## 固定映射全帧核对

以审计时 `candidate-manifest.json` 的SHA256 `43f6ebbaaf1109c0d8a555cb5a7f1f9865d4d774b11125d792ccf48ca6fad84c` 为依据；审计前后该文件相同。

排除制作中的NE movement后，38条、3957帧（AP32条3872帧，加SW/SE/NW movement六条85帧）逐文件验证：

- 每条clip全部帧都与manifest中唯一一组颜色参数逐像素吻合，未发现逐帧重新fit。
- AP全部帧都使用同一个以(128,132)为基准的×0.90625 nearest变换；alpha与该变换完全一致，没有额外蒙版改动；缩放过程中可见像素裁切计数0。
- 已有SW/SE/NW movement保持原native帧和帧顺序；新NWrun使用manifest记录的源帧索引逐帧匹配。
- 尺寸/帧数匹配，未发现少帧、多帧或文件内容与固定映射不符。

工具是 `audit_fixed_candidates.py`，完整快照结果见 `per-clip-candidate-audit.json`。它确认的是确定性输出与帧映射，不证明连续播放“绝无闪烁”：源片材质随帧变化仍可能存在，动作转换也需要实机审阅。本轮未连续播放全库。

## 银灰机械臂的最小LUT实验

按主执行者要求，对 `interact_s`、`death_n`、`whirl_sw` 做真实固定材质LUT试验；目标是旧front/back机械臂的暖黄铜。仅写本目录，未改 `palette.py`、`stage_candidates.py` 或Assets。

训练数据采用每条候选前三帧的人工框定机械前臂ROI；另框衣身/帽内/围领保护ROI，参考图见三张 `*-lut-standing-rois.png`。这些框只用于一次性学习颜色，**没有作为逐帧屏幕位置蒙版**。运行helper只按RGB查固定表，不读取当前姿态坐标。

结果：在较宽衣料保护范围下，三条的近灰金属样本都与衣料颜色共享，保守LUT无安全独有簇可映射，0个有效条目，before/after完全相同。三条各121帧均应用同一LUT，alpha完全相同。样张见 `interact_s-fixed-metal-lut-trial.png`、`death_n-fixed-metal-lut-trial.png`、`whirl_sw-fixed-metal-lut-trial.png`；它们**展示无收益结果**，不作为成功修复。

为排除宽ROI或颜色桶过粗造成假重叠，再用更紧的衣料/帽内框，分别以8、4、2以及精确RGB（1）复算：

| clip | 近灰金属样本 | 与更紧cloth框精确RGB重叠 | 重叠比例 |
| --- | ---: | ---: | ---: |
| interact_s | 394 | 394 | 100% |
| death_n | 158 | 158 | 100% |
| whirl_sw | 520 | 509 | 97.9% |

这三条确实在金属与衣料间复用了调色板颜色，单靠站姿金属ROI采样无法得到可靠的全片纯RGB语义分离。保护框仍是人工粗范围，并非完整语义真值；不过精确RGB重叠已足以否定“这些颜色一定只属于金属”的前提。

另作**明确禁止接入的诊断对照**：故意取消cloth保护、把同一批近灰簇向旧黄铜色度移动。图 `unsafe-metal-lut-cloth-collision.png` 用粉色显示被改变像素。interact_s改1400px，其中已知衣料ROI290px；death_n改682px，衣料100px；whirl_sw改612px，衣料111px。机械臂暖化时帽子、领子、衣料边缘和靴子也会受影响。这不是合格候选，不能把这些diagnostic JSON接入。

## 可复用交付与建议

`fixed_material_lut.py` 提供一次学习/全片固定应用的helper，三份 `*-fixed-metal-lut.json` 为保守配置；`try_material_lut.py` 可复现本次小样。统计见 `fixed-metal-lut-experiment.json`、`metal-cloth-bin-overlap.json`、`metal-cloth-tight-roi-overlap.json` 与 `unsafe-metal-lut-diagnostic.json`。所有unsafe文件均标记诊断用途。

**不建议接入本次LUT**：保守版本没有收益，激进版本会误染cloth。后续若必须准确恢复AP黄铜，需要语义材质分离，例如只改变金属的逐帧标注/可靠跟踪蒙版；固定屏幕矩形无法跟随攻击、旋转和倒地，不能代替。该步骤改变像素材质而不要求重做动作，但制作量与验收需如实记录。若当前只保留本轮固定缩放和逐clip校色，应在最终报告明确“AP金属材质尚未完全统一”。

本记录不将新NE或未做的Unity动态验收视为通过；正式接入后仍须检查同方向动作切换、AP金属与肤色、源片颜色波动、武器遮挡和脚点。
