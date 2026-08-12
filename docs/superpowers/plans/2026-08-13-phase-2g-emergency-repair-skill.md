# Phase 2G Emergency Repair Skill Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Add Pathfinder's first active skill, `应急修复`, with deterministic 30 Hz charging/healing, next-Tick input, a lower-left detail-panel skill strip, and safe View feedback.

**Architecture:** `BattleRules` owns one immutable `SkillDefinition`; `BattleState` owns one mutable `SkillRuntimeState`; `BattleSession` validates commands and advances charging/healing in the approved Tick order. Unity reads state for persistent HUD values and consumes one `PathfinderSkillActivated` presentation result for the short repair flash. The implementation deliberately stops short of a ScriptableObject pipeline, generic buff system, or universal effect framework.

**Tech Stack:** Unity 2022.3 LTS, C# pure gameplay assembly, UGUI, NUnit EditMode/PlayMode tests, UnitySkills REST at `http://localhost:8090/`, generated `BattlePrototype` scene through `BattlePrototypeBuilder`.

---

## Execution And Cost Contract

- Phase cap: RMB 80 from owner-reported cumulative RMB 156.19; warning gate RMB 56; additional trial budget before settlement RMB 500.
- This increment is more than one hour and is mostly approved routine implementation. A separate Terra task executes Tasks 1-6, focused tests, evidence, and focused local commits.
- Sol retains architecture changes, Tick-order judgment, cross-system debugging after two failed attempts, final diff review, release verification judgment, the four beginner review rounds, and the consolidated review.
- Do not push. Preserve all pre-existing dirty files. Never stage `.superpowers/`, tutorial deletions, package/project settings, the modified Phase 2C screenshot, or baseline screenshots.
- Use state-based waits. Real-time limits are diagnostic deadlines only; elapsed time is never success evidence.
- At RMB 56, remove optional easing and non-blocking test variants first. At RMB 80, add no behavior; close the smallest runnable verified handoff.

## File Map

**Create**

- `Assets/Bastion/Gameplay/Battle/SkillDefinition.cs`: immutable supported skill configuration and validation.
- `Assets/Bastion/Gameplay/Battle/SkillRuntimeState.cs`: mutable per-deployment lifecycle, charge, remaining duration, and healing remainder.
- `Assets/Bastion/Gameplay/Battle/EmergencyRepairEffect.cs`: deterministic integer healing calculation only.
- The matching three Unity `.meta` files after import.
- `Assets/Bastion/Tests/EditMode/Battle/EmergencyRepairTests.cs`: lifecycle, command, ordering, reset, and invalid-definition tests.
- `Assets/Bastion/Tests/PlayMode/EmergencyRepairPlayModeTests.cs`: HUD, View priority/restoration, Installer routing, and authored runtime smoke.
- Matching test `.meta` files after import.
- `Assets/Screenshots/phase-2g-emergency-repair.png` and `.meta`: final 1920x1080 live evidence.
- `docs/progress/2026-08-13-phase-2g-emergency-repair.md`: verification and internship-review ledger.

**Modify**

- `Assets/Bastion/Gameplay/Battle/BattleRules.cs`: own the approved Pathfinder skill definition.
- `Assets/Bastion/Gameplay/Battle/BattleState.cs`: expose/reset Pathfinder skill state and clamp healing.
- `Assets/Bastion/Gameplay/Battle/BattleSession.cs`: queue activation and advance it before attacks.
- `Assets/Bastion/Gameplay/Battle/BattlePresentationResult.cs`: add the one-shot activation result.
- `Assets/Bastion/Runtime/Battle/BattleHudPresenter.cs`: bind the skill strip and submit activation.
- `Assets/Bastion/Runtime/Enemies/PathfinderView.cs`: play repair feedback with defeat > hit > repair priority.
- `Assets/Bastion/Runtime/Enemies/BattlePrototypeInstaller.cs`: route activation without mutating gameplay.
- `Assets/Bastion/Editor/Battle/BattlePrototypeBuilder.cs`: author and serialize the skill strip.
- `Assets/Bastion/Tests/EditMode/Battle/BattlePrototypeBuilderTests.cs`: lock hierarchy, layout, and references.
- `Assets/Bastion/Tests/PlayMode/MinimalCombatPlayModeTests.cs`: add new required HUD fixture references.
- `Assets/Bastion/Tests/PlayMode/EnemyMovementPlayModeTests.cs`: add new required HUD fixture references.
- Builder-generated `Assets/Bastion/Scenes/BattlePrototype.unity`; never hand-edit its YAML.

