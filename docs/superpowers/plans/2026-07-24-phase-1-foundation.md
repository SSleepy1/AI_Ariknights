# 阶段 1：工程基础与固定步长领域骨架 Implementation Plan

> **面向自动化执行者：**必须使用 `superpowers:subagent-driven-development`（推荐）或 `superpowers:executing-plans`，按任务逐项执行。步骤使用复选框追踪，不得跳过失败测试、验证或本地提交。

**目标：**建立 Project Bastion 的程序集边界、30 Hz 固定步长时钟、网格/朝向/攻击范围/路径值对象，以及可运行的 Bootstrap 场景，为后续移动、部署和战斗系统提供可测试基础。

**架构：**`Bastion.Core` 保持纯 C# 且不引用 Unity；`Bastion.Gameplay` 组合核心值类型形成塔防规则；`Bastion.Runtime` 作为薄 Unity 接入层，将渲染帧时间转换为固定逻辑 Tick。所有规则先写 EditMode 失败测试，再实现最小代码。

**技术栈：**Unity 2022.3.57f1c2、C#、NUnit/Unity Test Framework 1.1.33、URP 14、UnitySkills REST（仅用于创建/检查场景和运行测试）、Git 本地提交。

---

## 0. 计划集与阶段边界

完整规格包含多个可独立验收子系统，不应放进一个超大实施文件。按以下顺序建立计划：

1. **阶段 1，本文件：**工程基础、固定时钟、网格、范围、路径、Bootstrap。
2. **阶段 1.5：**4-6 小时快速视觉原型，生成 8×6 工业地图、6 名 Agent、6 类敌人、ArtReview 场景和固定截图。
3. **阶段 2：**敌人移动、状态机、索敌、攻击和伤害。
4. **阶段 3：**部署、CP、朝向确认、撤退/再部署、阻挡和敌方仇恨。
5. **阶段 4：**六名单位、技力、技能、治疗、状态效果和对象池。
6. **阶段 5：**第一关垂直切片、HUD、教学、胜负和结算。
7. **阶段 6：**Level Editor、配置校验、第二关和完整敌人内容。
8. **阶段 7：**第三关、前端流程、编队、设置和存档。
9. **阶段 8：**MoonSharp、回放和性能压测。
10. **阶段 9：**可选 REST 分享、URP 表现、音频和 UI 动效。
11. **阶段 10：**构建、回归、性能报告、视频和简历材料。

阶段 1 不安装 MoonSharp、DOTween、Addressables、UniTask 或联网依赖，不创建单位/敌人配置，不提前实现战斗功能。

## 1. 文件结构

阶段 1 创建以下文件：

```text
Assets/Bastion/
  Core/
    Bastion.Core.asmdef
    Grid/GridCoord.cs
    Grid/GridDirection.cs
    Math/Float2.cs
    Time/BattleClock.cs
    Time/BattleTimeScale.cs
  Gameplay/
    Bastion.Gameplay.asmdef
    Grid/AttackRange.cs
    Pathing/PathNode.cs
    Pathing/PathNodeKind.cs
    Pathing/BattlePath.cs
  Runtime/
    Bastion.Runtime.asmdef
    Bootstrap/GameBootstrap.cs
    Battle/BattleRunner.cs
  Tests/EditMode/
    Bastion.Tests.EditMode.asmdef
    Core/GridCoordTests.cs
    Core/BattleClockTests.cs
    Gameplay/AttackRangeTests.cs
    Gameplay/BattlePathTests.cs
  Scenes/
    Bootstrap.unity
```

依赖方向必须保持：

```text
Bastion.Core <- Bastion.Gameplay <- Bastion.Runtime
       ^               ^
       +------ Bastion.Tests.EditMode
```

`Core` 和 `Gameplay` 不得引用 `Bastion.Runtime`。`Core` 代码不得出现 `UnityEngine` 命名空间。

## 2. Unity 测试命令约定

执行计划时 Unity Editor 保持打开，使用本地 UnitySkills 服务。第一次调用每个技能前必须执行 dry-run 参数校验。

运行指定 EditMode 测试：

```powershell
$body = @{ testName = "Bastion.Tests.EditMode.GridCoordTests"; testMode = "EditMode" } | ConvertTo-Json
Invoke-RestMethod -Method Post -Uri "http://localhost:8090/skill/test_run_by_name?mode=dryRun" -ContentType "application/json" -Body $body
$job = Invoke-RestMethod -Method Post -Uri "http://localhost:8090/skill/test_run_by_name" -ContentType "application/json" -Body $body
$job.jobId
```

轮询结果：

```powershell
$resultBody = @{ jobId = $job.jobId } | ConvertTo-Json
Invoke-RestMethod -Method Post -Uri "http://localhost:8090/skill/test_get_result" -ContentType "application/json" -Body $resultBody
```

预期完成结果必须满足：`status = Completed`、`failedTests = 0`。如果服务器因 Domain Reload 暂时不可用，等待 `/health` 恢复后再查询 `/compile/status`，不得重复创建测试任务。

## 3. 任务清单

