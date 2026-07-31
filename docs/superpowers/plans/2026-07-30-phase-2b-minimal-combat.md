# Phase 2B Minimal Combat Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Turn `BattlePrototype` into a playable five-enemy battle where the player deploys Pathfinder, blocks and kills Drifters, and reaches a visible victory or no-deployment defeat.

**Architecture:** A sealed pure C# `BattleSession` owns one battle through immutable `BattleRules`, mutable read-only-exposed `BattleState`, one complete deployment command, and a deterministic 30 Hz Tick. `BattlePrototypeInstaller` adapts the persistent `BattleRunner` to session-local Ticks; thin Unity Views, UGUI, and deployment controls only present state and submit input.

**Tech Stack:** Unity 2022.3.57f1c2, C# 9, URP 14, UGUI, NUnit EditMode, Unity Test Framework PlayMode, Unity Editor scene APIs, UnitySkills REST.

---

## Scope and Timebox

- Expected execution: one or two focused development sessions.
- Hard limit: five development days.
- Freeze mechanics when both authored victory and no-deployment defeat first run end to end.
- After two incomplete sessions, cut damage numbers, range-preview polish, and swing detail first.
- Do not add CP, retreat, enemy attacks, Pathfinder HP, multiple cards, object pooling, generalized event buses, or theoretical numeric matrices.

## File Map

```text
Assets/Bastion/Gameplay/Battle/
  BattleOutcome.cs                 Running/Victory/Defeat and settlement enums.
  BattlePresentationResult.cs      Four one-shot presentation result types.
  BattleGrid.cs                    Authored 8x6 grid/world conversion.
  BattleRules.cs                   Immutable rules for this battle.
  BattleState.cs                   Read-only-exposed mutable session state, enemies, Pathfinder.
  BattleSession.cs                 Commands, local Tick order, wave, block, combat, settlement.

Assets/Bastion/Gameplay/Properties/
  AssemblyInfo.cs                  Internal access for focused test assemblies.

Assets/Bastion/Gameplay/Enemies/
  EnemyMovementSystem.cs           Add an optional stop-at-Move-node boundary.

Assets/Bastion/Runtime/Battle/
  PathfinderView.cs                Position/facing and short code-driven swing.
  DeploymentInputController.cs     Card/tile/direction selection and range preview.
  BattleHudPresenter.cs            Life, progress, card, damage feedback, outcome.

Assets/Bastion/Runtime/Properties/
  AssemblyInfo.cs                  Internal access for PlayMode tests.

Assets/Bastion/Runtime/Enemies/
  BattlePrototypeInstaller.cs      Own BattleSession and map domain entities to Views.
  EnemyView.cs                     Bind combat enemy, refresh HP, flash on damage.

Assets/Bastion/Editor/Battle/
  BattlePrototypeBuilder.cs        Generate combat scene roots, UGUI, refs, prefabs.

Assets/Bastion/Tests/EditMode/Battle/
  BattleSessionTests.cs            Normal loop and three high-value invariants.

Assets/Bastion/Tests/EditMode/Gameplay/
  EnemyMovementTests.cs            Stop-at-node movement contract.

Assets/Bastion/Tests/PlayMode/
  MinimalCombatPlayModeTests.cs     Deployment interaction and authored outcomes.
  EnemyMovementPlayModeTests.cs     Retain valid View/lifecycle tests; remove old one-enemy scene contract.

docs/progress/
  2026-07-30-phase-2b-minimal-combat.md
```

## Task 1: Stop Movement at a Blocking Node

**Files:**
- Modify: `Assets/Bastion/Gameplay/Enemies/EnemyMovementSystem.cs`
- Modify: `Assets/Bastion/Tests/EditMode/Gameplay/EnemyMovementTests.cs`

- [ ] **Step 1: Add the failing movement-boundary test**

Add a test that starts before a short Move node, gives enough distance to cross it, and requests a stop at that node:

```csharp
[Test]
public void AdvanceUntilMoveNode_StopsAtRequestedNodeAndDiscardsRemainingBudget()
{
    var path = new BattlePath("blocking-node", new[]
    {
        PathNode.Move(new Float2(0f, 0f)),
        PathNode.Move(new Float2(0.25f, 0f)),
        PathNode.Move(new Float2(1f, 0f))
    });
    var enemy = new EnemyRuntimeState(path, 3f);
    var system = new EnemyMovementSystem();

    bool stopped = system.AdvanceUntilMoveNode(enemy, 1.0 / 6.0, 1);

    Assert.That(stopped, Is.True);
    Assert.That(enemy.Position, Is.EqualTo(new Float2(0.25f, 0f)));
    Assert.That(enemy.NextNodeIndex, Is.EqualTo(2));
    Assert.That(enemy.State, Is.EqualTo(EnemyMovementState.Moving));
}
```

Also prove an already-passed node does not rewind the enemy:

```csharp
[Test]
public void AdvanceUntilMoveNode_DoesNotStopAfterRequestedNodeWasPassed()
{
    var enemy = new EnemyRuntimeState(CreateStraightPath(), 3f);
    var system = new EnemyMovementSystem();
    system.Advance(enemy, 0.5);
    Float2 before = enemy.Position;

    bool stopped = system.AdvanceUntilMoveNode(enemy, 1.0 / 30.0, 1);

    Assert.That(stopped, Is.False);
    Assert.That(enemy.Position.X, Is.GreaterThan(before.X));
}
```

