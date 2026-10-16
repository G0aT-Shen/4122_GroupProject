# 6号本机实现与自行 Git 提交说明

> 开发记录署名：Shen Hanyang
>
> 基线：main / 80c2a331760a6e84b05740bac99ab72d9c23f7ef。此次只修改本机文件；未执行暂存、提交、推送或创建 PR。

## 已写入的内容

- 当前 Playable 自动安装 UI Toolkit HUD，使用 Resources 中的 UXML、USS、共享运行时 PanelSettings 和主题；不改共享场景/Prefab YAML。原 OnGUI 保留为资源缺失或 UI 禁用时的回退，F8 联调面板仍保留。
- 候选按实际数量显示（含1/2张），显示名称、说明、稀有度和选择成本；赐福列表、持有神明、HP/San、主动状态、房间选择及胜负重开接入当前 Campaign。
- BlessingUiBinding 负责立即读取已有入口奖励、RunStarted 换服务、解除旧订阅、拒绝旧运行/旧候选的按钮。确认走原服务，不额外扣 San。
- 暂停/设置与赐福/导航暂停叠加；关闭设置不会提前恢复底层奖励。统一 UI 操作的同帧保护，阻挡鼠标穿透 HUD 攻击以及确认后同帧的攻击/冲刺/技能输入。
- HP/San 通过现有状态事件更新。San 五档使用绝对值，追加静态色偏/边缘压力和状态条分色；关闭画面扰动即移除覆盖层，无周期闪烁、Bloom 或 San 镜头位移。
- 设置持久化总音量、音效音量、独立震动开关、减少战斗动态反馈和 San 视觉强度。沿用原 ReducedMotion 偏好；不写局内状态或永久成长。
- 程序合成确认/取消短音效和两拍心跳，现有战斗音效接入音效音量。心跳在暂停、死亡、胜利时停止，组件关闭时释放播放；不包含正式 BGM 或完整敌人/Boss 音频制作。
- `Whisper > QA > Audit Selected Sprite Assets` 只检查用户明确选中的贴图：导入、PPU、采样、压缩、Mip、Wrap、Max Size、CA-01 Pivot。报告写入 `docs/evidence/current/role6-asset-audit.json`，不会修改旧 Importer。

## 新增测试

新增20个 EditMode 用例（含参数化边界）和20个 PlayMode 用例：

- UI绑定：晚绑定、重复绑定、换服务、旧按钮、取消/确认、Dispose/重新启用。
- 卡池：已持有卡排除、短候选池、神明耗尽、全18卡耗尽、缓存剔除已获得卡。
- UI资产/真实场景：UXML绑定、穿透层、入口显示、Submit重复确认、两次重开、禁用/恢复、设置叠加暂停、耗尽后开门、同帧输入。
- 战斗：测试涉及全部18条现有赐福；验证主动成本/每房上限与回访、清雾标记、护盾、免死、San比例增幅、吸血、五杀回复、冲刺暴击、灼烧刷新/停止、低血增幅、火焰溅射、背击、闪避减伤、固定种子暴击、脱战潜行、连续命中强化。尚不能以这些源码代替实际运行通过或完整构筑平衡验收。
- San/设置：五档边界、关闭/低强度、音量钳位和本地偏好恢复。

## 已执行与未执行验证

原始汇总见 [本机验证记录](../evidence/current/role6-local-validation.json)。

1. `tools/check_role6_changes.py`：15个新增Unity资源及meta、GUID和26个UXML查询绑定检查通过；不依赖Git。
2. `tools/Test-Role6Domain.ps1`：直接编译生产逻辑和相关NUnit测试，30项通过、0失败。其中19项是新增逻辑用例，11项是原有服务用例。使用轻量Unity生命周期/偏好替身和合成18卡配置，只能证明独立逻辑；不验证实际Resources配置、Unity导入、PlayerPrefs磁盘、渲染或场景。
3. Roslyn兼容性编译：Runtime及新增测试/编辑器检查器通过。本机仅有Unity2022.3程序集；检查副本中将既有Unity6的linearVelocity/GetEntityId/FindAnyObjectByType换为旧版等价名称，并使用InputSystem/TestTools接口替身。项目源文件没有降级。这个检查不是Unity6000.6.2f1的完整编译证明。
4. **尚未执行** Unity6000.6.2f1 Test Runner、实际UXML/USS导入与Game View视觉验收、真实键鼠/手柄全流程、Windows构建、性能/干净机验收。本机工作副本还是上次读取仓库时建立的稀疏副本，不能直接当完整Unity工程打开。