### 任务 1：建立程序集与目录边界

**文件：**

- 创建：`Assets/Bastion/Core/Bastion.Core.asmdef`
- 创建：`Assets/Bastion/Gameplay/Bastion.Gameplay.asmdef`
- 创建：`Assets/Bastion/Runtime/Bastion.Runtime.asmdef`
- 创建：`Assets/Bastion/Tests/EditMode/Bastion.Tests.EditMode.asmdef`

- [ ] **步骤 1：创建 Core 程序集**

```json
{
  "name": "Bastion.Core",
  "rootNamespace": "Bastion.Core",
  "references": [],
  "includePlatforms": [],
  "excludePlatforms": [],
  "allowUnsafeCode": false,
  "overrideReferences": false,
  "precompiledReferences": [],
  "autoReferenced": true,
  "defineConstraints": [],
  "versionDefines": [],
  "noEngineReferences": true
}
```

- [ ] **步骤 2：创建 Gameplay 程序集**

```json
{
  "name": "Bastion.Gameplay",
  "rootNamespace": "Bastion.Gameplay",
  "references": ["Bastion.Core"],
  "includePlatforms": [],
  "excludePlatforms": [],
  "allowUnsafeCode": false,
  "overrideReferences": false,
  "precompiledReferences": [],
  "autoReferenced": true,
  "defineConstraints": [],
  "versionDefines": [],
  "noEngineReferences": true
}
```

- [ ] **步骤 3：创建 Runtime 程序集**

```json
{
  "name": "Bastion.Runtime",
  "rootNamespace": "Bastion.Runtime",
  "references": ["Bastion.Core", "Bastion.Gameplay"],
  "includePlatforms": [],
  "excludePlatforms": [],
  "allowUnsafeCode": false,
  "overrideReferences": false,
  "precompiledReferences": [],
  "autoReferenced": true,
  "defineConstraints": [],
  "versionDefines": [],
  "noEngineReferences": false
}
```

- [ ] **步骤 4：创建 EditMode 测试程序集**

```json
{
  "name": "Bastion.Tests.EditMode",
  "rootNamespace": "Bastion.Tests.EditMode",
  "references": ["Bastion.Core", "Bastion.Gameplay"],
  "includePlatforms": ["Editor"],
  "excludePlatforms": [],
  "allowUnsafeCode": false,
  "overrideReferences": false,
  "precompiledReferences": [],
  "autoReferenced": false,
  "defineConstraints": ["UNITY_INCLUDE_TESTS"],
  "versionDefines": [],
  "noEngineReferences": false,
  "optionalUnityReferences": ["TestAssemblies"]
}
```

- [ ] **步骤 5：等待 Unity 导入并检查编译**

请求：`GET http://localhost:8090/compile/status`

预期：`success = true`、`errorCount = 0`。如果 asmdef schema 报错，只修正 Unity 2022.3 不接受的字段，不添加程序集间反向依赖。

- [ ] **步骤 6：本地提交**

```powershell
git add Assets/Bastion
git commit -m "chore: establish Bastion assembly boundaries"
```

不得执行 `git push`。

### 任务 2：实现网格坐标与四向旋转

**文件：**

- 创建：`Assets/Bastion/Core/Grid/GridDirection.cs`
- 创建：`Assets/Bastion/Core/Grid/GridCoord.cs`
- 测试：`Assets/Bastion/Tests/EditMode/Core/GridCoordTests.cs`

- [ ] **步骤 1：编写失败测试**

```csharp
using Bastion.Core.Grid;
using NUnit.Framework;

namespace Bastion.Tests.EditMode.Core
{
    public sealed class GridCoordTests
    {
        [TestCase(GridDirection.North, 1, 2)]
        [TestCase(GridDirection.East, 2, -1)]
        [TestCase(GridDirection.South, -1, -2)]
        [TestCase(GridDirection.West, -2, 1)]
        public void Rotate_ReturnsExpectedCoordinate(GridDirection direction, int expectedX, int expectedZ)
        {
            var source = new GridCoord(1, 2);

            GridCoord result = source.Rotate(direction);

            Assert.That(result, Is.EqualTo(new GridCoord(expectedX, expectedZ)));
        }

        [Test]
        public void Add_CombinesCoordinates()
        {
            Assert.That(new GridCoord(2, 3) + new GridCoord(-1, 4), Is.EqualTo(new GridCoord(1, 7)));
        }

        [Test]
        public void Equality_UsesBothAxes()
        {
            Assert.That(new GridCoord(3, 5), Is.EqualTo(new GridCoord(3, 5)));
            Assert.That(new GridCoord(3, 5), Is.Not.EqualTo(new GridCoord(5, 3)));
        }
    }
}
```

- [ ] **步骤 2：触发编译并确认红灯失败**

等待 Unity 导入测试文件并请求 `GET /compile/status`。

预期：`lastCompilation.success = false`，错误提示 `Bastion.Core.Grid`、`GridCoord` 或 `GridDirection` 不存在。类型缺失会阻止 Test Runner 启动；看到该预期编译失败即完成 TDD 红灯验证。

