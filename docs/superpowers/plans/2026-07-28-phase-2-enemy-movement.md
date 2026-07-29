# Phase 2A Single-Enemy Movement Loop Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Build a visible single-Drifter loop that starts from Bootstrap, follows a fixed 30 Hz authored path with a Stop node, reaches the goal, and removes its View.

**Architecture:** Pure C# types in `Bastion.Gameplay` own movement state and advance it from fixed battle ticks. Thin `Bastion.Runtime` components compose the demo and copy the latest logical position into a Unity View; no Transform feeds back into battle rules. An Editor builder derives `BattlePrototype.unity` from the verified ArtReview environment and wires stable serialized references.

**Tech Stack:** Unity 2022.3.57f1c2, C# 9, URP 14, NUnit/EditMode, Unity Test Framework/PlayMode, Unity Editor APIs, UnitySkills REST, Git.

---

## File Map

```text
Assets/Bastion/Gameplay/Enemies/
  EnemyMovementState.cs       Three-state movement enum.
  EnemyRuntimeState.cs        Per-enemy mutable battle state.
  EnemyMovementSystem.cs      Pure fixed-tick path advancement.

Assets/Bastion/Runtime/Enemies/
  EnemyView.cs                One-way logical-position-to-Transform bridge.
  BattlePrototypeInstaller.cs Scene composition and Tick subscription owner.

Assets/Bastion/Editor/Battle/
  BattlePrototypeBuilder.cs   Reproducible scene and Bootstrap wiring tool.

Assets/Bastion/Scenes/
  BattlePrototype.unity       Runtime movement demonstration scene.

Assets/Bastion/Tests/EditMode/Gameplay/
  EnemyMovementTests.cs       Pure state and movement behavior.

Assets/Bastion/Tests/PlayMode/
  EnemyMovementPlayModeTests.cs Bootstrap-to-scene integration and View lifecycle.

Assets/Bastion/Runtime/Bootstrap/GameBootstrap.cs
  Loads the configured startup scene after the unique runner is initialized.
```

## Task 1: Define Enemy Runtime State

**Files:**
- Create: `Assets/Bastion/Gameplay/Enemies/EnemyMovementState.cs`
- Create: `Assets/Bastion/Gameplay/Enemies/EnemyRuntimeState.cs`
- Create: `Assets/Bastion/Tests/EditMode/Gameplay/EnemyMovementTests.cs`

- [ ] **Step 1: Write the failing state-construction tests**

Create `EnemyMovementTests.cs` with the first tests:

```csharp
using System;
using Bastion.Core.Math;
using Bastion.Gameplay.Enemies;
using Bastion.Gameplay.Pathing;
using NUnit.Framework;

namespace Bastion.Tests.EditMode.Gameplay
{
    public sealed class EnemyMovementTests
    {
        [Test]
        public void RuntimeState_StartsAtFirstMoveNode()
        {
            BattlePath path = CreateStraightPath();

            var enemy = new EnemyRuntimeState(path, 3f);

            Assert.That(enemy.Position, Is.EqualTo(new Float2(0f, 0f)));
            Assert.That(enemy.NextNodeIndex, Is.EqualTo(1));
            Assert.That(enemy.MoveSpeed, Is.EqualTo(3f));
            Assert.That(enemy.State, Is.EqualTo(EnemyMovementState.Moving));
            Assert.That(enemy.WaitRemaining, Is.Zero);
        }

        [TestCase(0f)]
        [TestCase(-1f)]
        [TestCase(float.NaN)]
        [TestCase(float.PositiveInfinity)]
        public void RuntimeState_RejectsInvalidMoveSpeed(float speed)
        {
            Assert.Throws<ArgumentOutOfRangeException>(
                () => new EnemyRuntimeState(CreateStraightPath(), speed));
        }

        [Test]
        public void RuntimeState_RejectsNullPath()
        {
            Assert.Throws<ArgumentNullException>(() => new EnemyRuntimeState(null, 1f));
        }

        private static BattlePath CreateStraightPath()
        {
            return new BattlePath("straight", new[]
            {
                PathNode.Move(new Float2(0f, 0f)),
                PathNode.Move(new Float2(3f, 0f))
            });
        }
    }
}
```

- [ ] **Step 2: Run the targeted EditMode test and verify RED**

Run with UnitySkills:

```text
test_run_by_name
testMode: EditMode
testName: Bastion.Tests.EditMode.Gameplay.EnemyMovementTests
```

Expected: compilation or test failure because `EnemyRuntimeState` and `EnemyMovementState` do not exist.

- [ ] **Step 3: Commit the RED tests**

```powershell
git add Assets/Bastion/Tests/EditMode/Gameplay/EnemyMovementTests.cs Assets/Bastion/Tests/EditMode/Gameplay/EnemyMovementTests.cs.meta
git commit -m "test: define enemy movement runtime state"
```

- [ ] **Step 4: Implement the enum and runtime state**

Create `EnemyMovementState.cs`:

```csharp
namespace Bastion.Gameplay.Enemies
{
    public enum EnemyMovementState
    {
        Moving,
        Waiting,
        Reached
    }
}
```

Create `EnemyRuntimeState.cs`:

