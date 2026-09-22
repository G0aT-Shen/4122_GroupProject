# Week 1 Unity Prototype Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Build and verify a playable one-room Unity prototype in which the player moves, attacks and defeats a pursuing enemy that can damage the player.

**Architecture:** File-backed runtime scripts contain deterministic gameplay behavior; EditMode tests cover health, cooldown and movement rules. An idempotent editor builder creates `Week1Prototype.unity`, while KitWright MCP drives compilation, tests, scene construction, Play Mode and screenshot verification in the running Unity editor.

**Tech Stack:** Unity 6000.6.2f1, URP 2D 17.6, Unity Input System 1.20, Unity Test Framework 1.8, C#, KitWright MCP for Unity.

**Spec:** `docs/superpowers/specs/2026-09-22-week1-prototype-design.md`

## Global Constraints

- Work in `E:\4122Game\4122_GroupProject`; the running Unity editor and MCP server target this checkout.
- Preserve the user's modified `.gitignore` and untracked `4122_GroupProject.slnx`.
- Leave `Assets/Scenes/SampleScene.unity` unchanged.
- Use Unity 6000.6.2f1; do not migrate the project.
- Use the existing URP 2D and Input System packages.
- Keep Week 1 limited to movement, attack, health, one enemy, one room, camera, HUD and restart.
- Use test-first development for runtime behavior.
- Use KitWright MCP for Unity compilation, scene authoring, tests, Play Mode inspection and screenshot verification.

## File Map

- `Assets/_Project/Runtime/Whisper.Runtime.asmdef`: runtime assembly and Input System reference.
- `Assets/_Project/Runtime/Core/Health.cs`: reusable health, healing, damage and death events.
- `Assets/_Project/Runtime/Core/AttackCooldown.cs`: deterministic attack timing rule.
- `Assets/_Project/Runtime/Player/MovementMath.cs`: normalized movement helper.
- `Assets/_Project/Runtime/Player/PlayerController.cs`: Rigidbody2D top-down movement and facing.
- `Assets/_Project/Runtime/Player/PlayerAttack.cs`: short-range enemy hit query and cooldown.
- `Assets/_Project/Runtime/Enemy/EnemyChaser.cs`: simple pursuit movement.
- `Assets/_Project/Runtime/Enemy/ContactDamage.cs`: interval-limited collision damage.
- `Assets/_Project/Runtime/Presentation/PrototypeVisual.cs`: runtime square sprite and color setup.
- `Assets/_Project/Runtime/Presentation/CameraFollow2D.cs`: camera tracking.
- `Assets/_Project/Runtime/Presentation/PrototypeHud.cs`: health, controls, objective and end-state OnGUI.
- `Assets/_Project/Runtime/Prototype/PrototypeSession.cs`: victory, defeat and restart flow.
- `Assets/_Project/Editor/Whisper.Editor.asmdef`: editor-only assembly.
- `Assets/_Project/Editor/Week1PrototypeBuilder.cs`: idempotent scene construction.
- `Assets/_Project/Tests/EditMode/Whisper.EditModeTests.asmdef`: EditMode test assembly.
- `Assets/_Project/Tests/EditMode/HealthTests.cs`: health behavior tests.
- `Assets/_Project/Tests/EditMode/AttackCooldownTests.cs`: cooldown behavior tests.
- `Assets/_Project/Tests/EditMode/MovementMathTests.cs`: movement normalization tests.
- `Assets/_Project/Scenes/Week1Prototype.unity`: generated playable prototype scene.
- `docs/week1-prototype.md`: scope, controls, run instructions and Week 2 handoff.

---

### Task 1: Assembly And Health Contract

**Files:**
- Create: `Assets/_Project/Runtime/Whisper.Runtime.asmdef`
- Create: `Assets/_Project/Tests/EditMode/Whisper.EditModeTests.asmdef`
- Create: `Assets/_Project/Tests/EditMode/HealthTests.cs`
- Create: `Assets/_Project/Runtime/Core/Health.cs`