- [ ] **步骤 3：实现方向枚举**

```csharp
namespace Bastion.Core.Grid
{
    public enum GridDirection
    {
        North = 0,
        East = 1,
        South = 2,
        West = 3
    }
}
```

- [ ] **步骤 4：实现不可变网格坐标**

```csharp
using System;

namespace Bastion.Core.Grid
{
    public readonly struct GridCoord : IEquatable<GridCoord>
    {
        public GridCoord(int x, int z)
        {
            X = x;
            Z = z;
        }

        public int X { get; }
        public int Z { get; }

        public GridCoord Rotate(GridDirection direction)
        {
            return direction switch
            {
                GridDirection.North => this,
                GridDirection.East => new GridCoord(Z, -X),
                GridDirection.South => new GridCoord(-X, -Z),
                GridDirection.West => new GridCoord(-Z, X),
                _ => throw new ArgumentOutOfRangeException(nameof(direction), direction, null)
            };
        }

        public bool Equals(GridCoord other) => X == other.X && Z == other.Z;
        public override bool Equals(object obj) => obj is GridCoord other && Equals(other);
        public override int GetHashCode() => HashCode.Combine(X, Z);
        public override string ToString() => $"({X}, {Z})";

        public static GridCoord operator +(GridCoord left, GridCoord right) =>
            new GridCoord(left.X + right.X, left.Z + right.Z);

        public static bool operator ==(GridCoord left, GridCoord right) => left.Equals(right);
        public static bool operator !=(GridCoord left, GridCoord right) => !left.Equals(right);
    }
}
```

- [ ] **步骤 5：运行测试并确认通过**

运行 `Bastion.Tests.EditMode.Core.GridCoordTests`。

预期：6 个测试全部通过，0 失败。

- [ ] **步骤 6：本地提交**

```powershell
git add Assets/Bastion/Core/Grid Assets/Bastion/Tests/EditMode/Core/GridCoordTests.cs
git commit -m "feat: add grid coordinates and direction rotation"
```

### 任务 3：实现离散攻击范围模板

**文件：**

- 创建：`Assets/Bastion/Gameplay/Grid/AttackRange.cs`
- 测试：`Assets/Bastion/Tests/EditMode/Gameplay/AttackRangeTests.cs`

- [ ] **步骤 1：编写失败测试**

```csharp
using System;
using Bastion.Core.Grid;
using Bastion.Gameplay.Grid;
using NUnit.Framework;

namespace Bastion.Tests.EditMode.Gameplay
{
    public sealed class AttackRangeTests
    {
        [Test]
        public void GetCells_RotatesOffsetsAndAddsOrigin()
        {
            var range = new AttackRange(new[]
            {
                new GridCoord(0, 0),
                new GridCoord(0, 1),
                new GridCoord(1, 1)
            });

            GridCoord[] cells = range.GetCells(new GridCoord(5, 5), GridDirection.East);

            Assert.That(cells, Is.EqualTo(new[]
            {
                new GridCoord(5, 5),
                new GridCoord(6, 5),
                new GridCoord(6, 4)
            }));
        }

        [Test]
        public void Constructor_RejectsEmptyTemplate()
        {
            Assert.Throws<ArgumentException>(() => new AttackRange(Array.Empty<GridCoord>()));
        }

        [Test]
        public void Constructor_RejectsDuplicateOffsets()
        {
            Assert.Throws<ArgumentException>(() => new AttackRange(new[]
            {
                new GridCoord(0, 0),
                new GridCoord(0, 0)
            }));
        }
    }
}
```

- [ ] **步骤 2：触发编译并确认红灯失败**

等待 Unity 导入测试文件并请求 `GET /compile/status`。

预期：`lastCompilation.success = false`，提示 `AttackRange` 不存在。此时不调用 Test Runner。

- [ ] **步骤 3：实现最小攻击范围**

```csharp
using System;
using System.Collections.Generic;
using Bastion.Core.Grid;

namespace Bastion.Gameplay.Grid
{
    public sealed class AttackRange
    {
        private readonly GridCoord[] _northOffsets;

        public AttackRange(IReadOnlyList<GridCoord> northOffsets)
        {
            if (northOffsets == null)
                throw new ArgumentNullException(nameof(northOffsets));
            if (northOffsets.Count == 0)
                throw new ArgumentException("Attack range requires at least one cell.", nameof(northOffsets));

            var unique = new HashSet<GridCoord>();
            _northOffsets = new GridCoord[northOffsets.Count];
            for (int i = 0; i < northOffsets.Count; i++)
            {
                if (!unique.Add(northOffsets[i]))
                    throw new ArgumentException("Attack range cannot contain duplicate cells.", nameof(northOffsets));
                _northOffsets[i] = northOffsets[i];
            }
        }

        public GridCoord[] GetCells(GridCoord origin, GridDirection direction)
        {
            var cells = new GridCoord[_northOffsets.Length];
            for (int i = 0; i < _northOffsets.Length; i++)
                cells[i] = origin + _northOffsets[i].Rotate(direction);
            return cells;
        }
    }
}
```

