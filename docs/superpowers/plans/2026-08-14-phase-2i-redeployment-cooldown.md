# Phase 2I Redeployment Cooldown Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Add a deterministic 12-second Pathfinder redeployment cooldown after retreat or defeat, expose it through the existing Chinese operator HUD, and prove the complete retreat-to-redeploy decision loop in the authored three-wave battle.

**Architecture:** `BattleRules` owns the fixed 360-Tick duration, `PathfinderRuntimeState` owns the mutable remaining Tick count, and `BattleSession.Tick()` alone advances and applies the cooldown. `BattleHudPresenter` and `DeploymentInputController` only read that domain state: the HUD formats it, while input refuses to expose placement controls until the value is zero. No coroutine, `WaitForSeconds`, new serialized HUD reference, Builder layout, generic cooldown framework, or second unit is introduced.

**Tech Stack:** Unity 2022.3 LTS, C# gameplay assembly, deterministic 30 Hz battle Tick, UGUI, NUnit EditMode/PlayMode tests, UnitySkills REST at `http://127.0.0.1:8090/`, Builder-authored `BattlePrototype` scene.

---

## Execution And Cost Contract

- Approved specification: `docs/superpowers/specs/2026-08-14-phase-2i-redeployment-cooldown-design.md` at commit `f7921b2`.
- Before Task 1, create and switch to local branch `codex/phase-2i-redeployment-cooldown` from the latest Phase 2I plan commit on `codex/phase-2h-wave-rhythm`. If that branch already exists, verify its merge-base contains the specification and plan before continuing.
- Phase cap: RMB 80. The last owner-reported cumulative amount remains RMB 172.00 and the remaining additional trial budget remains RMB 484.19 until the owner reports a newer bill. Phase 2H has no separate closing billing snapshot, so a later number proves only the combined post-Phase-2G spend unless the owner also supplies a Phase 2H boundary. Codex has no live RMB billing access.
- This increment is expected to exceed one hour and is mostly specified implementation, test migration, PlayMode coverage, and evidence work. A separate Terra task should execute Tasks 1-5 and make focused local commits. Sol retains Tick-order judgment, design changes, cross-system debugging after two failed attempts, final diff review, verification judgment, beginner review, and cost settlement.
- Do not push. Preserve every pre-existing dirty file. Never stage `.superpowers/`, unrelated prefab/art changes, tutorial deletions, package/project settings, old screenshots, or baseline screenshots.
- Run Unity Test Runner jobs serially. `test_run` and `test_run_by_name` return a job ID; poll `test_get_result(jobId)` to a terminal result before starting another job.
- A real-time limit is only a hang guard. Wait for `RemainingRedeployTicks == 0`, a terminal test job, scene readiness, screenshot freshness, or battle outcome directly; do not treat a fixed delay as success evidence.
- At owner-reported Phase 2I spend RMB 56, freeze optional polish and non-blocking test variants. At RMB 80, add no new behavior and close the smallest runnable, truthfully verified handoff.
- Phase 2H's owner-facing beginner review remains explicitly deferred by the owner. Do not mark it complete or overwrite its pending ledger while implementing Phase 2I.

## Player-Visible Acceptance

- Retreat and defeat both begin a `360`-Tick cooldown. The first decrement occurs on the following running Tick.
- Pause freezes the value. Normal and fast speed both consume exactly 360 logical Ticks; fast speed finishes sooner in real time.
- While cooling down, the existing card remains clickable for details but cannot open the tile, facing arrows, highlight, or range preview.
- The card shows `再部署中 12.0s` at 360 Ticks. A defeated Pathfinder's detail shows `已击倒 / 再部署中 12.0s`.
- At zero cooldown, the existing `可部署` or `部署点不足` status returns according to CP. A legal new deployment still pays the escalated cost and starts at full HP with reset skill runtime.
- Retry creates a fresh session with zero cooldown. A terminal battle no longer advances cooldown.
- The authored Bootstrap smoke performs deploy -> retreat -> wait for observed zero -> redeploy -> existing battle outcome with no Console errors and writes a fresh 1920x1080 screenshot.

## Explicit Non-Goals And Freeze Point

- No second operator, per-unit cooldown data, generic cooldown collection, ScriptableObject balance pipeline, save/load, particles, audio, or cooldown animation.
- No new HUD panel, serialized reference, Builder hierarchy, prefab, scene YAML edit, route, enemy, wave, targeting, or combat rule.
- Freeze feature behavior after the domain boundary, existing card/detail text, placement lockout, pause/speed/retry coverage, authored smoke, screenshot, evidence record, and owner-facing review are complete.

## Highest Reachable Risks

1. **Off-by-one Tick order:** retreat or defeat must leave exactly `360`, not `359`, on the transition Tick. Decrement the cooldown at Tick start before `ApplyRetreat()` and before defeat resolution.
2. **Domain/UI disagreement:** the card, detail, and placement overlay must all read the same `RemainingRedeployTicks`; no view-side timer may continue during pause or finish independently.

## File Map

**Create**

- `Assets/Bastion/Tests/EditMode/Battle/RedeploymentCooldownTests.cs` and generated `.meta`: focused domain rules, timing boundaries, rejection invariants, and terminal behavior.
- `Assets/Bastion/Tests/PlayMode/RedeploymentCooldownPlayModeTests.cs` and generated `.meta`: HUD/input, pause, normal/fast, and authored vertical-slice evidence.
- `Assets/Screenshots/phase-2i-redeployment-cooldown.png` and generated `.meta`: fresh 1920x1080 Game View evidence.
- `docs/progress/2026-08-14-phase-2i-redeployment-cooldown.md`: factual verification, review ledger, interview material, contribution boundary, and plan deviations.

**Modify**

- `Assets/Bastion/Gameplay/Battle/BattleRules.cs`: expose the approved `RedeployCooldownTicks = 360` rule.
- `Assets/Bastion/Gameplay/Battle/BattleState.cs`: store, start, advance, and clear `PathfinderRuntimeState.RemainingRedeployTicks`.
- `Assets/Bastion/Gameplay/Battle/BattleSession.cs`: reject commands, preserve Tick order, atomically start cooldown on retreat/defeat, and defensively discard stale pending deployment.
- `Assets/Bastion/Runtime/Battle/BattleHudPresenter.cs`: format card/detail cooldown text without adding references.
- `Assets/Bastion/Runtime/Battle/DeploymentInputController.cs`: use one cooldown-aware placement predicate for every entry point.
- `Assets/Bastion/Tests/EditMode/Battle/BattleSessionTests.cs`: replace three immediate-redeploy assumptions with condition-based cooldown completion.
- `Assets/Bastion/Tests/EditMode/Battle/EmergencyRepairTests.cs`: preserve skill reset assertions across the new cooldown.
- `Assets/Bastion/Tests/PlayMode/EmergencyRepairPlayModeTests.cs`: update direct defeat setup to the new atomic state transition.
- `Assets/Bastion/Tests/PlayMode/MinimalCombatPlayModeTests.cs`: update direct defeat, redeployment waits, and authored Retry reset evidence.

`BattlePrototypeBuilder.cs`, `BattlePrototype.unity`, and all prefabs remain unchanged. Existing card/detail labels have enough responsibility and no new serialized contract is needed.

## Task 1: Deterministic Domain Cooldown

**Files:** create `RedeploymentCooldownTests.cs`; modify `BattleRules.cs`, `BattleState.cs`, `BattleSession.cs`, `BattleSessionTests.cs`, `EmergencyRepairTests.cs`, `EmergencyRepairPlayModeTests.cs`, and `MinimalCombatPlayModeTests.cs`.

- [ ] **Step 1: Write the focused RED domain tests**

Create `RedeploymentCooldownTests.cs` with these seven tests and the concrete prototype helper:

