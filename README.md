# 4122 Group Project

Unity 2D prototype for the 4122 group project, developed with Unity `6000.6.2f1`.

## Current Build

The repository currently contains the Week 1 playable prototype:

- Scene: `Assets/_Project/Scenes/Week1Prototype.unity`
- Game type: pseudo-3D angled-view single-room combat prototype on a 2D physics plane
- Rebuild menu: `Whisper > Build Week 1 Prototype`
- Detailed handoff: [docs/week1-prototype.md](docs/week1-prototype.md)

## Run The Prototype

For a new checkout, install Unity `6000.6.2f1` with Unity Hub and open the repository root as the Unity project. Wait for Unity Package Manager to resolve packages and for script compilation to finish. The CSharp Console `2.4.1` package is included at `Vendor/com.zh1zh1.csharpconsole`; no neighboring repository is required. Package Manager needs internet access to download packages from the Unity registry.

1. Open the project with Unity `6000.6.2f1`.
2. Open `Assets/_Project/Scenes/Week1Prototype.unity`.
3. Press Play.

### 中文：新电脑首次运行

1. 从 GitHub 克隆本仓库，并通过 Unity Hub 安装 Unity `6000.6.2f1`。
2. 在 Unity Hub 中打开仓库根目录作为 Unity 工程；首次打开时保持联网，让 Unity Package Manager 下载注册表依赖，并等待脚本编译完成。
3. CSharp Console `2.4.1` 已包含在 `Vendor/com.zh1zh1.csharpconsole` 中，无需另行克隆相邻目录。
4. 打开场景 `Assets/_Project/Scenes/Week1Prototype.unity`，点击 Play 运行。

Controls:

- Move: `WASD` or arrow keys
- Attack: `J` or left mouse button
- Restart after victory or defeat: `R`

## Implemented Prototype Scope

- 2D player movement with normalized diagonal input and character-foot Y sorting
- Short-range attack with cooldown and enemy layer filtering
- Health, damage, death and defeat handling
- Pursuing enemy with interval-limited contact damage
- Angled room boundary, split foreground/collision props, occlusion fade and camera follow
- UI Toolkit health/San HUD, objective text and victory/defeat states
- Idempotent editor scene builder

San data and the `San >= 40` admission rule are available. Gameplay sources that change San, the Boss room entrance, Blessing selection, random maps, limb systems and final art remain for later work.

## Verification

- Unity compilation: no errors or warnings
- EditMode tests: `30/30` passed
- MCP Play Mode smoke test: movement, room boundaries, combat, victory, defeat and contact damage verified
- Editor Play Mode: San/health HUD updates and both end-state overlays verified
- Original `Assets/Scenes/SampleScene.unity` remains unchanged

## Project Structure

```text
Assets/_Project/Runtime/     Runtime gameplay scripts
Assets/_Project/Editor/      Week 1 and pseudo-3D technical scene builders
Assets/_Project/Tests/       EditMode tests
Assets/_Project/Scenes/      Playable prototype scene
Assets/_Project/UI/          Shared theme, panel settings and HUD UXML/USS
docs/                        Team handoff and planning documents
```

## Project Decisions And Workflow

- [Core flow](docs/core-flow.md)
- [Six-week scope freeze](docs/scope-freeze.md)
- [Architecture decision records](docs/decisions/README.md)
- [Contribution and Git workflow](CONTRIBUTING.md)
- [Week 1 acceptance evidence](docs/evidence/week1/verification.md)
- [Week 1 progress report](docs/reports/week1.md)
- [Week 2 input migration evidence](docs/evidence/week2/input-actions-verification.md)
- [Week 2 San and UI Toolkit HUD evidence](docs/evidence/week2/san-ui-verification.md)