- [ ] **步骤 4：运行测试并确认通过**

运行 `Bastion.Tests.EditMode.Gameplay.AttackRangeTests`。

预期：3 个测试全部通过。

- [ ] **步骤 5：运行 Core 与 Gameplay 当前全部 EditMode 测试**

运行整个 `EditMode` 测试集。

预期：9 个测试通过，0 失败。

- [ ] **步骤 6：本地提交**

```powershell
git add Assets/Bastion/Gameplay/Grid Assets/Bastion/Tests/EditMode/Gameplay/AttackRangeTests.cs
git commit -m "feat: add directional attack range templates"
```

### 任务 4：实现 30 Hz 固定步长战斗时钟

**文件：**

- 创建：`Assets/Bastion/Core/Time/BattleTimeScale.cs`
- 创建：`Assets/Bastion/Core/Time/BattleClock.cs`
- 测试：`Assets/Bastion/Tests/EditMode/Core/BattleClockTests.cs`

- [ ] **步骤 1：编写失败测试**

```csharp
using System;
using Bastion.Core.Time;
using NUnit.Framework;

namespace Bastion.Tests.EditMode.Core
{
    public sealed class BattleClockTests
    {
        [Test]
        public void Advance_ProducesThirtyTicksPerSecond()
        {
            var clock = new BattleClock(30);

            int ticks = clock.Advance(1.0);

            Assert.That(ticks, Is.EqualTo(30));
            Assert.That(clock.Tick, Is.EqualTo(30));
        }

        [Test]
        public void Advance_AccumulatesFractionalFrameTime()
        {
            var clock = new BattleClock(30);

            Assert.That(clock.Advance(0.01), Is.EqualTo(0));
            Assert.That(clock.Advance(0.01), Is.EqualTo(0));
            Assert.That(clock.Advance(0.02), Is.EqualTo(1));
        }

        [TestCase(BattleTimeScale.Tactical, 15)]
        [TestCase(BattleTimeScale.Normal, 30)]
        [TestCase(BattleTimeScale.Fast, 60)]
        public void Advance_UsesSelectedScale(BattleTimeScale scale, int expectedTicks)
        {
            var clock = new BattleClock(30, maxTicksPerAdvance: 120);
            clock.SetScale(scale);

            Assert.That(clock.Advance(1.0), Is.EqualTo(expectedTicks));
        }

        [Test]
        public void Advance_WhilePausedProducesNoTicksAndDoesNotAccumulate()
        {
            var clock = new BattleClock(30);
            clock.SetPaused(true);

            Assert.That(clock.Advance(2.0), Is.EqualTo(0));
            clock.SetPaused(false);
            Assert.That(clock.Advance(1.0 / 30.0), Is.EqualTo(1));
        }

        [Test]
        public void Advance_RejectsNegativeDelta()
        {
            var clock = new BattleClock(30);

            Assert.Throws<ArgumentOutOfRangeException>(() => clock.Advance(-0.1));
        }

        [Test]
        public void Advance_CapsTicksToPreventSpiralOfDeath()
        {
            var clock = new BattleClock(30, maxTicksPerAdvance: 8);

            Assert.That(clock.Advance(1.0), Is.EqualTo(8));
            Assert.That(clock.PendingSeconds, Is.LessThan(clock.TickDuration));
        }
    }
}
```

- [ ] **步骤 2：触发编译并确认红灯失败**

等待 Unity 导入测试文件并请求 `GET /compile/status`。

预期：`lastCompilation.success = false`，提示 `BattleClock` 或 `BattleTimeScale` 不存在。此时不调用 Test Runner。

- [ ] **步骤 3：实现时间倍率枚举**

```csharp
namespace Bastion.Core.Time
{
    public enum BattleTimeScale
    {
        Tactical,
        Normal,
        Fast
    }
}
```

- [ ] **步骤 4：实现固定步长时钟**

```csharp
using System;

namespace Bastion.Core.Time
{
    public sealed class BattleClock
    {
        private readonly int _maxTicksPerAdvance;
        private double _accumulator;
        private double _scale = 1.0;
        private bool _paused;

        public BattleClock(int ticksPerSecond, int maxTicksPerAdvance = 8)
        {
            if (ticksPerSecond <= 0)
                throw new ArgumentOutOfRangeException(nameof(ticksPerSecond));
            if (maxTicksPerAdvance <= 0)
                throw new ArgumentOutOfRangeException(nameof(maxTicksPerAdvance));

            TickDuration = 1.0 / ticksPerSecond;
            _maxTicksPerAdvance = maxTicksPerAdvance;
        }

        public long Tick { get; private set; }
        public double TickDuration { get; }
        public double PendingSeconds => _accumulator;
        public bool IsPaused => _paused;

        public void SetPaused(bool paused)
        {
            _paused = paused;
            if (paused)
                _accumulator = 0.0;
        }

        public void SetScale(BattleTimeScale scale)
        {
            _scale = scale switch
            {
                BattleTimeScale.Tactical => 0.5,
                BattleTimeScale.Normal => 1.0,
                BattleTimeScale.Fast => 2.0,
                _ => throw new ArgumentOutOfRangeException(nameof(scale), scale, null)
            };
        }

        public int Advance(double realDeltaSeconds)
        {
            if (realDeltaSeconds < 0.0)
                throw new ArgumentOutOfRangeException(nameof(realDeltaSeconds));
            if (_paused || realDeltaSeconds == 0.0)
                return 0;

            _accumulator += realDeltaSeconds * _scale;
            int availableTicks = (int)Math.Floor((_accumulator + 1e-9) / TickDuration);
            int ticks = Math.Min(availableTicks, _maxTicksPerAdvance);

            if (availableTicks > _maxTicksPerAdvance)
            {
                _accumulator = 0.0;
            }
            else
            {
                _accumulator -= ticks * TickDuration;
            }

            Tick += ticks;
            return ticks;
        }
    }
}
```

