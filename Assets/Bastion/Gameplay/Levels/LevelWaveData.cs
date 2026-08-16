using System;
using System.Collections.Generic;

namespace Bastion.Gameplay.Levels
{
    public readonly struct LevelWaveData : IEquatable<LevelWaveData>
    {
        public const int TicksPerSecond = 30;

        public LevelWaveData(int startDelayTicks, int enemyCount, int spawnIntervalTicks)
        {
            StartDelayTicks = startDelayTicks;
            EnemyCount = enemyCount;
            SpawnIntervalTicks = spawnIntervalTicks;
        }

        public int StartDelayTicks { get; }
        public int EnemyCount { get; }
        public int SpawnIntervalTicks { get; }

        public bool Equals(LevelWaveData other) =>
            StartDelayTicks == other.StartDelayTicks &&
            EnemyCount == other.EnemyCount &&
            SpawnIntervalTicks == other.SpawnIntervalTicks;

        public override bool Equals(object obj) => obj is LevelWaveData other && Equals(other);

        public override int GetHashCode() =>
            HashCode.Combine(StartDelayTicks, EnemyCount, SpawnIntervalTicks);

        public override string ToString() =>
            $"wave delay={StartDelayTicks} count={EnemyCount} interval={SpawnIntervalTicks}";

        public static LevelWaveData CreateDefaultFirstWave() =>
            new LevelWaveData(90, 2, 45);

        public static IReadOnlyList<LevelWaveData> CreatePrototypeThreeWaves()
        {
            return new[]
            {
                new LevelWaveData(90, 2, 45),
                new LevelWaveData(90, 2, 36),
                new LevelWaveData(90, 3, 27)
            };
        }

        public static int SecondsToTicks(double seconds)
        {
            if (double.IsNaN(seconds) || double.IsInfinity(seconds))
            {
                return seconds > 0 ? int.MaxValue : 0;
            }

            decimal ticks = (decimal)seconds * TicksPerSecond;
            if (ticks >= int.MaxValue) return int.MaxValue;
            if (ticks <= int.MinValue) return int.MinValue;
            return (int)Math.Round(ticks, MidpointRounding.AwayFromZero);
        }

        public static double TicksToSeconds(int ticks)
        {
            return ticks / (double)TicksPerSecond;
        }
    }
}
