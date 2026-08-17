using System;
using System.Collections.Generic;
using System.Linq;
using Bastion.Gameplay.Enemies;

namespace Bastion.Gameplay.Battle
{
    public sealed class WaveDefinition
    {
        public WaveDefinition(
            IReadOnlyList<SpawnGroupDefinition> spawnGroups,
            int startDelayTicks = 0)
        {
            if (spawnGroups == null) throw new ArgumentNullException(nameof(spawnGroups));
            if (spawnGroups.Count == 0)
                throw new ArgumentException("A wave must contain at least one spawn group.", nameof(spawnGroups));
            if (startDelayTicks < 0)
                throw new ArgumentOutOfRangeException(nameof(startDelayTicks));
            if (spawnGroups[0].DelayAfterPreviousGroupTicks != 0)
                throw new ArgumentException(
                    "The first spawn group of a wave must have zero group delay.", nameof(spawnGroups));

            SpawnGroups = Array.AsReadOnly(spawnGroups.ToArray());
            StartDelayTicks = startDelayTicks;

            long total = 0L;
            foreach (SpawnGroupDefinition group in SpawnGroups)
            {
                total += group.EnemyCount;
                if (total > int.MaxValue)
                {
                    throw new OverflowException(
                        "The wave enemy count exceeds the supported int range.");
                }
            }

            EnemyCount = (int)total;
        }

        /// <summary>
        /// Compatibility constructor for the legacy single-Drifter wave shape.
        /// Authored multi-group waves must use the group-list constructor.
        /// </summary>
        public WaveDefinition(int enemyCount, int spawnIntervalTicks, int startDelayTicks = 0)
            : this(new[]
            {
                new SpawnGroupDefinition(EnemyKind.Drifter, enemyCount, spawnIntervalTicks, 0)
            }, startDelayTicks)
        {
        }

        public IReadOnlyList<SpawnGroupDefinition> SpawnGroups { get; }
        public int StartDelayTicks { get; }
        public int EnemyCount { get; }

        /// <summary>
        /// Legacy single-group convenience. Multi-group waves have no single
        /// interval and must be scheduled from <see cref="SpawnGroups"/>.
        /// </summary>
        public int SpawnIntervalTicks
        {
            get
            {
                if (SpawnGroups.Count != 1)
                {
                    throw new InvalidOperationException(
                        "SpawnIntervalTicks is only defined for the legacy single-group wave shape.");
                }

                return SpawnGroups[0].SpawnIntervalTicks;
            }
        }
    }
}