- [ ] **步骤 5：运行测试并确认通过**

运行 `Bastion.Tests.EditMode.Core.BattleClockTests`。

预期：8 个测试通过。特别确认 `Fast` 在允许 120 Tick 上限时产生 60 Tick，卡顿保护测试只产生 8 Tick 且丢弃积压。

- [ ] **步骤 6：运行当前全部 EditMode 测试**

预期：17 个测试通过，0 失败。

- [ ] **步骤 7：本地提交**

```powershell
git add Assets/Bastion/Core/Time Assets/Bastion/Tests/EditMode/Core/BattleClockTests.cs
git commit -m "feat: add fixed-step battle clock"
```

### 任务 5：实现无 Unity 依赖的二维点

**文件：**

- 创建：`Assets/Bastion/Core/Math/Float2.cs`
- 修改：`Assets/Bastion/Tests/EditMode/Core/GridCoordTests.cs`

- [ ] **步骤 1：在 GridCoordTests 中增加失败测试**

在测试类中增加：

```csharp
using Bastion.Core.Math;
```

以及：

```csharp
[Test]
public void Float2_DistanceUsesEuclideanLength()
{
    Assert.That(Float2.Distance(new Float2(0f, 0f), new Float2(3f, 4f)), Is.EqualTo(5f).Within(0.0001f));
}
```

- [ ] **步骤 2：触发编译并确认红灯失败**

等待 Unity 导入测试文件并请求 `GET /compile/status`。

预期：`lastCompilation.success = false`，提示 `Float2` 不存在。此时不调用 Test Runner。

- [ ] **步骤 3：实现 Float2**

```csharp
using System;

namespace Bastion.Core.Math
{
    public readonly struct Float2 : IEquatable<Float2>
    {
        public Float2(float x, float y)
        {
            X = x;
            Y = y;
        }

        public float X { get; }
        public float Y { get; }

        public static float Distance(Float2 left, Float2 right)
        {
            float x = right.X - left.X;
            float y = right.Y - left.Y;
            return (float)System.Math.Sqrt(x * x + y * y);
        }

        public bool Equals(Float2 other) => X.Equals(other.X) && Y.Equals(other.Y);
        public override bool Equals(object obj) => obj is Float2 other && Equals(other);
        public override int GetHashCode() => HashCode.Combine(X, Y);
    }
}
```

- [ ] **步骤 4：运行 GridCoordTests 并确认通过**

预期：新增测试通过，GridCoord 原测试无回归。

- [ ] **步骤 5：本地提交**

```powershell
git add Assets/Bastion/Core/Math Assets/Bastion/Tests/EditMode/Core/GridCoordTests.cs
git commit -m "feat: add engine-independent spatial point"
```

### 任务 6：实现路径节点与剩余路径距离

**文件：**

- 创建：`Assets/Bastion/Gameplay/Pathing/PathNodeKind.cs`
- 创建：`Assets/Bastion/Gameplay/Pathing/PathNode.cs`
- 创建：`Assets/Bastion/Gameplay/Pathing/BattlePath.cs`
- 测试：`Assets/Bastion/Tests/EditMode/Gameplay/BattlePathTests.cs`

- [ ] **步骤 1：编写失败测试**

