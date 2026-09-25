# Week 1 Acceptance Follow-up Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Close the verified Week 1 acceptance gaps without expanding the playable prototype beyond its approved scope.

**Architecture:** Preserve the existing runtime architecture and add only one pure session-state rule so the first terminal outcome is authoritative. Treat the six-week planning summary and the prior Unity 6.6 confirmation as the decision source for governance documents, then archive reproducible Week 1 evidence in the repository.

**Tech Stack:** Unity 6000.6.2f1, C#, NUnit/EditMode tests, Git, Markdown.

**Spec:** `E:\workbuddy\检查\outputs\第一周验收报告.md`

## Global Constraints

- Keep Unity at `6000.6.2f1`; do not migrate to Unity 2022.3 LTS.
- Preserve the original checkout's modified `.gitignore`, untracked `4122_GroupProject.slnx`, and untracked `ProjectSettings/SceneTemplateSettings.json`.
- Do not modify `Assets/Scenes/SampleScene.unity`.
- Do not implement Week 2 gameplay systems in this follow-up.
- Use test-first development for the terminal-state bug.
- Use the seven decisions already recorded in `E:\codex\4122小组项目\企划书六周规划总结.md`; do not invent a different game scope.
- Keep generated Unity `Library`, `Logs`, solution files, and import-time settings churn out of commits.

---

### Task 1: Protect Existing Health Event Contract

**Files:**
- Modify: `Assets/_Project/Tests/EditMode/HealthTests.cs`

**Interfaces:**
- Consumes: `Health.Changed`, `Health.Initialize(int)`, and `Health.ApplyDamage(int)`.
- Produces: a regression test requiring post-damage `(current, maximum)` values of `(9, 12)`.

- [x] **Step 1: Add the missing contract test**

Add `DamagePublishesCurrentAndMaximumHealth`, subscribe to `Changed` after initialization, apply 3 damage to a 12-health component, and assert literal values `9` and `12`.

- [x] **Step 2: Run the focused test**

Run Unity EditMode tests filtered to `Whisper.Tests.EditMode.HealthTests.DamagePublishesCurrentAndMaximumHealth` and require one pass.

- [x] **Step 3: Perform a mutation check**

Temporarily publish an incorrect maximum from `Health.ApplyDamage`, rerun the focused test and require a failure, then restore `Health.cs` and rerun to require a pass. Do not commit the mutation.

### Task 2: Make the First Terminal Outcome Authoritative

**Files:**
- Create: `Assets/_Project/Runtime/Prototype/PrototypeSessionRules.cs`
- Create: `Assets/_Project/Runtime/Prototype/PrototypeSessionRules.cs.meta`
- Create: `Assets/_Project/Tests/EditMode/PrototypeSessionRulesTests.cs`
- Create: `Assets/_Project/Tests/EditMode/PrototypeSessionRulesTests.cs.meta`
- Modify: `Assets/_Project/Runtime/Prototype/PrototypeSession.cs`

**Interfaces:**
- Produces: `PrototypeSessionRules.ResolveFinalState(PrototypeState current, PrototypeState requested)`.
- Consumes: `PrototypeState.Playing`, `PrototypeState.Victory`, and `PrototypeState.Defeat`.

- [x] **Step 1: Write the failing state-resolution test**

Assert that a `Playing` session accepts either terminal result and that an existing `Victory` or `Defeat` result remains unchanged when the opposite result is requested.

- [x] **Step 2: Verify RED**

Run the new test fixture and require a compile or assertion failure because `PrototypeSessionRules` does not yet exist.

- [x] **Step 3: Add the minimal pure rule**

Return `requested` only when `current == PrototypeState.Playing`; otherwise return `current`.

- [x] **Step 4: Integrate the rule into `Finish`**

Resolve the next state first, return without side effects when the state is already terminal, then perform the existing control shutdown exactly once.

- [x] **Step 5: Verify GREEN and commit runtime coverage**

Run all EditMode tests and require zero failures, then commit the tests and runtime changes with `fix: preserve first prototype outcome`.

### Task 3: Record Scope, Decisions, Core Flow, and Collaboration Rules

