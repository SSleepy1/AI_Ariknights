using System;
using System.Collections.Generic;
using System.Linq;
using Bastion.Core.Grid;
using Bastion.Gameplay.Enemies;
using Bastion.Gameplay.Levels;
using Bastion.Runtime.Levels;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Bastion.Tests.EditMode.Levels
{
    public sealed class WaveAuthoringDataTests
    {
        private const string TempFolder = "Assets/Bastion/Tests/Fixtures/Levels/TempWaveRoundTrip";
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
        public void LevelWaveData_ExposesExactTickFields()
        {
            var wave = new LevelWaveData(90, 2, 45);

            Assert.That(wave.StartDelayTicks, Is.EqualTo(90));
            Assert.That(wave.EnemyCount, Is.EqualTo(2));
            Assert.That(wave.SpawnIntervalTicks, Is.EqualTo(45));
        }

        [Test]
        public void PrototypeThreeWaves_HaveApprovedTickValues()
        {
            IReadOnlyList<LevelWaveData> waves = LevelWaveData.CreatePrototypeThreeWaves();

            Assert.That(waves.Count, Is.EqualTo(3));
            Assert.That(waves[0].StartDelayTicks, Is.EqualTo(90));
            Assert.That(waves[0].EnemyCount, Is.EqualTo(2));
            Assert.That(waves[0].SpawnIntervalTicks, Is.EqualTo(45));
            Assert.That(waves[1].StartDelayTicks, Is.EqualTo(90));
            Assert.That(waves[1].EnemyCount, Is.EqualTo(2));
            Assert.That(waves[1].SpawnIntervalTicks, Is.EqualTo(36));
            Assert.That(waves[2].StartDelayTicks, Is.EqualTo(90));
            Assert.That(waves[2].EnemyCount, Is.EqualTo(3));
            Assert.That(waves[2].SpawnIntervalTicks, Is.EqualTo(27));
        }

        [Test]
        public void SecondsToTicks_UsesFixedThirtyHertzRounding()
        {
            Assert.That(LevelWaveData.SecondsToTicks(3.0), Is.EqualTo(90));
            Assert.That(LevelWaveData.SecondsToTicks(1.5), Is.EqualTo(45));
            Assert.That(LevelWaveData.SecondsToTicks(1.2), Is.EqualTo(36));
            Assert.That(LevelWaveData.SecondsToTicks(0.9), Is.EqualTo(27));
            Assert.That(LevelWaveData.SecondsToTicks(0.0), Is.EqualTo(0));
            Assert.That(LevelWaveData.SecondsToTicks(0.1), Is.EqualTo(3));
            Assert.That(LevelWaveData.TicksToSeconds(90), Is.EqualTo(3.0).Within(0.000001));
            Assert.That(LevelWaveData.TicksToSeconds(45), Is.EqualTo(1.5).Within(0.000001));
        }

        [Test]
        public void BlankDraft_StartsWithOneApprovedDefaultWave()
        {
            LevelDefinitionData data = LevelDefinitionData.CreateBlankDraft("wave-draft", "波次草稿", 8, 6);

            Assert.That(data.Waves.Count, Is.EqualTo(1));
            Assert.That(data.Waves[0].StartDelayTicks, Is.EqualTo(90));
            Assert.That(data.Waves[0].EnemyCount, Is.EqualTo(2));
            Assert.That(data.Waves[0].SpawnIntervalTicks, Is.EqualTo(45));
        }

        [Test]
        public void EmptyLegacyWaveList_IsPreservedForMigrationValidation()
        {
            LevelDefinitionData blank = LevelDefinitionData.CreateBlankDraft("legacy", "旧关卡", 8, 6);
            var data = new LevelDefinitionData(blank.Id, blank.DisplayName, blank.Width, blank.Height,
                blank.Cells, blank.Route, blank.Waits, Array.Empty<LevelWaveData>());

            Assert.That(data.Waves, Is.Empty);
        }

        [Test]
        public void LevelDefinitionData_DefensivelyCopiesWaveOrder()
        {
            var waves = new List<LevelWaveData>
            {
                new LevelWaveData(90, 2, 45),
                new LevelWaveData(60, 3, 30),
                new LevelWaveData(0, 1, 15)
            };
            LevelDefinitionData blank = LevelDefinitionData.CreateBlankDraft("copy", "复制波次", 8, 6);
            var data = new LevelDefinitionData(blank.Id, blank.DisplayName, blank.Width, blank.Height,
                blank.Cells, blank.Route, blank.Waits, waves);

            waves[0] = new LevelWaveData(1, 99, 7);
            waves.RemoveAt(2);

            Assert.That(data.Waves.Count, Is.EqualTo(3));
            Assert.That(data.Waves[0].StartDelayTicks, Is.EqualTo(90));
            Assert.That(data.Waves[0].EnemyCount, Is.EqualTo(2));
            Assert.That(data.Waves[0].SpawnIntervalTicks, Is.EqualTo(45));
            Assert.That(data.Waves[2].StartDelayTicks, Is.EqualTo(0));
            Assert.That(data.Waves[2].EnemyCount, Is.EqualTo(1));
            Assert.That(data.Waves[2].SpawnIntervalTicks, Is.EqualTo(15));
        }

        [Test]
        public void CreateFromDataAndToData_RoundTripOrderedWaves()
        {
            LevelDefinitionData blank = LevelDefinitionData.CreateBlankDraft("wave-asset", "波次资产", 8, 6);
            var data = new LevelDefinitionData(blank.Id, blank.DisplayName, blank.Width, blank.Height,
                blank.Cells, blank.Route, blank.Waits,
                new[]
                {
                    new LevelWaveData(30, 1, 15),
                    new LevelWaveData(0, 2, 10),
                    new LevelWaveData(90, 3, 27)
                });

            LevelDefinitionAsset asset = LevelDefinitionAsset.CreateFromData(data);

            Assert.That(asset.ToData().Waves.Count, Is.EqualTo(3));
            Assert.That(asset.ToData().Waves[0].StartDelayTicks, Is.EqualTo(30));
            Assert.That(asset.ToData().Waves[0].EnemyCount, Is.EqualTo(1));
            Assert.That(asset.ToData().Waves[0].SpawnIntervalTicks, Is.EqualTo(15));
            Assert.That(asset.ToData().Waves[1].StartDelayTicks, Is.EqualTo(0));
            Assert.That(asset.ToData().Waves[2].StartDelayTicks, Is.EqualTo(90));
            Assert.That(asset.ToData().Waves[2].SpawnIntervalTicks, Is.EqualTo(27));
        }

        [Test]
        public void SavedAsset_ReimportsExactOrderedWaveGroups()
        {
            LevelDefinitionAsset asset = LevelDefinitionAssetFactoryCreateForTest(
                "wave-roundtrip", "波次往返", 8, 6);
            string path = AssetDatabase.GetAssetPath(asset);
            _createdPaths.Add(path);

            var so = new SerializedObject(asset);
            SerializedProperty waves = so.FindProperty("waves");
            waves.arraySize = 3;
            SetWave(waves.GetArrayElementAtIndex(0), 45, 1, 12);
            SetWave(waves.GetArrayElementAtIndex(1), 0, 2, 9);
            SetWave(waves.GetArrayElementAtIndex(2), 90, 3, 27);
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(asset);
            AssetDatabase.SaveAssets();
            AssetDatabase.ImportAsset(path);

            LevelDefinitionAsset reloaded = AssetDatabase.LoadAssetAtPath<LevelDefinitionAsset>(path);
            IReadOnlyList<LevelWaveData> data = reloaded.ToData().Waves;

            Assert.That(data.Count, Is.EqualTo(3));
            Assert.That(data[0].StartDelayTicks, Is.EqualTo(45));
            Assert.That(data[0].EnemyCount, Is.EqualTo(1));
            Assert.That(data[0].SpawnIntervalTicks, Is.EqualTo(12));
            Assert.That(data[0].SpawnGroups.Count, Is.EqualTo(1));
            Assert.That(data[0].SpawnGroups[0].EnemyKind, Is.EqualTo(EnemyKind.Drifter));
            Assert.That(data[0].SpawnGroups[0].DelayAfterPreviousGroupTicks, Is.EqualTo(0));
            Assert.That(data[1].StartDelayTicks, Is.EqualTo(0));
            Assert.That(data[2].StartDelayTicks, Is.EqualTo(90));
            Assert.That(data[2].SpawnIntervalTicks, Is.EqualTo(27));
        }

        [Test]
        public void EmptyWaveList_IsErrorWithStableCode()
        {
            LevelDefinitionData data = WithValidMapAndWaves(Array.Empty<LevelWaveData>());

            LevelValidationResult result = Validate(data);

            Assert.That(result.Errors.Any(e => e.Code == LevelIssueCode.EmptyWaves), Is.True);
        }

        [Test]
        public void NegativeDelay_IsErrorLocatingWaveAndField()
        {
            LevelDefinitionData data = WithValidMapAndWaves(new[]
            {
                new LevelWaveData(90, 2, 45),
                new LevelWaveData(-1, 2, 45)
            });

            LevelIssue issue = Validate(data).Errors.First(e => e.Code == LevelIssueCode.WaveStartDelayNegative);

            Assert.That(issue.WaveIndex, Is.EqualTo(1));
            Assert.That(issue.WaveField, Is.EqualTo(LevelWaveField.StartDelay));
            Assert.That(issue.Message, Does.Contain("等待"));
        }

        [Test]
        public void NonPositiveCountAndInterval_AreErrorsLocatingWaveGroupAndField()
        {
            LevelDefinitionData zeroCount = WithValidMapAndWaves(new[] { new LevelWaveData(90, 0, 45) });
            LevelIssue countIssue = Validate(zeroCount).Errors.First(e => e.Code == LevelIssueCode.SpawnGroupEnemyCountNotPositive);
            Assert.That(countIssue.WaveIndex, Is.EqualTo(0));
            Assert.That(countIssue.SpawnGroupIndex, Is.EqualTo(0));
            Assert.That(countIssue.SpawnGroupField, Is.EqualTo(LevelSpawnGroupField.EnemyCount));

            LevelDefinitionData zeroInterval = WithValidMapAndWaves(new[] { new LevelWaveData(90, 2, 0) });
            LevelIssue intervalIssue = Validate(zeroInterval).Errors.First(e => e.Code == LevelIssueCode.SpawnGroupSpawnIntervalNotPositive);
            Assert.That(intervalIssue.WaveIndex, Is.EqualTo(0));
            Assert.That(intervalIssue.SpawnGroupIndex, Is.EqualTo(0));
            Assert.That(intervalIssue.SpawnGroupField, Is.EqualTo(LevelSpawnGroupField.SpawnInterval));
        }

        [Test]
        public void TotalEnemyCountOverflow_IsError()
        {
            LevelDefinitionData data = WithValidMapAndWaves(new[]
            {
                new LevelWaveData(90, int.MaxValue, 45),
                new LevelWaveData(90, 2, 45)
            });

            Assert.That(Validate(data).Errors.Any(e => e.Code == LevelIssueCode.WaveTotalEnemyCountOverflow), Is.True);
        }

        [Test]
        public void FirstWaveZeroDelay_IsWarningNotError()
        {
            LevelDefinitionData data = WithValidMapAndWaves(new[] { new LevelWaveData(0, 2, 45) });

            LevelValidationResult result = Validate(data);

            Assert.That(result.HasErrors, Is.False);
            Assert.That(result.Warnings.Any(w => w.Code == LevelIssueCode.FirstWaveNoRoutePreview), Is.True);
        }

        [Test]
        public void OutOfPortfolioWaveScale_IsWarningNotError()
        {
            LevelDefinitionData data = WithValidMapAndWaves(new[]
            {
                new LevelWaveData(900, 50, 45)
            });

            LevelValidationResult result = Validate(data);

            Assert.That(result.HasErrors, Is.False);
            Assert.That(result.Warnings.Any(w => w.Code == LevelIssueCode.WaveScaleOutsidePortfolioRange), Is.True);
        }

        [Test]
        public void WaveErrors_AreSeparatedFromMapErrorsInResult()
        {
            LevelDefinitionData data = LevelDefinitionData.CreateBlankDraft("both", "两类错误", 8, 6);
            var withEmptyWaves = new LevelDefinitionData(data.Id, data.DisplayName, data.Width, data.Height,
                data.Cells, data.Route, data.Waits, Array.Empty<LevelWaveData>());

            LevelValidationResult result = Validate(withEmptyWaves);

            Assert.That(result.HasWaveErrors, Is.True);
            Assert.That(result.HasMapErrors, Is.True);
            Assert.That(result.WaveErrors.Any(e => e.Code == LevelIssueCode.EmptyWaves), Is.True);
            Assert.That(result.MapErrors.Any(e => e.Code == LevelIssueCode.MissingEntry), Is.True);
        }

        private static LevelDefinitionAsset LevelDefinitionAssetFactoryCreateForTest(
            string id, string displayName, int width, int height)
        {
            return Bastion.Editor.Levels.LevelDefinitionAssetFactory.CreateNew(
                id, displayName, width, height, TempFolder);
        }

        private static void SetWave(SerializedProperty wave, int startDelayTicks, int enemyCount, int spawnIntervalTicks)
        {
            wave.FindPropertyRelative("startDelayTicks").intValue = startDelayTicks;
            wave.FindPropertyRelative("enemyCount").intValue = enemyCount;
            wave.FindPropertyRelative("spawnIntervalTicks").intValue = spawnIntervalTicks;

            SerializedProperty groups = wave.FindPropertyRelative("groups");
            groups.arraySize = 1;
            SerializedProperty group = groups.GetArrayElementAtIndex(0);
            group.FindPropertyRelative("enemyKind").intValue = (int)EnemyKind.Drifter;
            group.FindPropertyRelative("enemyCount").intValue = enemyCount;
            group.FindPropertyRelative("spawnIntervalTicks").intValue = spawnIntervalTicks;
            group.FindPropertyRelative("delayAfterPreviousGroupTicks").intValue = 0;
        }

        private static LevelValidationResult Validate(LevelDefinitionData data)
        {
            return LevelDefinitionValidator.Validate(data, Array.Empty<string>());
        }

        private static LevelDefinitionData WithValidMapAndWaves(IReadOnlyList<LevelWaveData> waves)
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

            var route = new[]
            {
                new GridCoord(0, 2), new GridCoord(1, 2), new GridCoord(2, 2), new GridCoord(3, 2),
                new GridCoord(3, 3), new GridCoord(4, 3), new GridCoord(5, 3), new GridCoord(6, 3),
                new GridCoord(7, 3)
            };

            return new LevelDefinitionData("wave-valid", "波次验证", 8, 6, cells, route,
                Array.Empty<LevelWaitData>(), waves);
        }
    }
}