```csharp
using System;
using Bastion.Core.Math;
using Bastion.Gameplay.Pathing;

namespace Bastion.Gameplay.Enemies
{
    public sealed class EnemyRuntimeState
    {
        public EnemyRuntimeState(BattlePath path, float moveSpeed)
        {
            Path = path ?? throw new ArgumentNullException(nameof(path));
            if (moveSpeed <= 0f || float.IsNaN(moveSpeed) || float.IsInfinity(moveSpeed))
                throw new ArgumentOutOfRangeException(nameof(moveSpeed));

            MoveSpeed = moveSpeed;
            Position = path[0].Position;
            NextNodeIndex = 1;
            State = EnemyMovementState.Moving;
        }

        public BattlePath Path { get; }
        public Float2 Position { get; internal set; }
        public int NextNodeIndex { get; internal set; }
        public float MoveSpeed { get; }
        public EnemyMovementState State { get; internal set; }
        public double WaitRemaining { get; internal set; }
    }
}
```

- [ ] **Step 5: Run targeted tests and verify GREEN**

Expected: all three state test methods and all test cases pass; compilation reports 0 errors and 0 warnings.

- [ ] **Step 6: Commit the implementation**

```powershell
git add Assets/Bastion/Gameplay/Enemies Assets/Bastion/Tests/EditMode/Gameplay/EnemyMovementTests.cs.meta
git commit -m "feat: add enemy movement runtime state"
```

## Task 2: Implement Fixed-Tick Path Advancement

**Files:**
- Create: `Assets/Bastion/Gameplay/Enemies/EnemyMovementSystem.cs`
- Modify: `Assets/Bastion/Tests/EditMode/Gameplay/EnemyMovementTests.cs`

- [ ] **Step 1: Add failing movement, crossing, waiting, and reached tests**

Append these methods inside `EnemyMovementTests`:

```csharp
[Test]
public void Advance_MovesAtConfiguredSpeed()
{
    var enemy = new EnemyRuntimeState(CreateStraightPath(), 3f);
    var system = new EnemyMovementSystem();

    for (int i = 0; i < 10; i++)
        system.Advance(enemy, 1.0 / 30.0);

    Assert.That(enemy.Position.X, Is.EqualTo(1f).Within(0.0001f));
    Assert.That(enemy.Position.Y, Is.Zero.Within(0.0001f));
    Assert.That(enemy.State, Is.EqualTo(EnemyMovementState.Moving));
}

[Test]
public void Advance_CarriesDistanceAcrossShortMoveNodes()
{
    var path = new BattlePath("short", new[]
    {
        PathNode.Move(new Float2(0f, 0f)),
        PathNode.Move(new Float2(0.05f, 0f)),
        PathNode.Move(new Float2(0.10f, 0f)),
        PathNode.Move(new Float2(1f, 0f))
    });
    var enemy = new EnemyRuntimeState(path, 3f);
    var system = new EnemyMovementSystem();

    system.Advance(enemy, 1.0 / 30.0);

    Assert.That(enemy.Position.X, Is.EqualTo(0.1f).Within(0.0001f));
    Assert.That(enemy.NextNodeIndex, Is.EqualTo(3));
}

[Test]
public void Advance_WaitsAtStopThenContinuesOnFollowingTick()
{
    var path = new BattlePath("stop", new[]
    {
        PathNode.Move(new Float2(0f, 0f)),
        PathNode.Move(new Float2(0.1f, 0f)),
        PathNode.Stop(new Float2(0.1f, 0f), 0.1f),
        PathNode.Move(new Float2(1f, 0f))
    });
    var enemy = new EnemyRuntimeState(path, 3f);
    var system = new EnemyMovementSystem();

    system.Advance(enemy, 1.0 / 30.0);
    Assert.That(enemy.State, Is.EqualTo(EnemyMovementState.Waiting));
    Assert.That(enemy.Position.X, Is.EqualTo(0.1f).Within(0.0001f));

    system.Advance(enemy, 0.05);
    Assert.That(enemy.State, Is.EqualTo(EnemyMovementState.Waiting));
    Assert.That(enemy.Position.X, Is.EqualTo(0.1f).Within(0.0001f));

    system.Advance(enemy, 0.05);
    Assert.That(enemy.State, Is.EqualTo(EnemyMovementState.Moving));
    Assert.That(enemy.Position.X, Is.EqualTo(0.1f).Within(0.0001f));

    system.Advance(enemy, 1.0 / 30.0);
    Assert.That(enemy.Position.X, Is.GreaterThan(0.1f));
}

[Test]
public void Advance_ReachesFinalMoveNode()
{
    var enemy = new EnemyRuntimeState(CreateStraightPath(), 3f);
    var system = new EnemyMovementSystem();

    system.Advance(enemy, 1.0);

    Assert.That(enemy.Position, Is.EqualTo(new Float2(3f, 0f)));
    Assert.That(enemy.State, Is.EqualTo(EnemyMovementState.Reached));
}

[TestCase(-0.01)]
[TestCase(double.NaN)]
[TestCase(double.PositiveInfinity)]
public void Advance_RejectsInvalidTickDuration(double tickDuration)
{
    var enemy = new EnemyRuntimeState(CreateStraightPath(), 3f);
    var system = new EnemyMovementSystem();

    Assert.Throws<ArgumentOutOfRangeException>(() => system.Advance(enemy, tickDuration));
}

[Test]
public void Advance_RejectsNullEnemy()
{
    var system = new EnemyMovementSystem();

    Assert.Throws<ArgumentNullException>(() => system.Advance(null, 1.0 / 30.0));
}
```

- [ ] **Step 2: Run the targeted test and verify RED**