**Interfaces:**
- Produces: `Whisper.Core.Health` with `Max`, `Current`, `IsDead`, `Damaged`, `Changed`, `Died`, `ApplyDamage(int)` and `Heal(int)`.
- Consumes: Unity `MonoBehaviour`; no game-specific dependency.

- [ ] **Step 1: Create assembly definitions and write the failing health tests**

`Whisper.Runtime.asmdef` references `Unity.InputSystem` and sets `rootNamespace` to `Whisper`.

`HealthTests.cs` must contain these behaviors:

```csharp
[Test]
public void StartsAtMaximum()
{
    var health = CreateHealth(10);
    Assert.That(health.Current, Is.EqualTo(10));
}

[Test]
public void DamageClampsAtZeroAndDeathFiresOnce()
{
    var health = CreateHealth(10);
    var deaths = 0;
    health.Died += () => deaths++;
    health.ApplyDamage(25);
    health.ApplyDamage(1);
    Assert.That(health.Current, Is.Zero);
    Assert.That(health.IsDead, Is.True);
    Assert.That(deaths, Is.EqualTo(1));
}

[Test]
public void HealingClampsAtMaximumAndDeadTargetsIgnoreHealing()
{
    var health = CreateHealth(10);
    health.ApplyDamage(4);
    health.Heal(99);
    Assert.That(health.Current, Is.EqualTo(10));
    health.ApplyDamage(10);
    health.Heal(5);
    Assert.That(health.Current, Is.Zero);
}
```

- [ ] **Step 2: Request compilation through MCP and verify RED**

Call KitWright `request_recompile`, then `wait_for_compilation`. Expected: compilation fails because `Whisper.Core.Health` does not exist. Confirm that the failure names the missing production type rather than an assembly configuration error.

- [ ] **Step 3: Implement the minimal Health component**

Implement an integer health component with serialized `maxHealth`, `Awake` initialization, non-negative damage, healing only while alive and single-fire death semantics:

```csharp
public void ApplyDamage(int amount)
{
    if (IsDead || amount <= 0) return;
    Current = Mathf.Max(0, Current - amount);
    Damaged?.Invoke(amount);
    Changed?.Invoke(Current, Max);
    if (Current == 0)
    {
        IsDead = true;
        Died?.Invoke();
    }
}
```

Expose an editor/test initialization method `Initialize(int maximum)` that clamps the maximum to at least one and resets current health.

- [ ] **Step 4: Compile and run HealthTests through MCP**

Expected: compilation succeeds and all three `HealthTests` pass with zero failures.

- [ ] **Step 5: Commit the health contract**

```powershell
git add -- Assets/_Project/Runtime Assets/_Project/Tests/EditMode
git commit -m "feat: add tested health foundation"
```

### Task 2: Movement Rule And Player Controller

**Files:**
- Create: `Assets/_Project/Tests/EditMode/MovementMathTests.cs`
- Create: `Assets/_Project/Runtime/Player/MovementMath.cs`
- Create: `Assets/_Project/Runtime/Player/PlayerController.cs`

**Interfaces:**
- Consumes: `Whisper.Core.Health`; Unity Input System `Keyboard`.
- Produces: `MovementMath.Normalize(Vector2)`, `PlayerController.Facing`, Rigidbody2D movement.

- [ ] **Step 1: Write the failing movement tests**

```csharp
[TestCase(1f, 0f, 1f)]
[TestCase(1f, 1f, 1f)]
[TestCase(0.25f, 0.25f, 0.3535534f)]
public void NormalizeCapsOnlyInputsAboveUnitLength(float x, float y, float expectedMagnitude)
{
    var result = MovementMath.Normalize(new Vector2(x, y));
    Assert.That(result.magnitude, Is.EqualTo(expectedMagnitude).Within(0.0001f));
}
```

- [ ] **Step 2: Compile through MCP and verify RED**

