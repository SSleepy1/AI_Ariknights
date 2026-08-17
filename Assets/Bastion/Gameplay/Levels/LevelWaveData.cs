using System;
using System.Collections.Generic;
using System.Linq;
using Bastion.Gameplay.Enemies;

namespace Bastion.Gameplay.Levels
{
    public readonly struct LevelWaveData : IEquatable<LevelWaveData>
    {
        public const int TicksPerSecond = 30;

        private readonly IReadOnlyList<LevelSpawnGroupData> _spawnGroups;
        private readonly long _enemyCountTotal;

        public LevelWaveData(int startDelayTicks, IReadOnlyList<LevelSpawnGroupData> spawnGroups)
        {
            if (spawnGroups == null) throw new ArgumentNullException(nameof(spawnGroups));

            StartDelayTicks = startDelayTicks;
            _spawnGroups = Array.AsReadOnly(spawnGroups.ToArray());

            long total = 0L;
            foreach (LevelSpawnGroupData group in _spawnGroups)
            {
                total += group.EnemyCount;
            }

            _enemyCountTotal = total;
        }

        /// <summary>
        /// Compatibility constructor for the legacy single-Drifter wave shape.
        /// Authored multi-group waves must use the group-list constructor.
        /// </summary>
        public LevelWaveData(int startDelayTicks, int enemyCount, int spawnIntervalTicks)
            : this(startDelayTicks, new[]
            {
                new LevelSpawnGroupData(EnemyKind.Drifter, enemyCount, spawnIntervalTicks, 0)
            })
        {
        }

        public int StartDelayTicks { get; }
        public IReadOnlyList<LevelSpawnGroupData> SpawnGroups => _spawnGroups;

        public long EnemyCountTotal => _enemyCountTotal;

        public int EnemyCount => checked((int)_enemyCountTotal);

        /// <summary>
        /// Legacy single-group convenience. Multi-group waves have no single
        /// interval and must be scheduled from <see cref="SpawnGroups"/>.
        /// </summary>
        public int SpawnIntervalTicks
        {
            get
            {
                if (_spawnGroups.Count != 1)
                {
                    throw new InvalidOperationException(
                        "SpawnIntervalTicks is only defined for the legacy single-group wave shape.");
                }

                return _spawnGroups[0].SpawnIntervalTicks;
            }
        }

        public bool Equals(LevelWaveData other)
        {
            if (StartDelayTicks != other.StartDelayTicks ||
                _spawnGroups.Count != other._spawnGroups.Count)
            {
                return false;
            }

            for (int i = 0; i < _spawnGroups.Count; i++)
            {
                if (!_spawnGroups[i].Equals(other._spawnGroups[i]))
                {
                    return false;
                }
            }

            return true;
        }

        public override bool Equals(object obj) => obj is LevelWaveData other && Equals(other);

        public override int GetHashCode()
        {
            var hash = new HashCode();
            hash.Add(StartDelayTicks);
            foreach (LevelSpawnGroupData group in _spawnGroups)
            {
                hash.Add(group);
            }

            return hash.ToHashCode();
        }

        public override string ToString()
        {
            return _spawnGroups.Count == 1
                ? $"wave delay={StartDelayTicks} group[{_spawnGroups[0]}]"
                : $"wave delay={StartDelayTicks} groups={_spawnGroups.Count} countTotal={_enemyCountTotal}";
        }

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