Expected: failure because `EnemyMovementSystem` does not exist.

- [ ] **Step 3: Commit the RED tests**

```powershell
git add Assets/Bastion/Tests/EditMode/Gameplay/EnemyMovementTests.cs
git commit -m "test: define fixed-tick enemy path movement"
```

- [ ] **Step 4: Implement `EnemyMovementSystem`**

Create `EnemyMovementSystem.cs`:

```csharp
using System;
using Bastion.Core.Math;
using Bastion.Gameplay.Pathing;

namespace Bastion.Gameplay.Enemies
{
    public sealed class EnemyMovementSystem
    {
        private const double PositionEpsilon = 1e-6;

        public void Advance(EnemyRuntimeState enemy, double tickDuration)
        {
            if (enemy == null)
                throw new ArgumentNullException(nameof(enemy));
            if (tickDuration < 0.0 || double.IsNaN(tickDuration) || double.IsInfinity(tickDuration))
                throw new ArgumentOutOfRangeException(nameof(tickDuration));
            if (tickDuration == 0.0 || enemy.State == EnemyMovementState.Reached)
                return;

            if (enemy.State == EnemyMovementState.Waiting)
            {
                enemy.WaitRemaining = Math.Max(0.0, enemy.WaitRemaining - tickDuration);
                if (enemy.WaitRemaining <= PositionEpsilon)
                    enemy.State = EnemyMovementState.Moving;
                return;
            }

            double remainingDistance = enemy.MoveSpeed * tickDuration;
            while (remainingDistance > PositionEpsilon && enemy.State == EnemyMovementState.Moving)
            {
                if (enemy.NextNodeIndex >= enemy.Path.NodeCount)
                {
                    enemy.State = EnemyMovementState.Reached;
                    return;
                }

                PathNode node = enemy.Path[enemy.NextNodeIndex];
                if (node.Kind == PathNodeKind.Stop)
                {
                    enemy.NextNodeIndex++;
                    enemy.WaitRemaining = node.Duration;
                    enemy.State = EnemyMovementState.Waiting;
                    return;
                }

                double dx = (double)node.Position.X - enemy.Position.X;
                double dy = (double)node.Position.Y - enemy.Position.Y;
                double distance = Math.Sqrt(dx * dx + dy * dy);
                if (distance <= PositionEpsilon)
                {
                    enemy.Position = node.Position;
                    enemy.NextNodeIndex++;
                    MarkReachedIfComplete(enemy);
                    continue;
                }

                if (remainingDistance < distance)
                {
                    double ratio = remainingDistance / distance;
                    enemy.Position = new Float2(
                        (float)(enemy.Position.X + dx * ratio),
                        (float)(enemy.Position.Y + dy * ratio));
                    return;
                }

                enemy.Position = node.Position;
                remainingDistance -= distance;
                enemy.NextNodeIndex++;
                MarkReachedIfComplete(enemy);
            }
        }

        private static void MarkReachedIfComplete(EnemyRuntimeState enemy)
        {
            if (enemy.NextNodeIndex >= enemy.Path.NodeCount)
                enemy.State = EnemyMovementState.Reached;
        }
    }
}
```

- [ ] **Step 5: Run targeted and full EditMode tests**

Expected: all `EnemyMovementTests` pass; full EditMode count increases from 250 with 0 failures.

- [ ] **Step 6: Commit the implementation**

```powershell
git add Assets/Bastion/Gameplay/Enemies/EnemyMovementSystem.cs Assets/Bastion/Gameplay/Enemies/EnemyMovementSystem.cs.meta
git commit -m "feat: advance enemies along authored paths"
```

## Task 3: Add the Runtime View and Installer

**Files:**
- Create: `Assets/Bastion/Runtime/Enemies/EnemyView.cs`
- Create: `Assets/Bastion/Runtime/Enemies/BattlePrototypeInstaller.cs`
- Create: `Assets/Bastion/Tests/PlayMode/EnemyMovementPlayModeTests.cs`

- [ ] **Step 1: Write failing View and installer lifecycle tests**

Create `EnemyMovementPlayModeTests.cs` with these initial tests:

```csharp
using System.Collections;
using System.Reflection;
using Bastion.Core.Math;
using Bastion.Gameplay.Enemies;
using Bastion.Gameplay.Pathing;
using Bastion.Runtime.Enemies;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Bastion.Tests.PlayMode
{
    public sealed class EnemyMovementPlayModeTests
    {
        [Test]
        public void EnemyView_ShowsLatestLogicalPositionWithoutChangingState()
        {
            var path = new BattlePath("view", new[]
            {
                PathNode.Move(new Float2(1f, 2f)),
                PathNode.Move(new Float2(3f, 4f))
            });
            var state = new EnemyRuntimeState(path, 1f);
            var gameObject = new GameObject("EnemyViewTest");
            var view = gameObject.AddComponent<EnemyView>();

            try
            {
                view.Bind(state, 0.2f);
                view.Refresh();

                Assert.That(gameObject.transform.position, Is.EqualTo(new Vector3(1f, 0.2f, 2f)));
                Assert.That(state.Position, Is.EqualTo(new Float2(1f, 2f)));
            }
            finally
            {
                Object.DestroyImmediate(gameObject);
            }
        }

        [UnityTest]
        public IEnumerator Installer_DisablesItselfWhenRequiredReferencesAreMissing()
        {
            LogAssert.Expect(LogType.Error, "BattlePrototypeInstaller requires an enemy root and Drifter prefab.");
            var gameObject = new GameObject("InstallerTest");
            var installer = gameObject.AddComponent<BattlePrototypeInstaller>();

            yield return null;

            Assert.That(installer.enabled, Is.False);
            Object.Destroy(gameObject);
        }
    }
}
```

