# Phase 2D CP Deployment And Retreat Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Add a deterministic CP-backed Pathfinder deployment, retreat, refund, and redeployment loop with an original Bastion command dock anchored at the bottom-right.

**Architecture:** Keep all CP, cost, deployment, retreat, and block-release truth inside the 30 Hz pure C# `BattleSession`. `BattleHudPresenter` reads state and submits commands only; `BattlePrototypeInstaller` synchronizes the Pathfinder View from `IsDeployed`; the existing Editor Builder owns the authored UGUI hierarchy.

**Tech Stack:** Unity 2022.3 LTS, C#, UGUI legacy `Text`, pure C# domain state, NUnit EditMode/PlayMode tests, Unity Test Runner, UnitySkills local REST API.

---

## Scope And File Map

- Modify `Assets/Bastion/Gameplay/Battle/BattleRules.cs`: add fixed CP and deployment-cost rules.
- Modify `Assets/Bastion/Gameplay/Battle/BattleState.cs`: store CP and Pathfinder deployment history.
- Modify `Assets/Bastion/Gameplay/Battle/BattleSession.cs`: queue/apply retreat, recover CP, deduct/refund CP, and release blocks.
- Modify `Assets/Bastion/Tests/EditMode/Battle/BattleSessionTests.cs`: lock CP timing, command atomicity, refund, block release, and second deployment.
- Modify `Assets/Bastion/Runtime/Battle/BattleHudPresenter.cs`: display CP/cost/status and submit retreat.
- Modify `Assets/Bastion/Editor/Battle/BattlePrototypeBuilder.cs`: author the bottom-right `CommandDock` and serialize HUD references.
- Modify `Assets/Bastion/Tests/EditMode/Battle/BattlePrototypeBuilderTests.cs`: lock the authored layout and idempotence contract.
- Modify `Assets/Bastion/Runtime/Enemies/BattlePrototypeInstaller.cs`: remove and recreate the Pathfinder View from domain deployment state.
- Modify `Assets/Bastion/Tests/PlayMode/MinimalCombatPlayModeTests.cs`: verify HUD behavior and View lifecycle.
- Modify generated `Assets/Bastion/Scenes/BattlePrototype.unity`: rebuild through the existing Builder.
- Create `Assets/Screenshots/phase-2d-cp-retreat.png` and `.meta`: retain 16:9 runtime evidence.
- Create `docs/progress/2026-08-04-phase-2d-cp-retreat.md`: retain verification and internship evidence.

Do not modify asmdefs, packages, prefabs, enemy movement, hit-feedback animation, material restoration, or unrelated dirty files.

### Task 1: CP Recovery And Paid Deployment

**Files:**
- Modify: `Assets/Bastion/Tests/EditMode/Battle/BattleSessionTests.cs:23-39`
- Modify: `Assets/Bastion/Gameplay/Battle/BattleRules.cs:10-41`
- Modify: `Assets/Bastion/Gameplay/Battle/BattleState.cs:42-82`
- Modify: `Assets/Bastion/Gameplay/Battle/BattleSession.cs:10-75`

- [ ] **Step 1: Add failing CP and deployment-cost tests**

Add these tests beside the existing deployment test:

```csharp
[Test]
public void Tick_RecoversOneCommandPointEveryThirtyTicksAndStopsAtCap()
{
    BattleSession session = CreateSession();
    Assert.That(session.State.CommandPoints, Is.EqualTo(10));

    for (int index = 0; index < 29; index++) session.Tick();
    Assert.That(session.State.CommandPoints, Is.EqualTo(10));
    session.Tick();
    Assert.That(session.State.CommandPoints, Is.EqualTo(11));

    session.State.CommandPoints = 99;
    for (int index = 0; index < 30; index++) session.Tick();
    Assert.That(session.State.CommandPoints, Is.EqualTo(99));
}

[Test]
public void TryQueueDeploy_DeductsEightOnNextTickAndExposesSecondCost()
{
    BattleSession session = CreateSession();
    Assert.That(session.State.Pathfinder.NextDeploymentCost, Is.EqualTo(8));
    Assert.That(session.TryQueueDeploy(session.Rules.DeploymentCell, GridDirection.West), Is.True);
    Assert.That(session.State.CommandPoints, Is.EqualTo(10));

    session.Tick();

    Assert.That(session.State.CommandPoints, Is.EqualTo(2));
    Assert.That(session.State.Pathfinder.IsDeployed, Is.True);
    Assert.That(session.State.Pathfinder.LastDeploymentCost, Is.EqualTo(8));
    Assert.That(session.State.Pathfinder.NextDeploymentCost, Is.EqualTo(12));
}
```

