using System;
using Bastion.Gameplay.Enemies;

namespace Bastion.Gameplay.Levels
{
    public readonly struct LevelSpawnGroupData : IEquatable<LevelSpawnGroupData>
    {
        public LevelSpawnGroupData(
            EnemyKind enemyKind,
            int enemyCount,
            int spawnIntervalTicks,
            int delayAfterPreviousGroupTicks)
        {
            EnemyKind = enemyKind;
            EnemyCount = enemyCount;
            SpawnIntervalTicks = spawnIntervalTicks;
            DelayAfterPreviousGroupTicks = delayAfterPreviousGroupTicks;
        }

        public EnemyKind EnemyKind { get; }
        public int EnemyCount { get; }
        public int SpawnIntervalTicks { get; }
        public int DelayAfterPreviousGroupTicks { get; }

        public bool Equals(LevelSpawnGroupData other) =>
            EnemyKind == other.EnemyKind &&
            EnemyCount == other.EnemyCount &&
            SpawnIntervalTicks == other.SpawnIntervalTicks &&
            DelayAfterPreviousGroupTicks == other.DelayAfterPreviousGroupTicks;

        public override bool Equals(object obj) => obj is LevelSpawnGroupData other && Equals(other);

        public override int GetHashCode() => HashCode.Combine(
            (int)EnemyKind, EnemyCount, SpawnIntervalTicks, DelayAfterPreviousGroupTicks);

        public override string ToString() =>
            $"{EnemyKind} count={EnemyCount} interval={SpawnIntervalTicks} delay={DelayAfterPreviousGroupTicks}";
    }
}