- [ ] **Step 2: Run the targeted PlayMode test and verify RED**

Expected: compilation failure because the runtime types do not exist.

- [ ] **Step 3: Commit the RED tests**

```powershell
git add Assets/Bastion/Tests/PlayMode/EnemyMovementPlayModeTests.cs Assets/Bastion/Tests/PlayMode/EnemyMovementPlayModeTests.cs.meta
git commit -m "test: define enemy movement runtime bridge"
```

- [ ] **Step 4: Implement `EnemyView`**

```csharp
using System;
using Bastion.Gameplay.Enemies;
using UnityEngine;

namespace Bastion.Runtime.Enemies
{
    public sealed class EnemyView : MonoBehaviour
    {
        private EnemyRuntimeState _state;
        private float _worldY;

        public void Bind(EnemyRuntimeState state, float worldY)
        {
            _state = state ?? throw new ArgumentNullException(nameof(state));
            _worldY = worldY;
            Refresh();
        }

        public void Refresh()
        {
            if (_state == null)
                return;

            transform.position = new Vector3(_state.Position.X, _worldY, _state.Position.Y);
        }

        private void LateUpdate()
        {
            Refresh();
        }
    }
}
```

- [ ] **Step 5: Implement `BattlePrototypeInstaller`**

```csharp
using Bastion.Core.Math;
using Bastion.Gameplay.Enemies;
using Bastion.Gameplay.Pathing;
using Bastion.Runtime.Battle;
using UnityEngine;

namespace Bastion.Runtime.Enemies
{
    [DefaultExecutionOrder(-9000)]
    public sealed class BattlePrototypeInstaller : MonoBehaviour
    {
        private static BattlePrototypeInstaller _instance;

        [SerializeField] private GameObject drifterPrefab;
        [SerializeField] private Transform enemyRoot;
        [SerializeField, Min(0.01f)] private float moveSpeed = 1.5f;
        [SerializeField] private float worldY = 0.2f;

        private readonly EnemyMovementSystem _movementSystem = new EnemyMovementSystem();
        private BattleRunner _runner;
        private EnemyRuntimeState _enemy;
        private EnemyView _view;

        public bool HasActiveEnemy => _enemy != null && _enemy.State != EnemyMovementState.Reached;
        public EnemyMovementState? ActiveEnemyState => _enemy?.State;
        public Vector3? ActiveViewPosition =>
            _view != null ? _view.transform.position : (Vector3?)null;

        private void OnEnable()
        {
            if (!Application.isPlaying)
                return;

            if (_instance != null && _instance != this)
            {
                Debug.LogError("BattlePrototype only supports one installer.", this);
                enabled = false;
                return;
            }

            _instance = this;
            if (enemyRoot == null || drifterPrefab == null)
            {
                Debug.LogError("BattlePrototypeInstaller requires an enemy root and Drifter prefab.", this);
                enabled = false;
                return;
            }

            if (moveSpeed <= 0f || float.IsNaN(moveSpeed) || float.IsInfinity(moveSpeed))
            {
                Debug.LogError("BattlePrototypeInstaller requires a finite positive move speed.", this);
                enabled = false;
                return;
            }

            BattleRunner[] runners = FindObjectsOfType<BattleRunner>();
            if (runners.Length != 1 || !runners[0].IsInitialized)
            {
                Debug.LogError("BattlePrototypeInstaller requires one initialized BattleRunner.", this);
                enabled = false;
                return;
            }

            _runner = runners[0];
            _enemy = new EnemyRuntimeState(CreateDemoPath(), moveSpeed);
            GameObject instance = Instantiate(drifterPrefab, enemyRoot);
            instance.name = "Drifter";
            _view = instance.GetComponent<EnemyView>() ?? instance.AddComponent<EnemyView>();
            _view.Bind(_enemy, worldY);
            _runner.Tick += OnBattleTick;
        }

        private void OnBattleTick(long _, double tickDuration)
        {
            _movementSystem.Advance(_enemy, tickDuration);
            if (_enemy.State != EnemyMovementState.Reached)
                return;

            _runner.Tick -= OnBattleTick;
            if (_view != null)
                Destroy(_view.gameObject);
            _view = null;
        }

        private void OnDisable()
        {
            if (!Application.isPlaying)
                return;

            if (_runner != null)
                _runner.Tick -= OnBattleTick;
            if (_view != null)
                Destroy(_view.gameObject);
            _view = null;
            if (_instance == this)
                _instance = null;
        }

        private static BattlePath CreateDemoPath()
        {
            return new BattlePath("battle-prototype", new[]
            {
                PathNode.Move(new Float2(-6f, -0.75f)),
                PathNode.Move(new Float2(-1.5f, -0.75f)),
                PathNode.Stop(new Float2(-1.5f, -0.75f), 1f),
                PathNode.Move(new Float2(-1.5f, 0.75f)),
                PathNode.Move(new Float2(6f, 0.75f))
            });
        }
    }
}
```

- [ ] **Step 6: Run targeted tests and fresh compilation**

Expected: the View and missing-reference tests pass; compilation is 0 errors and 0 warnings.