- [ ] **Step 2: Run targeted EditMode tests and verify RED**

Run `Bastion.Tests.EditMode.Gameplay.EnemyMovementTests` through `test_run_by_name`.

Expected: compilation fails because `AdvanceUntilMoveNode` does not exist.

- [ ] **Step 3: Commit the RED tests**

```powershell
git add Assets/Bastion/Tests/EditMode/Gameplay/EnemyMovementTests.cs
git commit -m "test: define movement blocking boundary"
```

- [ ] **Step 4: Add the minimal stop-aware overload**

Keep the existing `Advance` behavior unchanged and route both APIs through one private core:

```csharp
public void Advance(EnemyRuntimeState enemy, double tickDuration)
{
    AdvanceCore(enemy, tickDuration, -1);
}

public bool AdvanceUntilMoveNode(
    EnemyRuntimeState enemy,
    double tickDuration,
    int stopAtMoveNodeIndex)
{
    if (enemy == null)
        throw new ArgumentNullException(nameof(enemy));
    if (stopAtMoveNodeIndex <= 0 || stopAtMoveNodeIndex >= enemy.Path.NodeCount ||
        enemy.Path[stopAtMoveNodeIndex].Kind != PathNodeKind.Move)
    {
        throw new ArgumentOutOfRangeException(nameof(stopAtMoveNodeIndex));
    }

    return AdvanceCore(enemy, tickDuration, stopAtMoveNodeIndex);
}
```

In the existing Move-node completion branch, capture the completed index and return before carrying residual budget when it matches:

```csharp
int completedNodeIndex = enemy.NextNodeIndex;
remainingDistance =
    (enemy.SegmentProgress - segmentLength) + enemy.MovementCompensation;
CompleteMoveNode(enemy);
if (completedNodeIndex == stopAtMoveNodeIndex)
    return true;
```

`AdvanceCore` returns `false` after normal completion, partial movement, Stop waiting, or reached state. Do not add callbacks, blockers, or combat concepts to `EnemyMovementSystem`.

- [ ] **Step 5: Run targeted and full EditMode tests**

Expected: all `EnemyMovementTests` pass and existing movement precision tests remain green.

- [ ] **Step 6: Commit the movement boundary**

```powershell
git add Assets/Bastion/Gameplay/Enemies/EnemyMovementSystem.cs
git commit -m "feat: stop enemy movement at blocking nodes"
```

## Task 2: Define Battle Rules, Grid, and Deployment State

**Files:**
- Create: `Assets/Bastion/Gameplay/Battle/BattleOutcome.cs`
- Create: `Assets/Bastion/Gameplay/Battle/BattleGrid.cs`
- Create: `Assets/Bastion/Gameplay/Battle/BattleRules.cs`
- Create: `Assets/Bastion/Gameplay/Battle/BattleState.cs`
- Create: `Assets/Bastion/Gameplay/Battle/BattlePresentationResult.cs`
- Create: `Assets/Bastion/Gameplay/Properties/AssemblyInfo.cs`
- Create: `Assets/Bastion/Tests/EditMode/Battle/BattleSessionTests.cs`

- [ ] **Step 1: Write failing grid and deployment tests**

Create `BattleSessionTests.cs` with focused contracts:

```csharp
[Test]
public void BattleGrid_MapsAuthoredTileCenterAndHalfOpenBoundary()
{
    Assert.That(BattleGrid.GetWorldCenter(new GridCoord(3, 2)),
        Is.EqualTo(new Float2(-0.75f, -0.75f)));
    Assert.That(BattleGrid.GetCell(new Float2(-0.75f, -0.75f)),
        Is.EqualTo(new GridCoord(3, 2)));
    Assert.That(BattleGrid.GetCell(new Float2(0f, 0f)),
        Is.EqualTo(new GridCoord(4, 3)));
}

[Test]
public void TryQueueDeploy_AcceptsOnlyAuthoredTileOnce()
{
    BattleSession session = CreateSession();

    Assert.That(session.TryQueueDeploy(new GridCoord(2, 2), GridDirection.West), Is.False);
    Assert.That(session.TryQueueDeploy(new GridCoord(3, 2), GridDirection.West), Is.True);
    Assert.That(session.TryQueueDeploy(new GridCoord(3, 2), GridDirection.North), Is.False);

    session.Tick();
    Assert.That(session.State.Pathfinder.IsDeployed, Is.True);
    Assert.That(session.State.Pathfinder.Facing, Is.EqualTo(GridDirection.West));
}
```

The helper constructs the approved path and constants:

```csharp
private static BattleSession CreateSession()
{
    var path = new BattlePath("minimal-combat", new[]
    {
        PathNode.Move(new Float2(-6f, -0.75f)),
        PathNode.Move(new Float2(-1.5f, -0.75f)),
        PathNode.Stop(new Float2(-1.5f, -0.75f), 1f),
        PathNode.Move(new Float2(-0.75f, -0.75f)),
        PathNode.Move(new Float2(-0.75f, 0.75f)),
        PathNode.Move(new Float2(6f, 0.75f))
    });
    return new BattleSession(BattleRules.CreatePrototype(path));
}
```