## Task 1: Skill Definition, Runtime State, And Integer Healing

**Files:** create the three gameplay files and `EmergencyRepairTests.cs`; modify `BattleRules.cs` and `BattleState.cs`.

- [ ] **Step 1: Write RED definition and lifecycle tests**

Add tests named exactly:

```csharp
[Test]
public void Definition_ExposesApprovedEmergencyRepairValues()
{
    SkillDefinition skill = CreateSession().Rules.PathfinderSkill;
    Assert.That(skill.Id, Is.EqualTo("emergency-repair"));
    Assert.That(skill.DisplayName, Is.EqualTo("应急修复"));
    Assert.That(skill.ChargeMode, Is.EqualTo(SkillChargeMode.Automatic));
    Assert.That(skill.TriggerMode, Is.EqualTo(SkillTriggerMode.Manual));
    Assert.That(skill.EffectType, Is.EqualTo(SkillEffectType.SelfHealing));
    Assert.That(skill.ChargeRequirementTicks, Is.EqualTo(150));
    Assert.That(skill.ActiveDurationTicks, Is.EqualTo(90));
    Assert.That(skill.TotalHealing, Is.EqualTo(150));
}

[Test]
public void Runtime_ChargesExactlyAndActiveHealingAttemptsExactlyOneHundredFifty()
{
    SkillDefinition definition = SkillDefinition.CreateEmergencyRepair();
    var state = new SkillRuntimeState();
    state.BeginCharging();
    for (int tick = 0; tick < 149; tick++) state.AdvanceCharging(definition);
    Assert.That(state.Lifecycle, Is.EqualTo(SkillLifecycleState.Charging));
    state.AdvanceCharging(definition);
    Assert.That(state.Lifecycle, Is.EqualTo(SkillLifecycleState.Ready));

    state.Activate(definition);
    int attempted = 0;
    for (int tick = 0; tick < 90; tick++)
    {
        int healing = EmergencyRepairEffect.CalculateTickHealing(
            definition, state.HealingRemainder, out int nextRemainder);
        attempted += healing;
        state.CompleteActiveTick(definition, nextRemainder);
    }

    Assert.That(attempted, Is.EqualTo(150));
    Assert.That(state.Lifecycle, Is.EqualTo(SkillLifecycleState.Charging));
    Assert.That(state.Energy, Is.Zero);
    Assert.That(state.RemainingActiveTicks, Is.Zero);
    Assert.That(state.HealingRemainder, Is.Zero);
}
```

Also assert constructor rejection for blank ID/name, non-positive Tick/healing values, undefined enum casts, and calling `Activate` outside `Ready`.

- [ ] **Step 2: Run the focused test and confirm the expected failure**

Use UnitySkills `test_run_by_name` with `testMode=EditMode` and `testName=Bastion.Tests.EditMode.Battle.EmergencyRepairTests`. Poll the returned job with `test_get_result` until terminal. Expected RED: compile/test failure because the skill types do not exist.

- [ ] **Step 3: Add the minimal production contracts**

Create the three files with these exact minimal contracts and behavior (place them in `Bastion.Gameplay.Battle`; add `using System;` where required):

