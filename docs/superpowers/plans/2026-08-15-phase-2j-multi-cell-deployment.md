# Phase 2J Multi-Cell Deployment And Route Telegraph Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Replace Pathfinder's single hard-coded deployment point with 42 legal battlefield cells, preserve deterministic route-cell blocking and off-route attacks, and preview the authored enemy route before every wave.

**Architecture:** A fixed pure-C# `PrototypeBattleMap` owns all 48 cell kinds and seven route-cell-to-Move-node mappings. `BattleSession` remains the sole deployment, blocking, targeting, and outcome authority; `DeploymentInputController` owns only temporary pointer selection; `RouteTelegraphView` reads phase/path/runner state and never writes combat state. `BattlePrototypeBuilder` authors the one approved map, input surface, reusable previews, route line, materials, and strict scene references.

**Tech Stack:** Unity 2022.3 LTS, C# gameplay/runtime/editor assemblies, deterministic 30 Hz battle Tick, UGUI pointer events, `LineRenderer`, NUnit EditMode/PlayMode tests, UnitySkills REST at `http://127.0.0.1:8090/`, Builder-authored `BattlePrototype` scene.

---

## Execution And Cost Contract

- Approved specification: `docs/superpowers/specs/2026-08-15-phase-2j-multi-cell-deployment-design.md` at commit `70bfbd8`.
- Before Task 1, create and switch to `codex/phase-2j-multi-cell-deployment` from the commit containing this plan. Preserve every pre-existing dirty file and never stage `.superpowers/`, unrelated prefabs, `ArtReview.unity`, tutorial deletions, package/project settings, old screenshots, baseline screenshots, or `Assets/Temp.meta`.
- Do not push. Use focused local commits with the exact Phase 2J paths listed by each task.
- Default Phase 2J cap: `RMB 80`. The last owner-reported cumulative bill is `RMB 183`, and the remaining trial budget is `RMB 473.19`; Codex cannot read live billing. At owner-reported Phase 2J spend `RMB 56`, freeze optional visual polish, animation variants, and non-blocking test expansion. At `RMB 80`, add no behavior and close the smallest runnable truthful handoff unless the owner raises the cap.
- The approved increment is expected to exceed one hour and is mostly specified implementation, test migration, Builder work, and mechanical verification. The owner currently prefers a separate `v4pro` task rather than Terra for Tasks 1-6. Sol retains design/Tick-order decisions, conflicts that survive two repair attempts, final diff review, verification judgment, four beginner review rounds, consolidated review, and cost settlement.
- Run Unity Test Runner jobs serially. Poll each returned job ID until a terminal result before starting another job.
- Every asynchronous wait names an observable condition and has a realtime diagnostic deadline. Never use `WaitForSeconds`, `Task.Delay`, `Thread.Sleep`, a fixed frame count, or a longer timeout as completion evidence. Animation-progress tests may advance an explicit presentation clock because elapsed progress is the behavior under test.
- Preserve the approved boundary: one Pathfinder, one fixed 8 by 6 prototype map, one path, one entry, one goal. Do not add Rusher, a unit collection, high-ground deployment, general map authoring, NavMesh, physics blocking, particles, audio, or copied Arknights assets/layouts.

## Player-Visible Acceptance

1. Selecting Pathfinder shows exactly 42 legal-cell hints; the four high-ground cells, entry `(0,2)`, and goal `(7,3)` are unavailable.
2. A map click selects one legal cell, moves one highlight and four facing controls, previews the rotated two-cell range, and queues only a complete legal cell-plus-facing command for the next Tick.
3. Deployments at early `(1,2)`, turn `(3,3)`, and late `(6,3)` route cells block at their exact mapped Move nodes. Passed enemies never snap backward or become recaptured there.
4. A legal off-route cell cannot block. It attacks a route enemy only when the rotated logical range contains the enemy cell.
5. Retreat, defeat, redeployment cooldown, escalating cost, skill, enemy counterattack, pause/speed, retry, waves, and outcomes retain their current domain behavior from the newly selected cell.
6. A red-orange route line plays once in every Preparing and Resting phase, draws for normalized progress `0.00-0.70`, holds for `0.70-0.85`, fades for `0.85-1.00`, freezes when paused, follows battle scale, and is hidden in Active or terminal states.
7. The authored Bootstrap smoke captures a 1920 by 1080 Preparing screenshot with route plus legal hints, deploys at a non-default route cell, observes blocking/combat, and reaches the existing three-wave Victory with no new Console warning/error.

## Highest Reachable Risks

1. **Selected-cell/node disagreement:** a route cell must resolve one exact Move-node index for both pre-node movement stopping and at-node block establishment. Never infer it from Transform distance, Collider overlap, tile material, or one global deployment index.
2. **Input/HUD event collision:** the one transparent battlefield surface must be below HUD controls in Canvas raycast order. A HUD click must not also select a map cell, and `BattleGrid.GetCell` clamping must not turn an outside click into an edge-cell deployment.

## File Map

### Create

- `Assets/Bastion/Gameplay/Battle/PrototypeBattleMap.cs` and `.meta`: fixed cell kinds, legality, exact blocking mappings, canonical path, and strict construction validation.
- `Assets/Bastion/Tests/EditMode/Battle/PrototypeBattleMapTests.cs` and `.meta`: all 48 coordinates, counts, path geometry, bounds, and invalid configuration evidence.
- `Assets/Bastion/Tests/EditMode/Battle/MultiCellDeploymentTests.cs` and `.meta`: legal/illegal command matrix, route blocking, passed-node behavior, off-route range behavior, and redeployment cell replacement.
- `Assets/Bastion/Runtime/Battle/BattlefieldInputSurface.cs` and `.meta`: one UGUI pointer receiver that forwards left-click screen coordinates only.
- `Assets/Bastion/Tests/PlayMode/MultiCellDeploymentPlayModeTests.cs` and `.meta`: pointer projection, selection replacement, UI state, complete command, cleanup, and HUD interception.
- `Assets/Bastion/Runtime/Battle/RouteTelegraphView.cs` and `.meta`: presentation-only route drawing, hold/fade timeline, pause/speed, phase reset, and cleanup.
- `Assets/Bastion/Tests/PlayMode/RouteTelegraphPlayModeTests.cs` and `.meta`: deterministic presentation-clock and lifecycle evidence.
- `Assets/Bastion/Art/Materials/Prototype/MAT_DeploymentHint.mat` and `.meta`: original transparent Bastion cyan overlay material.
- `Assets/Bastion/Art/Materials/Prototype/MAT_RouteTelegraph.mat` and `.meta`: original transparent red-orange danger-line material.
- `Assets/Screenshots/phase-2j-multi-cell-deployment.png` and `.meta`: final 1920 by 1080 Preparing evidence.
- `docs/progress/2026-08-15-phase-2j-multi-cell-deployment.md`: factual evidence, review ledger, interview card, portfolio record, deviations, and contribution boundary.

### Modify

- `Assets/Bastion/Gameplay/Battle/BattleGrid.cs`: add width/height and non-clamping `TryGetCell`.
- `Assets/Bastion/Gameplay/Battle/BattleRules.cs`: own `PrototypeBattleMap`; remove the single deployment cell/node authority.
- `Assets/Bastion/Gameplay/Battle/BattleSession.cs`: validate selected cells, revalidate pending commands, resolve per-cell blocking, and retain range targeting from `Pathfinder.Cell`.
- `Assets/Bastion/Runtime/Battle/DeploymentInputController.cs`: replace fixed tile Button input with projected cell selection and reusable preview state.
- `Assets/Bastion/Runtime/Enemies/BattlePrototypeInstaller.cs`: use the canonical path/map, bind telegraph/input, remove fixed deployment-tile dependency, and sync lifecycle cleanup.
- `Assets/Bastion/Editor/Battle/BattlePrototypeBuilder.cs`: rebuild exact map tile kinds, 42 hints, one input surface, one selection root, two range previews, four direction controls, telegraph hierarchy/material, and strict references.
- `Assets/Bastion/Scenes/BattlePrototype.unity`: Builder-authored Phase 2J scene contract.
- `Assets/Bastion/Tests/EditMode/Battle/BattlePrototypeBuilderTests.cs`: exact scene/map/hierarchy/material/reference assertions.
- `Assets/Bastion/Tests/EditMode/Battle/BattleSessionTests.cs`, `EmergencyRepairTests.cs`, `RedeploymentCooldownTests.cs`, and `WaveRhythmTests.cs`: replace legacy global deployment cell/node references with explicit fixture cells and map lookups.
- `Assets/Bastion/Tests/PlayMode/MinimalCombatPlayModeTests.cs`, `EmergencyRepairPlayModeTests.cs`, `RedeploymentCooldownPlayModeTests.cs`, `WaveRhythmPlayModeTests.cs`, and `EnemyMovementPlayModeTests.cs`: update input fixtures, canonical path helpers, installer helpers, and regression assertions.