```csharp
using System;
using Bastion.Core.Math;
using Bastion.Gameplay.Pathing;
using NUnit.Framework;

namespace Bastion.Tests.EditMode.Gameplay
{
    public sealed class BattlePathTests
    {
        private static BattlePath CreatePath()
        {
            return new BattlePath("main", new[]
            {
                PathNode.Move(new Float2(0f, 0f)),
                PathNode.Move(new Float2(3f, 0f)),
                PathNode.Stop(new Float2(3f, 0f), 2f),
                PathNode.Move(new Float2(3f, 4f))
            });
        }

        [Test]
        public void TotalDistance_IgnoresStopDurationAndZeroLengthStopNode()
        {
            Assert.That(CreatePath().TotalDistance, Is.EqualTo(7f).Within(0.0001f));
        }

        [Test]
        public void GetRemainingDistance_UsesCurrentPositionAndFollowingSegments()
        {
            BattlePath path = CreatePath();

            float remaining = path.GetRemainingDistance(nextNodeIndex: 1, currentPosition: new Float2(1f, 0f));

            Assert.That(remaining, Is.EqualTo(6f).Within(0.0001f));
        }

        [Test]
        public void Constructor_RejectsMissingId()
        {
            Assert.Throws<ArgumentException>(() => new BattlePath("", new[]
            {
                PathNode.Move(new Float2(0f, 0f)),
                PathNode.Move(new Float2(1f, 0f))
            }));
        }

        [Test]
        public void Constructor_RejectsPathWithFewerThanTwoMoveNodes()
        {
            Assert.Throws<ArgumentException>(() => new BattlePath("bad", new[]
            {
                PathNode.Move(new Float2(0f, 0f)),
                PathNode.Stop(new Float2(0f, 0f), 1f)
            }));
        }

        [Test]
        public void Stop_RejectsNegativeDuration()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => PathNode.Stop(new Float2(0f, 0f), -1f));
        }
    }
}
```

- [ ] **步骤 2：触发编译并确认红灯失败**

等待 Unity 导入测试文件并请求 `GET /compile/status`。

预期：`lastCompilation.success = false`，提示 `PathNode` 或 `BattlePath` 不存在。此时不调用 Test Runner。

- [ ] **步骤 3：实现节点类型和节点**

`PathNodeKind.cs`：

```csharp
namespace Bastion.Gameplay.Pathing
{
    public enum PathNodeKind
    {
        Move,
        Stop
    }
}
```

`PathNode.cs`：

```csharp
using System;
using Bastion.Core.Math;

namespace Bastion.Gameplay.Pathing
{
    public readonly struct PathNode
    {
        private PathNode(PathNodeKind kind, Float2 position, float duration)
        {
            Kind = kind;
            Position = position;
            Duration = duration;
        }

        public PathNodeKind Kind { get; }
        public Float2 Position { get; }
        public float Duration { get; }

        public static PathNode Move(Float2 position) => new PathNode(PathNodeKind.Move, position, 0f);

        public static PathNode Stop(Float2 position, float duration)
        {
            if (duration < 0f || float.IsNaN(duration) || float.IsInfinity(duration))
                throw new ArgumentOutOfRangeException(nameof(duration));
            return new PathNode(PathNodeKind.Stop, position, duration);
        }
    }
}
```

- [ ] **步骤 4：实现 BattlePath**

```csharp
using System;
using System.Collections.Generic;
using Bastion.Core.Math;

namespace Bastion.Gameplay.Pathing
{
    public sealed class BattlePath
    {
        private readonly PathNode[] _nodes;

        public BattlePath(string id, IReadOnlyList<PathNode> nodes)
        {
            if (string.IsNullOrWhiteSpace(id))
                throw new ArgumentException("Path id is required.", nameof(id));
            if (nodes == null)
                throw new ArgumentNullException(nameof(nodes));

            int moveCount = 0;
            _nodes = new PathNode[nodes.Count];
            for (int i = 0; i < nodes.Count; i++)
            {
                _nodes[i] = nodes[i];
                if (nodes[i].Kind == PathNodeKind.Move)
                    moveCount++;
            }

            if (moveCount < 2)
                throw new ArgumentException("Path requires at least two move nodes.", nameof(nodes));

            Id = id;
            TotalDistance = CalculateTotalDistance();
        }

        public string Id { get; }
        public int NodeCount => _nodes.Length;
        public float TotalDistance { get; }
        public PathNode this[int index] => _nodes[index];

        public float GetRemainingDistance(int nextNodeIndex, Float2 currentPosition)
        {
            if (nextNodeIndex < 0 || nextNodeIndex >= _nodes.Length)
                throw new ArgumentOutOfRangeException(nameof(nextNodeIndex));

            float distance = Float2.Distance(currentPosition, _nodes[nextNodeIndex].Position);
            for (int i = nextNodeIndex + 1; i < _nodes.Length; i++)
                distance += Float2.Distance(_nodes[i - 1].Position, _nodes[i].Position);
            return distance;
        }

        private float CalculateTotalDistance()
        {
            float distance = 0f;
            for (int i = 1; i < _nodes.Length; i++)
                distance += Float2.Distance(_nodes[i - 1].Position, _nodes[i].Position);
            return distance;
        }
    }
}
```

- [ ] **步骤 5：运行测试并确认通过**

运行 `Bastion.Tests.EditMode.Gameplay.BattlePathTests`。

预期：5 个测试通过。

- [ ] **步骤 6：运行全部 EditMode 测试**

预期：23 个测试通过，0 失败。测试数量以 Unity 参数化测试实际展开结果为准，但所有测试类必须无失败。

- [ ] **步骤 7：本地提交**

```powershell
git add Assets/Bastion/Gameplay/Pathing Assets/Bastion/Tests/EditMode/Gameplay/BattlePathTests.cs
git commit -m "feat: add authored battle path model"
```

### 任务 7：接入 Unity Bootstrap 与 BattleRunner