```csharp
public enum SkillChargeMode { Automatic }
public enum SkillTriggerMode { Manual }
public enum SkillEffectType { SelfHealing }

public sealed class SkillDefinition
{
    public string Id { get; }
    public string DisplayName { get; }
    public SkillChargeMode ChargeMode { get; }
    public SkillTriggerMode TriggerMode { get; }
    public SkillEffectType EffectType { get; }
    public int ChargeRequirementTicks { get; }
    public int ActiveDurationTicks { get; }
    public int TotalHealing { get; }
    internal SkillDefinition(string id, string displayName,
        SkillChargeMode chargeMode, SkillTriggerMode triggerMode,
        SkillEffectType effectType, int chargeRequirementTicks,
        int activeDurationTicks, int totalHealing)
    {
        if (string.IsNullOrWhiteSpace(id)) throw new ArgumentException("Skill ID is required.", nameof(id));
        if (string.IsNullOrWhiteSpace(displayName)) throw new ArgumentException("Skill display name is required.", nameof(displayName));
        if (!Enum.IsDefined(typeof(SkillChargeMode), chargeMode)) throw new ArgumentOutOfRangeException(nameof(chargeMode));
        if (!Enum.IsDefined(typeof(SkillTriggerMode), triggerMode)) throw new ArgumentOutOfRangeException(nameof(triggerMode));
        if (!Enum.IsDefined(typeof(SkillEffectType), effectType)) throw new ArgumentOutOfRangeException(nameof(effectType));
        if (chargeRequirementTicks <= 0) throw new ArgumentOutOfRangeException(nameof(chargeRequirementTicks));
        if (activeDurationTicks <= 0) throw new ArgumentOutOfRangeException(nameof(activeDurationTicks));
        if (totalHealing <= 0) throw new ArgumentOutOfRangeException(nameof(totalHealing));
        Id = id;
        DisplayName = displayName;
        ChargeMode = chargeMode;
        TriggerMode = triggerMode;
        EffectType = effectType;
        ChargeRequirementTicks = chargeRequirementTicks;
        ActiveDurationTicks = activeDurationTicks;
        TotalHealing = totalHealing;
    }
    public static SkillDefinition CreateEmergencyRepair() => new SkillDefinition(
        "emergency-repair", "应急修复", SkillChargeMode.Automatic,
        SkillTriggerMode.Manual, SkillEffectType.SelfHealing, 150, 90, 150);
}

public enum SkillLifecycleState { Unavailable, Charging, Ready, Active }

public sealed class SkillRuntimeState
{
    public SkillLifecycleState Lifecycle { get; private set; }
    public int Energy { get; private set; }
    public int RemainingActiveTicks { get; private set; }
    public int HealingRemainder { get; private set; }

    internal void ResetUnavailable()
    {
        Lifecycle = SkillLifecycleState.Unavailable;
        Energy = 0;
        RemainingActiveTicks = 0;
        HealingRemainder = 0;
    }

    internal void BeginCharging()
    {
        Lifecycle = SkillLifecycleState.Charging;
        Energy = 0;
        RemainingActiveTicks = 0;
        HealingRemainder = 0;
    }

    internal void AdvanceCharging(SkillDefinition definition)
    {
        if (definition == null) throw new ArgumentNullException(nameof(definition));
        if (Lifecycle != SkillLifecycleState.Charging) return;
        Energy = Math.Min(definition.ChargeRequirementTicks, Energy + 1);
        if (Energy == definition.ChargeRequirementTicks)
            Lifecycle = SkillLifecycleState.Ready;
    }

    internal void Activate(SkillDefinition definition)
    {
        if (definition == null) throw new ArgumentNullException(nameof(definition));
        if (Lifecycle != SkillLifecycleState.Ready ||
            Energy != definition.ChargeRequirementTicks)
            throw new InvalidOperationException("Only a fully charged skill can activate.");
        Lifecycle = SkillLifecycleState.Active;
        Energy = 0;
        RemainingActiveTicks = definition.ActiveDurationTicks;
        HealingRemainder = 0;
    }

    internal void CompleteActiveTick(SkillDefinition definition, int nextRemainder)
    {
        if (definition == null) throw new ArgumentNullException(nameof(definition));
        if (Lifecycle != SkillLifecycleState.Active || RemainingActiveTicks <= 0)
            throw new InvalidOperationException("No active skill Tick is available.");
        if (nextRemainder < 0 || nextRemainder >= definition.ActiveDurationTicks)
            throw new ArgumentOutOfRangeException(nameof(nextRemainder));
        HealingRemainder = nextRemainder;
        RemainingActiveTicks--;
        if (RemainingActiveTicks == 0) BeginCharging();
    }
}

internal static class EmergencyRepairEffect
{
    internal static int CalculateTickHealing(
        SkillDefinition definition, int currentRemainder, out int nextRemainder)
    {
        if (definition == null) throw new ArgumentNullException(nameof(definition));
        if (definition.EffectType != SkillEffectType.SelfHealing)
            throw new InvalidOperationException("Emergency repair requires self healing.");
        if (currentRemainder < 0 || currentRemainder >= definition.ActiveDurationTicks)
            throw new ArgumentOutOfRangeException(nameof(currentRemainder));
        int accumulated = checked(currentRemainder + definition.TotalHealing);
        nextRemainder = accumulated % definition.ActiveDurationTicks;
        return accumulated / definition.ActiveDurationTicks;
    }
}
```