## Task 1: Fixed Prototype Map And Canonical Path

**Files:** create `PrototypeBattleMap.cs` and `PrototypeBattleMapTests.cs`; modify `BattleGrid.cs` only. Keep `BattleRules` disconnected until Task 2 so the existing six-node fixtures remain GREEN during this commit.

- [ ] **Step 1: Write the RED map and boundary tests**

Create `PrototypeBattleMapTests.cs` with these focused behaviors:

```csharp
using System;
using System.Linq;
using Bastion.Core.Grid;
using Bastion.Core.Math;
using Bastion.Gameplay.Battle;
using Bastion.Gameplay.Pathing;
using NUnit.Framework;

namespace Bastion.Tests.EditMode.Battle
{
    public sealed class PrototypeBattleMapTests
    {
        [Test]
        public void Create_ContainsExactFortyEightCellContract()
        {
            BattlePath path = PrototypeBattleMap.CreatePath();
            PrototypeBattleMap map = PrototypeBattleMap.Create(path);

            Assert.That(map.Cells, Has.Count.EqualTo(48));
            Assert.That(map.Cells.Select(cell => cell.Cell).Distinct(), Has.Count.EqualTo(48));
            Assert.That(map.Cells.Count(cell => cell.IsPathfinderLegal), Is.EqualTo(42));
            Assert.That(map.Cells.Count(cell => cell.Kind == PrototypeCellKind.Route), Is.EqualTo(7));
            Assert.That(map.Cells.Count(cell => cell.Kind == PrototypeCellKind.OrdinaryGround), Is.EqualTo(35));
            Assert.That(map.Cells.Count(cell => cell.Kind == PrototypeCellKind.HighGround), Is.EqualTo(4));
            Assert.That(map.GetCell(new GridCoord(0, 2)).Kind, Is.EqualTo(PrototypeCellKind.Entry));
            Assert.That(map.GetCell(new GridCoord(7, 3)).Kind, Is.EqualTo(PrototypeCellKind.Goal));
        }

        [Test]
        public void Create_MapsEveryRouteCellToItsExactMoveNodeCenter()
        {
            BattlePath path = PrototypeBattleMap.CreatePath();
            PrototypeBattleMap map = PrototypeBattleMap.Create(path);
            GridCoord[] routeCells =
            {
                new GridCoord(1, 2), new GridCoord(2, 2), new GridCoord(3, 2),
                new GridCoord(3, 3), new GridCoord(4, 3), new GridCoord(5, 3),
                new GridCoord(6, 3)
            };

            foreach (GridCoord cell in routeCells)
            {
                Assert.That(map.TryGetBlockingMoveNodeIndex(cell, out int nodeIndex), Is.True);
                Assert.That(path[nodeIndex].Kind, Is.EqualTo(PathNodeKind.Move));
                Assert.That(path[nodeIndex].Position, Is.EqualTo(BattleGrid.GetWorldCenter(cell)));
            }
        }

        [Test]
        public void CreatePath_PreservesDistanceTurnStopAndGoal()
        {
            BattlePath path = PrototypeBattleMap.CreatePath();

            Assert.That(path.TotalDistance, Is.EqualTo(13.5f));
            Assert.That(path[3].Position, Is.EqualTo(new Float2(-1.5f, -0.75f)));
            Assert.That(path[4].Kind, Is.EqualTo(PathNodeKind.Stop));
            Assert.That(path[4].Duration, Is.EqualTo(1f));
            Assert.That(path[path.NodeCount - 1].Position, Is.EqualTo(new Float2(6f, 0.75f)));
        }

        [TestCase(-6f, -4.5f, 0, 0, true)]
        [TestCase(5.999f, 4.499f, 7, 5, true)]
        [TestCase(6f, 0f, 0, 0, false)]
        [TestCase(-6.001f, 0f, 0, 0, false)]
        [TestCase(0f, 4.5f, 0, 0, false)]
        [TestCase(0f, -4.501f, 0, 0, false)]
        public void TryGetCell_RejectsOutsideInsteadOfClamping(
            float x, float z, int expectedX, int expectedZ, bool expected)
        {
            bool actual = BattleGrid.TryGetCell(new Float2(x, z), out GridCoord cell);

            Assert.That(actual, Is.EqualTo(expected));
            if (expected)
                Assert.That(cell, Is.EqualTo(new GridCoord(expectedX, expectedZ)));
        }

        [Test]
        public void Constructor_RejectsDuplicateMissingOutOfBoundsUnknownAndWrongMapping()
        {
            BattlePath path = PrototypeBattleMap.CreatePath();
            PrototypeBattleMap valid = PrototypeBattleMap.Create(path);
            PrototypeCellDefinition[] cells = valid.Cells.ToArray();

            Assert.Throws<ArgumentException>(() =>
                new PrototypeBattleMap(path, cells.Take(47).ToArray()));
            Assert.Throws<ArgumentException>(() =>
                new PrototypeBattleMap(path, cells.Take(47).Concat(new[] { cells[0] }).ToArray()));

            PrototypeCellDefinition[] outside = cells.ToArray();
            outside[0] = new PrototypeCellDefinition(
                new GridCoord(8, 0), PrototypeCellKind.OrdinaryGround,
                PrototypeCellDefinition.NoBlockingMoveNode);
            Assert.Throws<ArgumentOutOfRangeException>(() => new PrototypeBattleMap(path, outside));

            PrototypeCellDefinition[] unknown = cells.ToArray();
            unknown[0] = new PrototypeCellDefinition(
                unknown[0].Cell, (PrototypeCellKind)int.MaxValue,
                PrototypeCellDefinition.NoBlockingMoveNode);
            Assert.Throws<ArgumentException>(() => new PrototypeBattleMap(path, unknown));

            PrototypeCellDefinition[] wrongMapping = cells.ToArray();
            int routeIndex = Array.FindIndex(wrongMapping,
                cell => cell.Cell == new GridCoord(1, 2));
            wrongMapping[routeIndex] = new PrototypeCellDefinition(
                wrongMapping[routeIndex].Cell, PrototypeCellKind.Route, 2);
            Assert.Throws<ArgumentException>(() => new PrototypeBattleMap(path, wrongMapping));

            var misalignedPath = new BattlePath("misaligned-prototype", new[]
            {
                PathNode.Move(new Float2(-6f, -0.75f)),
                PathNode.Move(new Float2(-3.5f, -0.75f)),
                PathNode.Move(BattleGrid.GetWorldCenter(new GridCoord(2, 2))),
                PathNode.Move(new Float2(-1.5f, -0.75f)),
                PathNode.Stop(new Float2(-1.5f, -0.75f), 1f),
                PathNode.Move(BattleGrid.GetWorldCenter(new GridCoord(3, 2))),
                PathNode.Move(BattleGrid.GetWorldCenter(new GridCoord(3, 3))),
                PathNode.Move(BattleGrid.GetWorldCenter(new GridCoord(4, 3))),
                PathNode.Move(BattleGrid.GetWorldCenter(new GridCoord(5, 3))),
                PathNode.Move(BattleGrid.GetWorldCenter(new GridCoord(6, 3))),
                PathNode.Move(new Float2(6f, 0.75f))
            });
            Assert.Throws<ArgumentException>(() => PrototypeBattleMap.Create(misalignedPath));
        }
    }
}
```