Expected: test compilation fails because `MovementMath` does not exist.

- [ ] **Step 3: Implement MovementMath and PlayerController**

`MovementMath.Normalize` returns `Vector2.ClampMagnitude(input, 1f)`.

`PlayerController` must:

- Require `Rigidbody2D` and `Health`.
- Read WASD and arrow keys from `Keyboard.current` in `Update`.
- Store the latest non-zero normalized vector in `Facing`.
- Apply `body.linearVelocity = input * moveSpeed` in `FixedUpdate`.
- Set velocity to zero when health is dead or controls are disabled.
- Expose `SetControlsEnabled(bool)` for session shutdown.

- [ ] **Step 4: Run EditMode tests and compile**

Expected: movement and health tests pass; Unity Console has no compilation errors.

- [ ] **Step 5: Commit player movement**

```powershell
git add -- Assets/_Project/Runtime/Player Assets/_Project/Tests/EditMode/MovementMathTests.cs
git commit -m "feat: add top-down player movement"
```

### Task 3: Attack Timing And Player Attack

**Files:**
- Create: `Assets/_Project/Tests/EditMode/AttackCooldownTests.cs`
- Create: `Assets/_Project/Runtime/Core/AttackCooldown.cs`
- Create: `Assets/_Project/Runtime/Player/PlayerAttack.cs`

**Interfaces:**
- Consumes: `PlayerController.Facing`, enemy `Health` components and Unity Input System.
- Produces: `AttackCooldown.TryConsume(float now)`, player overlap attack and `LastAttackCenter` for verification.

- [ ] **Step 1: Write the failing cooldown tests**

```csharp
[Test]
public void FirstAttackSucceedsEarlyRepeatFailsAndLaterAttackSucceeds()
{
    var cooldown = new AttackCooldown(0.4f);
    Assert.That(cooldown.TryConsume(1f), Is.True);
    Assert.That(cooldown.TryConsume(1.2f), Is.False);
    Assert.That(cooldown.TryConsume(1.4f), Is.True);
}
```

- [ ] **Step 2: Compile through MCP and verify RED**

Expected: test compilation fails because `AttackCooldown` does not exist.

- [ ] **Step 3: Implement AttackCooldown and PlayerAttack**

`AttackCooldown` stores `duration` and `nextReadyTime`; its constructor clamps duration to zero or greater. `TryConsume` returns false before `nextReadyTime`, otherwise advances it by duration and returns true.

`PlayerAttack` must:

- Read left mouse and `J` button-down events.
- Ignore input when the player is dead or controls are disabled.
- Compute attack center as player position plus `Facing * attackDistance`.
- Use `Physics2D.OverlapCircleAll` with an enemy layer mask.
- Deduplicate `Health` targets in the same attack.
- Apply serialized integer damage once per target.
- Draw a short-lived gold circle using `OnDrawGizmosSelected` and expose `LastAttackCenter`.

- [ ] **Step 4: Run all EditMode tests**

Expected: health, movement and cooldown tests pass with zero failures.

- [ ] **Step 5: Commit attack behavior**

```powershell
git add -- Assets/_Project/Runtime/Core/AttackCooldown.cs Assets/_Project/Runtime/Player/PlayerAttack.cs Assets/_Project/Tests/EditMode/AttackCooldownTests.cs
git commit -m "feat: add tested player attack timing"
```

### Task 4: Enemy, Presentation And Session Flow

**Files:**
- Create: `Assets/_Project/Runtime/Enemy/EnemyChaser.cs`
- Create: `Assets/_Project/Runtime/Enemy/ContactDamage.cs`
- Create: `Assets/_Project/Runtime/Presentation/PrototypeVisual.cs`
- Create: `Assets/_Project/Runtime/Presentation/CameraFollow2D.cs`
- Create: `Assets/_Project/Runtime/Presentation/PrototypeHud.cs`
- Create: `Assets/_Project/Runtime/Prototype/PrototypeSession.cs`

