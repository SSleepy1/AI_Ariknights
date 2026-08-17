using System;
using Bastion.Gameplay.Enemies;

namespace Bastion.Gameplay.Battle
{
    public sealed class SpawnGroupDefinition
    {
        public SpawnGroupDefinition(
            EnemyKind enemyKind,
            int enemyCount,
            int spawnIntervalTicks,
            int delayAfterPreviousGroupTicks)
        {
            if (!Enum.IsDefined(typeof(EnemyKind), enemyKind))
                throw new ArgumentOutOfRangeException(nameof(enemyKind));
            if (enemyCount <= 0)
                throw new ArgumentOutOfRangeException(nameof(enemyCount));
            if (spawnIntervalTicks <= 0)
                throw new ArgumentOutOfRangeException(nameof(spawnIntervalTicks));
            if (delayAfterPreviousGroupTicks < 0)
                throw new ArgumentOutOfRangeException(nameof(delayAfterPreviousGroupTicks));

            EnemyKind = enemyKind;
            EnemyCount = enemyCount;
            SpawnIntervalTicks = spawnIntervalTicks;
            DelayAfterPreviousGroupTicks = delayAfterPreviousGroupTicks;
        }

        public EnemyKind EnemyKind { get; }
        public int EnemyCount { get; }
        public int SpawnIntervalTicks { get; }
        public int DelayAfterPreviousGroupTicks { get; }
    }
}