- [ ] **Step 7: Commit runtime integration**

```powershell
git add Assets/Bastion/Runtime/Enemies Assets/Bastion/Tests/PlayMode/EnemyMovementPlayModeTests.cs.meta
git commit -m "feat: bridge enemy movement into Unity views"
```

## Task 4: Load the Prototype Scene from Bootstrap

**Files:**
- Modify: `Assets/Bastion/Runtime/Bootstrap/GameBootstrap.cs`
- Modify: `Assets/Bastion/Tests/PlayMode/BattleRunnerPlayModeTests.cs`

- [ ] **Step 1: Add a failing startup-scene decision test**

Add a pure method test through reflection or extract the following private decision helper and test it directly through reflection:

```csharp
[Test]
public void Bootstrap_LoadsConfiguredSceneOnlyWhenItDiffersFromActiveScene()
{
    MethodInfo method = typeof(GameBootstrap).GetMethod(
        "ShouldLoadStartupScene",
        BindingFlags.NonPublic | BindingFlags.Static);

    Assert.That(method, Is.Not.Null);
    Assert.That(method.Invoke(null, new object[] { "BattlePrototype", "Bootstrap" }), Is.True);
    Assert.That(method.Invoke(null, new object[] { "BattlePrototype", "BattlePrototype" }), Is.False);
    Assert.That(method.Invoke(null, new object[] { "", "Bootstrap" }), Is.False);
}
```

- [ ] **Step 2: Run `BattleRunnerPlayModeTests` and verify RED**

Expected: failure because `ShouldLoadStartupScene` does not exist.

- [ ] **Step 3: Commit the RED test**

```powershell
git add Assets/Bastion/Tests/PlayMode/BattleRunnerPlayModeTests.cs
git commit -m "test: define bootstrap startup scene routing"
```

- [ ] **Step 4: Add configured scene loading to `GameBootstrap`**

Add imports and fields:

```csharp
using UnityEngine.SceneManagement;

[SerializeField] private string startupSceneName;
private bool _startupSceneRequested;
```

After runner initialization in `TryClaimInstance`, add:

```csharp
string activeSceneName = SceneManager.GetActiveScene().name;
if (!_startupSceneRequested && ShouldLoadStartupScene(startupSceneName, activeSceneName))
{
    _startupSceneRequested = true;
    SceneManager.LoadScene(startupSceneName, LoadSceneMode.Single);
}
```

Add the helper:

```csharp
private static bool ShouldLoadStartupScene(string targetSceneName, string activeSceneName)
{
    return !string.IsNullOrWhiteSpace(targetSceneName) && targetSceneName != activeSceneName;
}
```

Keep dynamically created test Bootstraps safe: their serialized startup name defaults to empty, so they do not load a scene.

- [ ] **Step 5: Run the targeted and full PlayMode suites**

Expected: existing bootstrap tests and the new routing test all pass.

- [ ] **Step 6: Commit Bootstrap routing**

```powershell
git add Assets/Bastion/Runtime/Bootstrap/GameBootstrap.cs
git commit -m "feat: route bootstrap into configured startup scene"
```

## Task 5: Define the Real-Scene Contract Before Building It

**Files:**
- Create: `Assets/Bastion/Tests/EditMode/Battle/BattlePrototypeBuilderTests.cs`
- Modify: `Assets/Bastion/Tests/PlayMode/EnemyMovementPlayModeTests.cs`

- [ ] **Step 1: Write the failing Editor builder contract test**

Create `BattlePrototypeBuilderTests.cs`:

```csharp
using System;
using System.Reflection;
using NUnit.Framework;

namespace Bastion.Tests.EditMode.Battle
{
    public sealed class BattlePrototypeBuilderTests
    {
        [Test]
        public void Builder_ExposesTheStableMovementPrototypeMenu()
        {
            Type type = Type.GetType("Bastion.Editor.Battle.BattlePrototypeBuilder, Bastion.Editor");

            Assert.That(type, Is.Not.Null);
            MethodInfo rebuild = type.GetMethod("Rebuild", BindingFlags.NonPublic | BindingFlags.Static);
            Assert.That(rebuild, Is.Not.Null);
            Assert.That(rebuild.GetCustomAttribute<UnityEditor.MenuItem>(), Is.Not.Null);
        }
    }
}
```

- [ ] **Step 2: Add failing complete-route and time-scale PlayMode tests**

Append to `EnemyMovementPlayModeTests.cs`:

