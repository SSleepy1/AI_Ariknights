using System;
using System.Collections.Generic;
using System.Linq;
using Bastion.Core.Grid;
using Bastion.Editor.Levels;
using Bastion.Gameplay.Battle;
using Bastion.Gameplay.Levels;
using Bastion.Runtime.Levels;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Bastion.Tests.EditMode.Levels
{
    public sealed class LevelDefinitionAssetTests
    {
        private const string TempFolder = "Assets/Bastion/Tests/Fixtures/Levels/TempRoundTrip";
        private readonly List<string> _createdPaths = new List<string>();

        [TearDown]
        public void TearDown()
        {
            foreach (string path in _createdPaths)
            {
                if (!string.IsNullOrEmpty(AssetDatabase.AssetPathToGUID(path)))
                {
                    AssetDatabase.DeleteAsset(path);
                }
            }

            _createdPaths.Clear();
            if (AssetDatabase.IsValidFolder(TempFolder))
            {
                AssetDatabase.DeleteAsset(TempFolder);
            }
        }

        [Test]
        public void Factory_CreatesDenseGroundDraftOfFixedSize()
        {
            LevelDefinitionAsset asset = LevelDefinitionAssetFactory.CreateNew(
                "draft", "草稿测试", 8, 6, TempFolder);
            _createdPaths.Add(AssetDatabase.GetAssetPath(asset));

            LevelDefinitionData data = asset.ToData();

            Assert.That(data.Id, Is.EqualTo("draft"));
            Assert.That(data.DisplayName, Is.EqualTo("草稿测试"));
            Assert.That(data.Width, Is.EqualTo(8));
            Assert.That(data.Height, Is.EqualTo(6));
            Assert.That(data.Cells.Count, Is.EqualTo(48));
            Assert.That(data.Cells.All(c => c.Terrain == LevelTerrain.Ground), Is.True);
            Assert.That(data.Route, Is.Empty);
            Assert.That(data.Waits, Is.Empty);
            Assert.That(data.Waves.Count, Is.EqualTo(1));
            Assert.That(data.Waves[0].StartDelayTicks, Is.EqualTo(90));
            Assert.That(data.Waves[0].EnemyCount, Is.EqualTo(2));
            Assert.That(data.Waves[0].SpawnIntervalTicks, Is.EqualTo(45));
        }

        [Test]
        public void Factory_RejectsOutOfRangeSizes()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                LevelDefinitionAssetFactory.CreateNew("a", "太小", 3, 4, TempFolder));
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                LevelDefinitionAssetFactory.CreateNew("b", "太宽", 17, 4, TempFolder));
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                LevelDefinitionAssetFactory.CreateNew("c", "太矮", 8, 3, TempFolder));
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                LevelDefinitionAssetFactory.CreateNew("d", "太高", 8, 13, TempFolder));
        }

        [Test]
        public void Factory_CreatesUniquePathsForDuplicateIds()
        {
            LevelDefinitionAsset first = LevelDefinitionAssetFactory.CreateNew(
                "dup", "重复一", 4, 4, TempFolder);
            LevelDefinitionAsset second = LevelDefinitionAssetFactory.CreateNew(
                "dup", "重复二", 4, 4, TempFolder);
            _createdPaths.Add(AssetDatabase.GetAssetPath(first));
            _createdPaths.Add(AssetDatabase.GetAssetPath(second));

            Assert.That(AssetDatabase.GetAssetPath(second), Is.Not.EqualTo(AssetDatabase.GetAssetPath(first)));
        }

        [Test]
        public void AuthoredContent_SurvivesSaveAndReimportWithImmutableSize()
        {
            LevelDefinitionAsset asset = LevelDefinitionAssetFactory.CreateNew(
                "roundtrip", "往返测试", 8, 6, TempFolder);
            string path = AssetDatabase.GetAssetPath(asset);
            _createdPaths.Add(path);

            var so = new SerializedObject(asset);
            so.FindProperty("cells").GetArrayElementAtIndex(1 + 2 * 8)
                .FindPropertyRelative("terrain").intValue = (int)LevelTerrain.HighGround;
            SerializedProperty route = so.FindProperty("route");
            route.arraySize = 3;
            SetRouteNode(route.GetArrayElementAtIndex(0), 0, 2);
            SetRouteNode(route.GetArrayElementAtIndex(1), 1, 2);
            SetRouteNode(route.GetArrayElementAtIndex(2), 2, 2);
            SerializedProperty waits = so.FindProperty("waits");
            waits.arraySize = 1;
            waits.GetArrayElementAtIndex(0).FindPropertyRelative("segmentIndex").intValue = 1;
            waits.GetArrayElementAtIndex(0).FindPropertyRelative("waitTicks").intValue = 45;
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(asset);
            AssetDatabase.SaveAssets();
            AssetDatabase.ImportAsset(path);

            LevelDefinitionAsset reloaded = AssetDatabase.LoadAssetAtPath<LevelDefinitionAsset>(path);
            Assert.That(reloaded, Is.Not.Null);
            LevelDefinitionData data = reloaded.ToData();

            Assert.That(data.Id, Is.EqualTo("roundtrip"));
            Assert.That(data.DisplayName, Is.EqualTo("往返测试"));
            Assert.That(data.Width, Is.EqualTo(8));
            Assert.That(data.Height, Is.EqualTo(6));
            Assert.That(data.Cells.Count, Is.EqualTo(48));
            Assert.That(data.Cells.Single(c => c.X == 1 && c.Z == 2).Terrain, Is.EqualTo(LevelTerrain.HighGround));
            Assert.That(data.Route.Count, Is.EqualTo(3));
            Assert.That(data.Route[0], Is.EqualTo(new GridCoord(0, 2)));
            Assert.That(data.Route[2], Is.EqualTo(new GridCoord(2, 2)));
            Assert.That(data.Waits.Count, Is.EqualTo(1));
            Assert.That(data.Waits[0].SegmentIndex, Is.EqualTo(1));
            Assert.That(data.Waits[0].WaitTicks, Is.EqualTo(45));

            Assert.That(reloaded.Width, Is.EqualTo(8));
            Assert.That(reloaded.Height, Is.EqualTo(6));
        }

        [Test]
        public void InvalidDraft_SurvivesSaveAndReportsSameErrorsAfterReload()
        {
            LevelDefinitionAsset asset = LevelDefinitionAssetFactory.CreateNew(
                "broken", "坏草稿", 8, 6, TempFolder);
            string path = AssetDatabase.GetAssetPath(asset);
            _createdPaths.Add(path);

            var so = new SerializedObject(asset);
            SerializedProperty route = so.FindProperty("route");
            route.arraySize = 1;
            SetRouteNode(route.GetArrayElementAtIndex(0), 3, 3);
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(asset);
            AssetDatabase.SaveAssets();

            string[] before = LevelDefinitionValidator.Validate(asset.ToData(), Array.Empty<string>())
                .Errors.Select(e => e.Code.ToString()).OrderBy(c => c).ToArray();
            Assert.That(before, Is.Not.Empty);

            AssetDatabase.ImportAsset(path);
            LevelDefinitionAsset reloaded = AssetDatabase.LoadAssetAtPath<LevelDefinitionAsset>(path);
            string[] after = LevelDefinitionValidator.Validate(reloaded.ToData(), Array.Empty<string>())
                .Errors.Select(e => e.Code.ToString()).OrderBy(c => c).ToArray();

            Assert.That(after, Is.EqualTo(before));
        }

        [Test]
        public void CompiledMap_DoesNotAliasMutableSerializedLists()
        {
            LevelDefinitionAsset asset = LevelDefinitionAssetFactory.CreateNew(
                "alias", "别名测试", 4, 4, TempFolder);
            string path = AssetDatabase.GetAssetPath(asset);
            _createdPaths.Add(path);

            var so = new SerializedObject(asset);
            so.FindProperty("cells").GetArrayElementAtIndex(0 + 1 * 4)
                .FindPropertyRelative("terrain").intValue = (int)LevelTerrain.Entry;
            so.FindProperty("cells").GetArrayElementAtIndex(3 + 1 * 4)
                .FindPropertyRelative("terrain").intValue = (int)LevelTerrain.Goal;
            SerializedProperty route = so.FindProperty("route");
            route.arraySize = 4;
            for (int i = 0; i < 4; i++)
            {
                SetRouteNode(route.GetArrayElementAtIndex(i), i, 1);
            }

            SerializedProperty waits = so.FindProperty("waits");
            waits.arraySize = 1;
            waits.GetArrayElementAtIndex(0).FindPropertyRelative("segmentIndex").intValue = 1;
            waits.GetArrayElementAtIndex(0).FindPropertyRelative("waitTicks").intValue = 30;
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(asset);
            AssetDatabase.SaveAssets();

            LevelValidationResult result = LevelDefinitionValidator.Validate(asset.ToData(), Array.Empty<string>());
            Assert.That(result.HasErrors, Is.False, () => string.Join("; ", result.Errors.Select(e => e.Code + ": " + e.Message)));
            BattleMapDefinition map = LevelDefinitionCompiler.Compile(asset.ToData(), result);

            LevelTerrain before = map.GetTerrain(new GridCoord(0, 0));
            Assert.That(before, Is.EqualTo(LevelTerrain.Ground));

            var mutating = new SerializedObject(asset);
            mutating.FindProperty("cells").GetArrayElementAtIndex(0 + 0 * 4)
                .FindPropertyRelative("terrain").intValue = (int)LevelTerrain.Blocked;
            mutating.ApplyModifiedPropertiesWithoutUndo();

            Assert.That(asset.ToData().Cells.Single(c => c.X == 0 && c.Z == 0).Terrain,
                Is.EqualTo(LevelTerrain.Blocked));
            Assert.That(map.GetTerrain(new GridCoord(0, 0)), Is.EqualTo(before));
        }

        [Test]
        public void CanonicalDefault_ReproducesPhase2JContentAndCenteredBounds()
        {
            LevelDefinitionAsset asset = LevelDefinitionAssetFactory.EnsureCanonicalDefault();
            LevelDefinitionData data = asset.ToData();

            Assert.That(data.Id, Is.EqualTo("prototype"));
            Assert.That(data.DisplayName, Is.EqualTo("默认原型"));
            Assert.That(data.Width, Is.EqualTo(8));
            Assert.That(data.Height, Is.EqualTo(6));

            LevelValidationResult result = LevelDefinitionValidator.Validate(data, Array.Empty<string>());
            Assert.That(result.HasErrors, Is.False, () => string.Join("; ", result.Errors.Select(e => e.Code + ": " + e.Message)));

            BattleMapDefinition map = LevelDefinitionCompiler.Compile(data, result);
            Assert.That(map.Grid.Minimum, Is.EqualTo(new Bastion.Core.Math.Float2(-6f, -4.5f)));
            Assert.That(map.EntryCell, Is.EqualTo(new GridCoord(0, 2)));
            Assert.That(map.GoalCell, Is.EqualTo(new GridCoord(7, 3)));
            Assert.That(map.RouteCells.Count, Is.EqualTo(7));
            Assert.That(map.Waits.Count, Is.EqualTo(1));
            Assert.That(map.Waits[0].WaitTicks, Is.EqualTo(30));
            Assert.That(map.Path.NodeCount, Is.EqualTo(11));
        }

        [Test]
        public void SmallAndLargeFixtures_AreValidCompiledAndCentered()
        {
            LevelDefinitionAsset small = LevelDefinitionAssetFactory.EnsurePhase2KSmall();
            LevelDefinitionData smallData = small.ToData();
            LevelValidationResult smallResult = LevelDefinitionValidator.Validate(smallData, Array.Empty<string>());
            Assert.That(smallResult.HasErrors, Is.False, () => string.Join("; ", smallResult.Errors.Select(e => e.Code + ": " + e.Message)));
            BattleMapDefinition smallMap = LevelDefinitionCompiler.Compile(smallData, smallResult);
            Assert.That(smallMap.Width, Is.EqualTo(4));
            Assert.That(smallMap.Height, Is.EqualTo(4));
            Assert.That(smallMap.Grid.Minimum, Is.EqualTo(new Bastion.Core.Math.Float2(-3f, -3f)));
            Assert.That(smallMap.Waits.Count, Is.EqualTo(1));
            Assert.That(smallMap.Waits[0].WaitTicks, Is.EqualTo(30));
            Assert.That(smallMap.IsPathfinderLegal(new GridCoord(1, 1)), Is.True);

            LevelDefinitionAsset large = LevelDefinitionAssetFactory.EnsurePhase2KLarge();
            LevelDefinitionData largeData = large.ToData();
            LevelValidationResult largeResult = LevelDefinitionValidator.Validate(largeData, Array.Empty<string>());
            Assert.That(largeResult.HasErrors, Is.False, () => string.Join("; ", largeResult.Errors.Select(e => e.Code + ": " + e.Message)));
            BattleMapDefinition largeMap = LevelDefinitionCompiler.Compile(largeData, largeResult);
            Assert.That(largeMap.Width, Is.EqualTo(16));
            Assert.That(largeMap.Height, Is.EqualTo(12));
            Assert.That(largeMap.Grid.Minimum, Is.EqualTo(new Bastion.Core.Math.Float2(-12f, -9f)));
            Assert.That(largeMap.IsPathfinderLegal(new GridCoord(8, 6)), Is.True);
        }

        [Test]
        public void FreshSessionsFromSavedAsset_UseTheSameCompiledMap()
        {
            LevelDefinitionAsset asset = LevelDefinitionAssetFactory.EnsureCanonicalDefault();
            LevelDefinitionData data = asset.ToData();
            LevelValidationResult result = LevelDefinitionValidator.Validate(data, Array.Empty<string>());
            BattleMapDefinition map = LevelDefinitionCompiler.Compile(data, result);

            BattleSession first = BattleSession.CreateWithoutAutomaticWavesForTests(
                BattleRules.CreatePrototype(map));
            BattleSession second = BattleSession.CreateWithoutAutomaticWavesForTests(
                BattleRules.CreatePrototype(map));

            Assert.That(first.Rules.Map, Is.SameAs(map));
            Assert.That(second.Rules.Map, Is.SameAs(map));
            Assert.That(first.Rules.Map.Grid.GetCell(new Bastion.Core.Math.Float2(-0.75f, -0.75f)),
                Is.EqualTo(new GridCoord(3, 2)));
            Assert.That(second.Rules.Map.Grid.GetCell(new Bastion.Core.Math.Float2(-0.75f, -0.75f)),
                Is.EqualTo(new GridCoord(3, 2)));

            first.Tick();
            Assert.That(first.State.CurrentTick, Is.EqualTo(1));
            Assert.That(second.State.CurrentTick, Is.Zero);
        }

        private static void SetRouteNode(SerializedProperty element, int x, int z)
        {
            element.FindPropertyRelative("x").intValue = x;
            element.FindPropertyRelative("z").intValue = z;
        }
    }
}
