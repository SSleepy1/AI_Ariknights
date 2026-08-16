using System.Collections.Generic;
using System.Linq;
using Bastion.Core.Grid;
using Bastion.Gameplay.Levels;
using NUnit.Framework;

namespace Bastion.Tests.EditMode.Levels
{
    public sealed class LevelDefinitionValidatorTests
    {
        [Test]
        public void Canonical8x6Draft_IsValidAndWarnsAboutHighGround()
        {
            LevelDefinitionData data = CreateCanonicalData();

            LevelValidationResult result = LevelDefinitionValidator.Validate(data, System.Array.Empty<string>());

            Assert.That(result.HasErrors, Is.False);
            Assert.That(result.IsValid, Is.True);
            Assert.That(result.Warnings.Any(i => i.Code == LevelIssueCode.HighGroundWithoutOperator), Is.True);
            Assert.That(result.Warnings.All(i => i.Severity == LevelIssueSeverity.Warning), Is.True);
        }

        [TestCase(3, 4, LevelIssueCode.WidthOutOfRange)]
        [TestCase(17, 4, LevelIssueCode.WidthOutOfRange)]
        [TestCase(8, 3, LevelIssueCode.HeightOutOfRange)]
        [TestCase(8, 13, LevelIssueCode.HeightOutOfRange)]
        public void OutOfRangeSizes_AreErrors(int width, int height, LevelIssueCode expectedCode)
        {
            LevelDefinitionData data = CreateBlank(width, height);

            LevelValidationResult result = Validate(data);

            Assert.That(result.Errors.Any(e => e.Code == expectedCode), Is.True);
        }

        [Test]
        public void EmptyIdAndName_AreErrors()
        {
            LevelDefinitionData emptyId = new LevelDefinitionData("", "默认原型", 8, 6,
                CreateCanonicalData().Cells, CreateCanonicalData().Route, CreateCanonicalData().Waits,
                LevelWaveData.CreatePrototypeThreeWaves());
            LevelDefinitionData emptyName = new LevelDefinitionData("prototype", " ", 8, 6,
                CreateCanonicalData().Cells, CreateCanonicalData().Route, CreateCanonicalData().Waits,
                LevelWaveData.CreatePrototypeThreeWaves());

            Assert.That(Validate(emptyId).Errors.Any(e => e.Code == LevelIssueCode.EmptyId), Is.True);
            Assert.That(Validate(emptyName).Errors.Any(e => e.Code == LevelIssueCode.EmptyDisplayName), Is.True);
        }

        [Test]
        public void DuplicateId_IsErrorOnlyWhenAnotherAssetAlreadyUsesIt()
        {
            LevelDefinitionData data = new LevelDefinitionData("dup", "默认原型", 8, 6,
                CreateCanonicalData().Cells, CreateCanonicalData().Route, CreateCanonicalData().Waits,
                LevelWaveData.CreatePrototypeThreeWaves());

            Assert.That(Validate(data).Errors.Any(e => e.Code == LevelIssueCode.DuplicateId), Is.False);
            Assert.That(Validate(data, new[] { "dup" }).Errors.Any(e => e.Code == LevelIssueCode.DuplicateId), Is.True);
        }

        [Test]
        public void MissingCellData_IsError()
        {
            LevelDefinitionData data = CreateCanonicalData();
            var cells = data.Cells.Where(c => c.X != 1 || c.Z != 2).ToList();
            var reduced = new LevelDefinitionData(data.Id, data.DisplayName, data.Width, data.Height,
                cells, data.Route, data.Waits, data.Waves);

            Assert.That(Validate(reduced).Errors.Any(e => e.Code == LevelIssueCode.MissingCellData), Is.True);
        }

        [Test]
        public void DuplicateCellRecord_IsError()
        {
            LevelDefinitionData data = CreateCanonicalData();
            var cells = data.Cells.Select(c => (c.X == 1 && c.Z == 2)
                ? new LevelCellData(0, 2, LevelTerrain.Ground) : c).ToList();
            var duplicated = new LevelDefinitionData(data.Id, data.DisplayName, data.Width, data.Height,
                cells, data.Route, data.Waits, data.Waves);

            Assert.That(Validate(duplicated).Errors.Any(e => e.Code == LevelIssueCode.DuplicateCell), Is.True);
        }