```csharp
[UnityTest]
public IEnumerator BootstrapScene_RunsCompleteDrifterRoute()
{
    SceneManager.LoadScene("Bootstrap", LoadSceneMode.Single);
    yield return WaitForCondition(
        () => SceneManager.GetActiveScene().name == "BattlePrototype",
        3.0,
        "Bootstrap did not load BattlePrototype.");

    BattleRunner[] runners = Object.FindObjectsOfType<BattleRunner>();
    BattlePrototypeInstaller installer = Object.FindObjectOfType<BattlePrototypeInstaller>();
    Assert.That(runners, Has.Length.EqualTo(1));
    Assert.That(runners[0].IsInitialized, Is.True);
    Assert.That(installer, Is.Not.Null);
    Assert.That(installer.HasActiveEnemy, Is.True);

    Assert.That(installer.ActiveViewPosition.HasValue, Is.True);
    Vector3 start = installer.ActiveViewPosition.Value;
    yield return WaitForCondition(
        () => installer.ActiveViewPosition.HasValue && installer.ActiveViewPosition.Value != start,
        2.0,
        "Drifter View did not move.");
    yield return WaitForCondition(
        () => !installer.HasActiveEnemy,
        15.0,
        "Drifter did not complete the authored route.");
    yield return null;

    Assert.That(installer.ActiveEnemyState, Is.EqualTo(EnemyMovementState.Reached));
    Assert.That(GameObject.Find("Drifter"), Is.Null);
}

[UnityTest]
public IEnumerator BattlePrototype_RespectsTacticalNormalAndFastTimeScales()
{
    SceneManager.LoadScene("Bootstrap", LoadSceneMode.Single);
    yield return WaitForCondition(
        () => SceneManager.GetActiveScene().name == "BattlePrototype",
        3.0,
        "Bootstrap did not load BattlePrototype.");

    BattleRunner runner = Object.FindObjectOfType<BattleRunner>();
    BattlePrototypeInstaller installer = Object.FindObjectOfType<BattlePrototypeInstaller>();

    runner.SetScale(BattleTimeScale.Tactical);
    Assert.That(installer.ActiveViewPosition.HasValue, Is.True);
    Vector3 tacticalStart = installer.ActiveViewPosition.Value;
    yield return WaitForSecondsRealtime(0.4);
    Assert.That(installer.ActiveViewPosition.HasValue, Is.True);
    float tacticalDistance = Vector3.Distance(tacticalStart, installer.ActiveViewPosition.Value);

    runner.SetScale(BattleTimeScale.Normal);
    Vector3 normalStart = installer.ActiveViewPosition.Value;
    yield return WaitForSecondsRealtime(0.4);
    Assert.That(installer.ActiveViewPosition.HasValue, Is.True);
    float normalDistance = Vector3.Distance(normalStart, installer.ActiveViewPosition.Value);

    runner.SetScale(BattleTimeScale.Fast);
    Vector3 fastStart = installer.ActiveViewPosition.Value;
    yield return WaitForSecondsRealtime(0.4);
    Assert.That(installer.ActiveViewPosition.HasValue, Is.True);
    float fastDistance = Vector3.Distance(fastStart, installer.ActiveViewPosition.Value);

    Assert.That(normalDistance, Is.GreaterThan(tacticalDistance * 1.5f));
    Assert.That(fastDistance, Is.GreaterThan(normalDistance * 1.5f));
}

[UnityTest]
public IEnumerator BattlePrototype_HoldsViewStillWhileWaitingAtStopNode()
{
    SceneManager.LoadScene("Bootstrap", LoadSceneMode.Single);
    yield return WaitForCondition(
        () => SceneManager.GetActiveScene().name == "BattlePrototype",
        3.0,
        "Bootstrap did not load BattlePrototype.");

    BattlePrototypeInstaller installer = Object.FindObjectOfType<BattlePrototypeInstaller>();
    yield return WaitForCondition(
        () => installer.ActiveEnemyState == EnemyMovementState.Waiting,
        6.0,
        "Drifter did not enter the authored Stop node.");

    Assert.That(installer.ActiveViewPosition.HasValue, Is.True);
    Vector3 waitingPosition = installer.ActiveViewPosition.Value;
    yield return WaitForSecondsRealtime(0.3);

    Assert.That(installer.ActiveEnemyState, Is.EqualTo(EnemyMovementState.Waiting));
    Assert.That(installer.ActiveViewPosition, Is.EqualTo((Vector3?)waitingPosition));
}

private static IEnumerator WaitForSecondsRealtime(double duration)
{
    double until = Time.realtimeSinceStartupAsDouble + duration;
    while (Time.realtimeSinceStartupAsDouble < until)
        yield return null;
}

private static IEnumerator WaitForCondition(Func<bool> condition, double timeout, string failureMessage)
{
    double until = Time.realtimeSinceStartupAsDouble + timeout;
    while (!condition() && Time.realtimeSinceStartupAsDouble < until)
        yield return null;
    Assert.That(condition(), Is.True, failureMessage);
}
```

Add imports for `System`, `Bastion.Core.Time`, `Bastion.Runtime.Battle`, `Bastion.Runtime.Bootstrap`, and `UnityEngine.SceneManagement`. Add this cleanup inside `EnemyMovementPlayModeTests`, so scene tests do not leak `DontDestroyOnLoad` state into other tests:

```csharp
[UnityTearDown]
public IEnumerator CleanupScenes()
{
    foreach (BattlePrototypeInstaller installer in Object.FindObjectsOfType<BattlePrototypeInstaller>())
    {
        if (installer != null)
            Object.Destroy(installer.gameObject);
    }

    foreach (GameBootstrap bootstrap in Object.FindObjectsOfType<GameBootstrap>())
    {
        if (bootstrap != null)
            Object.Destroy(bootstrap.gameObject);
    }

    yield return null;
}
```

- [ ] **Step 3: Run both targeted suites and verify RED**

Expected:

- EditMode fails because `BattlePrototypeBuilder` does not exist.
- PlayMode fails because Bootstrap is not wired to a valid BattlePrototype scene.

- [ ] **Step 4: Commit the RED contracts**

```powershell
git add Assets/Bastion/Tests/EditMode/Battle Assets/Bastion/Tests/PlayMode/EnemyMovementPlayModeTests.cs
git commit -m "test: define movement prototype scene contract"
```