**Files:**
- Create: `docs/decisions/README.md`
- Create: `docs/decisions/ADR-0001-boss-san-gate.md`
- Create: `docs/decisions/ADR-0002-pixel-density.md`
- Create: `docs/decisions/ADR-0003-six-week-scope.md`
- Create: `docs/decisions/ADR-0004-extension-features.md`
- Create: `docs/decisions/ADR-0005-run-structure.md`
- Create: `docs/decisions/ADR-0006-enemy-roster.md`
- Create: `docs/decisions/ADR-0007-numeric-validation.md`
- Create: `docs/decisions/ADR-0008-unity-version.md`
- Create: `docs/core-flow.md`
- Create: `docs/scope-freeze.md`
- Create: `CONTRIBUTING.md`
- Modify: `docs/superpowers/specs/2026-09-22-week1-prototype-design.md`
- Modify: `README.md`

**Interfaces:**
- Produces: repository-tracked decision sources for Week 2 and later work.
- Consumes: the seven decisions in the six-week planning summary and the approved Unity 6.6 project baseline.

- [x] **Step 1: Add one ADR per frozen decision plus the Unity version ADR**

Record status, context, decision, consequences, and owner/review trigger. Use `San >= 40`, `PPU = 16`, 8-12 rooms, 4-6 jumps, 5 basic enemies plus 1 elite with a producer-approved 4+1 fallback, and Unity `6000.6.2f1`.

- [x] **Step 2: Add the core flow confirmation**

Document the target Demo flow from startup through room traversal, San/blessing decisions, Boss admission, encounter, settlement, and restart. Clearly mark the Week 1 implemented slice.

- [x] **Step 3: Add the scope freeze and change-control rules**

Freeze the six-week included and excluded scope, identify the producer as final approver, and require each scope change to record impact on schedule, owner, and acceptance criteria.

- [x] **Step 4: Add Git and Unity collaboration rules**

Define branch names, Conventional Commits, pull-request review, Unity-generated file exclusions, scene/prefab ownership, required tests, and evidence expectations.

- [x] **Step 5: Correct the three verified spec mismatches**

Replace the nonexistent `DamageDealer` claim with the real `PlayerAttack`/`ContactDamage` contracts, state that the Week 1 HUD uses `OnGUI`, and state that `EnemyChaser` receives a serialized player reference.

- [x] **Step 6: Link the governance documents from README and commit**

Commit the documentation set with `docs: freeze week one scope and decisions`.

### Task 4: Clean Repository Naming and Archive Evidence

**Files:**
- Delete: `My project.slnx`
- Create: `docs/evidence/week1/week1-prototype.png`
- Create: `docs/evidence/week1/editmode-results.xml`
- Create: `docs/evidence/week1/verification.md`
- Modify: `docs/week1-prototype.md`

**Interfaces:**
- Produces: clone-safe evidence and removes the tracked solution file with the template project name.
- Consumes: the existing verified screenshot and the final fresh Unity test result.

- [x] **Step 1: Remove only the tracked template-named solution file**

Delete `My project.slnx`; do not add local `.slnx` files to Git and do not modify `.gitignore`.

- [x] **Step 2: Copy and inspect the Week 1 screenshot**

Copy `Library/KitWrightMcp/Screenshots/week1-prototype.png` from the original checkout to `docs/evidence/week1/week1-prototype.png`, verify that it is nonblank, and record its dimensions and SHA-256 hash.

- [x] **Step 3: Run final Unity EditMode verification**

Run the complete EditMode suite in Unity 6000.6.2f1. Require zero failed tests and copy the resulting XML to `docs/evidence/week1/editmode-results.xml`.

- [x] **Step 4: Write the verification record and update the handoff**

Record the test count, Unity version, screenshot hash, scene path, known manual-input limitation, and the acceptance issues closed by this follow-up.

- [x] **Step 5: Check repository hygiene and commit evidence**

Require no `Library`, `Logs`, generated solution, user settings, or import-time setting churn in the staged diff. Commit with `chore: archive week one acceptance evidence`.

### Task 5: Final Verification and Integration

**Files:**
- Verify all files changed by Tasks 1-4.

**Interfaces:**
- Produces: a verified follow-up branch ready to merge into `main`.

- [x] **Step 1: Run the complete EditMode suite from a clean source state**

Require all tests to pass with zero compilation errors.

- [x] **Step 2: Review the diff against the acceptance report**

Confirm each P0/P1/P2 item is either closed or explicitly scheduled with rationale; confirm no Week 2 gameplay feature was implemented.

- [x] **Step 3: Verify branch cleanliness and commit history**

Require an empty tracked working-tree diff and review the commits relative to `main`.

- [ ] **Step 4: Use the finishing-a-development-branch workflow**

Present verified integration choices and merge only after the selected integration action is authorized.
