# Phase 2C Combat Feedback Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Add a short Pathfinder strike plus a surviving Drifter white flash and recoil without changing combat state or rules.

**Architecture:** `BattleSession` remains the source of truth and continues to emit `DamageResolved`. `BattlePrototypeInstaller` routes that result directly to the existing Pathfinder and target Views; each View owns a small unscaled-time animation on its child `VisualRoot`. Enemy logical-root movement remains exclusively owned by `EnemyView.Refresh()` / `LateUpdate()`.

**Tech Stack:** Unity 2022.3, C# MonoBehaviours, URP/Lit, indexed `MaterialPropertyBlock`, NUnit Unity PlayMode tests, UnitySkills REST test runner.

---

## Scope Lock

**Player-visible outcome:** Pathfinder lunges 0.18 world units for 0.16 seconds; a surviving Drifter recoils 0.12 world units and flashes white for 0.14 seconds; both restore their authored visual state at Normal and Fast speed.

**Acceptance checks:**

1. Every `DamageResolved` restarts the Pathfinder strike; only a still-alive target receives hit feedback.
2. Strike and recoil reach their specified peak offsets within 0.01 and restore within one rendered frame after their duration.
3. Repeated triggers restart from the displayed state, never queue, and converge on the authored pose and saved indexed blocks.
4. Animation uses `Time.unscaledDeltaTime`; the enemy and Pathfinder logical roots never receive animation offsets.
5. Missing `VisualRoot`, renderers, or supported color properties are safe fallbacks.
6. Existing victory and defeat flows remain green with zero runtime errors.

**Non-goals:** Death/leak animation, particles, sound, damage numbers, camera shake, DOTween, Animator assets, generic tween infrastructure, event bus/coordinator, domain changes, prefab/scene rebuild, exhaustive shader/frame-rate matrices, or a standalone build.

**Timebox / feature freeze:** One focused session, hard limit two development days. Freeze immediately after the authored attack, white flash, recoil, restoration, and healthy runtime smoke are visible.

**Highest reachable risks:** `EnemyView.LateUpdate()` overwriting an animated enemy root; indexed `MaterialPropertyBlock` state being cleared or restored to the wrong slot.

## File Map

- Modify `.opencode/skills/bastion-vertical-slice-priorities-skill/SKILL.md`: retain the approved handoff and release gates.
- Modify `Assets/Bastion/Runtime/Enemies/PathfinderView.cs`: resolve `VisualRoot`, animate a restartable unscaled-time strike, and restore lifecycle state.
- Modify `Assets/Bastion/Runtime/Enemies/EnemyView.cs`: animate `VisualRoot`, flash supported indexed material slots, and restore saved blocks.
- Modify `Assets/Bastion/Runtime/Enemies/BattlePrototypeInstaller.cs`: route damage presentation in the required order and derive recoil direction.
- Modify `Assets/Bastion/Tests/PlayMode/MinimalCombatPlayModeTests.cs`: add four focused behavior/integration tests and small local test helpers.
- Create `docs/progress/2026-08-02-phase-2c-combat-feedback.md`: persist verification and internship-oriented review evidence.
- Create `Assets/Screenshots/phase-2c-combat-feedback.png`: retain one authored-scene portfolio artifact.

Do not modify `BattleSession`, `BattlePresentationResult`, prefabs, scenes, Builder code, or asmdefs unless a verified blocker invalidates this map.

### Task 1: Define Pathfinder Strike Behavior

**Files:**
- Modify: `Assets/Bastion/Tests/PlayMode/MinimalCombatPlayModeTests.cs`
- Modify: `Assets/Bastion/Runtime/Enemies/PathfinderView.cs`

- [x] **Step 1: Add the failing strike test**

Create a root with a child named `VisualRoot`, bind a west-facing `PathfinderRuntimeState`, call `PlayAttack()`, sample frames for 0.16 seconds, and assert:

```csharp
Assert.That(root.transform.position, Is.EqualTo(logicalPosition));
Assert.That(maximumOffset, Is.EqualTo(0.18f).Within(0.01f));
Assert.That(Vector3.Distance(visualRoot.localPosition, authoredLocalPosition),
    Is.LessThanOrEqualTo(0.01f));
```

Run only `PathfinderView_PlayAttackMovesVisualRootAndRestoresAuthoredPose` with `test_run_by_name`. Expected RED: `PlayAttack()` never changes `VisualRoot`.