        [Test]
        public void OutOfRangeCellRecord_IsError()
        {
            LevelDefinitionData data = CreateCanonicalData();
            var cells = data.Cells.Select(c => (c.X == 1 && c.Z == 2)
                ? new LevelCellData(8, 2, LevelTerrain.Ground) : c).ToList();
            var shifted = new LevelDefinitionData(data.Id, data.DisplayName, data.Width, data.Height,
                cells, data.Route, data.Waits, data.Waves);

            Assert.That(Validate(shifted).Errors.Any(e => e.Code == LevelIssueCode.OutOfRangeCell), Is.True);
        }

        [Test]
        public void UnknownTerrain_IsError()
        {
            LevelDefinitionData data = CreateCanonicalData();
            var cells = data.Cells.Select(c => (c.X == 1 && c.Z == 2)
                ? new LevelCellData(1, 2, (LevelTerrain)99) : c).ToList();
            var unknown = new LevelDefinitionData(data.Id, data.DisplayName, data.Width, data.Height,
                cells, data.Route, data.Waits, data.Waves);

            Assert.That(Validate(unknown).Errors.Any(e => e.Code == LevelIssueCode.UnknownTerrain), Is.True);
        }

        [Test]
        public void MissingOrMultipleEntryAndGoal_AreErrors()
        {
            LevelDefinitionData noEntry = CreateCanonicalData().WithTerrain(0, 2, LevelTerrain.Ground);
            Assert.That(Validate(noEntry).Errors.Any(e => e.Code == LevelIssueCode.MissingEntry), Is.True);

            LevelDefinitionData twoEntries = CreateCanonicalData().WithTerrain(1, 0, LevelTerrain.Entry);
            Assert.That(Validate(twoEntries).Errors.Any(e => e.Code == LevelIssueCode.MultipleEntries), Is.True);

            LevelDefinitionData noGoal = CreateCanonicalData().WithTerrain(7, 3, LevelTerrain.Ground);
            Assert.That(Validate(noGoal).Errors.Any(e => e.Code == LevelIssueCode.MissingGoal), Is.True);

            LevelDefinitionData twoGoals = CreateCanonicalData().WithTerrain(6, 0, LevelTerrain.Goal);
            Assert.That(Validate(twoGoals).Errors.Any(e => e.Code == LevelIssueCode.MultipleGoals), Is.True);
        }

        [Test]
        public void RouteThatDoesNotStartAtEntryOrEndAtGoal_IsError()
        {
            LevelDefinitionData wrongStart = CreateCanonicalData().WithRoute(new[]
            {
                new GridCoord(1, 2), new GridCoord(2, 2), new GridCoord(3, 2), new GridCoord(3, 3),
                new GridCoord(4, 3), new GridCoord(5, 3), new GridCoord(6, 3), new GridCoord(7, 3)
            });
            Assert.That(Validate(wrongStart).Errors.Any(e => e.Code == LevelIssueCode.RouteDoesNotStartAtEntry), Is.True);

            LevelDefinitionData wrongEnd = CreateCanonicalData().WithRoute(new[]
            {
                new GridCoord(0, 2), new GridCoord(1, 2), new GridCoord(2, 2), new GridCoord(3, 2),
                new GridCoord(3, 3), new GridCoord(4, 3), new GridCoord(5, 3), new GridCoord(6, 3)
            });
            Assert.That(Validate(wrongEnd).Errors.Any(e => e.Code == LevelIssueCode.RouteDoesNotEndAtGoal), Is.True);
        }

        [Test]
        public void MissingRoute_IsError()
        {
            LevelDefinitionData data = CreateCanonicalData().WithRoute(new GridCoord[0]);

            Assert.That(Validate(data).Errors.Any(e => e.Code == LevelIssueCode.RouteMissing), Is.True);
        }

        [Test]
        public void DegenerateSingleCellRoute_IsEntryGoalConflict()
        {
            LevelDefinitionData data = CreateCanonicalData().WithRoute(new[] { new GridCoord(0, 2) });

            Assert.That(Validate(data).Errors.Any(e => e.Code == LevelIssueCode.EntryGoalConflict), Is.True);
        }