- [ ] **Step 2: Run the focused RED tests**

Run UnitySkills EditMode filter `Bastion.Tests.EditMode.Battle.PrototypeBattleMapTests` and poll the job to terminal status.

Expected: compile/test failure because `PrototypeBattleMap`, `PrototypeCellDefinition`, `PrototypeCellKind`, and `BattleGrid.TryGetCell` do not exist.

- [ ] **Step 3: Add the smallest fixed map contract**

Create `PrototypeBattleMap.cs` with one prototype-specific immutable definition. Use these exact kinds and canonical node order:

```csharp
using System;
using System.Collections.Generic;
using Bastion.Core.Grid;
using Bastion.Core.Math;
using Bastion.Gameplay.Pathing;

namespace Bastion.Gameplay.Battle
{
    public enum PrototypeCellKind
    {
        OrdinaryGround,
        Route,
        HighGround,
        Entry,
        Goal
    }

    public readonly struct PrototypeCellDefinition
    {
        public const int NoBlockingMoveNode = -1;

        public PrototypeCellDefinition(
            GridCoord cell, PrototypeCellKind kind, int blockingMoveNodeIndex)
        {
            Cell = cell;
            Kind = kind;
            BlockingMoveNodeIndex = blockingMoveNodeIndex;
        }

        public GridCoord Cell { get; }
        public PrototypeCellKind Kind { get; }
        public int BlockingMoveNodeIndex { get; }
        public bool IsPathfinderLegal =>
            Kind == PrototypeCellKind.OrdinaryGround || Kind == PrototypeCellKind.Route;
    }

    public sealed class PrototypeBattleMap
    {
        private readonly PrototypeCellDefinition[] _cells;
        private readonly PrototypeCellDefinition[,] _lookup =
            new PrototypeCellDefinition[BattleGrid.Width, BattleGrid.Height];
        private readonly IReadOnlyList<PrototypeCellDefinition> _readOnlyCells;

        internal PrototypeBattleMap(
            BattlePath path, IReadOnlyList<PrototypeCellDefinition> cells)
        {
            if (path == null) throw new ArgumentNullException(nameof(path));
            if (cells == null) throw new ArgumentNullException(nameof(cells));
            if (cells.Count != BattleGrid.Width * BattleGrid.Height)
                throw new ArgumentException("Prototype map requires exactly 48 cells.", nameof(cells));
            ValidatePathContract(path);

            _cells = new PrototypeCellDefinition[cells.Count];
            var seen = new bool[BattleGrid.Width, BattleGrid.Height];
            for (int index = 0; index < cells.Count; index++)
            {
                PrototypeCellDefinition definition = cells[index];
                if (!BattleGrid.IsValidCell(definition.Cell))
                    throw new ArgumentOutOfRangeException(nameof(cells), definition.Cell,
                        "Prototype map cell is outside the 8 by 6 grid.");
                if (!Enum.IsDefined(typeof(PrototypeCellKind), definition.Kind))
                    throw new ArgumentException("Prototype map contains an unknown cell kind.", nameof(cells));
                if (seen[definition.Cell.X, definition.Cell.Z])
                    throw new ArgumentException("Prototype map contains a duplicate cell.", nameof(cells));

                PrototypeCellKind expectedKind = GetExpectedKind(definition.Cell);
                int expectedNode = GetExpectedBlockingMoveNodeIndex(definition.Cell);
                if (definition.Kind != expectedKind ||
                    definition.BlockingMoveNodeIndex != expectedNode)
                    throw new ArgumentException("Prototype map cell does not match the approved contract.", nameof(cells));
                if (expectedNode >= 0 &&
                    (expectedNode >= path.NodeCount ||
                     path[expectedNode].Kind != PathNodeKind.Move ||
                     !path[expectedNode].Position.Equals(BattleGrid.GetWorldCenter(definition.Cell))))
                    throw new ArgumentException("Route cell does not match its authored Move node.", nameof(path));

                seen[definition.Cell.X, definition.Cell.Z] = true;
                _cells[index] = definition;
                _lookup[definition.Cell.X, definition.Cell.Z] = definition;
            }

            for (int z = 0; z < BattleGrid.Height; z++)
                for (int x = 0; x < BattleGrid.Width; x++)
                    if (!seen[x, z])
                        throw new ArgumentException("Prototype map is missing an in-bounds cell.", nameof(cells));

            _readOnlyCells = Array.AsReadOnly(_cells);
        }

        public IReadOnlyList<PrototypeCellDefinition> Cells => _readOnlyCells;

        public static BattlePath CreatePath() => new BattlePath("battle-prototype", new[]
        {
            PathNode.Move(new Float2(-6f, -0.75f)),
            PathNode.Move(BattleGrid.GetWorldCenter(new GridCoord(1, 2))),
            PathNode.Move(BattleGrid.GetWorldCenter(new GridCoord(2, 2))),
            PathNode.Move(new Float2(-1.5f, -0.75f)),
            PathNode.Stop(new Float2(-1.5f, -0.75f), 1f),
            PathNode.Move(BattleGrid.GetWorldCenter(new GridCoord(3, 2))),
            PathNode.Move(BattleGrid.GetWorldCenter(new GridCoord(3, 3))),
            PathNode.Move(BattleGrid.GetWorldCenter(new GridCoord(4, 3))),
            PathNode.Move(BattleGrid.GetWorldCenter(new GridCoord(5, 3))),
            PathNode.Move(BattleGrid.GetWorldCenter(new GridCoord(6, 3))),
            PathNode.Move(new Float2(6f, 0.75f))
        });

        public static PrototypeBattleMap Create(BattlePath path)
        {
            var cells = new List<PrototypeCellDefinition>(
                BattleGrid.Width * BattleGrid.Height);
            for (int z = 0; z < BattleGrid.Height; z++)
                for (int x = 0; x < BattleGrid.Width; x++)
                {
                    var cell = new GridCoord(x, z);
                    cells.Add(new PrototypeCellDefinition(
                        cell, GetExpectedKind(cell), GetExpectedBlockingMoveNodeIndex(cell)));
                }
            return new PrototypeBattleMap(path, cells);
        }

        public PrototypeCellDefinition GetCell(GridCoord cell)
        {
            if (!BattleGrid.IsValidCell(cell))
                throw new ArgumentOutOfRangeException(nameof(cell));
            return _lookup[cell.X, cell.Z];
        }

        public bool IsPathfinderLegal(GridCoord cell) =>
            BattleGrid.IsValidCell(cell) && _lookup[cell.X, cell.Z].IsPathfinderLegal;

        public bool TryGetBlockingMoveNodeIndex(GridCoord cell, out int nodeIndex)
        {
            if (!BattleGrid.IsValidCell(cell))
            {
                nodeIndex = PrototypeCellDefinition.NoBlockingMoveNode;
                return false;
            }
            nodeIndex = _lookup[cell.X, cell.Z].BlockingMoveNodeIndex;
            return nodeIndex >= 0;
        }

        private static void ValidatePathContract(BattlePath path)
        {
            BattlePath expected = CreatePath();
            if (path.NodeCount != expected.NodeCount)
                throw new ArgumentException("Prototype path requires exactly 11 nodes.", nameof(path));

            for (int index = 0; index < expected.NodeCount; index++)
            {
                if (path[index].Kind != expected[index].Kind ||
                    !path[index].Position.Equals(expected[index].Position) ||
                    !path[index].Duration.Equals(expected[index].Duration))
                {
                    throw new ArgumentException(
                        $"Prototype path node {index} does not match the approved contract.",
                        nameof(path));
                }
            }
        }

        private static PrototypeCellKind GetExpectedKind(GridCoord cell)
        {
            if (cell == new GridCoord(0, 2)) return PrototypeCellKind.Entry;
            if (cell == new GridCoord(7, 3)) return PrototypeCellKind.Goal;
            if (cell == new GridCoord(2, 1) || cell == new GridCoord(5, 1) ||
                cell == new GridCoord(2, 4) || cell == new GridCoord(5, 4))
                return PrototypeCellKind.HighGround;
            return GetExpectedBlockingMoveNodeIndex(cell) >= 0
                ? PrototypeCellKind.Route
                : PrototypeCellKind.OrdinaryGround;
        }

        private static int GetExpectedBlockingMoveNodeIndex(GridCoord cell)
        {
            if (cell == new GridCoord(1, 2)) return 1;
            if (cell == new GridCoord(2, 2)) return 2;
            if (cell == new GridCoord(3, 2)) return 5;
            if (cell == new GridCoord(3, 3)) return 6;
            if (cell == new GridCoord(4, 3)) return 7;
            if (cell == new GridCoord(5, 3)) return 8;
            if (cell == new GridCoord(6, 3)) return 9;
            return PrototypeCellDefinition.NoBlockingMoveNode;
        }
    }
}
```