## Task 6: Build and Wire `BattlePrototype.unity`

**Files:**
- Create: `Assets/Bastion/Editor/Battle/BattlePrototypeBuilder.cs`
- Create: `Assets/Bastion/Scenes/BattlePrototype.unity`
- Modify: `Assets/Bastion/Scenes/Bootstrap.unity`
- Modify: `ProjectSettings/EditorBuildSettings.asset`

The real-scene tests are already RED from Task 5. Do not hand-edit Unity YAML.

- [ ] **Step 1: Create the Editor builder with this complete implementation**

```csharp
using System;
using System.Collections.Generic;
using Bastion.Runtime.Bootstrap;
using Bastion.Runtime.Enemies;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Bastion.Editor.Battle
{
    internal static class BattlePrototypeBuilder
    {
        private const string ArtReviewPath = "Assets/Bastion/Scenes/ArtReview.unity";
        private const string BootstrapPath = "Assets/Bastion/Scenes/Bootstrap.unity";
        private const string BattlePrototypePath = "Assets/Bastion/Scenes/BattlePrototype.unity";
        private const string DrifterPath = "Assets/Bastion/Art/Prefabs/Prototype/PFB_Enemy_Drifter.prefab";

        [MenuItem("Bastion/Battle/Rebuild Movement Prototype")]
        private static void Rebuild()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                return;

            GameObject drifter = AssetDatabase.LoadAssetAtPath<GameObject>(DrifterPath);
            if (drifter == null || AssetDatabase.LoadAssetAtPath<SceneAsset>(ArtReviewPath) == null ||
                AssetDatabase.LoadAssetAtPath<SceneAsset>(BootstrapPath) == null)
                throw new InvalidOperationException("Movement prototype source assets are missing.");

            Scene source = EditorSceneManager.OpenScene(ArtReviewPath, OpenSceneMode.Single);
            if (!EditorSceneManager.SaveScene(source, BattlePrototypePath, true))
                throw new InvalidOperationException("Failed to copy ArtReview into BattlePrototype.");

            Scene battle = EditorSceneManager.OpenScene(BattlePrototypePath, OpenSceneMode.Single);
            DestroyRoot(battle, "[Agents]");
            DestroyRoot(battle, "[Enemies]");

            GameObject enemyRoot = new GameObject("[Enemies]");
            SceneManager.MoveGameObjectToScene(enemyRoot, battle);
            GameObject battleRoot = new GameObject("[Battle]");
            SceneManager.MoveGameObjectToScene(battleRoot, battle);
            BattlePrototypeInstaller installer = battleRoot.AddComponent<BattlePrototypeInstaller>();
            var serializedInstaller = new SerializedObject(installer);
            serializedInstaller.FindProperty("drifterPrefab").objectReferenceValue = drifter;
            serializedInstaller.FindProperty("enemyRoot").objectReferenceValue = enemyRoot.transform;
            serializedInstaller.FindProperty("moveSpeed").floatValue = 1.5f;
            serializedInstaller.FindProperty("worldY").floatValue = 0.2f;
            serializedInstaller.ApplyModifiedPropertiesWithoutUndo();

            Transform entry = FindRequiredTransform(battle, "Entry");
            Transform goal = FindRequiredTransform(battle, "Goal");
            entry.position = new Vector3(-6f, 0f, -0.75f);
            goal.position = new Vector3(6f, 0f, 0.75f);
            EditorSceneManager.MarkSceneDirty(battle);
            if (!EditorSceneManager.SaveScene(battle))
                throw new InvalidOperationException("Failed to save BattlePrototype.");

            Scene bootstrap = EditorSceneManager.OpenScene(BootstrapPath, OpenSceneMode.Single);
            GameBootstrap gameBootstrap = FindRequiredRoot(bootstrap, "[AppRoot]").GetComponent<GameBootstrap>();
            if (gameBootstrap == null)
                throw new InvalidOperationException("Bootstrap scene is missing GameBootstrap.");
            var serializedBootstrap = new SerializedObject(gameBootstrap);
            serializedBootstrap.FindProperty("startupSceneName").stringValue = "BattlePrototype";
            serializedBootstrap.ApplyModifiedPropertiesWithoutUndo();
            EditorSceneManager.MarkSceneDirty(bootstrap);
            if (!EditorSceneManager.SaveScene(bootstrap))
                throw new InvalidOperationException("Failed to save Bootstrap startup routing.");

            UpdateBuildSettings();
            EditorSceneManager.OpenScene(BattlePrototypePath, OpenSceneMode.Single);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("Movement prototype rebuilt successfully.");
        }

        private static void UpdateBuildSettings()
        {
            var scenes = new List<EditorBuildSettingsScene>
            {
                new EditorBuildSettingsScene(BootstrapPath, true)
            };
            foreach (EditorBuildSettingsScene scene in EditorBuildSettings.scenes)
            {
                if (scene.path == BootstrapPath || scene.path == BattlePrototypePath)
                    continue;
                scenes.Add(scene);
            }
            scenes.Add(new EditorBuildSettingsScene(BattlePrototypePath, true));
            EditorBuildSettings.scenes = scenes.ToArray();
        }

        private static void DestroyRoot(Scene scene, string name)
        {
            GameObject root = FindRoot(scene, name);
            if (root != null)
                UnityEngine.Object.DestroyImmediate(root);
        }

        private static GameObject FindRequiredRoot(Scene scene, string name)
        {
            return FindRoot(scene, name) ??
                throw new InvalidOperationException($"Scene {scene.name} is missing root {name}.");
        }

        private static GameObject FindRoot(Scene scene, string name)
        {
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                if (root.name == name)
                    return root;
            }
            return null;
        }

        private static Transform FindRequiredTransform(Scene scene, string name)
        {
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                Transform found = FindRecursive(root.transform, name);
                if (found != null)
                    return found;
            }
            throw new InvalidOperationException($"Scene {scene.name} is missing object {name}.");
        }

        private static Transform FindRecursive(Transform parent, string name)
        {
            if (parent.name == name)
                return parent;
            for (int i = 0; i < parent.childCount; i++)
            {
                Transform found = FindRecursive(parent.GetChild(i), name);
                if (found != null)
                    return found;
            }
            return null;
        }
    }
}
```