        [Test]
        public void RouteNodeProblems_AreErrors()
        {
            LevelDefinitionData outOfRange = CreateCanonicalData().WithRoute(new[]
            {
                new GridCoord(0, 2), new GridCoord(8, 2), new GridCoord(7, 3)
            });
            Assert.That(Validate(outOfRange).Errors.Any(e => e.Code == LevelIssueCode.RouteNodeOutOfRange), Is.True);

            LevelDefinitionData duplicate = CreateCanonicalData().WithRoute(new[]
            {
                new GridCoord(0, 2), new GridCoord(1, 2), new GridCoord(1, 2), new GridCoord(7, 3)
            });
            Assert.That(Validate(duplicate).Errors.Any(e => e.Code == LevelIssueCode.DuplicateRouteNode), Is.True);

            LevelDefinitionData diagonal = CreateCanonicalData().WithRoute(new[]
            {
                new GridCoord(0, 2), new GridCoord(1, 3), new GridCoord(7, 3)
            });
            Assert.That(Validate(diagonal).Errors.Any(e => e.Code == LevelIssueCode.RouteStepNotOrthogonal), Is.True);

            LevelDefinitionData jump = CreateCanonicalData().WithRoute(new[]
            {
                new GridCoord(0, 2), new GridCoord(4, 2), new GridCoord(7, 3)
            });
            Assert.That(Validate(jump).Errors.Any(e => e.Code == LevelIssueCode.RouteStepNotOrthogonal), Is.True);
        }

        [Test]
        public void RouteThroughHighGroundOrBlocked_IsError()
        {
            LevelDefinitionData throughHighGround = CreateCanonicalData()
                .WithTerrain(1, 2, LevelTerrain.HighGround);
            Assert.That(Validate(throughHighGround).Errors.Any(e => e.Code == LevelIssueCode.RouteUsesImpassableTerrain), Is.True);

            LevelDefinitionData throughBlocked = CreateCanonicalData()
                .WithTerrain(3, 3, LevelTerrain.Blocked);
            Assert.That(Validate(throughBlocked).Errors.Any(e => e.Code == LevelIssueCode.RouteUsesImpassableTerrain), Is.True);
        }

        [Test]
        public void RouteThroughHighGround_ErrorLocatesTheOffendingCell()
        {
            LevelDefinitionData data = CreateCanonicalData().WithTerrain(1, 2, LevelTerrain.HighGround);

            LevelIssue issue = Validate(data).Errors.First(e => e.Code == LevelIssueCode.RouteUsesImpassableTerrain);

            Assert.That(issue.CellX, Is.EqualTo(1));
            Assert.That(issue.CellZ, Is.EqualTo(2));
            Assert.That(issue.Message, Does.Contain("高台"));
        }

        [Test]
        public void WaitProblems_AreErrors()
        {
            LevelDefinitionData badSegment = CreateCanonicalData().WithWaits(
                new[] { new LevelWaitData(8, 30) });
            Assert.That(Validate(badSegment).Errors.Any(e => e.Code == LevelIssueCode.WaitSegmentOutOfRange), Is.True);

            LevelDefinitionData duplicateSegment = CreateCanonicalData().WithWaits(
                new[] { new LevelWaitData(2, 30), new LevelWaitData(2, 45) });
            Assert.That(Validate(duplicateSegment).Errors.Any(e => e.Code == LevelIssueCode.DuplicateWaitSegment), Is.True);

            LevelDefinitionData zeroTicks = CreateCanonicalData().WithWaits(
                new[] { new LevelWaitData(2, 0) });
            Assert.That(Validate(zeroTicks).Errors.Any(e => e.Code == LevelIssueCode.WaitTicksNotPositive), Is.True);
        }

        [Test]
        public void WaitSegmentError_ReportsTheSegmentIndex()
        {
            LevelDefinitionData data = CreateCanonicalData().WithWaits(new[] { new LevelWaitData(9, 30) });

            LevelIssue issue = Validate(data).Errors.First(e => e.Code == LevelIssueCode.WaitSegmentOutOfRange);

            Assert.That(issue.SegmentIndex, Is.EqualTo(9));
        }