```csharp
using Bastion.Core.Grid;
using Bastion.Core.Math;
using Bastion.Gameplay.Battle;
using Bastion.Gameplay.Pathing;
using NUnit.Framework;

namespace Bastion.Tests.EditMode.Battle
{
    public sealed class RedeploymentCooldownTests
    {
        [Test]
        public void PrototypeRulesAndNewSession_ExposeApprovedReadyState()
        {
            BattleSession session = CreateSession();

            Assert.That(session.Rules.RedeployCooldownTicks, Is.EqualTo(360));
            Assert.That(session.State.Pathfinder.RemainingRedeployTicks, Is.Zero);
        }

        [Test]
        public void Retreat_StartsAtThreeHundredSixtyAndDecrementsOnFollowingTick()
        {
            BattleSession session = Deploy();
            Assert.That(session.TryQueueRetreat(), Is.True);

            session.Tick();

            Assert.That(session.State.Pathfinder.IsDeployed, Is.False);
            Assert.That(session.State.Pathfinder.RemainingRedeployTicks, Is.EqualTo(360));

            session.Tick();

            Assert.That(session.State.Pathfinder.RemainingRedeployTicks, Is.EqualTo(359));
        }

        [Test]
        public void Defeat_StartsAtThreeHundredSixtyWithoutRefundingCommandPoints()
        {
            BattleSession session = Deploy();
            int commandPointsBeforeDefeat = session.State.CommandPoints;
            session.State.Pathfinder.TakeDamage(session.State.Pathfinder.HitPoints);

            session.Tick();

            Assert.That(session.State.Pathfinder.IsDefeated, Is.True);
            Assert.That(session.State.Pathfinder.IsDeployed, Is.False);
            Assert.That(session.State.Pathfinder.RemainingRedeployTicks, Is.EqualTo(360));
            Assert.That(session.State.CommandPoints, Is.EqualTo(commandPointsBeforeDefeat));
        }

        [Test]
        public void Cooldown_AfterThreeHundredFiftyNineFollowingTicksIsOneThenReachesZero()
        {
            BattleSession session = Retreat();

            for (int tick = 0; tick < 359; tick++) session.Tick();

            Assert.That(session.State.Pathfinder.RemainingRedeployTicks, Is.EqualTo(1));

            session.Tick();

            Assert.That(session.State.Pathfinder.RemainingRedeployTicks, Is.Zero);
        }

        [Test]
        public void Cooldown_RejectsDeployWithoutMutationThenAllowsEscalatedRedeployAtZero()
        {
            BattleSession session = Retreat();
            session.State.CommandPoints = 99;
            int commandPoints = session.State.CommandPoints;
            int deployments = session.State.Pathfinder.DeploymentCount;
            GridCoord cell = session.State.Pathfinder.Cell;
            GridDirection facing = session.State.Pathfinder.Facing;

            Assert.That(session.TryQueueDeploy(
                session.Rules.DeploymentCell, GridDirection.North), Is.False);
            Assert.That(session.State.CommandPoints, Is.EqualTo(commandPoints));
            Assert.That(session.State.Pathfinder.DeploymentCount, Is.EqualTo(deployments));
            Assert.That(session.State.Pathfinder.Cell, Is.EqualTo(cell));
            Assert.That(session.State.Pathfinder.Facing, Is.EqualTo(facing));

            AdvanceUntilReady(session);
            Assert.That(session.TryQueueDeploy(
                session.Rules.DeploymentCell, GridDirection.North), Is.True);
            session.Tick();

            Assert.That(session.State.Pathfinder.IsDeployed, Is.True);
            Assert.That(session.State.Pathfinder.IsDefeated, Is.False);
            Assert.That(session.State.Pathfinder.HitPoints,
                Is.EqualTo(session.State.Pathfinder.MaxHitPoints));
            Assert.That(session.State.Pathfinder.DeploymentCount, Is.EqualTo(2));
            Assert.That(session.State.CommandPoints, Is.EqualTo(87));
            Assert.That(session.State.Pathfinder.NextDeploymentCost, Is.EqualTo(16));
        }

        [Test]
        public void ApplyDeployment_DoesNotRetroactivelyDeployWhenCooldownChangesOneToZero()
        {
            BattleSession session = CreateSession();
            Assert.That(session.TryQueueDeploy(
                session.Rules.DeploymentCell, GridDirection.West), Is.True);
            session.State.Pathfinder.Retreat(1);
            int commandPoints = session.State.CommandPoints;

            session.Tick();

            Assert.That(session.State.Pathfinder.RemainingRedeployTicks, Is.Zero);
            Assert.That(session.State.Pathfinder.IsDeployed, Is.False);
            Assert.That(session.State.CommandPoints, Is.EqualTo(commandPoints));
            Assert.That(session.State.Pathfinder.DeploymentCount, Is.Zero);
            Assert.That(session.TryQueueDeploy(
                session.Rules.DeploymentCell, GridDirection.West), Is.True);
            session.Tick();
            Assert.That(session.State.Pathfinder.IsDeployed, Is.True);
        }

        [Test]
        public void TerminalBattle_DoesNotAdvanceExistingCooldownAfterTerminalTick()
        {
            BattleSession session = Retreat();
            session.State.Life = 0;
            session.Tick();
            Assert.That(session.State.Outcome, Is.EqualTo(BattleOutcome.Defeat));
            int terminalCooldown = session.State.Pathfinder.RemainingRedeployTicks;
            long terminalTick = session.State.CurrentTick;

            session.Tick();

            Assert.That(session.State.CurrentTick, Is.EqualTo(terminalTick));
            Assert.That(session.State.Pathfinder.RemainingRedeployTicks,
                Is.EqualTo(terminalCooldown));
        }

        private static BattleSession Deploy()
        {
            BattleSession session = CreateSession();
            Assert.That(session.TryQueueDeploy(
                session.Rules.DeploymentCell, GridDirection.West), Is.True);
            session.Tick();
            return session;
        }

        private static BattleSession Retreat()
        {
            BattleSession session = Deploy();
            Assert.That(session.TryQueueRetreat(), Is.True);
            session.Tick();
            return session;
        }

        private static void AdvanceUntilReady(BattleSession session)
        {
            int guard = session.Rules.RedeployCooldownTicks;
            while (session.State.Pathfinder.RemainingRedeployTicks > 0 && guard-- > 0)
                session.Tick();
            Assert.That(session.State.Pathfinder.RemainingRedeployTicks, Is.Zero,
                $"Cooldown did not finish at Tick {session.State.CurrentTick}.");
        }

        private static BattleSession CreateSession() =>
            BattleSession.CreateWithoutAutomaticWavesForTests(
                BattleRules.CreatePrototype(new BattlePath("redeployment-cooldown", new[]
                {
                    PathNode.Move(new Float2(-6f, -0.75f)),
                    PathNode.Move(new Float2(-1.5f, -0.75f)),
                    PathNode.Stop(new Float2(-1.5f, -0.75f), 1f),
                    PathNode.Move(new Float2(-0.75f, -0.75f)),
                    PathNode.Move(new Float2(-0.75f, 0.75f)),
                    PathNode.Move(new Float2(6f, 0.75f))
                })));
    }
}
```

- [ ] **Step 2: Run RED and confirm the failure is about the missing feature**

Run `test_run_by_name(testMode="EditMode", testName="Bastion.Tests.EditMode.Battle.RedeploymentCooldownTests")` and poll its job. Expected RED: compile errors for `RedeployCooldownTicks`, `RemainingRedeployTicks`, and `Retreat(int)`. Fix only test syntax if the job fails for a typo; do not write production code until the expected missing-contract failure is visible.

- [ ] **Step 3: Add the minimal rule and runtime-state contract**

In `BattleRules.cs`, keep the value fixed in the existing constructor and expose it:

```csharp
RedeployCooldownTicks = 360;

public int RedeployCooldownTicks { get; }
```

In `PathfinderRuntimeState`, add the property and keep transition ownership inside the state object:

```csharp
public int RemainingRedeployTicks { get; private set; }

internal void AdvanceRedeployCooldown()
{
    if (RemainingRedeployTicks > 0)
        RemainingRedeployTicks--;
}

private void BeginRedeployCooldown(int durationTicks)
{
    if (durationTicks <= 0)
        throw new System.ArgumentOutOfRangeException(nameof(durationTicks));
    RemainingRedeployTicks = durationTicks;
}
```