`CalculateTickHealing` must compute `accumulated = currentRemainder + TotalHealing`, return `accumulated / ActiveDurationTicks`, and output `accumulated % ActiveDurationTicks`. `CompleteActiveTick` records the remainder, decrements once, and enters zero-energy `Charging` only after Tick 90.

In `BattleRules`, initialize and expose `PathfinderSkill`. In `PathfinderRuntimeState`, initialize `Skill`, call `BeginCharging()` from `Deploy`, call `ResetUnavailable()` from both `Retreat` and `Defeat`, and add:

```csharp
internal void Heal(int amount)
{
    if (!IsDeployed || IsDefeated || amount <= 0) return;
    HitPoints = System.Math.Min(MaxHitPoints, HitPoints + amount);
}
```

- [ ] **Step 4: Verify GREEN and import metadata**

Wait for `/compile/status` to report terminal success, rerun the focused EditMode class, and assert all new tests pass. Confirm Unity generated all new `.meta` files.

- [ ] **Step 5: Commit Task 1 only**

```powershell
git add -- Assets/Bastion/Gameplay/Battle/SkillDefinition.cs Assets/Bastion/Gameplay/Battle/SkillDefinition.cs.meta Assets/Bastion/Gameplay/Battle/SkillRuntimeState.cs Assets/Bastion/Gameplay/Battle/SkillRuntimeState.cs.meta Assets/Bastion/Gameplay/Battle/EmergencyRepairEffect.cs Assets/Bastion/Gameplay/Battle/EmergencyRepairEffect.cs.meta Assets/Bastion/Gameplay/Battle/BattleRules.cs Assets/Bastion/Gameplay/Battle/BattleState.cs Assets/Bastion/Tests/EditMode/Battle/EmergencyRepairTests.cs Assets/Bastion/Tests/EditMode/Battle/EmergencyRepairTests.cs.meta
git commit -m "feat: add emergency repair skill state"
```

## Task 2: Next-Tick Command And Combat Ordering

**Files:** modify `BattleSession.cs`, `BattlePresentationResult.cs`, and `EmergencyRepairTests.cs`.

- [ ] **Step 1: Write RED command, order, and reset tests**

Cover these exact invariants in separate tests:

1. Deployment Tick starts `Charging` at energy 1; another 149 Ticks reach `Ready`.
2. Full-life `Ready` rejects activation without consuming energy; damage makes the same charge usable.
3. Accepted activation exposes `HasPendingSkillActivation=true`, rejects duplicate/retreat/deploy commands, changes no HP immediately, then activates and heals on the next Tick. The Tick result contains exactly one `BattlePresentationResultKind.PathfinderSkillActivated` entry.
4. A Pathfinder at 20 HP receives the first 1 HP repair before a due 20-damage enemy counterattack and survives at 1 HP; starting at 19 HP still defeats it.
5. Active state does not charge; 90 active Ticks end at zero-energy `Charging`.
6. Overhealing is discarded rather than stored: reach full HP during `Active`, take new damage, and prove a later remaining Tick heals only its normal `1` or `2` amount.
7. Retreat, defeat, redeploy, and a new `BattleSession` clear pending command, remaining Ticks, and remainder; a defeated Pathfinder cannot be revived by a later skill step.
8. Terminal battles do not advance charge/healing.