Modify `BattleGrid.cs` so input can reject outside points before cell conversion:

```csharp
public const int Width = 8;
public const int Height = 6;

public static bool TryGetCell(Float2 worldPosition, out GridCoord cell)
{
    float maximumX = Minimum.X + Width * CellSize;
    float maximumZ = Minimum.Y + Height * CellSize;
    if (worldPosition.X < Minimum.X || worldPosition.X >= maximumX ||
        worldPosition.Y < Minimum.Y || worldPosition.Y >= maximumZ)
    {
        cell = default;
        return false;
    }

    cell = new GridCoord(
        (int)System.Math.Floor((worldPosition.X - Minimum.X) / CellSize),
        (int)System.Math.Floor((worldPosition.Y - Minimum.Y) / CellSize));
    return true;
}
```

Do not connect `PrototypeBattleMap` to `BattleRules` in this task. That connection would make the still-unmigrated six-node test fixtures invalid before Task 2 can update them.

- [ ] **Step 4: Run GREEN and focused regressions**

Run, serially:

1. EditMode `PrototypeBattleMapTests`.
2. EditMode `BattleSessionTests`.
3. EditMode `EnemyMovementTests`.

Expected: every job terminal, zero failed/skipped/inconclusive, compile zero errors/warnings.

- [ ] **Step 5: Commit Task 1**

```powershell
git add -- Assets/Bastion/Gameplay/Battle/BattleGrid.cs Assets/Bastion/Gameplay/Battle/PrototypeBattleMap.cs Assets/Bastion/Gameplay/Battle/PrototypeBattleMap.cs.meta Assets/Bastion/Tests/EditMode/Battle/PrototypeBattleMapTests.cs Assets/Bastion/Tests/EditMode/Battle/PrototypeBattleMapTests.cs.meta
git commit -m "feat: define phase 2j prototype map"
```

## Task 2: Per-Cell Deployment, Blocking, And Range Combat

**Files:** create `MultiCellDeploymentTests.cs`; modify `BattleRules.cs`, `BattleSession.cs`, and the listed existing EditMode/PlayMode regression files.

- [ ] **Step 1: Write RED domain coverage**

Create `MultiCellDeploymentTests.cs` with these exact test cases:

```csharp
[Test]
public void TryQueueDeploy_AcceptsAllFortyTwoLegalCellsAndRejectsSixIllegalCells()
{
    BattleRules rules = BattleRules.CreatePrototype(PrototypeBattleMap.CreatePath());
    foreach (PrototypeCellDefinition definition in rules.Map.Cells)
    {
        BattleSession session = BattleSession.CreateWithoutAutomaticWavesForTests(rules);
        bool accepted = session.TryQueueDeploy(definition.Cell, GridDirection.North);
        Assert.That(accepted, Is.EqualTo(definition.IsPathfinderLegal), definition.Cell.ToString());
        if (accepted)
        {
            session.Tick();
            Assert.That(session.State.Pathfinder.Cell, Is.EqualTo(definition.Cell));
        }
        else
        {
            Assert.That(session.State.CommandPoints, Is.EqualTo(rules.InitialCommandPoints));
            Assert.That(session.State.Pathfinder.DeploymentCount, Is.Zero);
        }
    }
}

[TestCase(1, 2)]
[TestCase(3, 3)]
[TestCase(6, 3)]
public void Tick_BlocksAtSelectedRouteCellsExactMappedNode(int x, int z)
{
    BattleSession session = CreateSession();
    var cell = new GridCoord(x, z);
    Assert.That(session.TryQueueDeploy(cell, GridDirection.North), Is.True);
    session.Tick();
    BattleEnemy enemy = session.SpawnEnemyForTests();
    Assert.That(session.Rules.Map.TryGetBlockingMoveNodeIndex(cell, out int nodeIndex), Is.True);
    session.SetProgressForTests(enemy.Sequence, nodeIndex, 0d);

    session.Tick();

    Assert.That(enemy.IsBlocked, Is.True);
    Assert.That(enemy.Position, Is.EqualTo(BattleGrid.GetWorldCenter(cell)));
}

[Test]
public void Tick_DoesNotRecaptureEnemyPastSelectedRouteCell()
{
    BattleSession session = CreateSession();
    var cell = new GridCoord(3, 3);
    Assert.That(session.TryQueueDeploy(cell, GridDirection.North), Is.True);
    session.Tick();
    BattleEnemy enemy = session.SpawnEnemyForTests();
    Assert.That(session.Rules.Map.TryGetBlockingMoveNodeIndex(cell, out int nodeIndex), Is.True);
    session.SetProgressForTests(enemy.Sequence, nodeIndex, 0.2d);
    var before = enemy.Position;

    session.Tick();

    Assert.That(enemy.IsBlocked, Is.False);
    Assert.That(enemy.Position, Is.Not.EqualTo(before));
}

[Test]
public void Tick_OffRouteDeploymentAttacksCoveredEnemyWithoutBlocking()
{
    BattleSession session = CreateSession();
    Assert.That(session.TryQueueDeploy(new GridCoord(1, 1), GridDirection.North), Is.True);
    session.Tick();
    BattleEnemy enemy = session.SpawnEnemyForTests();
    session.SetProgressForTests(enemy.Sequence, 1, 0d);

    session.Tick();

    Assert.That(enemy.IsBlocked, Is.False);
    Assert.That(enemy.HP, Is.EqualTo(session.Rules.EnemyHitPoints - session.Rules.AttackDamage));
}

[Test]
public void Tick_OffRouteDeploymentDoesNotAttackOutsideRotatedRange()
{
    BattleSession session = CreateSession();
    Assert.That(session.TryQueueDeploy(new GridCoord(0, 0), GridDirection.North), Is.True);
    session.Tick();
    BattleEnemy enemy = session.SpawnEnemyForTests();
    session.SetProgressForTests(enemy.Sequence, 1, 0d);

    session.Tick();

    Assert.That(enemy.IsBlocked, Is.False);
    Assert.That(enemy.HP, Is.EqualTo(session.Rules.EnemyHitPoints));
}

private static BattleSession CreateSession() =>
    BattleSession.CreateWithoutAutomaticWavesForTests(
        BattleRules.CreatePrototype(PrototypeBattleMap.CreatePath()));
```

Add one retreat/redeployment test that deploys `(1,2)`, completes the existing 360-Tick cooldown by observing `RemainingRedeployTicks == 0`, deploys `(6,3)`, and asserts `Pathfinder.Cell == (6,3)` with the escalated cost and full HP.

- [ ] **Step 2: Run RED**

Run EditMode `MultiCellDeploymentTests`.

Expected: the legal-cell matrix and non-default route tests fail because `BattleSession` still accepts/blocks only the legacy `(3,2)` cell.

- [ ] **Step 3: Replace the global deployment node with selected-cell lookup**