Change the two lifecycle methods so retreat/defeat and cooldown start are atomic. `Deploy` defensively clears a completed cooldown:

```csharp
internal void Deploy(GridCoord cell, GridDirection facing, long nextAttackTick,
    int paidCost, int nextDeploymentCost)
{
    HitPoints = MaxHitPoints;
    IsDefeated = false;
    Cell = cell;
    Facing = facing;
    NextAttackTick = nextAttackTick;
    LastDeploymentCost = paidCost;
    DeploymentCount++;
    NextDeploymentCost = nextDeploymentCost;
    RemainingRedeployTicks = 0;
    IsDeployed = true;
    Skill.BeginCharging();
}

internal void Retreat(int redeployCooldownTicks)
{
    IsDeployed = false;
    IsDefeated = false;
    HitPoints = MaxHitPoints;
    Skill.ResetUnavailable();
    BeginRedeployCooldown(redeployCooldownTicks);
}

internal void Defeat(int redeployCooldownTicks)
{
    HitPoints = 0;
    IsDeployed = false;
    IsDefeated = true;
    Skill.ResetUnavailable();
    BeginRedeployCooldown(redeployCooldownTicks);
}
```

- [ ] **Step 4: Put the countdown at the approved Tick boundary and guard both command layers**

Update `TryQueueDeploy` with the public command guard:

```csharp
State.Pathfinder.IsDeployed ||
State.Pathfinder.RemainingRedeployTicks > 0 ||
_pendingDeployment.HasValue ||
```

At the top of `Tick()`, remember whether this Tick began in cooldown, then decrement before CP, retreat, and deployment:

```csharp
State.CurrentTick++;
_tickResults.Clear();
bool redeployCooldownWasActive = State.Pathfinder.RemainingRedeployTicks > 0;
State.Pathfinder.AdvanceRedeployCooldown();
AdvanceWaveScheduleAtTickStart();
RecoverCommandPoints();
ApplyRetreat();
ApplyDeployment(redeployCooldownWasActive);
```

Change `ApplyDeployment` so an impossible stale command is discarded without cost or deployment, including the Tick that changes `1 -> 0`:

```csharp
private void ApplyDeployment(bool redeployCooldownWasActive)
{
    if (!_pendingDeployment.HasValue)
        return;

    PendingDeployment deployment = _pendingDeployment.Value;
    _pendingDeployment = null;
    if (redeployCooldownWasActive ||
        State.Pathfinder.RemainingRedeployTicks > 0)
        return;

    State.CommandPoints -= deployment.Cost;
    int nextDeploymentCost = Rules.GetPathfinderDeploymentCost(
        State.Pathfinder.DeploymentCount + 1);
    State.Pathfinder.Deploy(deployment.Cell, deployment.Direction, State.CurrentTick,
        deployment.Cost, nextDeploymentCost);
}
```

Use the approved duration in both transitions:

```csharp
State.Pathfinder.Retreat(Rules.RedeployCooldownTicks);

State.Pathfinder.Defeat(Rules.RedeployCooldownTicks);
```

- [ ] **Step 5: Migrate existing tests that intentionally redeploy**

Add this helper independently to `BattleSessionTests.cs` and `EmergencyRepairTests.cs`; do not create a production test hook:

```csharp
private static void AdvanceUntilRedeployReady(BattleSession session)
{
    int guard = session.Rules.RedeployCooldownTicks;
    while (session.State.Pathfinder.RemainingRedeployTicks > 0 && guard-- > 0)
        session.Tick();

    Assert.That(session.State.Pathfinder.RemainingRedeployTicks, Is.Zero,
        $"Cooldown did not finish at Tick {session.State.CurrentTick}.");
}
```

Call it immediately before the second `TryQueueDeploy` in these existing tests:

```text
BattleSessionTests.Retreat_AppliesAtomicallyRefundsFourReleasesBlocksAndAllowsSecondDeployment
BattleSessionTests.Tick_FirstLethalCounterattackStopsLaterAttackersReleasesAndMovesThem
BattleSessionTests.PathfinderLife_InitialRetreatAndRedeployUseApprovedState
EmergencyRepairTests.RetreatAndDefeatResetSkillStateAndTerminalTickDoesNotAdvanceIt
EmergencyRepairTests.RetreatDefeatRedeployAndNewSessionClearAllSkillRuntimeState
```

Update the two direct state transitions to preserve their original test intent while satisfying the new atomic signature:

```csharp
session.State.Pathfinder.Defeat(session.Rules.RedeployCooldownTicks);
```

The two sites are `EmergencyRepairPlayModeTests.DetailSkillStrip_ShowsStateAndQueuesHealingForTheNextTick` and `MinimalCombatPlayModeTests.Hud_ShowsPathfinderHitPointsAndDefeatState`.

In the existing Pathfinder-view recreation flow in `MinimalCombatPlayModeTests`, replace the CP-only wait with a bounded condition wait:

```csharp
int redeployGuard = session.Rules.RedeployCooldownTicks;
while ((session.State.CommandPoints < session.State.Pathfinder.NextDeploymentCost ||
        session.State.Pathfinder.RemainingRedeployTicks > 0) && redeployGuard-- > 0)
    session.Tick();
Assert.That(session.State.Pathfinder.RemainingRedeployTicks, Is.Zero,
    $"Cooldown did not finish at Tick {session.State.CurrentTick}.");
Assert.That(session.State.CommandPoints,
    Is.GreaterThanOrEqualTo(session.State.Pathfinder.NextDeploymentCost));
```

- [ ] **Step 6: Verify GREEN and commit the domain slice**

Wait for compilation to finish successfully, then run these serial jobs:

```text
EditMode  Bastion.Tests.EditMode.Battle.RedeploymentCooldownTests  -> 7/7
EditMode  Bastion.Tests.EditMode.Battle.BattleSessionTests         -> all pass
EditMode  Bastion.Tests.EditMode.Battle.EmergencyRepairTests       -> all pass
PlayMode  Bastion.Tests.PlayMode.EmergencyRepairPlayModeTests      -> all pass
PlayMode  Bastion.Tests.PlayMode.MinimalCombatPlayModeTests         -> all pass
```

Commit only the listed domain and migrated test files plus Unity-generated new metadata:

```powershell
git add -- Assets/Bastion/Gameplay/Battle/BattleRules.cs Assets/Bastion/Gameplay/Battle/BattleState.cs Assets/Bastion/Gameplay/Battle/BattleSession.cs Assets/Bastion/Tests/EditMode/Battle/RedeploymentCooldownTests.cs Assets/Bastion/Tests/EditMode/Battle/RedeploymentCooldownTests.cs.meta Assets/Bastion/Tests/EditMode/Battle/BattleSessionTests.cs Assets/Bastion/Tests/EditMode/Battle/EmergencyRepairTests.cs Assets/Bastion/Tests/PlayMode/EmergencyRepairPlayModeTests.cs Assets/Bastion/Tests/PlayMode/MinimalCombatPlayModeTests.cs
git commit -m "feat: resolve pathfinder redeployment cooldown"
```

## Task 2: Cooldown-Aware HUD And Placement Input

**Files:** create `RedeploymentCooldownPlayModeTests.cs`; modify `BattleHudPresenter.cs` and `DeploymentInputController.cs`.

- [ ] **Step 1: Write two RED PlayMode presentation tests**

Create `RedeploymentCooldownPlayModeTests.cs` with a disabled-root fixture that constructs one configured `BattleHudPresenter` and `DeploymentInputController`. The exact fixture appears below the tests; every temporary object is parented below one root.

Use these exact behavior tests:

```csharp
[UnityTest]
public IEnumerator RetreatCooldown_KeepsCardInspectableButNeverOpensPlacement()
{
    using (HudFixture fixture = CreateHudFixture())
    {
        BattleSession session = fixture.Session;
        Assert.That(session.TryQueueDeploy(
            session.Rules.DeploymentCell, GridDirection.West), Is.True);
        session.Tick();
        Assert.That(session.TryQueueRetreat(), Is.True);
        session.Tick();
        fixture.Refresh();

        Assert.That(fixture.CardStatus.text, Is.EqualTo("再部署中 12.0s"));
        Assert.That(fixture.Card.interactable, Is.True);
        fixture.Card.onClick.Invoke();
        Assert.That(fixture.OperatorDetail.activeSelf, Is.True);
        Assert.That(fixture.DetailStatus.text, Is.EqualTo("再部署中 12.0s"));
        AssertPlacementHidden(fixture);

        fixture.Input.BeginPlacement();
        AssertPlacementHidden(fixture);

        session.Tick();
        fixture.Refresh();
        Assert.That(session.State.Pathfinder.RemainingRedeployTicks, Is.EqualTo(359));
        Assert.That(fixture.CardStatus.text, Is.EqualTo("再部署中 12.0s"));

        AdvanceUntilRedeployReady(session);
        fixture.Refresh();
        fixture.Hud.CloseDetail();
        fixture.Card.onClick.Invoke();
        Assert.That(fixture.CardStatus.text, Is.EqualTo("可部署"));
        Assert.That(fixture.TileButton.gameObject.activeSelf, Is.True);
    }
    yield return null;
}

[UnityTest]
public IEnumerator DefeatCooldown_ShowsDefeatContextInDetailAndBlocksPlacement()
{
    using (HudFixture fixture = CreateHudFixture())
    {
        BattleSession session = fixture.Session;
        Assert.That(session.TryQueueDeploy(
            session.Rules.DeploymentCell, GridDirection.West), Is.True);
        session.Tick();
        session.State.Pathfinder.TakeDamage(session.State.Pathfinder.HitPoints);
        session.Tick();
        fixture.Refresh();

        Assert.That(fixture.CardStatus.text, Is.EqualTo("再部署中 12.0s"));
        fixture.Card.onClick.Invoke();
        Assert.That(fixture.DetailStatus.text,
            Is.EqualTo("已击倒 / 再部署中 12.0s"));
        AssertPlacementHidden(fixture);
    }
    yield return null;
}
```

The fixture assertions are concrete and reused by later tests:

```csharp
private static void AssertPlacementHidden(HudFixture fixture)
{
    Assert.That(fixture.TileButton.gameObject.activeSelf, Is.False);
    Assert.That(fixture.Highlight.activeSelf, Is.False);
    foreach (Button direction in fixture.DirectionButtons)
        Assert.That(direction.gameObject.activeSelf, Is.False);
}

private static void AdvanceUntilRedeployReady(BattleSession session)
{
    int guard = session.Rules.RedeployCooldownTicks;
    while (session.State.Pathfinder.RemainingRedeployTicks > 0 && guard-- > 0)
        session.Tick();
    Assert.That(session.State.Pathfinder.RemainingRedeployTicks, Is.Zero);
}
```

Use this concrete fixture and helper implementation below the tests:

```csharp
private static HudFixture CreateHudFixture()
{
    GameObject root = new GameObject("RedeploymentHudFixture");
    root.SetActive(false);
    BattleSession session = CreateSession();
    BattleHudPresenter hud = root.AddComponent<BattleHudPresenter>();
    DeploymentInputController input = root.AddComponent<DeploymentInputController>();

    Camera camera = CreateObject("Camera", root.transform).AddComponent<Camera>();
    camera.transform.SetPositionAndRotation(
        new Vector3(0f, 10f, 0f), Quaternion.Euler(90f, 0f, 0f));
    camera.orthographic = true;
    Transform deploymentTile = CreateObject("DeploymentTile", root.transform).transform;
    Float2 deploymentCenter = BattleGrid.GetWorldCenter(session.Rules.DeploymentCell);
    deploymentTile.position = new Vector3(deploymentCenter.X, 0f, deploymentCenter.Y);
    Button tileButton = CreateButton("DeploymentTileButton", root.transform);
    Button[] directions =
    {
        CreateButton("North", root.transform),
        CreateButton("East", root.transform),
        CreateButton("South", root.transform),
        CreateButton("West", root.transform)
    };
    GameObject highlight = CreateObject("Highlight", root.transform);
    GameObject[] previews =
    {
        CreateObject("RangePreview0", root.transform),
        CreateObject("RangePreview1", root.transform)
    };
    SetField(input, "tileButton", tileButton);
    SetField(input, "directionButtons", directions);
    SetField(input, "battleCamera", camera);
    SetField(input, "deploymentTile", deploymentTile);
    SetField(input, "highlight", highlight);
    SetField(input, "rangePreviews", previews);

    Transform hudRoot = CreateObject("HUD", root.transform).transform;
    Transform waveRoot = CreateObject("WaveStatus", hudRoot).transform;
    Text waveTitle = CreateText("WaveTitle", waveRoot);
    Text waveDetail = CreateText("WaveDetail", waveRoot);
    Image[] waveSegments =
    {
        CreateImage("WaveSegment_1", waveRoot),
        CreateImage("WaveSegment_2", waveRoot),
        CreateImage("WaveSegment_3", waveRoot)
    };
    Button card = CreateButton("Card", hudRoot);
    Text cardStatus = CreateText("Status", card.transform);
    Button retreat = CreateButton("Retreat", hudRoot);
    Button closeDetail = CreateButton("Close", hudRoot);
    Button dismissDetail = CreateButton("DetailDismissLayer", hudRoot);
    GameObject operatorDetail = CreateObject("OperatorDetail", hudRoot);
    GameObject cardSelection = CreateObject("Selection", card.transform);
    Text detailStatus = CreateText("Status", operatorDetail.transform);

    SetField(hud, "lifeLabel", CreateText("Life", hudRoot));
    SetField(hud, "progressLabel", CreateText("Progress", hudRoot));
    SetField(hud, "commandPointsLabel", CreateText("CommandPoints", hudRoot));
    SetField(hud, "deploymentCostLabel", CreateText("DeploymentCost", hudRoot));
    SetField(hud, "cardStatusLabel", cardStatus);
    SetField(hud, "cardButton", card);
    SetField(hud, "retreatButton", retreat);
    SetField(hud, "closeDetailButton", closeDetail);
    SetField(hud, "dismissDetailButton", dismissDetail);
    SetField(hud, "operatorDetail", operatorDetail);
    SetField(hud, "cardSelection", cardSelection);
    SetField(hud, "detailNameLabel", CreateText("Name", operatorDetail.transform));
    SetField(hud, "detailStatusLabel", detailStatus);
    SetField(hud, "detailCostLabel", CreateText("Cost", operatorDetail.transform));
    SetField(hud, "detailHitPointsLabel", CreateText("HitPoints", operatorDetail.transform));
    SetField(hud, "detailHitPointsFill", CreateImage("HitPointsFill", operatorDetail.transform));
    SetField(hud, "detailSkillNameLabel", CreateText("SkillName", operatorDetail.transform));
    SetField(hud, "detailSkillStatusLabel", CreateText("SkillStatus", operatorDetail.transform));
    SetField(hud, "detailSkillProgressFill", CreateImage("SkillFill", operatorDetail.transform));
    SetField(hud, "detailSkillButton", CreateButton("Activate", operatorDetail.transform));
    SetField(hud, "waveTitleLabel", waveTitle);
    SetField(hud, "waveDetailLabel", waveDetail);
    SetField(hud, "waveSegments", waveSegments);

    Assert.That(input.IsConfigured, Is.True);
    Assert.That(hud.IsConfigured, Is.True);
    root.SetActive(true);
    input.Bind(session, camera, deploymentTile);
    hud.Bind(session, input);
    return new HudFixture(root, hud, input, session, cardStatus, detailStatus,
        card, operatorDetail, tileButton, directions, highlight);
}

private static BattleSession CreateSession() =>
    BattleSession.CreateWithoutAutomaticWavesForTests(
        BattleRules.CreatePrototype(new BattlePath("redeployment-ui", new[]
        {
            PathNode.Move(new Float2(-6f, -0.75f)),
            PathNode.Move(new Float2(-1.5f, -0.75f)),
            PathNode.Stop(new Float2(-1.5f, -0.75f), 1f),
            PathNode.Move(new Float2(-0.75f, -0.75f)),
            PathNode.Move(new Float2(-0.75f, 0.75f)),
            PathNode.Move(new Float2(6f, 0.75f))
        })));

private static GameObject CreateObject(string name, Transform parent)
{
    var value = new GameObject(name);
    value.transform.SetParent(parent, false);
    return value;
}

private static Text CreateText(string name, Transform parent)
{
    Text value = new GameObject(name, typeof(RectTransform),
        typeof(CanvasRenderer), typeof(Text)).GetComponent<Text>();
    value.transform.SetParent(parent, false);
    return value;
}

private static Image CreateImage(string name, Transform parent)
{
    Image value = new GameObject(name, typeof(RectTransform),
        typeof(CanvasRenderer), typeof(Image)).GetComponent<Image>();
    value.transform.SetParent(parent, false);
    return value;
}

private static Button CreateButton(string name, Transform parent)
{
    Button value = new GameObject(name, typeof(RectTransform),
        typeof(CanvasRenderer), typeof(Image), typeof(Button)).GetComponent<Button>();
    value.transform.SetParent(parent, false);
    return value;
}

private static void SetField<T>(object target, string name, T value) =>
    target.GetType().GetField(name,
        BindingFlags.Instance | BindingFlags.NonPublic).SetValue(target, value);

private sealed class HudFixture : IDisposable
{
    public HudFixture(GameObject root, BattleHudPresenter hud,
        DeploymentInputController input, BattleSession session,
        Text cardStatus, Text detailStatus, Button card,
        GameObject operatorDetail, Button tileButton,
        Button[] directionButtons, GameObject highlight)
    {
        Root = root;
        Hud = hud;
        Input = input;
        Session = session;
        CardStatus = cardStatus;
        DetailStatus = detailStatus;
        Card = card;
        OperatorDetail = operatorDetail;
        TileButton = tileButton;
        DirectionButtons = directionButtons;
        Highlight = highlight;
    }

    public GameObject Root { get; }
    public BattleHudPresenter Hud { get; }
    public DeploymentInputController Input { get; }
    public BattleSession Session { get; }
    public Text CardStatus { get; }
    public Text DetailStatus { get; }
    public Button Card { get; }
    public GameObject OperatorDetail { get; }
    public Button TileButton { get; }
    public Button[] DirectionButtons { get; }
    public GameObject Highlight { get; }

    public void Refresh() => typeof(BattleHudPresenter).GetMethod(
        "Refresh", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(Hud, null);

    public void Dispose() => UnityEngine.Object.DestroyImmediate(Root);
}
```