**文件：**

- 创建：`Assets/Bastion/Runtime/Battle/BattleRunner.cs`
- 创建：`Assets/Bastion/Runtime/Bootstrap/GameBootstrap.cs`
- 创建：`Assets/Bastion/Scenes/Bootstrap.unity`
- 修改：`ProjectSettings/EditorBuildSettings.asset`（通过 Unity Scene API，不手改 YAML）

- [ ] **步骤 1：创建 BattleRunner**

```csharp
using System;
using Bastion.Core.Time;
using UnityEngine;

namespace Bastion.Runtime.Battle
{
    public sealed class BattleRunner : MonoBehaviour
    {
        private BattleClock _clock;
        private bool _initialized;

        public event Action<long, double> Tick;

        public long CurrentTick => _clock?.Tick ?? 0;

        public void Initialize(int ticksPerSecond = 30)
        {
            if (_initialized)
                throw new InvalidOperationException("BattleRunner is already initialized.");

            _clock = new BattleClock(ticksPerSecond);
            _initialized = true;
        }

        public void SetPaused(bool paused)
        {
            EnsureInitialized();
            _clock.SetPaused(paused);
        }

        public void SetScale(BattleTimeScale scale)
        {
            EnsureInitialized();
            _clock.SetScale(scale);
        }

        private void Update()
        {
            if (!_initialized || _clock.IsPaused)
                return;

            int ticks = _clock.Advance(Time.unscaledDeltaTime);
            long firstTick = _clock.Tick - ticks + 1;
            for (int i = 0; i < ticks; i++)
                Tick?.Invoke(firstTick + i, _clock.TickDuration);
        }

        private void EnsureInitialized()
        {
            if (!_initialized)
                throw new InvalidOperationException("BattleRunner must be initialized before use.");
        }
    }
}
```

- [ ] **步骤 2：创建唯一组合根 GameBootstrap**

```csharp
using Bastion.Runtime.Battle;
using UnityEngine;

namespace Bastion.Runtime.Bootstrap
{
    [DefaultExecutionOrder(-10000)]
    public sealed class GameBootstrap : MonoBehaviour
    {
        [SerializeField] private BattleRunner battleRunner;

        private void Awake()
        {
            if (battleRunner == null)
            {
                Debug.LogError("GameBootstrap requires a BattleRunner reference.", this);
                enabled = false;
                return;
            }

            DontDestroyOnLoad(gameObject);
            battleRunner.Initialize(30);
        }
    }
}
```

- [ ] **步骤 3：检查编译**

请求 `/compile/status`。

预期：`errorCount = 0`、`warningCount = 0`。若 Unity 自动触发 Domain Reload，等待 `/health` 恢复。

- [ ] **步骤 4：通过 UnitySkills 创建 Bootstrap 场景**

先 dry-run `scene_create`，目标路径为 `Assets/Bastion/Scenes/Bootstrap.unity`。执行后创建以下层级：

```text
[AppRoot]
  GameBootstrap 组件
  BattleRunner 组件
```

执行要求：

1. 使用 `gameobject_create` 创建 `[AppRoot]`。
2. 使用 `component_add` 在 `[AppRoot]` 上添加 `GameBootstrap` 和 `BattleRunner` 组件。
3. 使用 `component_set_property` 将 `GameBootstrap.battleRunner` 指向同一对象上的 `BattleRunner` 组件。
4. 不创建承载这两个组件的子对象；`GameBootstrap` 调用 `DontDestroyOnLoad(gameObject)` 时必须让整个应用根节点一起持久化。
5. 使用 `scene_save` 保存。
6. 每个此前未成功调用过的技能先 dry-run，采用 schema 返回的精确参数名，不猜参数。

- [ ] **步骤 5：将 Bootstrap 加入 Build Settings**

使用 Unity 场景/编辑器 API 将 `Assets/Bastion/Scenes/Bootstrap.unity` 放在 Build Settings 索引 0。不得手工编辑 `EditorBuildSettings.asset` YAML。

- [ ] **步骤 6：验证场景契约**

使用 `scene_get_hierarchy` 和 `component_list` 验证：

- 场景路径正确。
- 只有一个 `[AppRoot]` 根对象。
- `[AppRoot]` 上同时存在 `GameBootstrap` 和 `BattleRunner` 组件，且没有用于承载它们的子对象。
- `GameBootstrap.battleRunner` 非空。
- 场景已保存且非 dirty。

- [ ] **步骤 7：运行 5 秒 Play Mode 冒烟检查**

使用 `editor_play_capture`，`durationSeconds = 5`，不需要截图。

预期：`healthy = true`，无异常、无 `GameBootstrap requires a BattleRunner reference` 日志。该调用会进入 Play Mode，必须等待异步作业完成并确认已经退出 Play Mode。

- [ ] **步骤 8：本地提交**

```powershell
git add Assets/Bastion/Runtime Assets/Bastion/Scenes ProjectSettings/EditorBuildSettings.asset
git commit -m "feat: add battle bootstrap and fixed-step runner"
```