- [ ] **Step 2: Run the test and verify RED**

Expected: compilation fails because the battle namespace and types do not exist.

- [ ] **Step 3: Commit the RED tests**

```powershell
git add Assets/Bastion/Tests/EditMode/Battle/BattleSessionTests.cs Assets/Bastion/Tests/EditMode/Battle/BattleSessionTests.cs.meta
git commit -m "test: define minimal battle state"
```

- [ ] **Step 4: Implement the small value layer**

Create enums:

```csharp
public enum BattleOutcome { Running, Victory, Defeat }
public enum EnemySettlementState { Alive, Dead, Leaked }
```

Create the final presentation result shape now so Task 2 can compile while returning no results:

```csharp
public enum BattlePresentationResultKind
{
    DamageResolved,
    EnemyDied,
    EnemyLeaked,
    BattleEnded
}

public readonly struct BattlePresentationResult
{
    // Read-only Kind, EnemySequence, Damage, and Outcome plus named static factories.
}
```

Create `Assets/Bastion/Gameplay/Properties/AssemblyInfo.cs`:

```csharp
using System.Runtime.CompilerServices;

[assembly: InternalsVisibleTo("Bastion.Tests.EditMode")]
[assembly: InternalsVisibleTo("Bastion.Tests.PlayMode")]
```

Create `BattleGrid` with the authored map constants:

```csharp
public static class BattleGrid
{
    public const float CellSize = 1.5f;
    public static readonly Float2 Minimum = new Float2(-6f, -4.5f);

    public static Float2 GetWorldCenter(GridCoord cell) =>
        new Float2(-5.25f + cell.X * CellSize, -3.75f + cell.Z * CellSize);

    public static GridCoord GetCell(Float2 position)
    {
        int x = Math.Max(0, Math.Min(7, (int)Math.Floor((position.X + 6f) / CellSize)));
        int z = Math.Max(0, Math.Min(5, (int)Math.Floor((position.Y + 4.5f) / CellSize)));
        return new GridCoord(x, z);
    }
}
```

Create immutable `BattleRules.CreatePrototype(path)` with exactly the approved values: life 3, five enemies, spawn interval 45 Ticks, deployment path node index 3, cell `(3,2)`, HP 180, speed 1.5, damage 30, attack interval 18 Ticks, block capacity 2, and range offsets `(0,0)` and `(0,1)`.

Create `BattleState`, `BattleEnemy`, and `PathfinderRuntimeState` in one focused state file. Public properties are read-only; setters and list mutation are internal. Pathfinder begins undeployed and enemies begin empty.

- [ ] **Step 5: Add minimal `BattleSession` deployment handling**

Create the session with one pending command and local Tick:

```csharp
public bool TryQueueDeploy(GridCoord cell, GridDirection facing)
{
    if (State.Outcome != BattleOutcome.Running || State.Pathfinder.IsDeployed ||
        _pendingDeployment.HasValue || cell != Rules.DeploymentCell ||
        !Enum.IsDefined(typeof(GridDirection), facing))
    {
        return false;
    }

    _pendingDeployment = new DeploymentCommand(cell, facing);
    return true;
}

public IReadOnlyList<BattlePresentationResult> Tick()
{
    State.CurrentTick++;
    ApplyDeployment();
    return Array.Empty<BattlePresentationResult>();
}
```

Deployment sets the approved cell/facing and `NextAttackTick = State.CurrentTick`.

- [ ] **Step 6: Run targeted tests and verify GREEN**

Expected: grid and deployment tests pass; compile reports 0 errors and 0 warnings.

- [ ] **Step 7: Commit the battle value layer**

```powershell
git add Assets/Bastion/Gameplay/Battle Assets/Bastion/Gameplay/Properties Assets/Bastion/Tests/EditMode/Battle/BattleSessionTests.cs.meta
git commit -m "feat: add minimal battle session state"
```

## Task 3: Spawn, Move, Leak, and Defeat

**Files:**
- Modify: `Assets/Bastion/Gameplay/Battle/BattleSession.cs`
- Modify: `Assets/Bastion/Gameplay/Battle/BattleState.cs`
- Modify: `Assets/Bastion/Tests/EditMode/Battle/BattleSessionTests.cs`

- [ ] **Step 1: Add the failing no-deployment battle test**

```csharp
[Test]
public void Tick_WithoutDeployment_LeaksThreeEnemiesAndDefeatsOnce()
{
    BattleSession session = CreateSession();
    int battleEndedCount = 0;

    for (int i = 0; i < 600 && session.State.Outcome == BattleOutcome.Running; i++)
    {
        foreach (BattlePresentationResult result in session.Tick())
        {
            if (result.Kind == BattlePresentationResultKind.BattleEnded)
                battleEndedCount++;
        }
    }

    Assert.That(session.State.Outcome, Is.EqualTo(BattleOutcome.Defeat));
    Assert.That(session.State.Life, Is.Zero);
    Assert.That(session.State.ResolvedEnemyCount, Is.EqualTo(3));
    Assert.That(battleEndedCount, Is.EqualTo(1));

    session.Tick();
    Assert.That(session.State.ResolvedEnemyCount, Is.EqualTo(3));
}
```