For the ordering test, create a normal session, deploy, advance its skill to `Ready`, damage Pathfinder to the chosen HP, spawn and block one enemy, set its internal `NextAttackTick` to `State.CurrentTick + 1`, queue the skill, then call one `Tick()`. Assert persistent HP/state and result kinds rather than waiting for a duration.

- [ ] **Step 2: Run RED**

Run `EmergencyRepairTests` again. Expected RED: `TryQueueSkillActivation`, `HasPendingSkillActivation`, Tick advancement, and activation presentation result are absent.

- [ ] **Step 3: Implement one shared pending-player-command gate**

Add `_pendingSkillActivation` and `public bool HasPendingSkillActivation`. Every queue method must reject when either of the other command types is pending. Implement:

```csharp
public bool TryQueueSkillActivation()
{
    if (State.Outcome != BattleOutcome.Running ||
        !State.Pathfinder.IsDeployed || State.Pathfinder.IsDefeated ||
        State.Pathfinder.HitPoints >= State.Pathfinder.MaxHitPoints ||
        State.Pathfinder.Skill.Lifecycle != SkillLifecycleState.Ready ||
        _pendingDeployment.HasValue || _pendingRetreat || _pendingSkillActivation)
        return false;

    _pendingSkillActivation = true;
    return true;
}
```

Apply the approved order:

```text
RecoverCommandPoints
ApplyRetreat
ApplyDeployment
ApplySkillActivation
AdvancePathfinderSkill
SpawnScheduledEnemy
ClearInvalidRelationships
EstablishBlocksForEnemiesAtDeploymentNode
ResolvePathfinderAttack
ResolveDeaths
ResolveEnemyAttacks
ResolvePathfinderDefeat
AdvanceAliveUnblockedEnemies
ResolveLeaks
ResolveOutcome
```

`ApplySkillActivation` must clear the pending flag first, recheck deployed/alive/injured/Ready truth, activate only if still legal, and append `BattlePresentationResult.PathfinderSkillActivated()`. `AdvancePathfinderSkill` charges once in `Charging`; in `Active`, it calculates one integer attempt, calls `Pathfinder.Heal`, and completes one active Tick. `ResolvePathfinderDefeat` already calls `Defeat`, which must clear skill state.

- [ ] **Step 4: Verify focused and existing domain tests**

Run `EmergencyRepairTests`, then `BattleSessionTests`. Expected: both classes pass with no failures; the lethal same-Tick test proves healing order, not animation timing.

- [ ] **Step 5: Commit Task 2 only**

```powershell
git add -- Assets/Bastion/Gameplay/Battle/BattleSession.cs Assets/Bastion/Gameplay/Battle/BattlePresentationResult.cs Assets/Bastion/Tests/EditMode/Battle/EmergencyRepairTests.cs
git commit -m "feat: resolve emergency repair in battle ticks"
```

## Task 3: Detail-Panel Skill Interaction

**Files:** modify `BattleHudPresenter.cs`, both existing PlayMode fixture files, and create `EmergencyRepairPlayModeTests.cs`.

- [ ] **Step 1: Extend fixtures, then write RED HUD tests**

Every configured HUD fixture must provide:

```csharp
Text detailSkillNameLabel;
Text detailSkillStatusLabel;
Image detailSkillProgressFill;
Button detailSkillButton;
```

Test the visible states `部署后充能`, charging percentage, `已准备 / 生命已满`, injured `已准备`, immediate `等待生效 / 已提交`, `修复中`, and `技能失效`. Assert the button is interactable only while running, interaction-enabled, deployed/alive/injured, `Ready`, and not pending. Clicking must only queue the command; HP changes after `session.Tick()`.

Add a pause interaction test through the existing `BattleControlPresenter`: opening pause closes the detail panel and blocks a new skill click; a skill command accepted immediately before pause remains pending while no Tick runs, then activates on the first Tick after resume.