- [ ] **Step 2: Run the two tests and verify RED**

Run through UnitySkills `test_run_by_name` in EditMode:

```text
Bastion.Tests.EditMode.Battle.BattleSessionTests.Tick_RecoversOneCommandPointEveryThirtyTicksAndStopsAtCap
Bastion.Tests.EditMode.Battle.BattleSessionTests.TryQueueDeploy_DeductsEightOnNextTickAndExposesSecondCost
```

Expected: compilation or test failure because CP and cost properties do not exist.

- [ ] **Step 3: Add fixed rules and persistent state**

In `BattleRules`, add constructor assignments and read-only properties:

```csharp
InitialCommandPoints = 10;
MaxCommandPoints = 99;
CommandPointRecoveryIntervalTicks = 30;
PathfinderBaseDeploymentCost = 8;

public int InitialCommandPoints { get; }
public int MaxCommandPoints { get; }
public int CommandPointRecoveryIntervalTicks { get; }
public int PathfinderBaseDeploymentCost { get; }

public int GetPathfinderDeploymentCost(int completedDeployments)
{
    if (completedDeployments < 0)
        throw new ArgumentOutOfRangeException(nameof(completedDeployments));
    if (completedDeployments == 0) return PathfinderBaseDeploymentCost;
    if (completedDeployments == 1) return PathfinderBaseDeploymentCost * 3 / 2;
    return PathfinderBaseDeploymentCost * 2;
}
```

Initialize `BattleState.CommandPoints` from the rules and construct Pathfinder state with its first cost:

```csharp
CommandPoints = rules.InitialCommandPoints;
Pathfinder = new PathfinderRuntimeState(rules.GetPathfinderDeploymentCost(0));

public int CommandPoints { get; internal set; }
```

Extend `PathfinderRuntimeState`:

```csharp
internal PathfinderRuntimeState(int nextDeploymentCost)
{
    NextDeploymentCost = nextDeploymentCost;
}

public int DeploymentCount { get; private set; }
public int LastDeploymentCost { get; private set; }
public int NextDeploymentCost { get; private set; }

internal void Deploy(GridCoord cell, GridDirection facing, long nextAttackTick,
    int paidCost, int nextDeploymentCost)
{
    Cell = cell;
    Facing = facing;
    NextAttackTick = nextAttackTick;
    LastDeploymentCost = paidCost;
    DeploymentCount++;
    NextDeploymentCost = nextDeploymentCost;
    IsDeployed = true;
}
```

- [ ] **Step 4: Recover CP and atomically deduct the queued cost**

Store the accepted cost in `PendingDeployment`, reject insufficient CP, and call recovery before deployment and spawning:

```csharp
int cost = State.Pathfinder.NextDeploymentCost;
if (State.CommandPoints < cost)
    return false;
_pendingDeployment = new PendingDeployment(cell, direction, cost);
```

Extend the pending value with the immutable accepted cost:

```csharp
public PendingDeployment(GridCoord cell, GridDirection direction, int cost)
{
    Cell = cell;
    Direction = direction;
    Cost = cost;
}

public int Cost { get; }
```

Then add:

```csharp
private void RecoverCommandPoints()
{
    if (State.CurrentTick % Rules.CommandPointRecoveryIntervalTicks == 0 &&
        State.CommandPoints < Rules.MaxCommandPoints)
        State.CommandPoints++;
}

private void ApplyDeployment()
{
    if (!_pendingDeployment.HasValue) return;
    PendingDeployment deployment = _pendingDeployment.Value;
    State.CommandPoints -= deployment.Cost;
    int nextCost = Rules.GetPathfinderDeploymentCost(
        State.Pathfinder.DeploymentCount + 1);
    State.Pathfinder.Deploy(deployment.Cell, deployment.Direction,
        State.CurrentTick, deployment.Cost, nextCost);
    _pendingDeployment = null;
}
```