        [Test]
        public void EntryPointingIntoTheMap_IsError()
        {
            LevelDefinitionData data = CreateCanonicalData()
                .WithTerrain(3, 3, LevelTerrain.Entry)
                .WithRoute(new[] { new GridCoord(3, 3), new GridCoord(4, 3), new GridCoord(7, 3) });

            Assert.That(Validate(data).Errors.Any(e => e.Code == LevelIssueCode.EntryEndpointDoesNotExitMap), Is.True);
        }

        [Test]
        public void GoalPointingIntoTheMap_IsError()
        {
            LevelDefinitionData data = CreateCanonicalData()
                .WithTerrain(7, 3, LevelTerrain.Ground)
                .WithTerrain(4, 3, LevelTerrain.Goal)
                .WithRoute(new[] { new GridCoord(0, 2), new GridCoord(3, 3), new GridCoord(4, 3) });

            Assert.That(Validate(data).Errors.Any(e => e.Code == LevelIssueCode.GoalEndpointDoesNotExitMap), Is.True);
        }

        [Test]
        public void NoDeployableGround_IsError()
        {
            LevelDefinitionData data = CreateCanonicalData();
            var cells = data.Cells.Select(c => (c.Terrain == LevelTerrain.Ground)
                ? new LevelCellData(c.X, c.Z, LevelTerrain.Blocked) : c).ToList();
            var blocked = new LevelDefinitionData(data.Id, data.DisplayName, data.Width, data.Height,
                cells, data.Route, data.Waits, data.Waves);

            Assert.That(Validate(blocked).Errors.Any(e => e.Code == LevelIssueCode.NoDeployableGround), Is.True);
        }

        [Test]
        public void FewDeployableCells_IsWarningNotError()
        {
            LevelDefinitionData few = CreateSmall4x4WithThreeDeployableCells();

            LevelValidationResult result = Validate(few);

            Assert.That(result.IsValid, Is.True);
            Assert.That(result.Warnings.Any(w => w.Code == LevelIssueCode.FewDeployableCells), Is.True);
        }

        [Test]
        public void TooShortRoute_IsWarningNotError()
        {
            var cells = new List<LevelCellData>(16);
            for (int z = 0; z < 4; z++)
            {
                for (int x = 0; x < 4; x++)
                {
                    cells.Add(new LevelCellData(x, z, LevelTerrain.Ground));
                }
            }

            cells[0 + 1 * 4] = new LevelCellData(0, 1, LevelTerrain.Entry);
            cells[3 + 1 * 4] = new LevelCellData(3, 1, LevelTerrain.Goal);
            LevelDefinitionData data = new LevelDefinitionData("short", "短路线", 4, 4, cells,
                new[] { new GridCoord(0, 1), new GridCoord(1, 1), new GridCoord(2, 1), new GridCoord(3, 1) },
                System.Array.Empty<LevelWaitData>(),
                new[] { new LevelWaveData(90, 2, 45) });

            LevelValidationResult result = Validate(data);

            Assert.That(result.IsValid, Is.True);
            Assert.That(result.Warnings.Any(w => w.Code == LevelIssueCode.RouteTooShort), Is.True);
        }

        [Test]
        public void UnusuallyLongWait_IsWarningNotError()
        {
            LevelDefinitionData data = CreateCanonicalData().WithWaits(new[] { new LevelWaitData(2, 301) });

            LevelValidationResult result = Validate(data);

            Assert.That(result.IsValid, Is.True);
            Assert.That(result.Warnings.Any(w => w.Code == LevelIssueCode.WaitTooLong), Is.True);
        }

        [Test]
        public void EveryIssueCarriesCodeSeverityAndChineseMessage()
        {
            LevelDefinitionData data = CreateCanonicalData()
                .WithTerrain(1, 2, LevelTerrain.HighGround)
                .WithWaits(new[] { new LevelWaitData(9, 30) });

            LevelValidationResult result = Validate(data);
            var issues = result.Errors.Concat(result.Warnings).ToList();

            Assert.That(issues, Is.Not.Empty);
            foreach (LevelIssue issue in issues)
            {
                Assert.That(issue.Message, Is.Not.Empty);
                Assert.That(issue.Severity == LevelIssueSeverity.Error || issue.Severity == LevelIssueSeverity.Warning, Is.True);
            }
        }