**Interfaces:**
- Consumes: player/enemy `Health`, player `PlayerController` and `PlayerAttack`.
- Produces: pursuit, contact damage, runtime visuals, camera follow, HUD and restart.

- [ ] **Step 1: Write contract-focused component tests**

Extend `HealthTests` with event assertions:

```csharp
[Test]
public void DamagePublishesCurrentAndMaximumHealth()
{
    var health = CreateHealth(12);
    var current = -1;
    var maximum = -1;
    health.Changed += (value, max) => { current = value; maximum = max; };
    health.ApplyDamage(3);
    Assert.That(current, Is.EqualTo(9));
    Assert.That(maximum, Is.EqualTo(12));
}
```

- [ ] **Step 2: Run the test and verify RED**

Expected: the test fails until `Changed` publishes the post-damage values exactly once.

- [ ] **Step 3: Implement enemy and session components**

- `EnemyChaser` uses `Rigidbody2D.linearVelocity` toward the player while both health components are alive and outside stopping distance.
- `ContactDamage` calls player `Health.ApplyDamage(damage)` no more often than `damageInterval` while collision persists.
- `PrototypeVisual` creates one shared 1x1 white sprite at runtime and applies serialized color/sorting order.
- `CameraFollow2D` tracks a serialized target in `LateUpdate` while preserving camera Z.
- `PrototypeSession` subscribes to player/enemy death, exposes `State` as `Playing`, `Victory` or `Defeat`, disables controls after completion and reloads the active scene when `R` is pressed.
- `PrototypeHud` draws a compact top-left health bar, controls, objective and centered victory/defeat message through `OnGUI`.

- [ ] **Step 4: Compile and run all EditMode tests through MCP**

Expected: zero failures and no compilation errors.

- [ ] **Step 5: Commit enemy and session flow**

```powershell
git add -- Assets/_Project/Runtime/Enemy Assets/_Project/Runtime/Presentation Assets/_Project/Runtime/Prototype Assets/_Project/Tests/EditMode/HealthTests.cs
git commit -m "feat: add enemy and prototype session flow"
```

### Task 5: Idempotent Scene Builder

**Files:**
- Create: `Assets/_Project/Editor/Whisper.Editor.asmdef`
- Create: `Assets/_Project/Editor/Week1PrototypeBuilder.cs`
- Create: `Assets/_Project/Scenes/Week1Prototype.unity`

**Interfaces:**
- Consumes: all runtime components from Tasks 1-4.
- Produces: menu item `Whisper/Build Week 1 Prototype` and static `Week1PrototypeBuilder.Build()`.

- [ ] **Step 1: Create the editor assembly and builder skeleton**

Reference `Whisper.Runtime`, `Unity.InputSystem` and `Unity.RenderPipelines.Universal.Runtime`; include platform `Editor` only. The builder must create a new empty scene, build all required objects and save to `Assets/_Project/Scenes/Week1Prototype.unity`.

- [ ] **Step 2: Request MCP compilation and verify the empty builder compiles**

Expected: `wait_for_compilation` reports success before scene mutation begins.

- [ ] **Step 3: Implement complete scene construction**

`Build()` must create:

- Floor at `(0,0)` scaled `(18,10)` colored `#1C2637`.
- Four visible walls with `BoxCollider2D`, inset to keep the player inside the room.
- Player at `(-4,0)` with blue-grey visual, warm-gold facing marker, `Rigidbody2D`, `CircleCollider2D`, `Health(10)`, `PlayerController` and `PlayerAttack`.
- Enemy at `(4,0)` on an `Enemy` layer with magenta visual, `Rigidbody2D`, `CircleCollider2D`, `Health(6)`, `EnemyChaser` and `ContactDamage`.
- Orthographic camera at `(0,0,-10)` with size `6`, dark indigo background and `CameraFollow2D` targeting the player.
- Global Light 2D with low-intensity blue-grey ambience.
- Session object with `PrototypeSession` and `PrototypeHud`, wired to player and enemy.
- Build Settings entry for the generated scene if absent.