- [ ] **Step 2: Refresh and verify fresh compilation**

Expected: 0 errors and 0 warnings.

- [ ] **Step 3: Execute the builder menu through UnitySkills**

Use `editor_execute_menu` with the exact path. Expected: a success log and a clean `BattlePrototype` scene.

- [ ] **Step 4: Run the RED suites again and verify GREEN**

Expected: `BattlePrototypeBuilderTests` passes and both real-scene PlayMode tests pass.

- [ ] **Step 5: Validate scene contracts**

Verify through UnitySkills:

- Roots are `[Environment]`, `[Battle]`, `[Enemies]`, `[Lighting]`, `[Camera]`.
- `[Battle]` has exactly one enabled `BattlePrototypeInstaller`.
- `[Enemies]` starts empty in edit mode.
- There is exactly one enabled Main Camera and AudioListener.
- No BattleRunner exists in BattlePrototype.
- Bootstrap still has one `[AppRoot]` and its `startupSceneName` is `BattlePrototype`.
- Build Settings index 0 is Bootstrap and BattlePrototype appears once.

- [ ] **Step 6: Commit the builder and generated scene configuration**

```powershell
git add Assets/Bastion/Editor/Battle Assets/Bastion/Scenes/BattlePrototype.unity Assets/Bastion/Scenes/BattlePrototype.unity.meta Assets/Bastion/Scenes/Bootstrap.unity ProjectSettings/EditorBuildSettings.asset
git commit -m "feat: assemble enemy movement prototype scene"
```

Do not stage the pre-existing `ProjectSettings/ProjectSettings.asset`, `ProjectSettings/ProjectVersion.txt`, root ignore files, package manifest, or `Assets/Temp.meta`.

## Task 7: Run End-to-End Verification

- [ ] **Step 1: Run all tests and a complete runtime capture**

Required fresh evidence:

- EditMode: all pass.
- PlayMode: all pass.
- Compilation: 0 errors, 0 warnings.
- `editor_play_capture`: at least 15 seconds, healthy, 0 runtime errors.
- Active scene returns to edit mode cleanly.

## Task 8: Record the Milestone and Learning Card

**Files:**
- Create: `docs/progress/2026-07-28-phase-2a-enemy-movement.md`
- Modify: `README.md`

- [ ] **Step 1: Write the progress record from actual evidence**

Record:

- The exact implementation commit range.
- EditMode and PlayMode totals.
- Compile errors and warnings.
- Runtime capture duration and error count.
- The demo route and Stop duration.
- Confirmed limitations: one Drifter, no interpolation, no wave, no leak damage, no combat.

- [ ] **Step 2: Add the 30-60 second interview card**

Use this factual structure, replacing verification counts with actual values:

```text
这一阶段我把敌人的战斗状态和 Unity 表现分开。普通 C# 的 EnemyRuntimeState 保存路径位置、下一节点和 Moving、Waiting、Reached 状态，由 30 Hz Tick 中的 EnemyMovementSystem 推进；EnemyView 只把最新逻辑位置显示到 Transform。移动时会保留跨节点后的剩余距离，Stop 节点则进入等待状态。这样以后加入插值、悬浮或受击动画不会影响索敌和到达目标的逻辑，也能在 EditMode 中直接测试移动规则。
```

- [ ] **Step 3: Update README status and document link**

State that phase 2A completes a single-enemy movement loop and the next increment is leak resolution or basic combat, without claiming those features exist.

- [ ] **Step 4: Run final verification**

```powershell
git diff --check
git status --short
```

Then rerun fresh compilation, all EditMode tests, all PlayMode tests, and the 15-second Bootstrap runtime capture.

- [ ] **Step 5: Commit milestone documentation**

```powershell
git add README.md docs/progress/2026-07-28-phase-2a-enemy-movement.md
git commit -m "docs: record single-enemy movement milestone"
```

## Completion Gate

Phase 2A is complete only when:

- Bootstrap automatically loads BattlePrototype.
- Exactly one BattleRunner survives the scene transition.
- A single Drifter follows the authored route under 30 Hz simulation.
- The Drifter visibly pauses at the Stop node, resumes, turns, reaches the goal, and is removed.
- Domain movement never reads or writes a Unity Transform.
- View code never changes logical movement state.
- Invalid movement inputs and required scene references fail clearly.
- Full EditMode and PlayMode suites pass with fresh evidence.
- A complete-path runtime capture is healthy.
- Stage files are committed locally without mixing the six pre-existing workspace differences.
- Nothing is pushed unless the user again confirms the proxy/upload action.
