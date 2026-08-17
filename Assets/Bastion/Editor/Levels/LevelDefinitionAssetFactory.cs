using System;
using System.Collections.Generic;
using Bastion.Core.Grid;
using Bastion.Gameplay.Levels;
using Bastion.Runtime.Levels;
using UnityEditor;
using UnityEngine;

namespace Bastion.Editor.Levels
{
    public static class LevelDefinitionAssetFactory
    {
        public const string DefaultFolder = "Assets/Bastion/Levels";
        public const string CanonicalDefaultPath =
            DefaultFolder + "/Level_BattlePrototype.asset";
        public const string SmallFixturePath =
            "Assets/Bastion/Tests/Fixtures/Levels/Level_Phase2K_Small.asset";
        public const string LargeFixturePath =
            "Assets/Bastion/Tests/Fixtures/Levels/Level_Phase2K_Large.asset";

        public static LevelDefinitionAsset CreateNew(
            string id,
            string displayName,
            int width,
            int height,
            string folder = DefaultFolder)
        {
            if (string.IsNullOrWhiteSpace(id))
            {
                throw new ArgumentException("Level id must not be empty.", nameof(id));
            }

            if (string.IsNullOrWhiteSpace(displayName))
            {
                throw new ArgumentException("Display name must not be empty.", nameof(displayName));
            }

            if (width < BattleGridGeometry.MinimumWidth ||
                width > BattleGridGeometry.MaximumWidth)
            {
                throw new ArgumentOutOfRangeException(nameof(width));
            }

            if (height < BattleGridGeometry.MinimumHeight ||
                height > BattleGridGeometry.MaximumHeight)
            {
                throw new ArgumentOutOfRangeException(nameof(height));
            }

            EnsureFolder(folder);
            string path = AssetDatabase.GenerateUniqueAssetPath(
                folder + "/" + SanitizeFileName(id) + ".asset");
            var asset = ScriptableObject.CreateInstance<LevelDefinitionAsset>();
            asset.Initialize(id, displayName, width, height);
            AssetDatabase.CreateAsset(asset, path);
            AssetDatabase.SaveAssets();
            return asset;
        }

        public static LevelDefinitionAsset EnsureCanonicalDefault()
        {
            return EnsureAsset(CanonicalDefaultPath, CreateCanonicalDefaultData());
        }

        public static LevelDefinitionAsset EnsurePhase2KSmall()
        {
            return EnsureAsset(SmallFixturePath, CreateSmallFixtureData());
        }

        public static LevelDefinitionAsset EnsurePhase2KLarge()
        {
            return EnsureAsset(LargeFixturePath, CreateLargeFixtureData());
        }

        private static LevelDefinitionAsset EnsureAsset(string path, LevelDefinitionData data)
        {
            var existing = AssetDatabase.LoadAssetAtPath<LevelDefinitionAsset>(path);
            if (existing != null)
            {
                return existing;
            }

            EnsureFolder(System.IO.Path.GetDirectoryName(path).Replace("\\", "/"));
            var asset = ScriptableObject.CreateInstance<LevelDefinitionAsset>();
            asset.Initialize(data.Id, data.DisplayName, data.Width, data.Height);
            AssetDatabase.CreateAsset(asset, path);
            ApplyContent(asset, data);
            EditorUtility.SetDirty(asset);
            AssetDatabase.SaveAssets();
            return asset;
        }