Use `SerializedObject` for private serialized field wiring. Rebuilding must overwrite the scene instead of creating duplicates.

- [ ] **Step 4: Invoke the builder through MCP**

Use KitWright `execute_code` to call:

```csharp
Whisper.Editor.Week1PrototypeBuilder.Build();
return UnityEditor.SceneManagement.EditorSceneManager.GetActiveScene().path;
```

Expected return value: `Assets/_Project/Scenes/Week1Prototype.unity`.

- [ ] **Step 5: Inspect scene structure through MCP and commit**

Verify one player, one enemy, four walls, one camera and one session object. Then commit:

```powershell
git add -- Assets/_Project/Editor Assets/_Project/Scenes
git commit -m "feat: build week one prototype scene"
```

### Task 6: MCP Playthrough And Visual Verification

**Files:**
- Modify only if defects are found: files created in Tasks 1-5.

**Interfaces:**
- Consumes: generated scene and KitWright MCP runtime tools.
- Produces: verified gameplay behavior and a nonblank Game view screenshot.

- [ ] **Step 1: Run the complete EditMode suite through MCP**

Expected: all tests pass, zero failures, no compilation errors.

- [ ] **Step 2: Enter Play Mode and inspect runtime objects**

Open `Week1Prototype`, start Play Mode, confirm player/enemy Rigidbody2D components are active and `PrototypeSession.State` is `Playing`.

- [ ] **Step 3: Verify movement and collision**

Simulate right movement for a short interval. Confirm player X increases and remains inside the right wall. Confirm diagonal input never exceeds configured movement speed.

- [ ] **Step 4: Verify combat and outcomes**

Move into attack range, simulate `J` or left-click enough times to defeat the enemy, and confirm session state becomes `Victory`. Restart, allow enemy contact damage, and confirm player health decreases at intervals rather than every frame.

- [ ] **Step 5: Capture and inspect the Game view**

Capture a screenshot through MCP at a desktop viewport. Require visible room boundaries, HUD, player and enemy with no overlap that obscures the playfield. Confirm the image is nonblank and uses dark indigo/blue-grey with gold and magenta signals.

- [ ] **Step 6: Inspect Console and exit Play Mode**

Require no new error or exception entries. Stop Play Mode cleanly.

### Task 7: Documentation And Final Verification

**Files:**
- Create: `docs/week1-prototype.md`
- Modify: `ProjectSettings/EditorBuildSettings.asset` only through the scene builder if required.

**Interfaces:**
- Consumes: verified controls, scene path and known limitations.
- Produces: team-facing run instructions and Week 2 handoff.

- [ ] **Step 1: Write the Week 1 handoff document**

Document:

- Unity version `6000.6.2f1`.
- Scene path `Assets/_Project/Scenes/Week1Prototype.unity`.
- Controls: WASD/arrows, left mouse/J, R.
- Implemented scope and acceptance results.
- Deferred Week 2 systems: San, blessing data/selection and Boss gate.
- Any verified non-blocking limitations.

- [ ] **Step 2: Run final verification through MCP**

Repeat compilation, complete EditMode tests, one Play Mode smoke pass, screenshot capture and Console inspection from a clean editor state.

- [ ] **Step 3: Review the Git diff**

Confirm no `Library`, `Temp`, logs, user settings, `.gitignore` change or untracked solution file is staged. Confirm `SampleScene.unity` is unchanged.

- [ ] **Step 4: Commit documentation**

```powershell
git add -- docs/week1-prototype.md
git commit -m "docs: add week one prototype guide"
```

- [ ] **Step 5: Report evidence**

Report test count, compilation status, scene path, screenshot result, Console error count, commits created and any residual risk. Do not claim completion without fresh MCP evidence from Step 2.