The `Tick()` prefix becomes:

```csharp
State.CurrentTick++;
_tickResults.Clear();
RecoverCommandPoints();
ApplyDeployment();
SpawnScheduledEnemy();
```

- [ ] **Step 5: Re-run focused tests and the existing timely-deployment test**

Expected: all three pass; first deployment still wins because initial CP is sufficient.

- [ ] **Step 6: Commit the paid-deployment slice**

```bash
git add -- Assets/Bastion/Gameplay/Battle/BattleRules.cs Assets/Bastion/Gameplay/Battle/BattleState.cs Assets/Bastion/Gameplay/Battle/BattleSession.cs Assets/Bastion/Tests/EditMode/Battle/BattleSessionTests.cs
git commit -m "feat: charge cp for pathfinder deployment"
```

### Task 2: Atomic Retreat, Refund, And Redeployment

**Files:**
- Modify: `Assets/Bastion/Tests/EditMode/Battle/BattleSessionTests.cs`
- Modify: `Assets/Bastion/Gameplay/Battle/BattleState.cs`
- Modify: `Assets/Bastion/Gameplay/Battle/BattleSession.cs`

- [ ] **Step 1: Add the failing retreat/redeployment test**

```csharp
[Test]
public void Retreat_RefundsReleasesBlocksAndAllowsSecondDeploymentAtTwelve()
{
    BattleSession session = CreateSession();
    Assert.That(session.TryQueueDeploy(session.Rules.DeploymentCell, GridDirection.West), Is.True);
    session.Tick();
    BattleEnemy enemy = session.State.Enemies[0];
    session.SetProgressForTests(enemy.Sequence, 3, 0.0);
    session.BlockForTests(enemy.Sequence);
    Float2 blockedPosition = enemy.Position;

    Assert.That(session.TryQueueRetreat(), Is.True);
    Assert.That(session.TryQueueRetreat(), Is.False);
    session.Tick();

    Assert.That(session.State.Pathfinder.IsDeployed, Is.False);
    Assert.That(session.State.CommandPoints, Is.EqualTo(6));
    Assert.That(enemy.IsBlocked, Is.False);
    Assert.That(enemy.Position, Is.Not.EqualTo(blockedPosition));
    Assert.That(session.State.Pathfinder.NextDeploymentCost, Is.EqualTo(12));

    while (session.State.CommandPoints < 12) session.Tick();
    Assert.That(session.TryQueueDeploy(session.Rules.DeploymentCell, GridDirection.North), Is.True);
    session.Tick();
    Assert.That(session.State.Pathfinder.IsDeployed, Is.True);
    Assert.That(session.State.Pathfinder.Facing, Is.EqualTo(GridDirection.North));
    Assert.That(session.State.CommandPoints, Is.EqualTo(0));
}
```

- [ ] **Step 2: Run the test and verify RED**

Expected: compile failure because `TryQueueRetreat` does not exist.

- [ ] **Step 3: Add retreat state transition and command gate**

In `PathfinderRuntimeState`:

```csharp
internal void Retreat()
{
    IsDeployed = false;
}
```

In `BattleSession`:

```csharp
private bool _pendingRetreat;

public bool TryQueueRetreat()
{
    if (State.Outcome != BattleOutcome.Running ||
        !State.Pathfinder.IsDeployed || _pendingRetreat || _pendingDeployment.HasValue)
        return false;
    _pendingRetreat = true;
    return true;
}
```

Also reject deployment while `_pendingRetreat` is true.

Insert `ApplyRetreat()` between recovery and deployment in `Tick()`:

```csharp
RecoverCommandPoints();
ApplyRetreat();
ApplyDeployment();
```

- [ ] **Step 4: Apply refund and release every block before movement**

```csharp
private void ApplyRetreat()
{
    if (!_pendingRetreat) return;

    int refund = Math.Min(
        State.Pathfinder.LastDeploymentCost / 2,
        Rules.PathfinderBaseDeploymentCost);
    State.CommandPoints = Math.Min(Rules.MaxCommandPoints,
        State.CommandPoints + refund);
    State.Pathfinder.Retreat();
    for (int index = 0; index < State.Enemies.Count; index++)
        State.Enemies[index].IsBlocked = false;
    _pendingRetreat = false;
}
```