- [ ] **Step 2: Verify RED and commit the test**

Expected: test fails because the session does not spawn or advance enemies.

```powershell
git add Assets/Bastion/Tests/EditMode/Battle/BattleSessionTests.cs
git commit -m "test: define wave leak defeat loop"
```

- [ ] **Step 3: Implement spawn and terminal results**

Use the four result kinds and named factories created in Task 2. Task 3 begins emitting `EnemyLeaked` and `BattleEnded`; it does not change the public result shape or add a generic payload, event bus, delegates, or Unity types.

In `BattleSession.Tick`:

```csharp
if (State.Outcome != BattleOutcome.Running)
    return Array.Empty<BattlePresentationResult>();

State.CurrentTick++;
_results.Clear();
ApplyDeployment();
SpawnScheduledEnemy();
AdvanceUnblockedEnemies();
ResolveLeaks();
ResolveOutcome();
return _results;
```

Spawn enemy sequence `n` when `CurrentTick >= 1 + n * SpawnIntervalTicks`. Advance every alive enemy with the existing movement system. A reached enemy becomes `Leaked`, decrements life once, increments resolved count once, and emits `EnemyLeaked`. Defeat emits one `BattleEnded` and stops future simulation.

- [ ] **Step 4: Run targeted tests and verify GREEN**

Expected: no-deployment test reaches defeat before local Tick 600 and all prior tests pass.

- [ ] **Step 5: Commit the enemy-side loop**

```powershell
git add Assets/Bastion/Gameplay/Battle
git commit -m "feat: spawn and settle leaking enemies"
```

## Task 4: Block, Target, Attack, Die, and Win

**Files:**
- Modify: `Assets/Bastion/Gameplay/Battle/BattleSession.cs`
- Modify: `Assets/Bastion/Gameplay/Battle/BattleState.cs`
- Modify: `Assets/Bastion/Tests/EditMode/Battle/BattleSessionTests.cs`

- [ ] **Step 1: Add three focused failing tests**

Add the approved normal path:

```csharp
[Test]
public void Tick_TimelyWestDeployment_BlocksAndWinsByTickSixHundred()
{
    BattleSession session = CreateSession();
    Assert.That(session.TryQueueDeploy(new GridCoord(3, 2), GridDirection.West), Is.True);
    bool observedBlockedEnemy = false;

    for (int i = 0; i < 600 && session.State.Outcome == BattleOutcome.Running; i++)
    {
        session.Tick();
        observedBlockedEnemy |= session.State.Enemies.Any(enemy => enemy.IsBlocked);
    }

    Assert.That(observedBlockedEnemy, Is.True);
    Assert.That(session.State.Outcome, Is.EqualTo(BattleOutcome.Victory));
    Assert.That(session.State.ResolvedEnemyCount, Is.EqualTo(5));
    Assert.That(session.State.Life, Is.GreaterThan(0));
}
```

Add settlement idempotence using an internal test seam that settles only an alive enemy:

```csharp
[Test]
public void Settlement_DeadEnemyCannotLeakOrResolveTwice()
{
    BattleSession session = CreateSession();
    BattleEnemy enemy = session.SpawnEnemyForTests();

    session.ApplyDamageForTests(enemy.Sequence, 999);
    session.LeakForTests(enemy.Sequence);

    Assert.That(enemy.Settlement, Is.EqualTo(EnemySettlementState.Dead));
    Assert.That(session.State.ResolvedEnemyCount, Is.EqualTo(1));
    Assert.That(session.State.Life, Is.EqualTo(3));
}
```

Expose these helpers as `internal` and use the existing test assembly visibility; do not expose them publicly or add Unity-only test hooks.

Add targeting order with three manually spawned enemies: one blocked target, one in-range enemy closer to goal, and one farther away. Assert blocked first; after settling it, assert the closer remaining-path target, then stable sequence on a tie.

- [ ] **Step 2: Run targeted tests and verify RED**

Expected: victory, settlement, and targeting tests fail because combat is absent.

- [ ] **Step 3: Commit the RED tests**

```powershell
git add Assets/Bastion/Tests/EditMode/Battle/BattleSessionTests.cs
git commit -m "test: define blocking combat and victory"
```

- [ ] **Step 4: Implement deterministic block and target helpers**

Extend the Task 3 Tick; do not replace deployment or spawning. The complete order is:

```csharp
if (State.Outcome != BattleOutcome.Running)
    return Array.Empty<BattlePresentationResult>();
State.CurrentTick++;
_results.Clear();
ApplyDeployment();
SpawnScheduledEnemy();
ClearInvalidRelationships();
EstablishBlocksForEnemiesAtDeploymentNode();
ResolvePathfinderAttack();
ResolveDeaths();
AdvanceAliveUnblockedEnemies();
ResolveLeaks();
ResolveOutcome();
```

