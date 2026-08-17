using System;
using System.Collections.Generic;
using Bastion.Core.Grid;
using Bastion.Gameplay.Enemies;
using Bastion.Gameplay.Levels;
using UnityEngine;

namespace Bastion.Runtime.Levels
{
    [Serializable]
    public sealed class LevelCellRecord
    {
        public int x;
        public int z;
        public int terrain;
    }

    [Serializable]
    public sealed class LevelRouteNodeRecord
    {
        public int x;
        public int z;
    }

    [Serializable]
    public sealed class LevelWaitRecord
    {
        public int segmentIndex;
        public int waitTicks;
    }

    [Serializable]
    public sealed class LevelSpawnGroupRecord
    {
        public int enemyKind;
        public int enemyCount;
        public int spawnIntervalTicks;
        public int delayAfterPreviousGroupTicks;
    }

    [Serializable]
    public sealed class LevelWaveRecord
    {
        public int startDelayTicks;
        public int enemyCount;
        public int spawnIntervalTicks;
        public List<LevelSpawnGroupRecord> groups = new List<LevelSpawnGroupRecord>();
    }

    public sealed class LevelDefinitionAsset : ScriptableObject
    {
        [SerializeField] private string levelId = "";
        [SerializeField] private string displayName = "";
        [SerializeField] private int width = 8;
        [SerializeField] private int height = 6;
        [SerializeField] private List<LevelCellRecord> cells = new List<LevelCellRecord>();
        [SerializeField] private List<LevelRouteNodeRecord> route = new List<LevelRouteNodeRecord>();
        [SerializeField] private List<LevelWaitRecord> waits = new List<LevelWaitRecord>();
        [SerializeField] private List<LevelWaveRecord> waves = new List<LevelWaveRecord>();

        public string LevelId => levelId;
        public string DisplayName => displayName;
        public int Width => width;
        public int Height => height;

        public void Initialize(string id, string newDisplayName, int newWidth, int newHeight)
        {
            if (id == null) throw new ArgumentNullException(nameof(id));
            if (newDisplayName == null) throw new ArgumentNullException(nameof(newDisplayName));
            if (newWidth < BattleGridGeometry.MinimumWidth ||
                newWidth > BattleGridGeometry.MaximumWidth)
            {
                throw new ArgumentOutOfRangeException(nameof(newWidth));
            }

            if (newHeight < BattleGridGeometry.MinimumHeight ||
                newHeight > BattleGridGeometry.MaximumHeight)
            {
                throw new ArgumentOutOfRangeException(nameof(newHeight));
            }

            levelId = id;
            displayName = newDisplayName;
            width = newWidth;
            height = newHeight;

            cells.Clear();
            route.Clear();
            waits.Clear();
            waves.Clear();
            LevelWaveData defaultWave = LevelWaveData.CreateDefaultFirstWave();
            waves.Add(CreateWaveRecord(defaultWave));
            for (int z = 0; z < newHeight; z++)
            {
                for (int x = 0; x < newWidth; x++)
                {
                    cells.Add(new LevelCellRecord
                    {
                        x = x,
                        z = z,
                        terrain = (int)LevelTerrain.Ground
                    });
                }
            }
        }

        public static LevelDefinitionAsset CreateFromData(LevelDefinitionData data)
        {
            if (data == null) throw new ArgumentNullException(nameof(data));

            var asset = CreateInstance<LevelDefinitionAsset>();
            asset.levelId = data.Id;
            asset.displayName = data.DisplayName;
            asset.width = data.Width;
            asset.height = data.Height;
            asset.cells = new List<LevelCellRecord>(data.Cells.Count);
            foreach (LevelCellData cell in data.Cells)
            {
                asset.cells.Add(new LevelCellRecord
                {
                    x = cell.X,
                    z = cell.Z,
                    terrain = (int)cell.Terrain
                });
            }

            asset.route = new List<LevelRouteNodeRecord>(data.Route.Count);
            foreach (GridCoord node in data.Route)
            {
                asset.route.Add(new LevelRouteNodeRecord { x = node.X, z = node.Z });
            }

            asset.waits = new List<LevelWaitRecord>(data.Waits.Count);
            foreach (LevelWaitData wait in data.Waits)
            {
                asset.waits.Add(new LevelWaitRecord
                {
                    segmentIndex = wait.SegmentIndex,
                    waitTicks = wait.WaitTicks
                });
            }

            asset.waves = new List<LevelWaveRecord>(data.Waves.Count);
            foreach (LevelWaveData wave in data.Waves)
            {
                asset.waves.Add(CreateWaveRecord(wave));
            }

            return asset;
        }