        private static LevelValidationResult Validate(LevelDefinitionData data, string[] existingIds = null)
        {
            return LevelDefinitionValidator.Validate(data, existingIds ?? System.Array.Empty<string>());
        }

        private static LevelDefinitionData CreateSmall4x4WithThreeDeployableCells()
        {
            var cells = new List<LevelCellData>(16);
            for (int z = 0; z < 4; z++)
            {
                for (int x = 0; x < 4; x++)
                {
                    cells.Add(new LevelCellData(x, z, LevelTerrain.Blocked));
                }
            }

            cells[0 + 0 * 4] = new LevelCellData(0, 0, LevelTerrain.Entry);
            cells[3 + 0 * 4] = new LevelCellData(3, 0, LevelTerrain.Goal);
            cells[1 + 0 * 4] = new LevelCellData(1, 0, LevelTerrain.Ground);
            cells[2 + 0 * 4] = new LevelCellData(2, 0, LevelTerrain.Ground);
            cells[0 + 2 * 4] = new LevelCellData(0, 2, LevelTerrain.Ground);
            return new LevelDefinitionData("few", "少部署格", 4, 4, cells,
                new[] { new GridCoord(0, 0), new GridCoord(1, 0), new GridCoord(2, 0), new GridCoord(3, 0) },
                System.Array.Empty<LevelWaitData>(),
                new[] { new LevelWaveData(90, 2, 45) });
        }

        private static LevelDefinitionData CreateBlank(int width, int height)
        {
            return LevelDefinitionData.CreateBlankDraft("blank", "空白", width, height);
        }

        private static LevelDefinitionData CreateCanonicalData()
        {
            var cells = new List<LevelCellData>(48);
            for (int z = 0; z < 6; z++)
            {
                for (int x = 0; x < 8; x++)
                {
                    cells.Add(new LevelCellData(x, z, LevelTerrain.Ground));
                }
            }

            cells[0 + 2 * 8] = new LevelCellData(0, 2, LevelTerrain.Entry);
            cells[7 + 3 * 8] = new LevelCellData(7, 3, LevelTerrain.Goal);
            cells[2 + 1 * 8] = new LevelCellData(2, 1, LevelTerrain.HighGround);
            cells[5 + 1 * 8] = new LevelCellData(5, 1, LevelTerrain.HighGround);
            cells[2 + 4 * 8] = new LevelCellData(2, 4, LevelTerrain.HighGround);
            cells[5 + 4 * 8] = new LevelCellData(5, 4, LevelTerrain.HighGround);

            var route = new[]
            {
                new GridCoord(0, 2), new GridCoord(1, 2), new GridCoord(2, 2), new GridCoord(3, 2),
                new GridCoord(3, 3), new GridCoord(4, 3), new GridCoord(5, 3), new GridCoord(6, 3),
                new GridCoord(7, 3)
            };
            var waits = new[] { new LevelWaitData(2, 30) };

            return new LevelDefinitionData("prototype", "默认原型", 8, 6, cells, route, waits,
                LevelWaveData.CreatePrototypeThreeWaves());
        }
    }
}

internal static class LevelDefinitionTestHelpers
{
    public static LevelDefinitionData WithTerrain(this LevelDefinitionData data, int x, int z, LevelTerrain terrain)
    {
        var cells = data.Cells
            .Select(c => (c.X == x && c.Z == z) ? new LevelCellData(x, z, terrain) : c)
            .ToList();
        return new LevelDefinitionData(data.Id, data.DisplayName, data.Width, data.Height,
            cells, data.Route, data.Waits, data.Waves);
    }

    public static LevelDefinitionData WithRoute(this LevelDefinitionData data, GridCoord[] route)
    {
        return new LevelDefinitionData(data.Id, data.DisplayName, data.Width, data.Height,
            data.Cells, route, data.Waits, data.Waves);
    }

    public static LevelDefinitionData WithWaits(this LevelDefinitionData data, LevelWaitData[] waits)
    {
        return new LevelDefinitionData(data.Id, data.DisplayName, data.Width, data.Height,
            data.Cells, data.Route, waits, data.Waves);
    }
}