- [ ] **Step 5: Run the focused test and full `BattleSessionTests`**

Expected: all BattleSession tests pass; no existing victory/defeat invariant regresses.

- [ ] **Step 6: Commit the retreat domain slice**

```bash
git add -- Assets/Bastion/Gameplay/Battle/BattleState.cs Assets/Bastion/Gameplay/Battle/BattleSession.cs Assets/Bastion/Tests/EditMode/Battle/BattleSessionTests.cs
git commit -m "feat: add atomic pathfinder retreat"
```

### Task 3: Bottom-Right Command Dock And HUD Behavior

**Files:**
- Modify: `Assets/Bastion/Tests/PlayMode/MinimalCombatPlayModeTests.cs:40-198,856-880`
- Modify: `Assets/Bastion/Runtime/Battle/BattleHudPresenter.cs`
- Modify: `Assets/Bastion/Tests/EditMode/Battle/BattlePrototypeBuilderTests.cs:56-410`
- Modify: `Assets/Bastion/Editor/Battle/BattlePrototypeBuilder.cs:267-355,422-495`
- Modify generated: `Assets/Bastion/Scenes/BattlePrototype.unity`

- [ ] **Step 1: Extend the PlayMode HUD test first**

Create and assign `cp`, `cost`, `cardStatus`, and `retreat` controls in `CardTileAndWestButtons_DeployPathfinderOnNextTick`, then add:

```csharp
Assert.That(cp.text, Is.EqualTo("10"));
Assert.That(cost.text, Is.EqualTo("8"));
Assert.That(cardStatus.text, Is.EqualTo("PATHFINDER"));
Assert.That(retreat.gameObject.activeSelf, Is.False);
// After deployment Tick and one rendered frame:
Assert.That(cp.text, Is.EqualTo("2"));
Assert.That(cost.text, Is.EqualTo("12"));
Assert.That(cardStatus.text, Is.EqualTo("ON FIELD"));
Assert.That(retreat.gameObject.activeSelf, Is.True);
```

Update all HUD fixtures through one helper:

```csharp
private static void ConfigureHud(BattleHudPresenter hud, Button card, Button retreat,
    Text life, Text progress, Text outcome, Text cp, Text cost, Text cardStatus)
{
    SetField(hud, "cardButton", card);
    SetField(hud, "retreatButton", retreat);
    SetField(hud, "lifeLabel", life);
    SetField(hud, "progressLabel", progress);
    SetField(hud, "outcomeLabel", outcome);
    SetField(hud, "commandPointsLabel", cp);
    SetField(hud, "deploymentCostLabel", cost);
    SetField(hud, "cardStatusLabel", cardStatus);
}
```

- [ ] **Step 2: Run the HUD test and verify RED**

Expected: missing serialized fields or incorrect labels.

- [ ] **Step 3: Implement HUD state reading and retreat command submission**

Add serialized fields, include them in `IsConfigured`, register/unregister the retreat listener, and refresh with:

```csharp
commandPointsLabel.text = state.CommandPoints.ToString();
deploymentCostLabel.text = state.Pathfinder.NextDeploymentCost.ToString();
cardStatusLabel.text = state.Pathfinder.IsDeployed ? "ON FIELD" : "PATHFINDER";
bool battleRunning = state.Outcome == BattleOutcome.Running;
cardButton.interactable = battleRunning && !state.Pathfinder.IsDeployed &&
    state.CommandPoints >= state.Pathfinder.NextDeploymentCost;
retreatButton.gameObject.SetActive(battleRunning && state.Pathfinder.IsDeployed);
retreatButton.interactable = battleRunning && state.Pathfinder.IsDeployed;
```

The click handler is only:

```csharp
private void Retreat()
{
    _session?.TryQueueRetreat();
}
```

- [ ] **Step 4: Add the failing Builder contract for the dock**

Assert this hierarchy and geometry after two Builder populations:

```text
HUD/CommandDock                         280 x 116, bottom-right, (-24, 24)
HUD/CommandDock/CP                      80 x 72, bottom-left
HUD/CommandDock/Card                    192 x 72, x = 88
HUD/CommandDock/Card/Cost/Value         "8"
HUD/CommandDock/Card/Label              "PATHFINDER"
HUD/CommandDock/Retreat                 112 x 36, x = 168, y = 80
```