- [x] **Step 2: Implement the minimal restartable strike**

In `Bind`, restore any prior animation, find only `transform.Find("VisualRoot")`, and cache its authored local position. Add constants `AttackDuration = 0.16f` and `AttackDistance = 0.18f`. `PlayAttack()` records the displayed local position as its restart origin and a fixed peak of `authored + Vector3.forward * AttackDistance`.

In `Update`, advance with `Time.unscaledDeltaTime`: first half lerps restart origin to the fixed peak, second half lerps peak to the authored pose. Completion, rebind, and `OnDisable` restore the authored local position. `LateUpdate()` continues to refresh only the logical root.

If `VisualRoot` is absent, `PlayAttack()` is a no-op; never fall back to `transform`.

Expose `internal bool IsAttackPlaying` as a read-only observation for the integration test; it must not control animation or domain behavior.

- [x] **Step 3: Re-run the focused test**

Expected GREEN: peak and restoration assertions pass, and the logical root remains at its grid center.

### Task 2: Define Drifter Hit Feedback And Indexed Restoration

**Files:**
- Modify: `Assets/Bastion/Tests/PlayMode/MinimalCombatPlayModeTests.cs`
- Modify: `Assets/Bastion/Runtime/Enemies/EnemyView.cs`

- [x] **Step 1: Add the failing surviving-hit test**

Create an enemy root with `VisualRoot` and a child `MeshRenderer` using URP/Lit. Record an originally empty indexed block, call `PresentDamage(Vector3.right)`, and sample 0.14 seconds:

```csharp
Assert.That(root.transform.position, Is.EqualTo(logicalPosition));
Assert.That(maximumRecoil, Is.EqualTo(0.12f).Within(0.01f));
Assert.That(maximumFlash.r, Is.EqualTo(Color.white.r).Within(0.01f));
Assert.That(Vector3.Distance(visualRoot.localPosition, authoredLocalPosition),
    Is.LessThanOrEqualTo(0.01f));
renderer.GetPropertyBlock(restoredBlock, 0);
Assert.That(restoredBlock.isEmpty, Is.True);
```

Expected RED: `PresentDamage(Vector3)` does not exist and no visual response occurs.

- [x] **Step 2: Implement per-slot capture, animation, and exact restore**

Replace `PresentDamage(int)` with `PresentDamage(Vector3 recoilDirection)`. On bind, first restore the prior pose and blocks, then resolve `VisualRoot`. Collect Renderers from `VisualRoot`, or from the logical root only for flash discovery when `VisualRoot` is missing.

For each `renderer.sharedMaterials` index whose material supports `_BaseColor` or fallback `_Color`, store:

```csharp
Renderer renderer;
int materialIndex;
int colorPropertyId;
MaterialPropertyBlock originalBlock;
bool originalBlockWasEmpty;
Color originalColor;
Color restartColor;
```

Use `renderer.GetPropertyBlock(block, materialIndex)` and indexed `renderer.SetPropertyBlock(block, materialIndex)`. Never access `renderer.material` / `renderer.materials`. For an originally empty slot, restore with `renderer.SetPropertyBlock(null, materialIndex)`; otherwise restore the saved indexed block.

Animate for `HitDuration = 0.14f`: the first half approaches a fixed 0.12 world-unit recoil peak and white; the second half returns to the authored local pose and saved color. Convert the world recoil vector into the logical root's local direction before writing `VisualRoot.localPosition`. Completion, rebind, and `OnDisable` restore exact saved state.

Expose `internal bool IsDamagePlaying` as a read-only observation for the integration test; it must not control animation or domain behavior.

- [x] **Step 3: Add and run the repeated-trigger test**

Apply a non-empty indexed block, trigger once, trigger again halfway, and assert the second trigger restarts without queuing and ends at the authored pose with the original indexed block values. Expected RED before restart logic; GREEN after restart captures displayed offset/color but retains fixed peak/final state.

### Task 3: Route Damage Presentation Without Domain Mutation

**Files:**
- Modify: `Assets/Bastion/Tests/PlayMode/MinimalCombatPlayModeTests.cs`
- Modify: `Assets/Bastion/Runtime/Enemies/BattlePrototypeInstaller.cs`

- [x] **Step 1: Add the failing Installer routing test**

Create configured runtime prefabs with `VisualRoot`, initialize the Installer, deploy Pathfinder, place a spawned enemy on the deployment node, and obtain real `DamageResolved` results from `session.Tick()`. Snapshot target HP and position after the Tick, route the results, then assert:

```csharp
Assert.That(target.HP, Is.EqualTo(hpAfterTick));
Assert.That(target.Position, Is.EqualTo(positionAfterTick));
Assert.That(pathfinderView.IsAttackPlaying, Is.True);
Assert.That(enemyView.IsDamagePlaying, Is.True);
```

Expected RED: Installer calls `PresentDamage(int)` only and never starts Pathfinder feedback.

- [x] **Step 2: Implement ordered routing**

Extract the existing result loop into a focused method called by `OnBattleTick`. For each `DamageResolved`:

1. Call `_pathfinderView?.PlayAttack()` before any target lookup.
2. Find the existing target View and the matching still-alive `BattleEnemy`.
3. Compute a normalized horizontal vector from target root to Pathfinder root.
4. If its squared magnitude is below `0.0001f`, use `Quaternion.Euler(0f, (int)Facing * 90f, 0f) * Vector3.forward` as the sole fallback.
5. Call `view.PresentDamage(recoilDirection)` and `view.RefreshHealth()`.

Keep existing immediate `EnemyDied` / `EnemyLeaked` View destruction. Do not recreate a settled target and do not change session state while routing.

- [x] **Step 3: Run all four new PlayMode tests together**

Expected GREEN: strike, surviving hit, repeat restoration, and Installer routing all pass without modifying domain HP or position after result production.

### Task 4: Fresh Verification, Runtime Evidence, And Review

**Files:**
- Create: `Assets/Screenshots/phase-2c-combat-feedback.png`
- Create: `docs/progress/2026-08-02-phase-2c-combat-feedback.md`

- [x] **Step 1: Verify compilation**

Use `debug_force_recompile`, wait through Domain Reload, then `debug_check_compilation` and `debug_get_errors`. Expected: 0 errors and 0 warnings relevant to project compilation.

- [x] **Step 2: Run full regression suites serially**

Run fresh EditMode with `test_run(testMode="EditMode")`, poll its new job ID to completion, then run fresh PlayMode with `test_run(testMode="PlayMode")`. Expected: every discovered project test passes; do not reuse Phase 2B job results.

- [x] **Step 3: Run authored-scene Fast smoke**

Load the authored Bootstrap/BattlePrototype path, set Fast speed, deploy West, and use one runtime capture long enough to observe at least one attack. Capture `Assets/Screenshots/phase-2c-combat-feedback.png`. Expected: strike, white flash, recoil, full restoration, healthy capture, 0 runtime errors, and Editor exits PlayMode.

- [x] **Step 4: Review before documenting**

Check specification compliance requirement-by-requirement, then review code quality for root-transform writes, Renderer-wide MPB clearing, material instantiation, state accumulation, unnecessary abstractions, and scope expansion. Fix only blocker/high reachable findings under the project risk gate.

- [x] **Step 5: Write the internship-oriented progress record**

Follow `docs/templates/internship-increment-review.md`. Include player-visible result, domain/presentation boundary, one real code excerpt of at most 20 lines, repeated-hit or lifecycle bug judgment, 30-60 second interview explanation, fresh test counts and job IDs, runtime capture evidence, intentional exclusions, portfolio artifact, deferred risks, and the next smallest playable increment.

- [x] **Step 6: Final repository verification and focused local commit**

Run `git diff --check`, inspect `git status`, `git diff`, and `git diff --cached`. Explicitly stage only the skill, plan, three runtime scripts, PlayMode test, Phase 2C progress record, and Phase 2C screenshot/meta. Do not stage pre-existing dirty files, `.superpowers/`, or the Phase 2B handoff screenshot.

Create one focused local commit with message:

```text
feat: add minimal combat hit feedback
```

Do not amend and do not push.

## Self-Review Result

- Spec coverage: every Phase 2C acceptance check maps to Tasks 1-4; fatal targets remain immediate because routing checks `IsAlive` after domain settlement.
- Placeholder scan: no unresolved markers, deferred implementation step, generic error-handling instruction, or unspecified test command remains.
- Type consistency: production signatures are `PathfinderView.PlayAttack()` and `EnemyView.PresentDamage(Vector3)`; Installer is the only recoil-direction fallback owner; tests observe the same APIs.
- Scope consistency: no domain, prefab, scene, Builder, asmdef, dependency, or standalone-build change is planned.
