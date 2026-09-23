# 4122 Group Project

Unity 2D prototype for the 4122 group project, developed with Unity `6000.6.2f1`.

## Current Build

The repository currently contains the Week 1 playable prototype:

- Scene: `Assets/_Project/Scenes/Week1Prototype.unity`
- Game type: pseudo-3D angled-view single-room combat prototype on a 2D physics plane
- Rebuild menu: `Whisper > Build Week 1 Prototype`
- Detailed handoff: [docs/week1-prototype.md](docs/week1-prototype.md)

## Run The Prototype

1. Open the project with Unity `6000.6.2f1`.
2. Open `Assets/_Project/Scenes/Week1Prototype.unity`.
3. Press Play.

Controls:

- Move: `WASD` or arrow keys
- Attack: `J` or left mouse button
- Restart after victory or defeat: `R`

## Week 1 Scope

- 2D player movement with normalized diagonal input and character-foot Y sorting
- Short-range attack with cooldown and enemy layer filtering
- Health, damage, death and defeat handling
- Pursuing enemy with interval-limited contact damage
- Angled room boundary, split foreground/collision props, occlusion fade and camera follow
- Health HUD, objective text and victory/defeat states
- Idempotent editor scene builder

Deferred to later weeks: San, Blessing data and selection, random maps, limb systems, Boss gate and final art assets.

## Verification

- Unity compilation: no errors or warnings
- EditMode tests: `23/23` passed
- MCP Play Mode smoke test: movement, room boundaries, combat, victory, defeat and contact damage verified
- Original `Assets/Scenes/SampleScene.unity` remains unchanged

## Project Structure

```text
Assets/_Project/Runtime/     Runtime gameplay scripts
Assets/_Project/Editor/      Week 1 and pseudo-3D technical scene builders
Assets/_Project/Tests/       EditMode tests
Assets/_Project/Scenes/      Playable prototype scene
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