Use `GetCanvasLocalRect` to assert `CommandDock` does not overlap `StatusBar` or `Outcome`, and assert the `BattleHudPresenter` serialized references point to the authored Value/Label/Button components.

- [ ] **Step 5: Run the Builder contract and verify RED**

Expected: `CommandDock` is missing and the old Card is still center-anchored.

- [ ] **Step 6: Author the fixed UGUI hierarchy in the existing Builder**

Create the dock under `HUD`:

```csharp
RectTransform commandDock = CreateUiObject("CommandDock", hudRoot).GetComponent<RectTransform>();
commandDock.anchorMin = new Vector2(1f, 0f);
commandDock.anchorMax = new Vector2(1f, 0f);
commandDock.pivot = new Vector2(1f, 0f);
commandDock.anchoredPosition = new Vector2(-24f, 24f);
commandDock.sizeDelta = new Vector2(280f, 116f);
```

Create an `80 x 72` CP cell at `(0, 0)`, a `192 x 72` Card at `(88, 0)`, a `44 x 72` orange Cost strip inside the Card, and a `112 x 36` Retreat button at `(168, 80)`. Use the existing charcoal, cyan, and orange palette; do not add icons, TMP, sprites, or a general layout framework.

Serialize `commandPointsLabel`, `deploymentCostLabel`, `cardStatusLabel`, `retreatButton`, and the existing labels through `SerializedObject`.

- [ ] **Step 7: Recompile, run the Builder menu twice, and run focused tests**

Run `debug_force_recompile`, execute `Bastion/Battle/Rebuild Movement Prototype` twice, then run the HUD PlayMode test and both Builder contract tests.

Expected: all focused tests pass and the second rebuild leaves one dock with stable references.

- [ ] **Step 8: Commit the command-dock slice**

```bash
git add -- Assets/Bastion/Runtime/Battle/BattleHudPresenter.cs Assets/Bastion/Editor/Battle/BattlePrototypeBuilder.cs Assets/Bastion/Tests/EditMode/Battle/BattlePrototypeBuilderTests.cs Assets/Bastion/Tests/PlayMode/MinimalCombatPlayModeTests.cs Assets/Bastion/Scenes/BattlePrototype.unity
git commit -m "feat: add bottom-right cp command dock"
```

### Task 4: Pathfinder View Retreat And Redeployment Lifecycle

**Files:**
- Modify: `Assets/Bastion/Tests/PlayMode/MinimalCombatPlayModeTests.cs:645-726`
- Modify: `Assets/Bastion/Runtime/Enemies/BattlePrototypeInstaller.cs:190-205`

- [ ] **Step 1: Add a failing PlayMode lifecycle test**

Build a configured installer fixture, deploy once, invoke `SyncPathfinderView`, queue retreat and Tick, invoke sync again, wait one rendered frame, then assert zero agent children. Accumulate CP to 12, redeploy, sync once more, and assert exactly one child:

```csharp
Assert.That(session.TryQueueDeploy(session.Rules.DeploymentCell, GridDirection.West), Is.True);
session.Tick();
Invoke(installer, "SyncPathfinderView");
Assert.That(agentRoot.transform.childCount, Is.EqualTo(1));

Assert.That(session.TryQueueRetreat(), Is.True);
session.Tick();
Invoke(installer, "SyncPathfinderView");
yield return null;
Assert.That(agentRoot.transform.childCount, Is.EqualTo(0));

while (session.State.CommandPoints < 12) session.Tick();
Assert.That(session.TryQueueDeploy(session.Rules.DeploymentCell, GridDirection.North), Is.True);
session.Tick();
Invoke(installer, "SyncPathfinderView");
Assert.That(agentRoot.transform.childCount, Is.EqualTo(1));
```

- [ ] **Step 2: Run the lifecycle test and verify RED**

Expected: the withdrawn View remains under `agentRoot`.

- [ ] **Step 3: Make `SyncPathfinderView` symmetric**

```csharp
if (!_session.State.Pathfinder.IsDeployed)
{
    if (_pathfinderView != null)
        Destroy(_pathfinderView.gameObject);
    _pathfinderView = null;
    return;
}
```