In `BattleRules.cs`, set `Path`, construct `Map = PrototypeBattleMap.Create(Path)`, expose `public PrototypeBattleMap Map { get; }`, and remove `DeploymentCell` and `DeploymentNodeIndex`. `Map` becomes the only deployment-legality/blocking source.

In `BattleSession.TryQueueDeploy`, replace the equality check with:

```csharp
!Rules.Map.IsPathfinderLegal(cell) ||
!Enum.IsDefined(typeof(GridDirection), direction)
```

In `ApplyDeployment`, discard a stale command before cost mutation:

```csharp
if (redeployCooldownWasActive ||
    State.Outcome != BattleOutcome.Running ||
    State.Pathfinder.IsDeployed ||
    State.Pathfinder.RemainingRedeployTicks > 0 ||
    State.CommandPoints < deployment.Cost ||
    deployment.Cost != State.Pathfinder.NextDeploymentCost ||
    !Rules.Map.IsPathfinderLegal(deployment.Cell) ||
    !Enum.IsDefined(typeof(GridDirection), deployment.Direction))
{
    return;
}
```

Replace `EstablishBlocksForEnemiesAtDeploymentNode` and the blocking branch of `AdvanceAliveUnblockedEnemies` with one shared selected-node query:

```csharp
private bool TryGetActiveBlockingMoveNode(out int nodeIndex)
{
    if (!State.Pathfinder.IsDeployed)
    {
        nodeIndex = PrototypeCellDefinition.NoBlockingMoveNode;
        return false;
    }

    return Rules.Map.TryGetBlockingMoveNodeIndex(State.Pathfinder.Cell, out nodeIndex);
}

private void EstablishBlocksForEnemiesAtDeploymentNode()
{
    if (!TryGetActiveBlockingMoveNode(out int nodeIndex)) return;

    Float2 center = BattleGrid.GetWorldCenter(State.Pathfinder.Cell);
    for (int index = 0; index < State.Enemies.Count; index++)
    {
        BattleEnemy enemy = State.Enemies[index];
        if (enemy.IsAlive && !enemy.IsBlocked &&
            enemy.RuntimeState.CurrentMoveNodeIndex == nodeIndex &&
            enemy.RuntimeState.NextNodeIndex == nodeIndex + 1 &&
            enemy.Position.Equals(center) && CountBlocks() < Rules.BlockCount)
        {
            Block(enemy);
        }
    }
}
```

For each living unblocked enemy, call `AdvanceUntilMoveNode` only when a selected blocking node exists, the enemy is still before it, and capacity is available; otherwise call ordinary `Advance`. Never call `AdvanceUntilMoveNode` for an off-route deployment or an enemy at/after the selected node.

Keep `SelectTarget()` based on `Rules.AttackRange.GetCells(State.Pathfinder.Cell, State.Pathfinder.Facing)`. Do not add Collider or Transform queries.

- [ ] **Step 4: Migrate legacy test fixtures without retaining a fake global authority**

Across the listed EditMode and PlayMode files:

- Replace `session.Rules.DeploymentCell` with an explicit fixture `new GridCoord(3, 2)` where the test is intentionally preserving old behavior.
- Replace `session.Rules.DeploymentNodeIndex` with `GetBlockingNode(session.Rules, new GridCoord(3, 2))` using this local helper in each affected test class:

```csharp
private static int GetBlockingNode(BattleRules rules, GridCoord cell)
{
    Assert.That(rules.Map.TryGetBlockingMoveNodeIndex(cell, out int nodeIndex), Is.True);
    return nodeIndex;
}
```

- Replace duplicate six-node prototype paths with `PrototypeBattleMap.CreatePath()` unless that test intentionally verifies malformed path construction.
- Preserve test meaning: cooldown tests still observe the exact 360-to-zero boundary; skill tests still verify skill reset; wave tests still verify the same schedule; authored tests still use condition-based scene/outcome waits.

- [ ] **Step 5: Run GREEN and affected regressions**

Run, serially: `MultiCellDeploymentTests`, `BattleSessionTests`, `RedeploymentCooldownTests`, `EmergencyRepairTests`, `WaveRhythmTests`, and EditMode `EnemyMovementTests`.

Then compile and run focused PlayMode `MinimalCombatPlayModeTests`, `EmergencyRepairPlayModeTests`, `RedeploymentCooldownPlayModeTests`, `WaveRhythmPlayModeTests`, and `EnemyMovementPlayModeTests` after their fixture migrations.

Expected: zero failures and zero compile warnings/errors. A regression failure must be diagnosed as changed contract versus real defect; do not weaken an assertion merely to restore GREEN.

- [ ] **Step 6: Commit Task 2**

Stage only the domain files, `MultiCellDeploymentTests` plus meta, and explicitly migrated regression test files.

```powershell
git add -- Assets/Bastion/Gameplay/Battle/BattleRules.cs Assets/Bastion/Gameplay/Battle/BattleSession.cs Assets/Bastion/Tests/EditMode/Battle/MultiCellDeploymentTests.cs Assets/Bastion/Tests/EditMode/Battle/MultiCellDeploymentTests.cs.meta Assets/Bastion/Tests/EditMode/Battle/BattleSessionTests.cs Assets/Bastion/Tests/EditMode/Battle/EmergencyRepairTests.cs Assets/Bastion/Tests/EditMode/Battle/RedeploymentCooldownTests.cs Assets/Bastion/Tests/EditMode/Battle/WaveRhythmTests.cs Assets/Bastion/Tests/PlayMode/MinimalCombatPlayModeTests.cs Assets/Bastion/Tests/PlayMode/EmergencyRepairPlayModeTests.cs Assets/Bastion/Tests/PlayMode/RedeploymentCooldownPlayModeTests.cs Assets/Bastion/Tests/PlayMode/WaveRhythmPlayModeTests.cs Assets/Bastion/Tests/PlayMode/EnemyMovementPlayModeTests.cs
git commit -m "feat: resolve multi-cell deployment combat"
```

## Task 3: Pointer Selection And Reusable Placement Presentation

**Files:** create `BattlefieldInputSurface.cs` and `MultiCellDeploymentPlayModeTests.cs`; modify `DeploymentInputController.cs` and affected PlayMode fixtures.

- [ ] **Step 1: Write RED input tests**

Build one focused fixture with an orthographic/perspective battle camera, Canvas/EventSystem, one `BattlefieldInputSurface`, 42 hint GameObjects, one selection root/highlight, four direction Buttons, and two range previews. Cover these cases:

```csharp
[Test]
public void BeginPlacement_ShowsExactlyFortyTwoHintsAndNoSelection()

[Test]
public void PointerClick_SelectsLegalCellAndReplacesTemporarySelection()

[Test]
public void PointerClick_OutsideOrIllegalPreservesSelectionAndDomainState()

[Test]
public void DirectionHover_RotatesRangeAroundSelectedCell()

[UnityTest]
public IEnumerator DirectionClick_QueuesCompleteCommandForNextTick()

[Test]
public void HudRaycastAboveSurface_DoesNotForwardBattlefieldClick()

[Test]
public void CancelDisableTerminalAndUnbind_ClearEveryPlacementObject()
```

The selection test must project the screen center of `(1,1)`, then `(6,3)`, and assert no CP/deployment mutation before direction confirmation. Boundary cases must include exact world minimum and maximum-excluded coordinates through `BattleGrid.TryGetCell`.

- [ ] **Step 2: Run RED**

Run PlayMode `MultiCellDeploymentPlayModeTests`.

Expected: compile/test failure because `BattlefieldInputSurface` and temporary selected-cell input do not exist.

- [ ] **Step 3: Add one pointer-forwarding surface**

Create `BattlefieldInputSurface.cs`:

```csharp
using UnityEngine;
using UnityEngine.EventSystems;

namespace Bastion.Runtime.Battle
{
    public sealed class BattlefieldInputSurface : MonoBehaviour, IPointerClickHandler
    {
        private DeploymentInputController _controller;

        internal void Bind(DeploymentInputController controller) =>
            _controller = controller;

        internal void Unbind() => _controller = null;

        public void OnPointerClick(PointerEventData eventData)
        {
            if (_controller != null &&
                eventData.button == PointerEventData.InputButton.Left)
            {
                _controller.TrySelectScreenPosition(eventData.position);
            }
        }
    }
}
```