Extend the existing missing-HUD-reference test so omitting any one of the four skill references makes `IsConfigured` false and causes `BattlePrototypeInstaller` to disable itself with its existing clear configuration error. Add an `Unbind` assertion proving a later button click cannot queue a command and no presentation cleanup mutates `BattleState`.

- [ ] **Step 2: Run RED**

Run `EmergencyRepairPlayModeTests` in PlayMode. Expected RED: presenter references and skill listener/status mapping do not exist.

- [ ] **Step 3: Implement presenter binding and state-driven display**

Add the four serialized references to `IsConfigured`, subscribe/unsubscribe `detailSkillButton.onClick`, and call only `TryQueueSkillActivation()` from the click handler. Use this precedence:

```text
defeated -> 技能失效
not deployed -> 部署后充能
pending -> 等待生效 / 已提交
Active -> 修复中 / 剩余秒数
Ready and full HP -> 已准备 / 生命已满
Ready and injured -> 已准备
Charging -> 充能中 N%
```

The fill is `Energy / ChargeRequirementTicks` while charging, `1` while Ready, and `RemainingActiveTicks / ActiveDurationTicks` while Active. Format active seconds from Ticks at 30 Hz with one decimal using invariant culture. Do not read `Time.time`, `deltaTime`, or animation state.

- [ ] **Step 4: Verify HUD and fixture compatibility**

Run the focused PlayMode class, then `MinimalCombatPlayModeTests` and `EnemyMovementPlayModeTests`. Expected: all pass and every test-created HUD satisfies `IsConfigured`.

- [ ] **Step 5: Commit Task 3 only**

```powershell
git add -- Assets/Bastion/Runtime/Battle/BattleHudPresenter.cs Assets/Bastion/Tests/PlayMode/EmergencyRepairPlayModeTests.cs Assets/Bastion/Tests/PlayMode/EmergencyRepairPlayModeTests.cs.meta Assets/Bastion/Tests/PlayMode/MinimalCombatPlayModeTests.cs Assets/Bastion/Tests/PlayMode/EnemyMovementPlayModeTests.cs
git commit -m "feat: expose emergency repair in operator details"
```

## Task 4: Repair Feedback And Priority Routing

**Files:** modify `PathfinderView.cs`, `BattlePrototypeInstaller.cs`, and `EmergencyRepairPlayModeTests.cs`.

- [ ] **Step 1: Write RED feedback tests**

Build a Pathfinder fixture with a root Transform, child `VisualRoot`, and a renderer containing two material slots with distinct indexed `MaterialPropertyBlock` values. Test:

- activation starts repair feedback but never changes root position/rotation;
- repair completes by a state-based `while (view.IsRepairPlaying)` wait with a diagnostic deadline;
- hit cancels repair, restores indexed blocks, then plays white hit feedback;
- defeat cancels both and wins over hit/repair;
- disable restores authored `VisualRoot.localPosition` and both indexed blocks;
- Installer routes `PathfinderSkillActivated` to `PresentRepair` without changing HP, lifecycle, energy, or remaining Ticks.

- [ ] **Step 2: Run RED**

Expected RED: `IsRepairPlaying`, `PresentRepair`, and Installer routing are absent.

- [ ] **Step 3: Implement a minimal teal flash on `VisualRoot` renderers**

Use a short constant duration near `0.24f` and a restrained teal target such as `(0.25, 1.0, 0.72, 1)`. `PresentRepair` must return when `VisualRoot` is absent, defeat is playing, or hit feedback is playing. Before starting, restore and recapture indexed state. Hit must cancel/restore repair before its own `CaptureRestartState`; defeat must clear all ordinary feedback before the existing red sink.

Do not move the root Transform. Do not add a root-renderer fallback for repair. Continue using `IndexedRendererColorState`; never call renderer-wide `SetPropertyBlock(null)`, `renderer.material`, or `renderer.materials`.

- [ ] **Step 4: Route the activation result**