During movement, if capacity is available and an enemy has not passed `DeploymentPathNodeIndex`, call `AdvanceUntilMoveNode`. A `true` result immediately sets `IsBlocked`, assigns monotonic `BlockOrder`, and discards remaining Tick distance. Capacity-full enemies use normal `Advance` and continue through.

Targeting uses:

```csharp
private BattleEnemy SelectTarget()
{
    BattleEnemy blocked = State.Enemies
        .Where(IsAliveBlocked)
        .OrderBy(enemy => enemy.BlockOrder)
        .FirstOrDefault();
    if (blocked != null)
        return blocked;

    HashSet<GridCoord> cells = new HashSet<GridCoord>(
        Rules.PathfinderRange.GetCells(State.Pathfinder.Cell, State.Pathfinder.Facing));
    return State.Enemies
        .Where(enemy => enemy.IsAlive && cells.Contains(BattleGrid.GetCell(enemy.Position)))
        .OrderBy(GetRemainingPathDistance)
        .ThenBy(enemy => enemy.Sequence)
        .FirstOrDefault();
}
```

Attack only when `CurrentTick >= NextAttackTick` and a legal target exists. Apply 30 damage, emit `DamageResolved`, and set the next deadline to `CurrentTick + 18`. Death occurs before movement, emits `EnemyDied`, increments resolved once, and releases the block.

- [ ] **Step 5: Run targeted and full EditMode tests**

Expected: all four battle contracts pass; full EditMode remains green. If approved authored values fail the normal victory test, make one constants-only balance adjustment and record it in the test name/message; do not change mechanics.

- [ ] **Step 6: Commit the pure C# combat loop**

```powershell
git add Assets/Bastion/Gameplay/Battle Assets/Bastion/Tests/EditMode/Battle/BattleSessionTests.cs
git commit -m "feat: complete minimal battle domain loop"
```

## Task 5: Bridge Battle State to Multiple Views

**Files:**
- Create: `Assets/Bastion/Runtime/Battle/PathfinderView.cs`
- Create: `Assets/Bastion/Runtime/Properties/AssemblyInfo.cs`
- Modify: `Assets/Bastion/Runtime/Enemies/EnemyView.cs`
- Modify: `Assets/Bastion/Runtime/Enemies/BattlePrototypeInstaller.cs`
- Modify: `Assets/Bastion/Tests/PlayMode/EnemyMovementPlayModeTests.cs`
- Create: `Assets/Bastion/Tests/PlayMode/MinimalCombatPlayModeTests.cs`

- [ ] **Step 1: Write failing runtime bridge tests**

Test a Pathfinder View without animation timing:

```csharp
[Test]
public void PathfinderView_RefreshesPositionAndFacingFromDomainState()
{
    GameObject gameObject = new GameObject("PathfinderViewTest");
    try
    {
        var view = gameObject.AddComponent<PathfinderView>();
        var state = new PathfinderRuntimeState();
        state.Deploy(new GridCoord(3, 2), GridDirection.West, 1);

        view.Bind(state, 0.2f);
        view.Refresh();

        Assert.That(gameObject.transform.position, Is.EqualTo(new Vector3(-0.75f, 0.2f, -0.75f)));
        Assert.That(gameObject.transform.eulerAngles.y, Is.EqualTo(270f).Within(0.01f));
    }
    finally { Object.DestroyImmediate(gameObject); }
}
```

Add a PlayMode installer missing-reference test for enemy root, agent root, and both prefabs. Expect one clear error and a disabled installer. HUD, deployment controller, camera, and deployment tile do not become installer dependencies until Task 6.

- [ ] **Step 2: Verify RED and commit tests**

Expected: compile fails because `PathfinderView` and new installer contract do not exist.

```powershell
git add Assets/Bastion/Tests/PlayMode/MinimalCombatPlayModeTests.cs Assets/Bastion/Tests/PlayMode/MinimalCombatPlayModeTests.cs.meta
git commit -m "test: define minimal combat runtime bridge"
```

- [ ] **Step 3: Implement `PathfinderView` and extend `EnemyView`**

Create runtime test visibility first:

```csharp
using System.Runtime.CompilerServices;

[assembly: InternalsVisibleTo("Bastion.Tests.PlayMode")]
```

`PathfinderView.Bind` stores a non-null state and world Y. `Refresh` maps grid center to `(x, y, z)` and cardinal direction to Y rotation. `PlayAttack` may set a short local swing timer; do not use Animator or decide damage.

Extend `EnemyView` with a combat overload:

```csharp
public void Bind(BattleEnemy enemy, float worldY)
{
    _combatEnemy = enemy ?? throw new ArgumentNullException(nameof(enemy));
    Bind(enemy.Movement, worldY);
    RefreshHealth();
}

public void PresentDamage(int damage)
{
    RefreshHealth();
    _flashRemaining = 0.1f;
}
```

Keep the existing movement-only binding so Phase 2A unit tests remain valid. Use a small generated child bar or optional serialized bar Transform; absence of the bar must not break combat.

- [ ] **Step 4: Replace the single-enemy installer with session ownership**

Keep the existing singleton/lifecycle guard. Replace `_enemy/_view` with:

```csharp
private BattleSession _session;
private readonly Dictionary<int, EnemyView> _enemyViews = new Dictionary<int, EnemyView>();
private PathfinderView _pathfinderView;
private long _lastRunnerTick;
```

On enable, validate the roots and prefabs, build approved `BattleRules`, create one session at local Tick 0, and subscribe once. HUD/input binding is added only after those types exist in Task 6. On each runner Tick:

```csharp
IReadOnlyList<BattlePresentationResult> results = _session.Tick();
SynchronizeSpawnedViews();
SynchronizePathfinderView();
Present(results);
```

Process `DamageResolved` before `EnemyDied` removes that View. On disable, unsubscribe and destroy all runtime Views. Do not use runner absolute Tick for session schedules.

Migrate `EnemyMovementPlayModeTests.cs` in the same step. Retain tests that still describe valid behavior: movement-only `EnemyView.Bind`, missing-reference disable, duplicate installer rejection, disable-during-Tick safety, and cleanup independence. Remove or rewrite tests that require one scene enemy, `_enemy`, `moveSpeed`, `HasActiveEnemy`, `ActiveEnemyState`, or `ActiveViewPosition`; the new real-scene victory/defeat tests replace those contracts. Do not retain obsolete public compatibility properties only for tests.

- [ ] **Step 5: Run targeted PlayMode tests and compile**

Expected: View and missing-reference tests pass with 0 compile errors/warnings.

- [ ] **Step 6: Commit the runtime bridge**

```powershell
git add Assets/Bastion/Runtime/Battle Assets/Bastion/Runtime/Properties Assets/Bastion/Runtime/Enemies Assets/Bastion/Tests/PlayMode/EnemyMovementPlayModeTests.cs Assets/Bastion/Tests/PlayMode/MinimalCombatPlayModeTests.cs.meta
git commit -m "feat: present the minimal battle session"
```

## Task 6: Add Card, Tile, Direction, and HUD Interaction

**Files:**
- Create: `Assets/Bastion/Runtime/Battle/DeploymentInputController.cs`
- Create: `Assets/Bastion/Runtime/Battle/BattleHudPresenter.cs`
- Modify: `Assets/Bastion/Runtime/Bastion.Runtime.asmdef`
- Modify: `Assets/Bastion/Tests/PlayMode/Bastion.Tests.PlayMode.asmdef`
- Modify: `Assets/Bastion/Runtime/Enemies/BattlePrototypeInstaller.cs`
- Modify: `Assets/Bastion/Tests/PlayMode/MinimalCombatPlayModeTests.cs`

- [ ] **Step 1: Write the failing interaction test**

Build a small runtime fixture with Buttons and invoke them in the real order:

```csharp
[UnityTest]
public IEnumerator DeploymentUi_CardTileAndWestArrow_DeploysPathfinder()
{
    CombatFixture fixture = CreateCombatFixture();
    fixture.Hud.PathfinderCard.onClick.Invoke();
    Assert.That(fixture.Input.TileButton.gameObject.activeSelf, Is.True);

    fixture.Input.TileButton.onClick.Invoke();
    Assert.That(fixture.Input.WestButton.gameObject.activeSelf, Is.True);

    fixture.Input.WestButton.onClick.Invoke();
    fixture.Session.Tick();
    yield return null;

    Assert.That(fixture.Session.State.Pathfinder.IsDeployed, Is.True);
    Assert.That(fixture.Session.State.Pathfinder.Facing, Is.EqualTo(GridDirection.West));
    Assert.That(fixture.Input.IsPlacementVisible, Is.False);
}
```

- [ ] **Step 2: Verify RED and commit the test**

Expected: compile fails because input and HUD types do not exist.

```powershell
git add Assets/Bastion/Tests/PlayMode/MinimalCombatPlayModeTests.cs
git commit -m "test: define card tile and facing deployment"
```

- [ ] **Step 3: Implement the deployment controller**

Add `Unity.UGUI` to the `references` arrays in `Bastion.Runtime.asmdef` and `Bastion.Tests.PlayMode.asmdef`. Use only `UnityEngine.UI.Text` for Phase 2B labels; do not add TextMeshPro or a dual text abstraction.

Use serialized `Button` refs for tile and four arrows, a Camera, authored tile Transform, one highlight, and two range-preview objects. `BeginPlacement` shows the projected tile Button. Tile click shows arrows. Direction hover/click positions preview cells with `BattleGrid.GetWorldCenter` and existing `AttackRange` rotation. Direction click calls `TryQueueDeploy`.

Each render update projects the world tile into the ScreenSpaceOverlay canvas:

```csharp
Vector3 screen = _camera.WorldToScreenPoint(_deploymentTile.position);
_tileButton.transform.position = screen;
_northButton.transform.position = screen + Vector3.up * ArrowOffset;
_eastButton.transform.position = screen + Vector3.right * ArrowOffset;
_southButton.transform.position = screen + Vector3.down * ArrowOffset;
_westButton.transform.position = screen + Vector3.left * ArrowOffset;
```

After session state confirms deployment, hide tile, arrows, highlight, and preview. Remove all Button listeners in `OnDisable`.

- [ ] **Step 4: Implement the HUD presenter**