- [ ] **Step 4: Refactor input around temporary `GridCoord?` selection**

Replace the fixed `tileButton` and fixed `deploymentTile` fields with:

```csharp
[SerializeField] private BattlefieldInputSurface battlefieldInputSurface;
[SerializeField] private GameObject[] legalCellHints;
[SerializeField] private Transform selectionRoot;
[SerializeField] private Button[] directionButtons;
[SerializeField] private Camera battleCamera;
[SerializeField] private GameObject highlight;
[SerializeField] private GameObject[] rangePreviews;

private GridCoord? _selectedCell;
private bool _placementActive;
```

`IsConfigured` must require one surface, 42 non-null hints, one selection root/highlight, four Buttons, two previews, and one camera. `BeginPlacement` must clear stale selection, enable the one surface, show all hints, and leave selection/directions/range hidden. `CanBeginPlacement` must include outcome, undeployed state, zero cooldown, and `CommandPoints >= NextDeploymentCost`.

Implement selection with a fixed ground plane and non-clamping conversion:

```csharp
internal bool TrySelectScreenPosition(Vector2 screenPosition)
{
    if (!_placementActive || !CanBeginPlacement()) return false;
    Ray ray = battleCamera.ScreenPointToRay(screenPosition);
    var plane = new Plane(Vector3.up, Vector3.zero);
    if (!plane.Raycast(ray, out float distance)) return false;
    Vector3 world = ray.GetPoint(distance);
    if (!BattleGrid.TryGetCell(new Float2(world.x, world.z), out GridCoord cell) ||
        !_session.Rules.Map.IsPathfinderLegal(cell))
        return false;

    _selectedCell = cell;
    Float2 center = BattleGrid.GetWorldCenter(cell);
    selectionRoot.position = new Vector3(center.X, selectionRoot.position.y, center.Y);
    highlight.SetActive(true);
    for (int index = 0; index < directionButtons.Length; index++)
        directionButtons[index].gameObject.SetActive(true);
    ProjectSelectionControls();
    return true;
}
```

`ProjectSelectionControls` converts `selectionRoot.position` to screen space and applies the existing 64-pixel cardinal offsets. `ShowRange(direction)` must return when there is no selected cell and otherwise use:

```csharp
GridCoord[] cells = _session.Rules.AttackRange.GetCells(_selectedCell.Value, direction);
```

Direction confirmation must call:

```csharp
_session.TryQueueDeploy(_selectedCell.Value, direction)
```

Add `using Bastion.Core.Math;` for the projected world point. `OnEnable` must call `battlefieldInputSurface.Bind(this)` before wiring the four direction listeners; `OnDisable` must unbind the surface before removing listeners. `HideAll` must disable surface, 42 hints, highlight, directions, and ranges, then set `_selectedCell = null` and `_placementActive = false`. `Update` may reproject the four direction controls while placement is active; do not add one `Update` per hint.

- [ ] **Step 5: Run GREEN and input regressions**

Run `MultiCellDeploymentPlayModeTests`, then the five affected existing PlayMode classes. Verify no test creates 42 Buttons; the fixture uses 42 inert hint GameObjects and one pointer surface.

- [ ] **Step 6: Commit Task 3**

```powershell
git add -- Assets/Bastion/Runtime/Battle/BattlefieldInputSurface.cs Assets/Bastion/Runtime/Battle/BattlefieldInputSurface.cs.meta Assets/Bastion/Runtime/Battle/DeploymentInputController.cs Assets/Bastion/Tests/PlayMode/MultiCellDeploymentPlayModeTests.cs Assets/Bastion/Tests/PlayMode/MultiCellDeploymentPlayModeTests.cs.meta Assets/Bastion/Tests/PlayMode/MinimalCombatPlayModeTests.cs Assets/Bastion/Tests/PlayMode/EmergencyRepairPlayModeTests.cs Assets/Bastion/Tests/PlayMode/RedeploymentCooldownPlayModeTests.cs Assets/Bastion/Tests/PlayMode/WaveRhythmPlayModeTests.cs Assets/Bastion/Tests/PlayMode/EnemyMovementPlayModeTests.cs
git commit -m "feat: select pathfinder deployment cells"
```

## Task 4: Presentation-Only Route Telegraph

**Files:** create `RouteTelegraphView.cs` and `RouteTelegraphPlayModeTests.cs`.

- [ ] **Step 1: Write RED telegraph tests with an explicit presentation clock**

Create a fixture containing `BattleRunner`, `BattleSession`, and `LineRenderer`. Call an internal `AdvancePresentation(float unscaledDeltaTime)` instead of waiting wall-clock time. Cover:

```csharp
[Test] public void Bind_PreparingStartsHiddenToGrowingEntryFirstLine()
[Test] public void Advance_DrawHoldFadeUsesSeventyFifteenFifteenTimeline()
[Test] public void Advance_PauseFreezesAndTacticalNormalFastUseHalfOneTwoScale()
[Test] public void PhaseChange_RestingResetsOnceAndActiveHidesImmediately()
[Test] public void TerminalUnbindDisableAndRetryResetHideAndClearProgress()
[Test] public void Advance_NeverMutatesWavePathEnemyOrOutcomeState()
```

Snapshot `CurrentTick`, `WavePhase`, `RemainingPhaseTicks`, `Outcome`, enemy count, and every `BattlePath` node before view advancement; assert all are unchanged afterward.

- [ ] **Step 2: Run RED**

Run PlayMode `RouteTelegraphPlayModeTests`.

Expected: compile failure because `RouteTelegraphView` does not exist.

- [ ] **Step 3: Implement deterministic route presentation**

Create `RouteTelegraphView` with serialized `LineRenderer`, `yOffset = 0.08f`, cached unique consecutive path points, cumulative distances, base colors, bound session/runner, observed phase/wave identity, and normalized presentation progress.

Required public/internal boundary:

```csharp
public bool IsConfigured => lineRenderer != null;
public void Bind(BattleSession session, BattleRunner runner);
public void Unbind();
internal void AdvancePresentation(float unscaledDeltaTime);
internal float NormalizedProgress { get; }
internal bool IsVisible => lineRenderer != null && lineRenderer.enabled;
```

`Update()` calls `AdvancePresentation(Time.unscaledDeltaTime)`. The method must:

1. Hide when unbound, outcome is terminal, or phase is Active/Completed.
2. Detect a new `(WavePhase, CurrentWaveIndex)` Preparing/Resting identity and reset progress exactly once.
3. Return without progress change while `runner.IsPaused`.
4. Advance by `unscaledDeltaTime * scaleMultiplier / phaseDurationSeconds`, where Tactical/Normal/Fast are `0.5/1/2` and phase duration is the corresponding rules Tick budget divided by 30.
5. Draw distance `Clamp01(progress / 0.70) * totalPathDistance` for `0.00-0.70`, hold the full route for `0.70-0.85`, then set line alpha to `1 - (progress - 0.85) / 0.15`.
6. Use entry-to-goal point order, skip only consecutive duplicate positions caused by Stop nodes, and interpolate the final visible endpoint within the current segment.
7. Never call `BattleSession.Tick`, mutate state/path, or gate phase transitions.

`Unbind` and `OnDisable` reset progress to zero, clear cached points, set `positionCount = 0`, and disable the line.

- [ ] **Step 4: Run GREEN and runner regressions**

Run PlayMode `RouteTelegraphPlayModeTests`, `BattleRunnerPlayModeTests`, and `WaveRhythmPlayModeTests` serially.

- [ ] **Step 5: Commit Task 4**

```powershell
git add -- Assets/Bastion/Runtime/Battle/RouteTelegraphView.cs Assets/Bastion/Runtime/Battle/RouteTelegraphView.cs.meta Assets/Bastion/Tests/PlayMode/RouteTelegraphPlayModeTests.cs Assets/Bastion/Tests/PlayMode/RouteTelegraphPlayModeTests.cs.meta
git commit -m "feat: present phase route telegraph"
```

