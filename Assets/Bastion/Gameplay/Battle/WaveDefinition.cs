using System;

namespace Bastion.Gameplay.Battle
{
    public sealed class WaveDefinition
    {
        public WaveDefinition(int enemyCount, int spawnIntervalTicks)
        {
            if (enemyCount <= 0)
                throw new ArgumentOutOfRangeException(nameof(enemyCount));
            if (spawnIntervalTicks <= 0)
                throw new ArgumentOutOfRangeException(nameof(spawnIntervalTicks));

            EnemyCount = enemyCount;
            SpawnIntervalTicks = spawnIntervalTicks;
        }

        public int EnemyCount { get; }
        public int SpawnIntervalTicks { get; }
    }
}
