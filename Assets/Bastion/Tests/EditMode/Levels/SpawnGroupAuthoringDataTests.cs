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
    public sealed class SpawnGroupAuthoringDataTests
    {
        [Test]
        public void EnemyKind_HasStableSerializedValues()
        {
            Assert.That((int)EnemyKind.Drifter, Is.EqualTo(0));
            Assert.That((int)EnemyKind.Rusher, Is.EqualTo(1));
        }

        [Test]
        public void SpawnGroupData_ExposesExactImmutableFields()
        {
            var group = new LevelSpawnGroupData(EnemyKind.Rusher, 4, 36, 60);

            Assert.That(group.EnemyKind, Is.EqualTo(EnemyKind.Rusher));
            Assert.That(group.EnemyCount, Is.EqualTo(4));
            Assert.That(group.SpawnIntervalTicks, Is.EqualTo(36));
            Assert.That(group.DelayAfterPreviousGroupTicks, Is.EqualTo(60));
        }

        [Test]
        public void WaveWithGroups_DefensivelyCopiesOrderedGroupList()
        {
            var groups = new List<LevelSpawnGroupData>
            {
                new LevelSpawnGroupData(EnemyKind.Drifter, 2, 45, 0),
                new LevelSpawnGroupData(EnemyKind.Rusher, 3, 30, 60)
            };
            var wave = new LevelWaveData(90, groups);

            groups[0] = new LevelSpawnGroupData(EnemyKind.Rusher, 99, 1, 7);
            groups.RemoveAt(1);

            Assert.That(wave.SpawnGroups.Count, Is.EqualTo(2));
            Assert.That(wave.SpawnGroups[0].EnemyKind, Is.EqualTo(EnemyKind.Drifter));
            Assert.That(wave.SpawnGroups[0].EnemyCount, Is.EqualTo(2));
            Assert.That(wave.SpawnGroups[0].SpawnIntervalTicks, Is.EqualTo(45));
            Assert.That(wave.SpawnGroups[1].EnemyKind, Is.EqualTo(EnemyKind.Rusher));
            Assert.That(wave.SpawnGroups[1].DelayAfterPreviousGroupTicks, Is.EqualTo(60));
        }

        [Test]
        public void WaveEnemyCount_IsWideCheckedSumOfGroups()
        {
            var wave = new LevelWaveData(30, new[]
            {
                new LevelSpawnGroupData(EnemyKind.Drifter, 2, 45, 0),
                new LevelSpawnGroupData(EnemyKind.Rusher, 3, 30, 60)
            });

            Assert.That(wave.EnemyCount, Is.EqualTo(5));
            Assert.That(wave.EnemyCountTotal, Is.EqualTo(5L));
        }

        [Test]
        public void CompatibilityConstructor_CreatesOneDrifterGroup()
        {
            var wave = new LevelWaveData(90, 2, 45);

            Assert.That(wave.StartDelayTicks, Is.EqualTo(90));
            Assert.That(wave.EnemyCount, Is.EqualTo(2));
            Assert.That(wave.SpawnIntervalTicks, Is.EqualTo(45));
            Assert.That(wave.SpawnGroups.Count, Is.EqualTo(1));
            Assert.That(wave.SpawnGroups[0].EnemyKind, Is.EqualTo(EnemyKind.Drifter));
            Assert.That(wave.SpawnGroups[0].EnemyCount, Is.EqualTo(2));
            Assert.That(wave.SpawnGroups[0].SpawnIntervalTicks, Is.EqualTo(45));
            Assert.That(wave.SpawnGroups[0].DelayAfterPreviousGroupTicks, Is.EqualTo(0));
        }

        [Test]
        public void WaveEnemyCountOverflow_IsPreservedAsWideTotalAndRejectedOnIntAccess()
        {
            var wave = new LevelWaveData(90, new[]
            {
                new LevelSpawnGroupData(EnemyKind.Drifter, int.MaxValue, 45, 0),
                new LevelSpawnGroupData(EnemyKind.Drifter, 1, 45, 30)
            });

            Assert.That(wave.EnemyCountTotal, Is.EqualTo(2147483648L));
            Assert.Throws<OverflowException>(() =>
            {
                int _ = wave.EnemyCount;
            });
        }

        [Test]
        public void BlankDraft_StartsWithOneApprovedDefaultDrifterGroup()
        {
            LevelDefinitionData data = LevelDefinitionData.CreateBlankDraft("group-draft", "批次草稿", 8, 6);

            Assert.That(data.Waves.Count, Is.EqualTo(1));
            Assert.That(data.Waves[0].StartDelayTicks, Is.EqualTo(90));
            Assert.That(data.Waves[0].SpawnGroups.Count, Is.EqualTo(1));
            Assert.That(data.Waves[0].SpawnGroups[0].EnemyKind, Is.EqualTo(EnemyKind.Drifter));
            Assert.That(data.Waves[0].SpawnGroups[0].EnemyCount, Is.EqualTo(2));
            Assert.That(data.Waves[0].SpawnGroups[0].SpawnIntervalTicks, Is.EqualTo(45));
            Assert.That(data.Waves[0].SpawnGroups[0].DelayAfterPreviousGroupTicks, Is.EqualTo(0));
        }

        [Test]
        public void CreateFromDataAndToData_RoundTripOrderedGroups()
        {
            LevelDefinitionData blank = LevelDefinitionData.CreateBlankDraft("group-asset", "批次资产", 8, 6);
            var data = new LevelDefinitionData(blank.Id, blank.DisplayName, blank.Width, blank.Height,
                blank.Cells, blank.Route, blank.Waits,
                new[]
                {
                    new LevelWaveData(30, new[]
                    {
                        new LevelSpawnGroupData(EnemyKind.Drifter, 1, 15, 0),
                        new LevelSpawnGroupData(EnemyKind.Rusher, 2, 10, 60)
                    }),
                    new LevelWaveData(0, new[]
                    {
                        new LevelSpawnGroupData(EnemyKind.Rusher, 3, 27, 0)
                    })
                });

            LevelDefinitionAsset asset = LevelDefinitionAsset.CreateFromData(data);

            Assert.That(asset.ToData().Waves.Count, Is.EqualTo(2));
            Assert.That(asset.ToData().Waves[0].StartDelayTicks, Is.EqualTo(30));
            Assert.That(asset.ToData().Waves[0].SpawnGroups.Count, Is.EqualTo(2));
            Assert.That(asset.ToData().Waves[0].SpawnGroups[0].EnemyKind, Is.EqualTo(EnemyKind.Drifter));
            Assert.That(asset.ToData().Waves[0].SpawnGroups[1].EnemyKind, Is.EqualTo(EnemyKind.Rusher));
            Assert.That(asset.ToData().Waves[0].SpawnGroups[1].DelayAfterPreviousGroupTicks, Is.EqualTo(60));
            Assert.That(asset.ToData().Waves[1].SpawnGroups.Single().EnemyCount, Is.EqualTo(3));
            Assert.That(asset.ToData().Waves[1].SpawnGroups.Single().SpawnIntervalTicks, Is.EqualTo(27));
        }

        [Test]
        public void LegacyWaveRecord_ReadsAsOneDrifterGroupWithoutMutatingAsset()
        {
            var asset = ScriptableObject.CreateInstance<LevelDefinitionAsset>();
            asset.Initialize("legacy-in-memory", "旧字段内存资产", 8, 6);
            var so = new SerializedObject(asset);
            SerializedProperty wave = so.FindProperty("waves").GetArrayElementAtIndex(0);
            wave.FindPropertyRelative("startDelayTicks").intValue = 30;
            wave.FindPropertyRelative("enemyCount").intValue = 4;
            wave.FindPropertyRelative("spawnIntervalTicks").intValue = 12;
            wave.FindPropertyRelative("groups").arraySize = 0;
            so.ApplyModifiedPropertiesWithoutUndo();

            LevelWaveData migrated = asset.ToData().Waves.Single();

            Assert.That(migrated.StartDelayTicks, Is.EqualTo(30));
            Assert.That(migrated.SpawnGroups.Count, Is.EqualTo(1));
            Assert.That(migrated.SpawnGroups[0].EnemyKind, Is.EqualTo(EnemyKind.Drifter));
            Assert.That(migrated.SpawnGroups[0].EnemyCount, Is.EqualTo(4));
            Assert.That(migrated.SpawnGroups[0].SpawnIntervalTicks, Is.EqualTo(12));
            Assert.That(migrated.SpawnGroups[0].DelayAfterPreviousGroupTicks, Is.EqualTo(0));

            SerializedProperty groupsAfter = new SerializedObject(asset)
                .FindProperty("waves").GetArrayElementAtIndex(0).FindPropertyRelative("groups");
            Assert.That(groupsAfter.arraySize, Is.EqualTo(0));
        }

        [Test]
        public void NonEmptyGroups_AreAuthoritativeOverLegacyWaveFields()
        {
            var asset = ScriptableObject.CreateInstance<LevelDefinitionAsset>();
            asset.Initialize("authoritative", "新结构优先", 8, 6);
            var so = new SerializedObject(asset);
            SerializedProperty wave = so.FindProperty("waves").GetArrayElementAtIndex(0);
            wave.FindPropertyRelative("enemyCount").intValue = 99;
            wave.FindPropertyRelative("spawnIntervalTicks").intValue = 7;
            SerializedProperty groups = wave.FindPropertyRelative("groups");
            groups.arraySize = 2;
            SetGroup(groups.GetArrayElementAtIndex(0), EnemyKind.Drifter, 2, 45, 0);
            SetGroup(groups.GetArrayElementAtIndex(1), EnemyKind.Rusher, 3, 30, 60);
            so.ApplyModifiedPropertiesWithoutUndo();

            LevelWaveData data = asset.ToData().Waves.Single();

            Assert.That(data.EnemyCount, Is.EqualTo(5));
            Assert.That(data.SpawnGroups.Count, Is.EqualTo(2));
            Assert.That(data.SpawnGroups[1].EnemyKind, Is.EqualTo(EnemyKind.Rusher));
            Assert.That(data.SpawnGroups[1].DelayAfterPreviousGroupTicks, Is.EqualTo(60));
        }

        [Test]
        public void TrackedLegacyFixture_StillReadsAsDrifterGroupsAndIsNotMutated()
        {
            const string path = "Assets/Bastion/Tests/Fixtures/Levels/Level_Phase2L_TwoWave.asset";
            LevelDefinitionAsset asset = AssetDatabase.LoadAssetAtPath<LevelDefinitionAsset>(path);
            Assume.That(asset, Is.Not.Null);

            IReadOnlyList<LevelWaveData> waves = asset.ToData().Waves;

            Assert.That(waves.Count, Is.EqualTo(2));
            Assert.That(waves.All(w => w.SpawnGroups.Count == 1), Is.True);
            Assert.That(waves.All(w => w.SpawnGroups[0].EnemyKind == EnemyKind.Drifter), Is.True);
            Assert.That(waves.All(w => w.SpawnGroups[0].DelayAfterPreviousGroupTicks == 0), Is.True);

            SerializedProperty serializedWaves = new SerializedObject(asset).FindProperty("waves");
            for (int i = 0; i < serializedWaves.arraySize; i++)
            {
                Assert.That(
                    serializedWaves.GetArrayElementAtIndex(i).FindPropertyRelative("groups").arraySize,
                    Is.EqualTo(0));
            }
        }

        [Test]
        public void UnknownEnemyKind_IsErrorLocatingWaveGroupAndField()
        {
            LevelDefinitionData data = WithValidMapAndWaves(new[]
            {
                new LevelWaveData(90, new[]
                {
                    new LevelSpawnGroupData((EnemyKind)99, 2, 45, 0)
                })
            });

            LevelIssue issue = Validate(data).Errors.First(e => e.Code == LevelIssueCode.SpawnGroupEnemyKindUnknown);

            Assert.That(issue.WaveIndex, Is.EqualTo(0));
            Assert.That(issue.SpawnGroupIndex, Is.EqualTo(0));
            Assert.That(issue.SpawnGroupField, Is.EqualTo(LevelSpawnGroupField.EnemyKind));
            Assert.That(issue.Message, Does.Contain("漂游者"));
            Assert.That(issue.Message, Does.Contain("突进者"));
        }

        [Test]
        public void WaveWithoutGroups_IsError()
        {
            LevelDefinitionData data = WithValidMapAndWaves(new[]
            {
                new LevelWaveData(90, Array.Empty<LevelSpawnGroupData>())
            });

            LevelIssue issue = Validate(data).Errors.First(e => e.Code == LevelIssueCode.WaveSpawnGroupsEmpty);

            Assert.That(issue.WaveIndex, Is.EqualTo(0));
        }

        [Test]
        public void NonPositiveCountAndInterval_AreErrorsLocatingWaveGroupAndField()
        {
            LevelDefinitionData zeroCount = WithValidMapAndWaves(new[]
            {
                new LevelWaveData(90, new[]
                {
                    new LevelSpawnGroupData(EnemyKind.Drifter, 0, 45, 0)
                })
            });
            LevelIssue countIssue = Validate(zeroCount).Errors.First(e => e.Code == LevelIssueCode.SpawnGroupEnemyCountNotPositive);
            Assert.That(countIssue.WaveIndex, Is.EqualTo(0));
            Assert.That(countIssue.SpawnGroupIndex, Is.EqualTo(0));
            Assert.That(countIssue.SpawnGroupField, Is.EqualTo(LevelSpawnGroupField.EnemyCount));

            LevelDefinitionData zeroInterval = WithValidMapAndWaves(new[]
            {
                new LevelWaveData(90, new[]
                {
                    new LevelSpawnGroupData(EnemyKind.Drifter, 2, 0, 0)
                })
            });
            LevelIssue intervalIssue = Validate(zeroInterval).Errors.First(e => e.Code == LevelIssueCode.SpawnGroupSpawnIntervalNotPositive);
            Assert.That(intervalIssue.WaveIndex, Is.EqualTo(0));
            Assert.That(intervalIssue.SpawnGroupIndex, Is.EqualTo(0));
            Assert.That(intervalIssue.SpawnGroupField, Is.EqualTo(LevelSpawnGroupField.SpawnInterval));
        }

        [Test]
        public void InvalidGroupDelays_AreErrorsLocatingWaveGroupAndField()
        {
            LevelDefinitionData negativeDelay = WithValidMapAndWaves(new[]
            {
                new LevelWaveData(90, new[]
                {
                    new LevelSpawnGroupData(EnemyKind.Drifter, 1, 30, 0),
                    new LevelSpawnGroupData(EnemyKind.Rusher, 1, 30, -1)
                })
            });
            LevelIssue delayIssue = Validate(negativeDelay).Errors.First(e => e.Code == LevelIssueCode.SpawnGroupDelayNegative);
            Assert.That(delayIssue.WaveIndex, Is.EqualTo(0));
            Assert.That(delayIssue.SpawnGroupIndex, Is.EqualTo(1));
            Assert.That(delayIssue.SpawnGroupField, Is.EqualTo(LevelSpawnGroupField.DelayAfterPreviousGroup));

            LevelDefinitionData firstDelay = WithValidMapAndWaves(new[]
            {
                new LevelWaveData(90, new[]
                {
                    new LevelSpawnGroupData(EnemyKind.Drifter, 1, 30, 5)
                })
            });
            LevelIssue firstIssue = Validate(firstDelay).Errors.First(e => e.Code == LevelIssueCode.FirstSpawnGroupDelayNotZero);
            Assert.That(firstIssue.WaveIndex, Is.EqualTo(0));
            Assert.That(firstIssue.SpawnGroupIndex, Is.EqualTo(0));
            Assert.That(firstIssue.SpawnGroupField, Is.EqualTo(LevelSpawnGroupField.DelayAfterPreviousGroup));
        }

        [Test]
        public void PerWaveOverflow_IsErrorLocatingWave()
        {
            LevelDefinitionData data = WithValidMapAndWaves(new[]
            {
                new LevelWaveData(90, new[]
                {
                    new LevelSpawnGroupData(EnemyKind.Drifter, int.MaxValue, 45, 0),
                    new LevelSpawnGroupData(EnemyKind.Drifter, 1, 45, 30)
                })
            });

            LevelIssue issue = Validate(data).Errors.First(e => e.Code == LevelIssueCode.WaveEnemyCountOverflow);

            Assert.That(issue.WaveIndex, Is.EqualTo(0));
        }

        [Test]
        public void GlobalEnemyCountOverflow_IsError()
        {
            LevelDefinitionData data = WithValidMapAndWaves(new[]
            {
                new LevelWaveData(90, new[]
                {
                    new LevelSpawnGroupData(EnemyKind.Drifter, int.MaxValue, 45, 0)
                }),
                new LevelWaveData(90, new[]
                {
                    new LevelSpawnGroupData(EnemyKind.Drifter, 2, 45, 0)
                })
            });

            Assert.That(Validate(data).Errors.Any(e => e.Code == LevelIssueCode.WaveTotalEnemyCountOverflow), Is.True);
        }

        private static void SetGroup(
            SerializedProperty group, EnemyKind kind, int count, int intervalTicks, int delayTicks)
        {
            group.FindPropertyRelative("enemyKind").intValue = (int)kind;
            group.FindPropertyRelative("enemyCount").intValue = count;
            group.FindPropertyRelative("spawnIntervalTicks").intValue = intervalTicks;
            group.FindPropertyRelative("delayAfterPreviousGroupTicks").intValue = delayTicks;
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

            return new LevelDefinitionData("spawn-group-validation", "批次校验", 8, 6,
                cells, route, Array.Empty<LevelWaitData>(), waves);
        }
    }
}