## Task 5: Builder, Materials, Installer, And Authored Scene

**Files:** create the two material assets; modify Builder, Installer, Builder tests, scene, and affected authored fixtures.

- [ ] **Step 1: Write RED Builder/Installer contract assertions**

Extend `BattlePrototypeBuilderTests` so both generated and committed authored scenes assert:

- Exactly 48 direct `Tile_x_z` children under `[Environment]` with no duplicates.
- Seven route cells use `ENV_Tile_Road`/`MAT_Road`, four high-ground cells use `ENV_Tile_HighGround`/`MAT_HighGround`, and the remaining ground, entry-cell surface, and goal-cell surface use ordinary ground presentation as specified.
- `[Deployment]/LegalHints` contains exactly 42 non-Button hint objects; `[Deployment]/Selection` contains one Highlight and two range previews.
- `[UI]/BattlefieldInputSurface` contains exactly one `BattlefieldInputSurface` and one raycastable transparent `Image`; it is the first direct child of `[UI]`, below the later HUD and direction controls in sibling/raycast order.
- Exactly four direction Buttons exist and no `DeploymentTileButton` exists.
- `[Battle]/RouteTelegraph` contains one configured `RouteTelegraphView` and `LineRenderer` using `MAT_RouteTelegraph` with red-orange transparent color.
- `DeploymentInputController.IsConfigured`, `RouteTelegraphView.IsConfigured`, HUD, controls, and installer references are strict and complete.
- Entry and goal keep the approved upright right-facing rotation.

Run EditMode `BattlePrototypeBuilderTests` and confirm RED against the old authored scene.

- [ ] **Step 2: Author original overlay materials**

Create/import:

- `MAT_DeploymentHint.mat`: URP transparent surface, ZWrite off, cyan base color near `(0.20, 0.90, 1.00, 0.55)`, transparent render queue.
- `MAT_RouteTelegraph.mat`: URP transparent surface, ZWrite off, red-orange base color near `(1.00, 0.24, 0.08, 0.90)`, transparent render queue.

Use Unity material APIs/Inspector serialization rather than hand-editing opaque YAML. Validate both shaders before scene rebuild.

- [ ] **Step 3: Rebuild the exact environment and placement hierarchy**

In `BattlePrototypeBuilder`:

1. Load `ENV_Tile_Ground.fbx`, `ENV_Tile_Road.fbx`, and `ENV_Tile_HighGround.fbx` plus their matching materials.
2. In the working BattlePrototype copy only, remove direct `[Environment]` children whose names match an exact `Tile_x_z` coordinate; preserve walls, lighting, Entry, and Goal.
3. Iterate `PrototypeBattleMap.Create(PrototypeBattleMap.CreatePath()).Cells` once. Instantiate the approved tile prefab at `BattleGrid.GetWorldCenter(cell)`, name it `Tile_x_z`, and assign the matching shared material. Route gets Road, HighGround gets HighGround, every other kind gets Ground.
4. Replace `CreateDeployment` with a result containing `Selection`, `Highlight`, two range previews, `LegalHints`, and the 42 hint objects. Each hint is one five-position world-space `LineRenderer` square around its cell boundary, uses the approved cyan material, has width `0.035`, sits just above the ground, and is inactive by default. Hints contain no Button, Collider, or `Update` behavior.
5. Create one full-stretch transparent `BattlefieldInputSurface` as the first direct child of the Canvas `[UI]`, before creating HUD and direction controls, so those later siblings win raycasts. Keep it inactive by default.
6. Keep four direction Buttons and place them only through controller projection. Remove `DeploymentTileButton`.
7. Create `[Battle]/RouteTelegraph`, its `LineRenderer`, and `RouteTelegraphView`; configure world space, width, no shadows, route material, and inactive/empty initial state.

- [ ] **Step 4: Bind canonical runtime contracts**

In `BattlePrototypeInstaller`:

- Replace `deploymentTile` with serialized `RouteTelegraphView routeTelegraph`.
- Require `routeTelegraph != null && routeTelegraph.IsConfigured` in `OnEnable`.
- Construct the session with `BattleRules.CreatePrototype(PrototypeBattleMap.CreatePath())`.
- Call `deploymentInput.Bind(_session, battleCamera)` and `routeTelegraph.Bind(_session, _runner)` before subscribing the Tick handler.
- Call `routeTelegraph.Unbind()` during cleanup before clearing session/runner.
- Change the test helper to `TryDeployForTests(GridCoord cell, GridDirection direction)` and update authored tests to pass explicit `(3,2)` unless Phase 2J acceptance intentionally uses another cell.
- Remove the private duplicate `CreateDemoPath` method and unused path/math usings.

Update Builder serialized references to `battlefieldInputSurface`, 42 hints, `selectionRoot`, four directions, highlight, two ranges, and installer `routeTelegraph`. Update `ValidateInstallerProperties` to match the new exact field names.

- [ ] **Step 5: Run Builder and authored-scene GREEN**

Use Unity menu `Bastion/Battle/Rebuild Movement Prototype`. Wait for compilation/import terminal success and the expected active scene/objects, not a fixed delay.

Run, serially:

1. EditMode `BattlePrototypeBuilderTests`.
2. PlayMode `MultiCellDeploymentPlayModeTests`.
3. PlayMode `RouteTelegraphPlayModeTests`.
4. PlayMode `MinimalCombatPlayModeTests`.
5. PlayMode `EmergencyRepairPlayModeTests`.
6. PlayMode `RedeploymentCooldownPlayModeTests`.
7. PlayMode `WaveRhythmPlayModeTests`.

Run scene validation, missing-reference validation, missing-script validation, and shader-error validation. Expected: zero errors/warnings, with only previously accepted duplicate-name Info if still present.

- [ ] **Step 6: Commit Task 5**

Stage only Builder/Installer/tests, the generated BattlePrototype scene, and the two material assets/metas.

```powershell
git add -- Assets/Bastion/Editor/Battle/BattlePrototypeBuilder.cs Assets/Bastion/Runtime/Enemies/BattlePrototypeInstaller.cs Assets/Bastion/Scenes/BattlePrototype.unity Assets/Bastion/Tests/EditMode/Battle/BattlePrototypeBuilderTests.cs Assets/Bastion/Tests/PlayMode/MinimalCombatPlayModeTests.cs Assets/Bastion/Tests/PlayMode/EmergencyRepairPlayModeTests.cs Assets/Bastion/Tests/PlayMode/RedeploymentCooldownPlayModeTests.cs Assets/Bastion/Tests/PlayMode/WaveRhythmPlayModeTests.cs Assets/Bastion/Tests/PlayMode/EnemyMovementPlayModeTests.cs Assets/Bastion/Art/Materials/Prototype/MAT_DeploymentHint.mat Assets/Bastion/Art/Materials/Prototype/MAT_DeploymentHint.mat.meta Assets/Bastion/Art/Materials/Prototype/MAT_RouteTelegraph.mat Assets/Bastion/Art/Materials/Prototype/MAT_RouteTelegraph.mat.meta
git commit -m "feat: author phase 2j battlefield presentation"
```

## Task 6: Authored Vertical Slice, Full Verification, And Factual Handoff

**Files:** modify authored smoke tests; create screenshot and progress record.

- [ ] **Step 1: Add one condition-driven authored acceptance smoke**

Add a single PlayMode test that:

1. Loads Bootstrap and waits until BattlePrototype is active with exactly one initialized non-faulted runner, one enabled installer, bound input, and visible Preparing telegraph.
2. Calls `BeginPlacement`, waits until exactly 42 hints are active and the telegraph has a visible non-zero route segment, captures `Assets/Screenshots/phase-2j-multi-cell-deployment.png` after one `WaitForEndOfFrame` render synchronization, then waits until the file exists with a fresh write time, valid PNG header, non-zero length, and `1920x1080` dimensions.
3. Selects non-default route cell `(3,3)` through the controller's screen projection and confirms a cardinal direction through the actual direction Button.
4. Waits until `Pathfinder.IsDeployed && Pathfinder.Cell == (3,3)`.
5. Uses the existing repair activation policy only when the domain skill is Ready and Pathfinder HP is below max.
6. Observes at least one blocked enemy at the selected node and waits until `Outcome != Running` with Tick/life/wave/spawned/settled diagnostics on deadline.
7. Asserts Victory, all enemies settled, runner healthy, one installer, route hidden at terminal state, placement objects hidden, and no unexpected Console warning/error.

The realtime deadline is only a hang guard. Victory, object counts, selected cell, blocked observation, screenshot file freshness/size, and terminal job status are the success conditions.

- [ ] **Step 2: Run the complete verification ladder**

Run serially and record every job ID/count:

1. Fresh compile: zero errors/warnings.
2. Focused EditMode `PrototypeBattleMapTests`, `MultiCellDeploymentTests`, and `BattlePrototypeBuilderTests`.
3. Focused PlayMode `MultiCellDeploymentPlayModeTests`, `RouteTelegraphPlayModeTests`, and the single authored smoke.
4. Full EditMode suite: zero failed/skipped/inconclusive.
5. Full PlayMode suite: zero failed/skipped/inconclusive.
6. Scene, missing references, missing scripts, and shader validations.
7. Clear Console, rerun only the authored smoke, then assert zero new warnings/errors.

Do not run a Windows build; the approved plan does not change build/pipeline behavior and this is not a phase release candidate.

- [ ] **Step 3: Inspect final visual evidence**

Verify the PNG header and exact `1920x1080` dimensions, then inspect the image manually. Record whether:

- Red-orange route order is readable from entry to goal.
- All visible legal hints use cyan and the six illegal cells are unmarked.
- Route, hints, range, characters, entry/goal, Chinese HUD, and direction controls do not overlap incoherently.
- The map reads as one L-shaped road with ordinary ground elsewhere.
- No shader-pink, missing text, clipped label, or stale single deployment marker remains.

Visual helper failure is not a reason for repeated optional retries; use the local image viewer and Builder geometry assertions.

- [ ] **Step 4: Write factual progress and review ledger**

Create `docs/progress/2026-08-15-phase-2j-multi-cell-deployment.md` with:

- Player-visible result and complete data flow.
- Exact commits, compile result, test job IDs/counts, validations, Console result, screenshot path, and intentional no-build decision.
- Real bugs only, each as symptom -> cause -> fix -> regression evidence. If fewer than two real bugs occurred, state that truthfully and leave the progressive review's two-bug requirement pending for Sol rather than inventing bugs.
- Plan deviations and why they were necessary.
- Deferred risks and exact revisit triggers.
- Honest AI/user contribution boundary.
- Interview card, resume bullet, and portfolio evidence.
- Four-round coverage ledger initialized to `Not taught`, with zero of two scored questions used. Do not mark review rounds complete; Sol conducts them interactively after final code review.
- Cost status based only on a new owner-reported cumulative bill; if none exists, retain start cumulative `RMB 183` and mark closing amount pending.

- [ ] **Step 5: Final diff hygiene and handoff commit**

Run `git diff --check`, inspect every Phase 2J diff for fixed waits and out-of-scope work, and confirm staging contains no `.superpowers/` or pre-existing dirt.

```powershell
git add -- Assets/Bastion/Tests/PlayMode/MultiCellDeploymentPlayModeTests.cs Assets/Screenshots/phase-2j-multi-cell-deployment.png Assets/Screenshots/phase-2j-multi-cell-deployment.png.meta
git commit -m "test: verify phase 2j multi-cell vertical slice"
git add -- docs/progress/2026-08-15-phase-2j-multi-cell-deployment.md
git commit -m "docs: record phase 2j verification evidence"
```

If the test and documentation changes form one inseparable final evidence unit, one non-empty focused commit is acceptable; never create an empty commit to match the suggested count.

## Task 7: Sol Final Review, Beginner Review, And Cost Settlement

**Owner:** Original Sol task after the separate `v4pro` execution handoff. This task is not delegated.

- [ ] Inspect every Phase 2J commit and the final combined diff against the approved specification, with emphasis on selected-cell/node consistency, passed-node no-recapture, stale command revalidation, HUD raycast ordering, route-view one-way state, Builder strictness, fixed-wait absence, and unrelated dirt exclusion.
- [ ] Independently rerun risk-proportionate focused tests and one final authored smoke if the v4pro evidence or runtime observation conflicts with code. Do not rerun all evidence without a reason.
- [ ] Classify findings through the Bastion risk gate. Repair Blocker/High reachable issues with focused regression evidence; time-box visible medium issues; record deferred risks rather than expanding scope.
- [ ] Conduct four separate beginner-first review rounds, reading/updating the progress ledger after each owner response. Define each professional term once on first use with a Bastion example; do not repeatedly introduce a fixed vocabulary list.
- [ ] After round four, send one consolidated Phase 2J study/interview review with no new mechanism and no new question.
- [ ] Ask once for the owner's current cumulative RMB bill, derive Phase 2J cost from the `RMB 183` start, update `docs/progress/project-cost-budget.md`, and create a focused local completion commit. Do not push unless separately requested with proxy confirmation.

## Implementation Handoff Prompt

Use this in a new `v4pro` task after the plan commit is approved:

```text
你将执行 Project Bastion Phase 2J：多地格部署与路线预告。

项目：E:\Unity\Ariknights
基线：当前包含 Phase 2J 规格与实施计划的提交
新分支：codex/phase-2j-multi-cell-deployment
UnitySkills：http://127.0.0.1:8090/（连接失败先提醒我确认端口）

先完整读取并严格执行：
1. .opencode/skills/bastion-vertical-slice-priorities-skill/SKILL.md
2. .opencode/skills/bastion-arknights-design-reference-skill/SKILL.md 及其要求的相关参考
3. docs/superpowers/specs/2026-08-15-phase-2j-multi-cell-deployment-design.md
4. docs/superpowers/plans/2026-08-15-phase-2j-multi-cell-deployment.md

使用 executing-plans，按 Tasks 1-6 逐项 TDD 实施、串行跑 Unity 测试、验证 Builder/场景/引用/脚本/Shader/Console、截图、记录 progress，并做聚焦本地提交。不要执行 Task 7，不要进行四轮复盘，不要更新最终成本，不要 push。

必须保留所有既有脏文件，只暂存计划明确列出的 Phase 2J 文件，绝对不要暂存 .superpowers/。不要加入 Rusher、第二干员、高台部署、通用地图编辑器、NavMesh、物理阻挡、粒子或音效。

关键边界：
- 战斗真相仍是纯 C# 30 Hz Tick；View 只读。
- 7 个路线部署格用显式 Move 节点映射；路线外合法地面可攻击但不能阻挡。
- 地图点击先判世界边界，不能让 BattleGrid.GetCell 的夹取把场外点击变成边缘格。
- 路线光线只读 WavePhase/BattlePath/BattleRunner，不能控制移动、波次、阻挡或胜负。
- 测试等待真实条件，deadline 只防死循环，不能用固定等待冒充完成。

RMB 80 是模块上限；如果我报告 Phase 2J 已花到 RMB 56，冻结可选打磨；到 RMB 80 停止新增行为并交回最小可运行结果。

遇到以下情况立即停止并报告，不要自行改规格：测试结果与实机冲突、两次修复仍失败、需要改变玩家可见行为/地图坐标/路线节点/验收范围、或发现现有代码无法满足已批准的一次性路线预告边界。

完成后交回：分支、逐提交列表、编译结果、全部测试 job ID/数量、验证与 Console 结果、截图路径及人工检查、真实 Bug、计划偏差、剩余既有脏文件。然后提醒我回到原 Sol 任务做最终 review、四轮初学者复盘、完整汇总和成本结算。
```
