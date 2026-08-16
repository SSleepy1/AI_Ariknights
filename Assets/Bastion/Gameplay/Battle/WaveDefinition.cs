using System;

namespace Bastion.Gameplay.Battle
{
    public sealed class WaveDefinition
    {
        public WaveDefinition(int enemyCount, int spawnIntervalTicks, int startDelayTicks = 0)
        {
            if (enemyCount <= 0)
                throw new ArgumentOutOfRangeException(nameof(enemyCount));
            if (spawnIntervalTicks <= 0)
                throw new ArgumentOutOfRangeException(nameof(spawnIntervalTicks));
            if (startDelayTicks < 0)
                throw new ArgumentOutOfRangeException(nameof(startDelayTicks));

            EnemyCount = enemyCount;
            SpawnIntervalTicks = spawnIntervalTicks;
            StartDelayTicks = startDelayTicks;
        }

        public int EnemyCount { get; }
        public int SpawnIntervalTicks { get; }
        public int StartDelayTicks { get; }
    }
}