        private static void ApplyContent(LevelDefinitionAsset asset, LevelDefinitionData data)
        {
            var so = new SerializedObject(asset);
            so.FindProperty("levelId").stringValue = data.Id;
            so.FindProperty("displayName").stringValue = data.DisplayName;
            so.FindProperty("width").intValue = data.Width;
            so.FindProperty("height").intValue = data.Height;

            SerializedProperty cells = so.FindProperty("cells");
            cells.arraySize = data.Cells.Count;
            for (int i = 0; i < data.Cells.Count; i++)
            {
                SerializedProperty element = cells.GetArrayElementAtIndex(i);
                element.FindPropertyRelative("x").intValue = data.Cells[i].X;
                element.FindPropertyRelative("z").intValue = data.Cells[i].Z;
                element.FindPropertyRelative("terrain").intValue = (int)data.Cells[i].Terrain;
            }

            SerializedProperty route = so.FindProperty("route");
            route.arraySize = data.Route.Count;
            for (int i = 0; i < data.Route.Count; i++)
            {
                SerializedProperty element = route.GetArrayElementAtIndex(i);
                element.FindPropertyRelative("x").intValue = data.Route[i].X;
                element.FindPropertyRelative("z").intValue = data.Route[i].Z;
            }

            SerializedProperty waits = so.FindProperty("waits");
            waits.arraySize = data.Waits.Count;
            for (int i = 0; i < data.Waits.Count; i++)
            {
                SerializedProperty element = waits.GetArrayElementAtIndex(i);
                element.FindPropertyRelative("segmentIndex").intValue = data.Waits[i].SegmentIndex;
                element.FindPropertyRelative("waitTicks").intValue = data.Waits[i].WaitTicks;
            }

            SerializedProperty waves = so.FindProperty("waves");
            waves.arraySize = data.Waves.Count;
            for (int i = 0; i < data.Waves.Count; i++)
            {
                SerializedProperty element = waves.GetArrayElementAtIndex(i);
                LevelWaveData wave = data.Waves[i];
                element.FindPropertyRelative("startDelayTicks").intValue = wave.StartDelayTicks;
                element.FindPropertyRelative("enemyCount").intValue =
                    wave.EnemyCountTotal >= 0 && wave.EnemyCountTotal <= int.MaxValue
                        ? (int)wave.EnemyCountTotal
                        : 0;
                element.FindPropertyRelative("spawnIntervalTicks").intValue =
                    wave.SpawnGroups.Count == 1 ? wave.SpawnGroups[0].SpawnIntervalTicks : 0;

                SerializedProperty groups = element.FindPropertyRelative("groups");
                groups.arraySize = wave.SpawnGroups.Count;
                for (int groupIndex = 0; groupIndex < wave.SpawnGroups.Count; groupIndex++)
                {
                    SerializedProperty group = groups.GetArrayElementAtIndex(groupIndex);
                    LevelSpawnGroupData spawnGroup = wave.SpawnGroups[groupIndex];
                    group.FindPropertyRelative("enemyKind").intValue = (int)spawnGroup.EnemyKind;
                    group.FindPropertyRelative("enemyCount").intValue = spawnGroup.EnemyCount;
                    group.FindPropertyRelative("spawnIntervalTicks").intValue = spawnGroup.SpawnIntervalTicks;
                    group.FindPropertyRelative("delayAfterPreviousGroupTicks").intValue =
                        spawnGroup.DelayAfterPreviousGroupTicks;
                }
            }

            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void EnsureFolder(string folder)
        {
            if (AssetDatabase.IsValidFolder(folder))
            {
                return;
            }

            string[] parts = folder.Split('/');
            string current = parts[0];
            for (int i = 1; i < parts.Length; i++)
            {
                string parent = current;
                current += "/" + parts[i];
                if (!AssetDatabase.IsValidFolder(current))
                {
                    AssetDatabase.CreateFolder(parent, parts[i]);
                }
            }
        }

        private static string SanitizeFileName(string id)
        {
            var invalid = new System.Collections.Generic.HashSet<char>(
                System.IO.Path.GetInvalidFileNameChars());
            var characters = new List<char>(id.Length);
            foreach (char c in id)
            {
                characters.Add(invalid.Contains(c) ? '_' : c);
            }

            return new string(characters.ToArray());
        }

        private static LevelDefinitionData CreateCanonicalDefaultData()
        {
            var cells = CreateGroundCells(8, 6);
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

        private static LevelDefinitionData CreateSmallFixtureData()
        {
            var cells = CreateGroundCells(4, 4);
            cells[0 + 1 * 4] = new LevelCellData(0, 1, LevelTerrain.Entry);
            cells[3 + 1 * 4] = new LevelCellData(3, 1, LevelTerrain.Goal);

            var route = new[]
            {
                new GridCoord(0, 1), new GridCoord(1, 1), new GridCoord(2, 1), new GridCoord(3, 1)
            };
            var waits = new[] { new LevelWaitData(1, 30) };
            return new LevelDefinitionData("phase2k-small", "2K 小地图 4x4", 4, 4, cells, route, waits,
                LevelWaveData.CreatePrototypeThreeWaves());
        }

        private static LevelDefinitionData CreateLargeFixtureData()
        {
            var cells = CreateGroundCells(16, 12);
            cells[0 + 5 * 16] = new LevelCellData(0, 5, LevelTerrain.Entry);
            cells[15 + 5 * 16] = new LevelCellData(15, 5, LevelTerrain.Goal);

            var route = new List<GridCoord>(16);
            for (int x = 0; x < 16; x++)
            {
                route.Add(new GridCoord(x, 5));
            }

            return new LevelDefinitionData("phase2k-large", "2K 大地图 16x12", 16, 12,
                cells, route, Array.Empty<LevelWaitData>(),
                LevelWaveData.CreatePrototypeThreeWaves());
        }

        private static LevelCellData[] CreateGroundCells(int width, int height)
        {
            var cells = new LevelCellData[width * height];
            int index = 0;
            for (int z = 0; z < height; z++)
            {
                for (int x = 0; x < width; x++)
                {
                    cells[index++] = new LevelCellData(x, z, LevelTerrain.Ground);
                }
            }

            return cells;
        }
    }
}