### 任务 8：阶段 1 全量验证与文档更新

**文件：**

- 修改：`README.md`
- 创建：`docs/progress/2026-07-24-phase-1-foundation.md`

- [ ] **步骤 1：运行全部 EditMode 测试**

运行 `test_run`，`testMode = EditMode`，轮询到完成。

预期：所有测试通过，`failedTests = 0`。

- [ ] **步骤 2：重新检查 Unity 编译状态**

请求 `GET /compile/status`。

预期：最近一次编译成功，`errorCount = 0`、`warningCount = 0`。

- [ ] **步骤 3：运行 Bootstrap Play Mode 冒烟检查**

重新运行 `editor_play_capture` 5 秒。

预期：`healthy = true`，执行后 `editor_get_state.isPlaying = false`。

- [ ] **步骤 4：检查程序集依赖约束**

搜索：

```powershell
rg -n "using UnityEngine" Assets/Bastion/Core Assets/Bastion/Gameplay
```

预期：无输出。然后检查 asmdef：

```powershell
rg -n "Bastion.Runtime" Assets/Bastion/Core Assets/Bastion/Gameplay Assets/Bastion/Tests
```

预期：无 Core/Gameplay 反向引用；测试也不依赖 Runtime。

- [ ] **步骤 5：更新 README 当前状态**

将“当前状态”改为：

```markdown
阶段 1 已完成：程序集边界、30 Hz 固定时钟、网格/方向/攻击范围/路径值对象和 Bootstrap 场景均已通过自动化验证。下一阶段是敌人移动与基础战斗。
```

- [ ] **步骤 6：写阶段进度记录**

`docs/progress/2026-07-24-phase-1-foundation.md` 必须包含以下实际结果，不得预填虚假数据：

```markdown
# 阶段 1：工程基础与领域骨架

## 已完成

- 程序集与依赖方向
- 30 Hz 固定步长时钟
- 网格坐标、方向和攻击范围
- 路径节点与剩余路径距离
- Bootstrap 场景与 BattleRunner

## 验证证据

- Unity 版本：填写 `/health` 的实际值
- 编译：填写 `/compile/status` 的实际错误和警告数
- EditMode：填写实际通过/失败数量
- PlayMode 冒烟：填写实际结果
- 提交：填写阶段相关提交哈希

## 已知限制

- 尚未实现敌人移动、部署、战斗和表现层。
- BattleRunner 当前只发出 Tick，不持有战斗状态。
- 路径只定义数据和距离，不推进实体。

## 下一阶段

敌人移动、状态机、基础索敌、攻击与伤害结算。
```

- [ ] **步骤 7：检查 Git 差异和敏感信息**

```powershell
git status --short
git diff --check
git diff --stat
rg -n "api[_-]?key|secret|password|Bearer|C:/Users/|E:/Unity-Skills-main" README.md docs Assets/Bastion
```

预期：只有 README 和进度文档未提交；无空白错误；无密钥或机器绝对路径。

- [ ] **步骤 8：本地提交阶段记录**

```powershell
git add README.md docs/progress/2026-07-24-phase-1-foundation.md
git commit -m "docs: record phase one foundation progress"
```

- [ ] **步骤 9：确认本地分支状态**

```powershell
git status --short --branch
git log --oneline --decorate -12
```

预期：工作区干净，本地 `main` 领先 `origin/main`。不得执行 `git push`。需要同步 GitHub 时，先通知项目负责人并等待代理开启确认。

## 4. 阶段 1 完成定义

只有同时满足以下条件，阶段 1 才能标记完成：

- `Bastion.Core` 和 `Bastion.Gameplay` 不引用 UnityEngine。
- 程序集依赖单向且无循环。
- GridCoord、AttackRange、BattleClock 和 BattlePath 的全部 EditMode 测试通过。
- Unity 最近一次编译为 0 错误、0 警告。
- Bootstrap 场景契约完整并位于 Build Settings 索引 0。
- 5 秒 Play Mode 冒烟无异常，执行后正常退出。
- README 与进度文档记录真实验证数据。
- 所有改动形成小粒度本地提交，工作区干净。
- 未执行远端推送。

## 5. 阶段 1 交接

阶段 1 完成后不要直接进入敌人移动。先执行：

`docs/superpowers/plans/2026-07-24-phase-1-5-visual-prototype.md`

阶段 1.5 只添加可替换灰盒视觉、ArtReview 场景和截图，不修改本阶段的 Core/Gameplay API。阶段 1.5 验收后再编写并执行阶段 2 敌人移动与基础战斗计划。

## 6. 阶段 1 之后禁止顺手添加的内容

- 不创建敌人 MonoBehaviour 或单位配置。
- 不创建全局单例、EventBus 或 Service Locator。
- 不将 ScriptableObject 用作运行时状态。
- 不把移动逻辑塞入 BattleRunner。
- 不安装 Lua、Tween、联网或资源热更新依赖。
- 不为了未来功能添加未使用的泛型框架。
- 不以“测试以后再补”为由跳过红灯与绿灯验证。