Add `using System;`, `using System.Collections;`, `using System.Globalization;`,
`using System.IO;`, `using System.Reflection;`, the Bastion grid/math/time/battle/pathing/runtime namespaces,
NUnit, `UnityEngine`, `UnityEngine.SceneManagement`, `UnityEngine.TestTools`, and `UnityEngine.UI`.

- [ ] **Step 2: Run RED**

Run the new PlayMode class. Expected RED: card/detail still show `已击倒` or `可部署`, and `BeginPlacement()` exposes the tile while cooldown is positive. A fixture configuration failure is not the expected RED; correct the fixture until the assertions fail on cooldown behavior.

- [ ] **Step 3: Format both existing HUD surfaces from domain state**

In `BattleHudPresenter.Refresh()`, replace the single status expression with separate card/detail values:

```csharp
bool coolingDown = pathfinder.RemainingRedeployTicks > 0;
string redeployStatus = "再部署中 " +
    FormatRedeploySeconds(pathfinder.RemainingRedeployTicks) + "s";
string cardStatus = deployed ? "已部署" : coolingDown ? redeployStatus :
    affordable ? "可部署" : "部署点不足";
string detailStatus = defeated && coolingDown
    ? "已击倒 / " + redeployStatus
    : cardStatus;
```

Assign the two strings independently:

```csharp
cardStatusLabel.text = cardStatus;
detailStatusLabel.text = detailStatus;
```

Keep the card inspectable during cooldown, but add the cooldown guard before opening placement:

```csharp
if (!state.Pathfinder.IsDeployed &&
    state.Pathfinder.RemainingRedeployTicks == 0 &&
    state.CommandPoints >= state.Pathfinder.NextDeploymentCost)
{
    _deploymentInput.BeginPlacement();
}
```

Use the same invariant formatter style as wave time:

```csharp
private static string FormatRedeploySeconds(int ticks) =>
    (ticks / 30.0).ToString("0.0", CultureInfo.InvariantCulture);
```

- [ ] **Step 4: Centralize placement eligibility inside the input controller**

Add one private predicate:

```csharp
private bool CanBeginPlacement() =>
    _interactionEnabled && _session != null &&
    _session.State.Outcome == BattleOutcome.Running &&
    !_session.State.Pathfinder.IsDeployed &&
    _session.State.Pathfinder.RemainingRedeployTicks == 0;
```

Use it in all visual entry points so an already-open overlay disappears if cooldown begins:

```csharp
public void BeginPlacement()
{
    if (!CanBeginPlacement())
    {
        HideAll();
        return;
    }

    HideAll();
    ProjectPlacement();
    tileButton.gameObject.SetActive(true);
    highlight.SetActive(true);
}

private void Update()
{
    if (!IsConfigured) return;
    if (!CanBeginPlacement()) HideAll();
    else if (tileButton.gameObject.activeSelf) ProjectPlacement();
}

private void ShowDirections()
{
    if (!CanBeginPlacement())
    {
        HideAll();
        return;
    }
    for (int index = 0; index < directionButtons.Length; index++)
        directionButtons[index].gameObject.SetActive(true);
}

internal void ShowRange(GridDirection direction)
{
    if (!CanBeginPlacement())
    {
        HideRange();
        return;
    }
    GridCoord[] cells = _session.Rules.AttackRange.GetCells(
        _session.Rules.DeploymentCell, direction);
    for (int index = 0; index < rangePreviews.Length; index++)
    {
        var center = BattleGrid.GetWorldCenter(cells[index]);
        rangePreviews[index].transform.position =
            new Vector3(center.X, deploymentTile.position.y, center.Y);
        rangePreviews[index].SetActive(true);
    }
}
```

`ChooseDirection` continues to call `TryQueueDeploy`, so the domain remains the final authority even if a visual entry point is missed later.

- [ ] **Step 5: Verify GREEN and commit the presentation slice**

Run the new PlayMode class and `MinimalCombatPlayModeTests`. Expect the two new HUD tests and all existing HUD/input tests to pass with no Console warning or error.

```powershell
git add -- Assets/Bastion/Runtime/Battle/BattleHudPresenter.cs Assets/Bastion/Runtime/Battle/DeploymentInputController.cs Assets/Bastion/Tests/PlayMode/RedeploymentCooldownPlayModeTests.cs Assets/Bastion/Tests/PlayMode/RedeploymentCooldownPlayModeTests.cs.meta
git commit -m "feat: present redeployment cooldown in battle hud"
```

## Task 3: Pause, Speed, And Retry Integration

**Files:** modify `RedeploymentCooldownPlayModeTests.cs` and `MinimalCombatPlayModeTests.cs`.

- [ ] **Step 1: Write RED pause and speed tests**

Use the following helpers to create a 30 Hz `BattleRunner`, subscribe the session, and prepare exactly 360 cooldown Ticks:

Add these tests:

```csharp
[UnityTest]
public IEnumerator Pause_FreezesDomainAndDisplayedCooldownUntilResume()
{
    using (HudFixture fixture = CreateHudFixture())
    using (RunnerFixture runner = new RunnerFixture(fixture.Session))
    {
        PrepareCooldown(fixture.Session);
        fixture.Refresh();
        runner.Runner.SetPaused(true);
        long pausedTick = fixture.Session.State.CurrentTick;
        int pausedCooldown = fixture.Session.State.Pathfinder.RemainingRedeployTicks;
        string pausedText = fixture.CardStatus.text;

        yield return new WaitForSecondsRealtime(0.1f);
        fixture.Refresh();

        Assert.That(fixture.Session.State.CurrentTick, Is.EqualTo(pausedTick));
        Assert.That(fixture.Session.State.Pathfinder.RemainingRedeployTicks,
            Is.EqualTo(pausedCooldown));
        Assert.That(fixture.CardStatus.text, Is.EqualTo(pausedText));

        runner.Runner.SetPaused(false);
        yield return runner.WaitUntil(() =>
            fixture.Session.State.Pathfinder.RemainingRedeployTicks < pausedCooldown);
        fixture.Refresh();
        Assert.That(fixture.CardStatus.text, Is.Not.EqualTo(pausedText));
    }
}

[UnityTest]
public IEnumerator NormalAndFast_ConsumeTheSameThreeHundredSixtyTicksAndFastFinishesFirst()
{
    using (RunnerFixture normal = CreateCooldownRunner(BattleTimeScale.Normal))
    using (RunnerFixture fast = CreateCooldownRunner(BattleTimeScale.Fast))
    {
        long normalStartTick = normal.Session.State.CurrentTick;
        long fastStartTick = fast.Session.State.CurrentTick;
        float deadline = Time.realtimeSinceStartup + 15f;

        while ((normal.RedeployFinishedAt < 0f || fast.RedeployFinishedAt < 0f) &&
               Time.realtimeSinceStartup < deadline)
            yield return null;

        Assert.That(normal.RedeployFinishedAt, Is.GreaterThanOrEqualTo(0f), normal.Describe());
        Assert.That(fast.RedeployFinishedAt, Is.GreaterThanOrEqualTo(0f), fast.Describe());
        Assert.That(normal.RedeployFinishedTick - normalStartTick, Is.EqualTo(360));
        Assert.That(fast.RedeployFinishedTick - fastStartTick, Is.EqualTo(360));
        Assert.That(fast.RedeployFinishedAt, Is.LessThan(normal.RedeployFinishedAt));
    }
}
```

```csharp
private static void PrepareCooldown(BattleSession session)
{
    Assert.That(session.TryQueueDeploy(
        session.Rules.DeploymentCell, GridDirection.West), Is.True);
    session.Tick();
    Assert.That(session.TryQueueRetreat(), Is.True);
    session.Tick();
    Assert.That(session.State.Pathfinder.RemainingRedeployTicks, Is.EqualTo(360));
}

private static RunnerFixture CreateCooldownRunner(BattleTimeScale scale)
{
    BattleSession session = CreateSession();
    PrepareCooldown(session);
    var fixture = new RunnerFixture(session);
    fixture.Runner.SetScale(scale);
    return fixture;
}

private sealed class RunnerFixture : IDisposable
{
    private readonly Action<long, double> _tickHandler;

    public RunnerFixture(BattleSession session)
    {
        Session = session;
        Root = new GameObject("RedeploymentRunnerFixture");
        Runner = Root.AddComponent<BattleRunner>();
        Runner.Initialize(30);
        _tickHandler = OnTick;
        Runner.Tick += _tickHandler;
    }

    public GameObject Root { get; }
    public BattleRunner Runner { get; }
    public BattleSession Session { get; }
    public long RedeployFinishedTick { get; private set; } = -1L;
    public float RedeployFinishedAt { get; private set; } = -1f;

    private void OnTick(long tick, double _)
    {
        bool cooldownWasActive = Session.State.Pathfinder.RemainingRedeployTicks > 0;
        Session.Tick();
        if (cooldownWasActive && RedeployFinishedTick < 0L &&
            Session.State.Pathfinder.RemainingRedeployTicks == 0)
        {
            RedeployFinishedTick = Session.State.CurrentTick;
            RedeployFinishedAt = Time.realtimeSinceStartup;
        }
    }

    public IEnumerator WaitUntil(Func<bool> condition)
    {
        float deadline = Time.realtimeSinceStartup + 5f;
        while (!condition() && Time.realtimeSinceStartup < deadline)
            yield return null;
        Assert.That(condition(), Is.True, Describe());
    }

    public string Describe() =>
        $"runnerTick={Runner.CurrentTick}, sessionTick={Session.State.CurrentTick}, " +
        $"cooldown={Session.State.Pathfinder.RemainingRedeployTicks}, " +
        $"paused={Runner.IsPaused}, scale={Runner.CurrentScale}, " +
        $"outcome={Session.State.Outcome}";

    public void Dispose()
    {
        Runner.Tick -= _tickHandler;
        UnityEngine.Object.DestroyImmediate(Root);
    }
}
```

`WaitForSecondsRealtime(0.1f)` is valid only in the pause test because absence of advancement over real time is the behavior under test. Every completion wait still uses a state predicate plus a diagnostic deadline.

- [ ] **Step 2: Run RED, then confirm the existing runner makes the tests GREEN without runtime changes**

Run the new PlayMode class before changing production code. These tests are expected to pass once Task 1 is present because `BattleRunner` already owns pause and speed. If they fail, inspect whether the failure is a fixture subscription error or a real cooldown integration defect. Do not change `BattleRunner`, `BattleClock`, or the 360 value unless the evidence proves the approved architecture is wrong.

- [ ] **Step 3: Strengthen authored Retry evidence**

In `MinimalCombatPlayModeTests.AuthoredBattlePrototype_ConfirmedRetryCreatesFreshSingleBattle`, obtain the old session, deploy, and retreat before clicking Pause -> Retry -> Confirm. Wait for each observable condition with a five-second deadline:

```csharp
BattleSession oldSession = GetField<BattleSession>(oldInstaller, "_session");
Assert.That(oldInstaller.TryDeployForTests(GridDirection.West), Is.True);
yield return WaitForCondition(
    () => oldSession.State.Pathfinder.IsDeployed,
    () => $"Deploy did not apply at Tick {oldSession.State.CurrentTick}.");
Assert.That(oldSession.TryQueueRetreat(), Is.True);
yield return WaitForCondition(
    () => !oldSession.State.Pathfinder.IsDeployed &&
          oldSession.State.Pathfinder.RemainingRedeployTicks > 0,
    () => $"Retreat did not start cooldown at Tick {oldSession.State.CurrentTick}.");
```

If the file does not already expose that exact generic helper, add this local iterator instead of a fixed frame wait:

```csharp
private static IEnumerator WaitForCondition(Func<bool> condition, Func<string> diagnostic)
{
    float deadline = Time.realtimeSinceStartup + 5f;
    while (!condition() && Time.realtimeSinceStartup < deadline)
        yield return null;
    Assert.That(condition(), Is.True, diagnostic());
}
```

After the new Installer appears, keep every existing clean-wave assertion and add:

```csharp
Assert.That(oldSession.State.Pathfinder.RemainingRedeployTicks, Is.GreaterThan(0));
Assert.That(newSession.State.Pathfinder.RemainingRedeployTicks, Is.Zero);
```

- [ ] **Step 4: Verify and commit lifecycle integration**

Run serially:

```text
PlayMode  Bastion.Tests.PlayMode.RedeploymentCooldownPlayModeTests
PlayMode  Bastion.Tests.PlayMode.BattleRunnerPlayModeTests
PlayMode  Bastion.Tests.PlayMode.MinimalCombatPlayModeTests.AuthoredBattlePrototype_ConfirmedRetryCreatesFreshSingleBattle
```

```powershell
git add -- Assets/Bastion/Tests/PlayMode/RedeploymentCooldownPlayModeTests.cs Assets/Bastion/Tests/PlayMode/MinimalCombatPlayModeTests.cs
git commit -m "test: verify redeployment lifecycle timing"
```

## Task 4: Authored Retreat-To-Redeploy Vertical Slice

**Files:** modify `RedeploymentCooldownPlayModeTests.cs`; create the screenshot and generated `.meta`.

- [ ] **Step 1: Write the authored-scene PlayMode test**

Add this complete authored test and its diagnostic helpers:

```csharp
[UnityTest]
public IEnumerator AuthoredBootstrap_RetreatCooldownRedeployAndReachExistingVictory()
{
    const string screenshotPath =
        "Assets/Screenshots/phase-2i-redeployment-cooldown.png";
    foreach (BattlePrototypeInstaller installer in
             UnityEngine.Object.FindObjectsOfType<BattlePrototypeInstaller>())
        UnityEngine.Object.Destroy(installer.gameObject);
    foreach (GameBootstrap bootstrap in
             UnityEngine.Object.FindObjectsOfType<GameBootstrap>())
        UnityEngine.Object.Destroy(bootstrap.gameObject);
    if (File.Exists(screenshotPath)) File.Delete(screenshotPath);
    yield return null;

    SceneManager.LoadScene("Bootstrap", LoadSceneMode.Single);
    float loadDeadline = Time.realtimeSinceStartup + 5f;
    while ((SceneManager.GetActiveScene().name != "BattlePrototype" ||
            UnityEngine.Object.FindObjectOfType<BattlePrototypeInstaller>() == null) &&
           Time.realtimeSinceStartup < loadDeadline)
        yield return null;

    BattlePrototypeInstaller installer =
        UnityEngine.Object.FindObjectOfType<BattlePrototypeInstaller>();
    BattleRunner runner = UnityEngine.Object.FindObjectOfType<BattleRunner>();
    Assert.That(SceneManager.GetActiveScene().name, Is.EqualTo("BattlePrototype"));
    Assert.That(installer, Is.Not.Null);
    Assert.That(installer.enabled, Is.True);
    Assert.That(runner, Is.Not.Null);
    Assert.That(runner.IsInitialized, Is.True);
    Assert.That(runner.IsFaulted, Is.False);
    BattleSession session = GetField<BattleSession>(installer, "_session");
    Assert.That(session, Is.Not.Null);

    Screen.SetResolution(1920, 1080, false);
    float resolutionDeadline = Time.realtimeSinceStartup + 3f;
    while ((Screen.width != 1920 || Screen.height != 1080) &&
           Time.realtimeSinceStartup < resolutionDeadline)
        yield return null;
    Assert.That(Screen.width, Is.EqualTo(1920));
    Assert.That(Screen.height, Is.EqualTo(1080));

    runner.SetScale(BattleTimeScale.Fast);
    Assert.That(installer.TryDeployForTests(GridDirection.West), Is.True);
    float deployDeadline = Time.realtimeSinceStartup + 5f;
    while (!session.State.Pathfinder.IsDeployed &&
           session.State.Outcome == BattleOutcome.Running &&
           Time.realtimeSinceStartup < deployDeadline)
        yield return null;
    Assert.That(session.State.Pathfinder.IsDeployed, Is.True,
        DescribeBattle(runner, session));

    Assert.That(session.TryQueueRetreat(), Is.True);
    float retreatDeadline = Time.realtimeSinceStartup + 5f;
    while ((session.State.Pathfinder.IsDeployed ||
            session.State.Pathfinder.RemainingRedeployTicks == 0) &&
           session.State.Outcome == BattleOutcome.Running &&
           Time.realtimeSinceStartup < retreatDeadline)
        yield return null;
    Assert.That(session.State.Pathfinder.RemainingRedeployTicks, Is.GreaterThan(0),
        DescribeBattle(runner, session));

    runner.SetPaused(true);
    Canvas canvas = UnityEngine.Object.FindObjectOfType<Canvas>();
    Assert.That(canvas, Is.Not.Null);
    Text cardStatus = canvas.transform.Find(
        "HUD/CommandDock/Card/Status")?.GetComponent<Text>();
    Text detailStatus = canvas.transform.Find(
        "HUD/OperatorDetail/Body/Status")?.GetComponent<Text>();
    Button card = canvas.transform.Find(
        "HUD/CommandDock/Card")?.GetComponent<Button>();
    Assert.That(cardStatus, Is.Not.Null);
    Assert.That(detailStatus, Is.Not.Null);
    Assert.That(card, Is.Not.Null);
    card.onClick.Invoke();
    yield return null;

    double shownSeconds = session.State.Pathfinder.RemainingRedeployTicks / 30.0;
    string expectedCard = "\u518d\u90e8\u7f72 " +
        shownSeconds.ToString("0.0", CultureInfo.InvariantCulture) + "s";
    Assert.That(cardStatus.text, Is.EqualTo(expectedCard));
    Assert.That(detailStatus.text, Is.EqualTo(expectedCard));
    Canvas.ForceUpdateCanvases();
    DateTime screenshotRequestUtc = DateTime.UtcNow;
    ScreenCapture.CaptureScreenshot(screenshotPath);
    runner.SetPaused(false);

    float cooldownDeadline = Time.realtimeSinceStartup + 10f;
    while (session.State.Pathfinder.RemainingRedeployTicks > 0 &&
           session.State.Outcome == BattleOutcome.Running &&
           Time.realtimeSinceStartup < cooldownDeadline)
        yield return null;
    Assert.That(session.State.Pathfinder.RemainingRedeployTicks, Is.Zero,
        DescribeBattle(runner, session));
    Assert.That(session.State.Outcome, Is.EqualTo(BattleOutcome.Running),
        DescribeBattle(runner, session));
    Assert.That(session.State.CommandPoints,
        Is.GreaterThanOrEqualTo(session.State.Pathfinder.NextDeploymentCost));

    Assert.That(installer.TryDeployForTests(GridDirection.West), Is.True);
    float redeployDeadline = Time.realtimeSinceStartup + 5f;
    while (!session.State.Pathfinder.IsDeployed &&
           session.State.Outcome == BattleOutcome.Running &&
           Time.realtimeSinceStartup < redeployDeadline)
        yield return null;
    Assert.That(session.State.Pathfinder.IsDeployed, Is.True,
        DescribeBattle(runner, session));
    Assert.That(session.State.Pathfinder.DeploymentCount, Is.EqualTo(2));

    bool queuedSkill = false;
    float outcomeDeadline = Time.realtimeSinceStartup + 45f;
    while (session.State.Outcome == BattleOutcome.Running &&
           Time.realtimeSinceStartup < outcomeDeadline)
    {
        if (!queuedSkill && session.State.Pathfinder.IsDeployed &&
            session.State.Pathfinder.Skill.Lifecycle == SkillLifecycleState.Ready &&
            session.State.Pathfinder.HitPoints < session.State.Pathfinder.MaxHitPoints)
        {
            queuedSkill = session.TryQueueSkillActivation();
        }
        yield return null;
    }

    Assert.That(session.State.Outcome, Is.EqualTo(BattleOutcome.Victory),
        DescribeBattle(runner, session));
    Assert.That(session.State.WavePhase, Is.EqualTo(WavePhase.Completed));
    Assert.That(session.State.SpawnedEnemyCount, Is.EqualTo(7));
    Assert.That(session.State.SettledEnemyCount, Is.EqualTo(7));
    Assert.That(session.State.Life, Is.GreaterThan(0));
    Assert.That(runner.IsFaulted, Is.False);

    float screenshotDeadline = Time.realtimeSinceStartup + 3f;
    while ((!File.Exists(screenshotPath) ||
            File.GetLastWriteTimeUtc(screenshotPath) < screenshotRequestUtc) &&
           Time.realtimeSinceStartup < screenshotDeadline)
        yield return null;
    Assert.That(File.Exists(screenshotPath), Is.True);
    Assert.That(File.GetLastWriteTimeUtc(screenshotPath),
        Is.GreaterThanOrEqualTo(screenshotRequestUtc));

    UnityEngine.Object.Destroy(installer.gameObject);
    GameBootstrap cleanupBootstrap =
        UnityEngine.Object.FindObjectOfType<GameBootstrap>();
    if (cleanupBootstrap != null)
        UnityEngine.Object.Destroy(cleanupBootstrap.gameObject);
    yield return null;
}

private static T GetField<T>(BattlePrototypeInstaller installer, string name) =>
    (T)typeof(BattlePrototypeInstaller).GetField(name,
        BindingFlags.Instance | BindingFlags.NonPublic).GetValue(installer);

private static string DescribeBattle(BattleRunner runner, BattleSession session)
{
    PathfinderRuntimeState pathfinder = session.State.Pathfinder;
    return $"runnerTick={runner?.CurrentTick}, sessionTick={session.State.CurrentTick}, " +
        $"cooldown={pathfinder.RemainingRedeployTicks}, deployed={pathfinder.IsDeployed}, " +
        $"hp={pathfinder.HitPoints}/{pathfinder.MaxHitPoints}, cp={session.State.CommandPoints}, " +
        $"phase={session.State.WavePhase}, wave={session.State.CurrentWaveIndex}, " +
        $"spawned={session.State.SpawnedEnemyCount}, settled={session.State.SettledEnemyCount}, " +
        $"life={session.State.Life}, outcome={session.State.Outcome}";
}
```