Serialize `UnityEngine.UI.Text` labels and the card Button. Bind to session and deployment controller. Initialize all labels from state. Refresh life/progress on leak/death results and outcome on `BattleEnded`. Card click calls `BeginPlacement`; deployed state disables the card.

In the same step, extend `BattlePrototypeInstaller` with required HUD, deployment controller, camera, and deployment tile references. Validate and bind them after the session is created; cleanup unbinds them before destroying runtime Views. Add the complete missing-reference PlayMode case here, now that all referenced types exist.

Damage numbers are optional inside the timebox. If retained, reuse one short-lived HUD Text at the projected enemy position; do not create a general popup pool.

- [ ] **Step 5: Run interaction and lifecycle tests**

Expected: interaction test passes. Add one lifecycle assertion that disabling HUD/input removes Button listeners and disabling installer prevents further runner-driven session Ticks.

- [ ] **Step 6: Commit the input and HUD**

```powershell
git add Assets/Bastion/Runtime/Bastion.Runtime.asmdef Assets/Bastion/Tests/PlayMode/Bastion.Tests.PlayMode.asmdef Assets/Bastion/Runtime/Battle Assets/Bastion/Runtime/Enemies/BattlePrototypeInstaller.cs Assets/Bastion/Tests/PlayMode/MinimalCombatPlayModeTests.cs
git commit -m "feat: add minimal battle deployment and HUD"
```

## Task 7: Generate and Validate the Combat Scene

**Files:**
- Modify: `Assets/Bastion/Editor/Battle/BattlePrototypeBuilder.cs`
- Modify: `Assets/Bastion/Editor/Bastion.Editor.asmdef`
- Modify: `Assets/Bastion/Tests/EditMode/Bastion.Tests.EditMode.asmdef`
- Modify: `Assets/Bastion/Scenes/BattlePrototype.unity`
- Modify: `Assets/Bastion/Tests/EditMode/Battle/BattlePrototypeBuilderTests.cs`
- Modify: `Assets/Bastion/Tests/PlayMode/EnemyMovementPlayModeTests.cs`
- Modify: `Assets/Bastion/Tests/PlayMode/MinimalCombatPlayModeTests.cs`

- [ ] **Step 1: Add failing real-scene contracts**

Extend Builder tests to require the Pathfinder prefab and the serialized installer/input/HUD property names used by the scene. Add PlayMode tests:

```csharp
[UnityTest]
public IEnumerator BattlePrototype_TimelyWestDeployment_ReachesVictory()
{
    yield return LoadBattlePrototypeFromBootstrap();
    BattlePrototypeInstaller installer = Object.FindObjectOfType<BattlePrototypeInstaller>();
    Assert.That(installer.TryDeployForTests(new GridCoord(3, 2), GridDirection.West), Is.True);

    yield return WaitForCondition(
        () => installer.Outcome != BattleOutcome.Running,
        20.0,
        "Expected authored battle to finish.");

    Assert.That(installer.ObservedBlockedEnemy, Is.True);
    Assert.That(installer.Outcome, Is.EqualTo(BattleOutcome.Victory));
}

[UnityTest]
public IEnumerator BattlePrototype_NoDeployment_ReachesDefeat()
{
    yield return LoadBattlePrototypeFromBootstrap();
    BattlePrototypeInstaller installer = Object.FindObjectOfType<BattlePrototypeInstaller>();

    yield return WaitForCondition(
        () => installer.Outcome != BattleOutcome.Running,
        20.0,
        "Expected no-deployment battle to finish.");

    Assert.That(installer.Outcome, Is.EqualTo(BattleOutcome.Defeat));
    Assert.That(installer.Life, Is.Zero);
}
```

The test-only deployment entry is internal and queues the same complete domain command as UI; it does not bypass battle rules.

- [ ] **Step 2: Run targeted suites and verify RED**

Expected: Builder/scene contracts fail because combat objects and refs are absent.

- [ ] **Step 3: Commit RED scene contracts**

```powershell
git add Assets/Bastion/Tests/EditMode/Battle/BattlePrototypeBuilderTests.cs Assets/Bastion/Tests/PlayMode/MinimalCombatPlayModeTests.cs
git commit -m "test: define playable combat scene contract"
```

- [ ] **Step 4: Extend the existing Builder, not its transaction framework**

Add `Unity.UGUI` to `Bastion.Editor.asmdef` and `Bastion.Tests.EditMode.asmdef` before Builder/tests reference `Button`, `Text`, `Canvas`, `GraphicRaycaster`, or `EventSystem`.

Add only current scene assembly work:

- Load `PFB_Agent_Pathfinder.prefab` in existing input validation.
- Treat `[Agents]`, `[Deployment]`, and `[UI]` as managed roots alongside current roots.
- Build empty runtime `[Agents]` and `[Enemies]` roots.
- Build `[Deployment]` with an authored marker at `Tile_3_2` center, one highlight, and two simple translucent range-preview meshes.
- Build one ScreenSpaceOverlay Canvas under `[UI]` with life, progress, Pathfinder card, result label, transparent tile Button, and four arrow Buttons.
- Ensure exactly one EventSystem.
- Add installer, input controller, and HUD to `[Battle]`, then assign every serialized reference explicitly.
- Update the path to include the deployment node `(-0.75, -0.75)`.

