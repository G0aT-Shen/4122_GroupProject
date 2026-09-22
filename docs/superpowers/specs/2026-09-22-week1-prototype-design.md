# Week 1 Unity Prototype Design

## Goal

Deliver the first-week playable foundation for *Whisper of the Drowned Port* in the existing Unity 6000.6.2f1 project. The prototype must let a player enter one room, move, attack and defeat a basic enemy while the enemy can pursue and damage the player.

## Scope

### Included

- Unity project structure under `Assets/_Project`
- A new `Week1Prototype` scene that leaves `SampleScene` unchanged
- Top-down player movement
- One short-range player attack
- Reusable health and damage rules
- One pursuing contact-damage enemy
- A bounded white-box room
- Orthographic camera follow
- Minimal health/status HUD and restart flow
- EditMode tests for deterministic gameplay rules
- Unity compilation, test, Play Mode and screenshot verification through KitWright MCP
- Week 1 scope and control documentation

### Excluded

- San system and Boss perception gate
- Blessings and three-choice rewards
- Prosthetic limb system
- Procedural room graph generation
- Boss encounter
- Final character, environment, UI or audio assets
- Meta progression and persistent save data

## Project Constraints

- Use the existing Unity 6000.6.2f1 project rather than migrating to Unity 2022.3 LTS.
- Keep URP 2D and the Unity Input System already installed by the project.
- Work directly in `E:\4122Game\4122_GroupProject` because the running Unity editor and KitWright MCP server target this checkout.
- Preserve the user's existing `.gitignore` modification and untracked solution file.
- Use placeholder visuals that follow the proposal's dark indigo, blue-grey, bone-white and danger-magenta palette.
- Keep gameplay code independent from placeholder rendering wherever practical.

## Approach

Use file-backed C# scripts for maintainability and version control, then use KitWright MCP for live Unity editor orchestration. MCP will trigger asset refresh and compilation, create and save the scene, run tests, enter Play Mode, simulate input where supported, inspect Console output and capture the final Game view.

This avoids fragile hand-authored Unity scene YAML while keeping all production behavior in normal source files. Scene assembly is repeatable through an editor-only builder invoked by MCP.

## Runtime Architecture

### Core Rules

`Health` owns current/max health, damage application, death state and health-change events. It does not know whether its owner is the player or an enemy.

`PlayerAttack` resolves short-range hits against enemy `Health` components. `ContactDamage` applies interval-limited damage to the player's `Health`; both paths share the same health contract.

### Player

`PlayerController` reads the existing Input System through keyboard/mouse fallbacks suitable for the prototype. It moves a `Rigidbody2D` in `FixedUpdate`, normalizes diagonal input and preserves the last non-zero facing direction.

`PlayerAttack` performs a short-lived overlap query in front of the player. It enforces attack cooldown, filters targets by layer and applies one damage event per target per attack.

### Enemy

`EnemyChaser` receives a serialized player reference from the scene builder, moves toward the player until contact range and respects a configurable movement speed.

`ContactDamage` damages the player at a fixed interval while overlapping, preventing frame-rate-dependent damage.

### Presentation

`CameraFollow2D` follows the player without affecting gameplay state.

`PrototypeHud` displays player health, controls and win/defeat state through a compact `OnGUI` overlay. `PrototypeSession` supports restarting the prototype scene after victory or defeat.

## Scene Design

The new scene contains:

- A dark blue-grey rectangular floor
- Four collision walls defining a single combat room
- A bone-white player placeholder with a warm-gold facing marker
- A magenta enemy placeholder
- One orthographic camera and one Global Light 2D
- A compact HUD containing health, objective and control text
- A `PrototypeSession` object that detects victory/defeat and manages restart

The room uses generated Unity primitive sprites or editor-created texture assets. No external or final art asset is required for Week 1.

## Input

- Move: `WASD` or arrow keys
- Attack: left mouse button or `J`
- Restart after victory/defeat: `R`

Input handling must remain replaceable by a project-wide Input Actions setup in later weeks.

## Data Flow

1. Input produces a normalized movement vector and facing direction.
2. `PlayerController` moves the player through `Rigidbody2D`.
3. Attack input asks `PlayerAttack` to resolve targets in front of the player.
4. `PlayerAttack` applies damage through the target's `Health` component.
5. `EnemyChaser` moves toward the tagged player.
6. Enemy overlap applies interval-limited damage through the player's `Health` component.
7. Health changes update the HUD.
8. Enemy death produces victory; player death produces defeat; either state allows restart.

## Failure Handling

- Missing required component references fail fast with clear Unity Console errors in development.
- Scene builder operations are idempotent: rebuilding replaces the generated prototype scene rather than duplicating objects.
- Player and enemy movement stop after victory or defeat.
- Attack and contact damage ignore dead targets.
- Runtime logic avoids editor-only APIs.

## Testing

EditMode tests cover deterministic behavior that does not require frame timing:

- Health starts at maximum.
- Damage clamps at zero and emits death once.
- Healing clamps at maximum.
- Dead targets ignore further damage.
- Attack cooldown accepts the first attack, rejects an early repeat and accepts an attack after the cooldown.
- Movement input normalization prevents faster diagonal movement.

MCP verification covers Unity-specific integration:

- Request script recompilation and wait until compilation completes.
- Run EditMode tests and require zero failures.
- Open `Week1Prototype` and enter Play Mode.
- Verify the player and enemy exist and the scene has no Console errors.
- Simulate movement and attack input where the MCP profile supports it.
- Capture a Game view screenshot showing the room, HUD, player and enemy.
- Exit Play Mode cleanly.

## Acceptance Criteria

- The project compiles with no C# errors.
- All new EditMode tests pass.
- `Week1Prototype` opens and runs independently of `SampleScene`.
- The player can move in four directions and cannot leave the room.
- The player can attack and defeat the enemy.
- The enemy pursues and can damage the player.
- Health is visible and victory/defeat can be followed by restart.
- The Game view is nonblank and visibly matches the proposal's restrained dark port palette.
- Unity Console contains no new errors after the verified playthrough.