- [ ] **Step 2: Run the authored RED/GREEN loop**

The authored test is RED before Tasks 1-2. After implementation it must reach Victory without relaxing the cooldown, changing waves, manually adding CP, mutating life, moving enemies, or changing damage. If the exact legal path loses, report the observed Tick/life/wave/enemy/cooldown state to Sol; that is a real acceptance conflict and must not be hidden by test-only combat mutations.

- [ ] **Step 3: Inspect the screenshot and runtime health**

Open `Assets/Screenshots/phase-2i-redeployment-cooldown.png` and confirm at 1920x1080:

- the existing card remains compact and shows a readable `再部署中 x.xs`;
- the left detail panel is open and shows the same state;
- tile/facing/range placement controls are absent;
- no text clipping, overlap, blue/orange residue, missing font glyph, or unexpected pink shader is visible.

Run scene validation, missing-reference validation, missing-script validation, shader-error validation, then clear Console and rerun only the authored smoke. Console must contain zero new warnings/errors afterward; the five existing duplicate-name Info entries remain non-blocking.

- [ ] **Step 4: Commit authored evidence**

```powershell
git add -- Assets/Bastion/Tests/PlayMode/RedeploymentCooldownPlayModeTests.cs Assets/Screenshots/phase-2i-redeployment-cooldown.png Assets/Screenshots/phase-2i-redeployment-cooldown.png.meta
git commit -m "test: verify authored redeployment cooldown loop"
```

## Task 5: Full Verification And Factual Handoff

**Files:** create `docs/progress/2026-08-14-phase-2i-redeployment-cooldown.md`; modify only test/runtime files if a reproducible release blocker appears.

- [ ] **Step 1: Run focused and dependent regressions serially**

Run and record terminal job IDs/counts for:

```text
EditMode  RedeploymentCooldownTests               expected 7/7
EditMode  BattleSessionTests                      expected all pass
EditMode  EmergencyRepairTests                    expected all pass
PlayMode  RedeploymentCooldownPlayModeTests       expected 5/5
PlayMode  BattleRunnerPlayModeTests               expected all pass
PlayMode  MinimalCombatPlayModeTests              expected all pass
PlayMode  EmergencyRepairPlayModeTests            expected all pass
PlayMode  WaveRhythmPlayModeTests                 expected all pass
```

Do not start another Test Runner job until the current job is terminal.

- [ ] **Step 2: Run full suites and static checks**

Run full EditMode and then full PlayMode. With exactly seven new EditMode tests and five new PlayMode tests, expected totals are `380/380` and `81/81`; if Unity discovers another legitimate test count, report the discovered total rather than forcing these numbers.

Then run:

```powershell
git diff --check
rg -n "WaitForSeconds\(|WaitForSecondsRealtime\(|Task\.Delay|Thread\.Sleep" Assets/Bastion/Tests Assets/Bastion/Runtime Assets/Bastion/Gameplay --glob '*.cs'
git status --short
```

Inspect each changed/new wait. The pause test's short realtime observation is allowed because frozen real time is the tested behavior; completion waits must all use predicates.

- [ ] **Step 3: Write the factual progress and review ledger**

Create `docs/progress/2026-08-14-phase-2i-redeployment-cooldown.md` with these exact sections:

```markdown
# Phase 2I Redeployment Cooldown - Verification Evidence

## Progressive Review Status
- Status: `Not started`
- Round 1 (behavior and principles): Pending Sol review
- Round 2 (Bastion implementation and key code): Pending Sol review
- Round 3 (real bugs, evidence, trade-offs): Pending Sol review
- Round 4 (teach-back and career evidence): Pending Sol review
- Final consolidated owner-facing review: Pending Sol review
- Question budget: 0 / 2

## Player-Visible Result
## Principle Walkthrough
## Engineering Story
## Key Code Reading
## Real Bugs And Judgment
## 30-60 Second Interview Version
## Owner Contribution Boundary
## Resume Material
## Verification Evidence
## Intentional Limits
## Deferred Risks
## Plan Deviations
```

Populate every factual line from the actual diff, job result, validation response, Console result, and screenshot. Keep each new technical term in the review topic ledger as `Not taught`; define it in plain Chinese only when Sol first uses it with the owner. Do not mark any review round complete from implementation evidence alone.

The honest architecture claim is: the owner approved a fixed-Tick cooldown decision; AI-assisted implementation placed authoritative timing in pure C# domain state, kept HUD/input one-way, and verified pause/speed/retry plus an authored redeploy loop. Do not claim a generic unit framework, production balance, live-service data pipeline, or independently handwritten implementation.

- [ ] **Step 4: Commit verification evidence without unrelated files**

```powershell
git add -- docs/progress/2026-08-14-phase-2i-redeployment-cooldown.md
git commit -m "docs: record phase 2i verification evidence"
```

Report the branch, ordered Phase 2I commits, compile result, every job ID/count, scene/reference/script/shader/Console results, screenshot path, deviations, and unchanged pre-existing dirty files. Do not push.

## Task 6: Sol Review, Beginner Review, And Cost Settlement

**Owner:** original Sol task after Terra hands back Tasks 1-5.

- [ ] **Step 1: Perform an independent final diff review**

Read every Phase 2I commit and verify Tick order, the `1 -> 0` boundary, command non-mutation, input overlay closure, no view-side timer, atomic retry reset, and no scope expansion. Reproduce any finding before changing code; add a failing regression test before a fix.

- [ ] **Step 2: Re-run release gates after any Sol change**

At minimum rerun compile, the two Phase 2I focused classes, affected dependent class, authored smoke, Console check, and `git diff --check`. If Sol changes shared domain or HUD behavior, rerun full EditMode and PlayMode.

- [ ] **Step 3: Conduct the four separate beginner review rounds**

Use the persisted ledger and give the owner one response opportunity after each round:

1. visible retreat/defeat/cooldown behavior and why 360 fixed Ticks differ from 12 guessed seconds;
2. `BattleRules -> BattleSession -> BattleState -> HUD/input` data flow, reading no more than 20 code lines;
3. at least two real implementation bugs as symptom -> cause -> fix -> regression evidence, plus pause/speed trade-off and intentional limits;
4. one owner teach-back, interview wording, honest contribution boundary, resume line, and portfolio screenshot.

Explain a term in plain Chinese only on its first actual use in this module. Do not mechanically repeat `RED test` or `regression test`; define whichever unfamiliar term is needed for the current reasoning.

- [ ] **Step 4: Send the consolidated review and settle cost once**

After all four rounds, send one no-new-concepts consolidated Phase 2I review comparable to Phase 2B and mark the ledger accurately. Ask once for the owner's current cumulative RMB bill, update `docs/progress/project-cost-budget.md` only from that reported number, and label the cost as a combined Phase 2H+2I delta unless the owner provides the missing Phase 2H boundary. Make a focused local docs commit. Phase 2H's deferred review remains a separate pending obligation.

---

## Terra Handoff Boundary

Terra stops after Task 5 and returns evidence. It must not perform Task 6, mark any owner review complete, push, redesign the cooldown, change the 360-Tick value, add a generic unit/cooldown framework, or relax a failing authored path. If implementation contradicts the approved specification, the authored legal path cannot reach the expected outcome, two fix attempts fail, or tests and runtime disagree, stop and return the exact evidence to Sol.