        private static LevelWaveRecord CreateWaveRecord(LevelWaveData wave)
        {
            var record = new LevelWaveRecord
            {
                startDelayTicks = wave.StartDelayTicks,
                enemyCount = wave.EnemyCountTotal >= 0 && wave.EnemyCountTotal <= int.MaxValue
                    ? (int)wave.EnemyCountTotal
                    : 0,
                spawnIntervalTicks = wave.SpawnGroups.Count == 1
                    ? wave.SpawnGroups[0].SpawnIntervalTicks
                    : 0
            };

            record.groups = new List<LevelSpawnGroupRecord>(wave.SpawnGroups.Count);
            foreach (LevelSpawnGroupData group in wave.SpawnGroups)
            {
                record.groups.Add(new LevelSpawnGroupRecord
                {
                    enemyKind = (int)group.EnemyKind,
                    enemyCount = group.EnemyCount,
                    spawnIntervalTicks = group.SpawnIntervalTicks,
                    delayAfterPreviousGroupTicks = group.DelayAfterPreviousGroupTicks
                });
            }

            return record;
        }

        public LevelDefinitionData ToData()
        {
            var cellList = new List<LevelCellData>(cells.Count);
            foreach (LevelCellRecord cell in cells)
            {
                cellList.Add(new LevelCellData(cell.x, cell.z, (LevelTerrain)cell.terrain));
            }

            var routeList = new List<GridCoord>(route.Count);
            foreach (LevelRouteNodeRecord node in route)
            {
                routeList.Add(new GridCoord(node.x, node.z));
            }

            var waitList = new List<LevelWaitData>(waits.Count);
            foreach (LevelWaitRecord wait in waits)
            {
                waitList.Add(new LevelWaitData(wait.segmentIndex, wait.waitTicks));
            }

            var waveList = new List<LevelWaveData>(waves.Count);
            foreach (LevelWaveRecord wave in waves)
            {
                waveList.Add(ReadWaveData(wave));
            }

            return new LevelDefinitionData(levelId, displayName, width, height,
                cellList, routeList, waitList, waveList);
        }

        private static LevelWaveData ReadWaveData(LevelWaveRecord wave)
        {
            if (wave.groups != null && wave.groups.Count > 0)
            {
                var groups = new LevelSpawnGroupData[wave.groups.Count];
                for (int i = 0; i < wave.groups.Count; i++)
                {
                    LevelSpawnGroupRecord group = wave.groups[i];
                    groups[i] = new LevelSpawnGroupData(
                        (EnemyKind)group.enemyKind,
                        group.enemyCount,
                        group.spawnIntervalTicks,
                        group.delayAfterPreviousGroupTicks);
                }

                return new LevelWaveData(wave.startDelayTicks, groups);
            }

            if (wave.enemyCount > 0 && wave.spawnIntervalTicks > 0)
            {
                // Legacy Phase 2L wave shape: read as one Drifter group without
                // mutating the serialized asset.
                return new LevelWaveData(
                    wave.startDelayTicks, wave.enemyCount, wave.spawnIntervalTicks);
            }

            return new LevelWaveData(wave.startDelayTicks, Array.Empty<LevelSpawnGroupData>());
        }
    }
}