Do not add new backup levels, disk fault injection, generalized UI factories, or prefab editing. Reuse the Builder's existing validation, working copy, save, rollback, and Build Settings code.

- [ ] **Step 5: Execute the Builder twice and verify idempotence**

Run menu `Bastion/Battle/Rebuild Movement Prototype` twice through `editor_execute_menu`.

Verify the final scene contains exactly:

- One `[Battle]`, `[Agents]`, `[Enemies]`, `[Deployment]`, and `[UI]` root.
- One enabled installer, deployment controller, HUD presenter, Canvas, GraphicRaycaster, and EventSystem.
- Empty edit-mode agent/enemy roots.
- Explicit Pathfinder/Drifter prefab, tile, camera, Button, label, highlight, and preview references.
- No `BattleRunner` inside `BattlePrototype`.

- [ ] **Step 6: Run targeted Builder and PlayMode tests**

Expected: real scene deployment, victory, and no-deployment defeat tests pass. Compile remains 0 errors/warnings.

- [ ] **Step 7: Commit generated combat scene**

```powershell
git add Assets/Bastion/Editor/Bastion.Editor.asmdef Assets/Bastion/Editor/Battle/BattlePrototypeBuilder.cs Assets/Bastion/Tests/EditMode/Bastion.Tests.EditMode.asmdef Assets/Bastion/Tests/PlayMode/Bastion.Tests.PlayMode.asmdef Assets/Bastion/Scenes/BattlePrototype.unity Assets/Bastion/Tests/EditMode/Battle/BattlePrototypeBuilderTests.cs Assets/Bastion/Tests/PlayMode/EnemyMovementPlayModeTests.cs Assets/Bastion/Tests/PlayMode/MinimalCombatPlayModeTests.cs
git commit -m "feat: assemble playable minimal combat scene"
```

Do not stage the user's existing root ignore changes, tutorial deletions, package manifest, project version, or `Assets/Temp.meta`.

## Task 8: Verify and Record the Internship Increment

**Files:**
- Create: `docs/progress/2026-07-30-phase-2b-minimal-combat.md`
- Modify: `README.md`
- Update only if needed: `docs/backlog/technical-risks.md`

- [ ] **Step 1: Run one fresh completion gate**

Required evidence:

- Fresh compile: 0 errors, 0 warnings.
- Full EditMode: all pass.
- Full PlayMode: all pass.
- One runtime smoke from clean Bootstrap covering the authored deployment victory, followed by a fresh no-deployment defeat.
- Runtime smoke healthy with 0 errors; active scene returns cleanly after PlayMode.
- `git diff --check` passes.

Do not add a standalone Windows build for this small increment unless implementation changes build/package/platform behavior or reveals an Editor-only risk.

- [ ] **Step 2: Apply the risk gate to review findings**

Fix only blockers or reachable high risks affecting the approved acceptance path. Record non-blocking findings in `docs/backlog/technical-risks.md` with trigger, reachability, impact, mitigation, defer reason, revisit trigger, and future verification. Do not restart review loops for theoretical numeric, fault-injection, or unsupported-scale gaps.

- [ ] **Step 3: Write the progress record from actual evidence**

Follow `docs/templates/internship-increment-review.md` and include:

- Player-visible card/tile/facing deployment, block-two combat, five-enemy wave, victory, and defeat.
- `BattleRules -> BattleSession -> BattleState` and why composition was chosen instead of a parent class.
- A real key-code excerpt no longer than 20 lines.
- A death-versus-leak Bug judgment question with answer.
- A factual 30-60 second interview version.
- Actual commit range and verification counts/jobs.
- `Standalone Windows build: Not required` with the small-increment reason.
- Intentional exclusions and deferred risks.
- One retained screenshot or runtime recording reference if available.

- [ ] **Step 4: Update README status without overclaiming**

State that Phase 2B completes one playable minimal combat loop. Explicitly retain non-goals: no CP, retreat, enemy attacks, skills, multiple Agents, or production content pipeline.

- [ ] **Step 5: Commit the milestone record**

```powershell
git add README.md docs/progress/2026-07-30-phase-2b-minimal-combat.md docs/backlog/technical-risks.md
git commit -m "docs: record playable minimal combat milestone"
```

Stage `docs/backlog/technical-risks.md` only when this increment actually adds or updates a concrete deferred item.

## Completion Gate

Phase 2B is complete only when:

- Card -> legal tile -> four-direction confirmation deploys Pathfinder.
- Pathfinder visibly blocks at least one enemy and never exceeds capacity two.
- Five enemies resolve through mutually exclusive death or leak.
- Timely West deployment reaches Victory by local Tick 600.
- A fresh no-deployment battle reaches Defeat on the third leak by local Tick 600.
- HUD and one-shot feedback reflect but never mutate domain state.
- Runtime composition cleans subscriptions and Views on disable/unload.
- Fresh compile, full tests, and one end-to-end runtime smoke pass.
- The internship increment review is persisted with factual evidence.
- Non-blocking edge cases are deferred instead of expanding the timebox.