In `BattlePrototypeInstaller.PresentResults`, handle `PathfinderSkillActivated` by calling `_pathfinderView?.PresentRepair()`. Keep result-list order authoritative: activation is emitted before enemy damage; `PresentDamage` cancels repair, and `PlayDefeat` cancels both, giving defeat > hit > repair.

- [ ] **Step 5: Verify focused feedback and old feedback regressions**

Run `EmergencyRepairPlayModeTests` and the existing Pathfinder/Installer tests in `MinimalCombatPlayModeTests`. Search:

```powershell
rg -n "SetPropertyBlock\(null\)|\.materials?\b|PresentRepair|transform\.position\s*=" Assets/Bastion/Runtime/Enemies
```

Accept only indexed `SetPropertyBlock(..., materialIndex)` restoration and the existing logical root write inside `PathfinderView.Refresh()`.

- [ ] **Step 6: Commit Task 4 only**

```powershell
git add -- Assets/Bastion/Runtime/Enemies/PathfinderView.cs Assets/Bastion/Runtime/Enemies/BattlePrototypeInstaller.cs Assets/Bastion/Tests/PlayMode/EmergencyRepairPlayModeTests.cs
git commit -m "feat: present emergency repair feedback"
```

## Task 5: Builder-Authored Skill Strip And Scene

**Files:** modify Builder and Builder tests; generate `BattlePrototype.unity`.

- [ ] **Step 1: Write RED Builder contracts**

Require `OperatorDetail/Body/SkillStrip` with `Icon`, `Name`, `Status`, `Progress/Fill`, and `Activate`; require all four serialized presenter references. Lock a compact original Bastion layout: detail panel `392 x 432`; Body keeps its current horizontal margins; `SkillStrip` fills the Body width from top-left position `(0, -198)` with size `(352, 86)`; `Icon` is `(44, 44)` at `(12, -12)`; `Name` is `(164, 24)` at `(68, -10)`; `Status` is `(164, 22)` at `(68, -36)`; `Progress` is `(164, 8)` at `(68, -64)`; `Activate` is `(96, 42)` at `(244, -22)`. The strip must not overlap the existing HP bar or bottom Actions area. Use a dark charcoal base, teal progress, orange primary action, Chinese Source Han text, and no copied icon/layout asset.

- [ ] **Step 2: Run Builder RED before rebuilding**

Run `BattlePrototypeBuilderTests`. Expected RED: hierarchy and serialized references are absent. Do not rebuild yet and do not hand-edit scene YAML.

- [ ] **Step 3: Author the strip in `CreateOperatorDetail`**

Increase only the height needed for the strip. Create a single compact row with ASCII `+` placeholder, name `应急修复`, state text `部署后充能`, horizontal filled progress image, and `启动` button. Return and serialize the four references from the existing tuple/call site. Keep `IsConfigured` strict so a stale authored scene fails loudly.

- [ ] **Step 4: Compile, run Builder GREEN, rebuild twice, and rerun**

Wait for clean compilation. Run focused Builder tests GREEN. Execute Unity menu `Bastion/Battle/Rebuild Movement Prototype` twice using `editor_execute_menu`; wait for each import/compile terminal state. Rerun Builder tests to prove idempotence and inspect `git diff -- Assets/Bastion/Scenes/BattlePrototype.unity` before staging.

- [ ] **Step 5: Validate the authored scene**

Open `BattlePrototype`, run `validate_scene`, `validate_missing_references`, and `validate_find_missing_scripts` including prefabs. Required: zero errors, missing references, and missing scripts; duplicate generic-name Info entries may remain if unchanged from Phase 2F.

- [ ] **Step 6: Commit Task 5 only**

```powershell
git add -- Assets/Bastion/Editor/Battle/BattlePrototypeBuilder.cs Assets/Bastion/Tests/EditMode/Battle/BattlePrototypeBuilderTests.cs Assets/Bastion/Scenes/BattlePrototype.unity
git commit -m "feat: author emergency repair skill strip"
```

Do not stage `Bootstrap.unity` unless `git diff` proves the Builder changed it and the change is required. Never stage unrelated project settings.

## Task 6: Authored Smoke, Full Verification, And Evidence