Leave the existing instantiate/bind/refresh path unchanged.

- [ ] **Step 4: Run the lifecycle test and all focused feedback tests**

Expected: lifecycle passes; Pathfinder strike, EnemyView recoil/flash, indexed material restoration, and authored rotation tests remain green.

- [ ] **Step 5: Commit the lifecycle slice**

```bash
git add -- Assets/Bastion/Runtime/Enemies/BattlePrototypeInstaller.cs Assets/Bastion/Tests/PlayMode/MinimalCombatPlayModeTests.cs
git commit -m "fix: sync pathfinder view after retreat"
```

### Task 5: Full Verification, Runtime Evidence, And Progress Record

**Files:**
- Create: `Assets/Screenshots/phase-2d-cp-retreat.png`
- Create: `Assets/Screenshots/phase-2d-cp-retreat.png.meta`
- Create: `docs/progress/2026-08-04-phase-2d-cp-retreat.md`

- [ ] **Step 1: Recompile and validate the authored scene**

Run UnitySkills `debug_force_recompile`, wait for reload, then `debug_check_compilation`, `debug_get_errors`, and scene validation.

Expected: 0 compilation errors, no missing HUD references/scripts, one EventSystem, one BattleHudPresenter, one CommandDock, and a non-dirty authored scene.

- [ ] **Step 2: Run full suites serially**

Run fresh full EditMode, poll its job to completion, then run fresh full PlayMode.

Expected: every discovered test passes with 0 failed/skipped/inconclusive. Record new job IDs and counts; do not reuse Phase 2C or HUD evidence.

- [ ] **Step 3: Execute the authored runtime acceptance path**

From `Bootstrap.unity`: enter PlayMode, confirm CP 10 and cost 8, deploy West, confirm CP 2 and at least one block/attack, click Retreat, confirm the Pathfinder View disappears and blocked enemies move, wait until CP 12, redeploy, and observe a legal terminal outcome. Exit PlayMode and confirm 0 unexpected logs/errors/exceptions/asserts.

- [ ] **Step 4: Capture and inspect the 16:9 artifact**

Capture `Assets/Screenshots/phase-2d-cp-retreat.png` while CP, Pathfinder cost/status, LIFE, and ENEMIES are visible. Inspect the image at desktop and a reduced viewport for clipping, overlap, unreadable labels, and incorrect bottom-right anchoring.

- [ ] **Step 5: Write the internship progress record**

Follow `docs/templates/internship-increment-review.md`. Record player choice, `BattleSession` ownership, command atomicity, refund/redeployment trade-off, at least two real bugs from TDD/review, fresh evidence, screenshot, intentional limits, honest AI-assisted contribution boundary, and the pending interactive review status.

- [ ] **Step 6: Review against the specification and repository scope**

Check every acceptance item in `docs/superpowers/specs/2026-08-04-phase-2d-cp-retreat-design.md`. Run `git diff --check`, inspect `git status`, and verify no unrelated dirty files are staged.

- [ ] **Step 7: Commit evidence only**

```bash
git add -- Assets/Screenshots/phase-2d-cp-retreat.png Assets/Screenshots/phase-2d-cp-retreat.png.meta docs/progress/2026-08-04-phase-2d-cp-retreat.md
git commit -m "docs: verify phase 2d cp retreat loop"
```

Do not push. Do not stage `.superpowers/`, package/project settings, tutorial deletions, baseline screenshots, or any unrelated user changes.

## Self-Review Checklist

- Spec coverage: Tasks 1-5 cover all eight acceptance checks, non-goals, top two risks, runtime smoke, screenshot, and learning artifact.
- TDD order: every behavior change starts with a focused failing test and ends with a focused pass before broader suites.
- Type consistency: `CommandPoints`, `NextDeploymentCost`, `LastDeploymentCost`, `TryQueueRetreat`, `commandPointsLabel`, `deploymentCostLabel`, `cardStatusLabel`, and `retreatButton` use the same names in domain, runtime, tests, and Builder steps.
- Scope: no cooldown, unit selection panel, multiple agents, skills, new package, TMP, prefab change, or general economic framework is introduced.
- Ownership: `BattleSession` changes truth; HUD submits commands; Installer synchronizes View lifetime; Builder owns authored hierarchy.
