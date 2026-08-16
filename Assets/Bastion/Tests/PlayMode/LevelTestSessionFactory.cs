using System;
using System.Collections.Generic;
using Bastion.Core.Grid;
using Bastion.Gameplay.Battle;
using Bastion.Gameplay.Levels;
using Bastion.Runtime.Levels;
using NUnit.Framework;
using UnityEngine;

namespace Bastion.Tests.PlayMode
{
    internal static class LevelTestSessionFactory
    {
        public static BattleSession CreateCanonicalSession() =>
            BattleSession.CreateWithoutAutomaticWavesForTests(CreateRules(CanonicalMap()));

        public static BattleSession CreateSmallSession() =>
            BattleSession.CreateWithoutAutomaticWavesForTests(CreateRules(SmallMap()));

        public static BattleSession CreateLargeSession() =>
            BattleSession.CreateWithoutAutomaticWavesForTests(CreateRules(LargeMap()));

        public static BattleMapDefinition CanonicalMap() => Compile(CanonicalData());
        public static BattleMapDefinition SmallMap() => Compile(SmallData());
        public static BattleMapDefinition LargeMap() => Compile(LargeData());

        public static BattleRules CreateRules(BattleMapDefinition map) => BattleRules.CreatePrototype(map);

        public static LevelDefinitionAsset CreateRuntimeAsset()
        {
            return LevelDefinitionAsset.CreateFromData(CanonicalData());
        }

        private static BattleMapDefinition Compile(LevelDefinitionData data)
        {
            LevelValidationResult result = LevelDefinitionValidator.Validate(data, Array.Empty<string>());
            Assert.That(result.HasErrors, Is.False, () => string.Join("; ", result.Errors));
            return LevelDefinitionCompiler.Compile(data, result);
        }

        public static LevelDefinitionData CanonicalData()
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
            return new LevelDefinitionData("prototype", "默认原型", 8, 6, cells, route,
                new[] { new LevelWaitData(2, 30) },
                LevelWaveData.CreatePrototypeThreeWaves());
        }

        public static LevelDefinitionData SmallData()
        {
            var cells = CreateGroundCells(4, 4);
            cells[0 + 1 * 4] = new LevelCellData(0, 1, LevelTerrain.Entry);
            cells[3 + 1 * 4] = new LevelCellData(3, 1, LevelTerrain.Goal);
            var route = new[]
            {
                new GridCoord(0, 1), new GridCoord(1, 1), new GridCoord(2, 1), new GridCoord(3, 1)
            };
            return new LevelDefinitionData("phase2k-small", "2K 小地图 4x4", 4, 4, cells, route,
                new[] { new LevelWaitData(1, 30) },
                LevelWaveData.CreatePrototypeThreeWaves());
        }

        public static LevelDefinitionData LargeData()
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