**Files:** finish `EmergencyRepairPlayModeTests.cs`; create screenshot and progress record.

- [ ] **Step 1: Add the authored Bootstrap smoke before final implementation claims**

The test must load `Bootstrap`, deploy Pathfinder west, wait until the real skill state is `Ready`, wait until actual HP is below max, queue activation, observe `Active`, observe HP increase, and capture the Game View while `Active` and still injured. At that exact condition, call `ScreenCapture.CaptureScreenshot("Assets/Screenshots/phase-2g-emergency-repair.png")`, then wait until the file exists with a write time newer than the request. Each loop exits on the real condition and uses a real-time deadline only to fail with diagnostics: runner Tick, HP, lifecycle, energy, remaining active Ticks, spawned/settled counts, and outcome.

Assert the click/queue itself does not heal; the following battle Tick does. Continue to a terminal battle outcome so the smoke proves the feature did not stall the existing loop.

Add a focused retry lifecycle test: enter an `Active` or pending state, invoke the existing retry flow, wait for a new initialized Installer/Session, and assert the new Pathfinder is not deployed, its skill is `Unavailable`, and no old pending command, active Tick, remainder, HUD listener, or View survives.

- [ ] **Step 2: Run focused RED/GREEN and capture evidence**

Run the authored smoke by exact name with Game View set to 1920x1080. On GREEN, confirm the condition-driven capture wrote `phase-2g-emergency-repair.png` and imported its `.meta`. Inspect it visually for readable Chinese skill text, active teal progress/feedback, non-full rising HP, no panel overlap, and upright objects. `scene_screenshot` may be used only as a manual replacement while the same live `Active && HitPoints < MaxHitPoints` condition is visibly true; never take it after the smoke has already returned to a different state.

- [ ] **Step 3: Run fresh full verification**

In this order:

1. `/compile/status`: not compiling/updating, last compile success, zero errors.
2. Full EditMode `test_run`; poll `test_get_result` to terminal with zero failures/skips/inconclusive.
3. Full PlayMode `test_run`; poll likewise.
4. Reload `BattlePrototype`; run scene, missing-reference, missing-script, and shader validation.
5. Read Console errors and exceptions; require zero new entries.
6. Re-run the material/root `rg` release-gate search.

A standalone Windows build is not required because this increment changes no build or platform pipeline.

- [ ] **Step 4: Create the progress and review ledger**

Start from `docs/templates/internship-increment-review.md`. Record exact job IDs/counts, compile/Console/scene results, screenshot path, commits, intentional limits, two real defect chains found during implementation, and contribution boundary. Initialize four review rounds as `Not started`, question budget `0 / 2`, and vocabulary topics as `Not taught`; do not falsely mark the owner-facing review complete.

- [ ] **Step 5: Run final scope and staging checks**

```powershell
git diff --check
git status --short
git diff --name-only HEAD
```

Compare every changed task file with the approved specification. Confirm no second skill, ScriptableObject pipeline, generic buff/stat framework, audio, particles, pooling, copied assets, or fixed-duration success wait was added.

- [ ] **Step 6: Commit evidence without pushing**

```powershell
git add -- Assets/Bastion/Tests/PlayMode/EmergencyRepairPlayModeTests.cs Assets/Screenshots/phase-2g-emergency-repair.png Assets/Screenshots/phase-2g-emergency-repair.png.meta docs/progress/2026-08-13-phase-2g-emergency-repair.md
git commit -m "test: verify emergency repair vertical slice"
```

If the test file is already clean from earlier commits, omit it. Verify the staged list before committing. Do not push.

## Sol Return Gate

After Terra completes Tasks 1-6, return to the original Sol task with branch name, commit list, `git status --short`, Unity job IDs/counts, scene/Console results, screenshot path, and any deviation. Sol must independently inspect the diff, rerun risk-proportionate verification, settle the module cost from one owner-reported cumulative bill, conduct four separate beginner review rounds, update the ledger after each response, deliver the final consolidated review, and make any final focused documentation commit. Phase 2G is not complete before that gate.