## 你自行 Git 时的步骤

### 先准备完整工程

推荐将 [改动清单](role6-change-manifest.json) 中的文件按相同相对路径复制到你自己完整、基于上述main提交的工作副本。不要复制外层PDF/旧企划包、`.git`、临时验证目录或其他无关资料；`.meta`必须一同复制。若你的main已前进，先检查 `DrownedPortCampaign` 等5个已有文件的差异，合并本次修改，不直接覆盖别人的改动。

如果继续使用此 `repo-review` 副本，由你自行联网执行 `git sparse-checkout disable` 补齐检出；若工程使用LFS，再按仓库配置拉取对应资源。该步骤完成前不启动Unity，不运行完整目录校验。此次没有替你执行这些Git操作。

### 目标版本验证

使用Unity6000.6.2f1，等待导入/编译，打开 `Assets/_Project/Scenes/DrownedPortL01_25D/Playable.unity`。

- Test Runner依次运行整个EditMode和PlayMode项目组，导出新的XML/日志到 `docs/evidence/current/`；不沿用旧83/23数量，不把0项发现当通过。
- 试玩入口奖励：鼠标/数字键选择、Esc取消、靠近祭印E重开、两次死亡重开、导航返回和39/40边界。
- 检查设置关闭时仍保留底层奖励暂停；面板内无攻击/主动误触；鼠标按住设置按钮时不击穿到世界。
- 在1080p、16:10、4:3及窄窗口检查中文、按钮、滚动、底部提示、安全区和裁切。检查“San画面关闭”和震动关闭实际生效。
- 在原生尺度验收明确选中的新资源；不要通过批量更改旧PPU制造通过结果。

若任何目标版本检查失败，先修复再提交，不把本次本机检查记录改写成Unity通过记录。

### 本地逻辑检查（可选复现）

```powershell
# 在完整工程根目录；使用你可用的Python解释器
& '<python.exe绝对路径>' tools/check_role6_changes.py

# 参数分别指向Roslyn csc.exe及NUnit框架DLL；结果是独立逻辑验证
./tools/Test-Role6Domain.ps1 -CompilerPath '<csc.exe绝对路径>' -NUnitPath '<nunit.framework.dll绝对路径>'
```

### 创建分支、选择性暂存与提交

在完整工程根目录执行；若已在自己的功能分支，可跳过创建分支。

```powershell
git switch -c feature/role6-ui-qa
git status --short
$role6Files = (Get-Content docs/development/role6-change-manifest.json -Raw | ConvertFrom-Json).files
git add -- $role6Files
git diff --cached --stat
git diff --cached --check
& '<python.exe绝对路径>' tools/check_project_layout.py --tracked-only
git diff --cached
git commit -m "feat: add campaign UI and role 6 regression coverage"
git push -u origin feature/role6-ui-qa
```

新跑出的真实Unity结果可另行选取后暂存。确认暂存列表没有Library、Temp、Logs、UserSettings、外层企划资料及本地兼容性编译产物。按仓库规则请一名非作者评审；涉及核心流程的5个既有文件请对应程序负责人一并核对。

## 仍需其他模块/资源的内容

义肢装配与成长、永久存档、正式三阶段Boss、完整候选策略、独立雾层/隐藏敌人正式内容、其余房间/敌人的正式美术、正式BGM及目标机构建性能不在本次完成声明内。资产检查器不证明材质、剪影、环境叙事与视差达到ENV正式标准。San覆盖层也不替代幻影敌人等玩法内容。
