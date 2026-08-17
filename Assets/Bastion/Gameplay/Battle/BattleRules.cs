using System;
using System.Collections.Generic;
using System.Linq;
using Bastion.Core.Grid;
using Bastion.Gameplay.Enemies;
using Bastion.Gameplay.Grid;
using Bastion.Gameplay.Levels;
using Bastion.Gameplay.Pathing;

namespace Bastion.Gameplay.Battle
{
    public sealed class BattleRules
    {
        internal BattleRules(
            BattleMapDefinition map,
            IReadOnlyList<WaveDefinition> waves)
            : this(map, waves, 0, 0)
        {
        }

        internal BattleRules(
            BattleMapDefinition map,
            IReadOnlyList<WaveDefinition> waves,
            int initialPreparationTicks,
            int interWaveRestTicks)
        {
            if (map == null) throw new ArgumentNullException(nameof(map));
            if (waves == null)
                throw new ArgumentNullException(nameof(waves));
            if (waves.Count == 0)
                throw new ArgumentException("At least one wave is required.", nameof(waves));
            if (waves.Any(wave => wave == null))
                throw new ArgumentException("Wave definitions cannot contain null.", nameof(waves));
            if (initialPreparationTicks < 0)
                throw new ArgumentOutOfRangeException(nameof(initialPreparationTicks));
            if (interWaveRestTicks < 0)
                throw new ArgumentOutOfRangeException(nameof(interWaveRestTicks));

            Map = map;
            Waves = Array.AsReadOnly(waves.ToArray());
            InitialPreparationTicks = initialPreparationTicks;
            InterWaveRestTicks = interWaveRestTicks;
            long totalEnemyCount = 0L;
            for (int i = 0; i < Waves.Count; i++)
            {
                totalEnemyCount += Waves[i].EnemyCount;
                if (totalEnemyCount > int.MaxValue)
                {
                    throw new ArgumentException(
                        "Total authored enemy count exceeds the supported range.", nameof(waves));
                }
            }

            EnemyCount = (int)totalEnemyCount;
            InitialLife = 3;
            EnemyHitPoints = 180;
            EnemyMoveSpeed = 1.5f;
            AttackDamage = 30;
            AttackIntervalTicks = 18;
            BlockCount = 2;
            InitialCommandPoints = 10;
            MaxCommandPoints = 99;
            CommandPointRecoveryIntervalTicks = 30;
            PathfinderBaseDeploymentCost = 8;
            PathfinderMaxHitPoints = 360;
            PathfinderSkill = SkillDefinition.CreateEmergencyRepair();
            RedeployCooldownTicks = 360;
            EnemyAttackDamage = 20;
            EnemyAttackIntervalTicks = 30;
            EnemyDefinitions = Array.AsReadOnly(new[]
            {
                new EnemyDefinition(
                    EnemyKind.Drifter, 180, 1.5f, 1.5f, 0, 20, 30),
                new EnemyDefinition(
                    EnemyKind.Rusher, 120, 1.5f, 3.0f, 90, 20, 30)
            });
            AttackRange = new AttackRange(new[]
            {
                new GridCoord(0, 0),
                new GridCoord(0, 1)
            });

            if (PathfinderMaxHitPoints <= 0 || EnemyAttackDamage <= 0 || EnemyAttackIntervalTicks <= 0)
            {
                throw new InvalidOperationException(
                    "Pathfinder HP, enemy damage, and enemy attack interval must be positive.");
            }
        }

        public BattleMapDefinition Map { get; }
        public BattlePath Path => Map.Path;
        public int InitialLife { get; }
        public IReadOnlyList<WaveDefinition> Waves { get; }
        public int InitialPreparationTicks { get; }
        public int InterWaveRestTicks { get; }
        public int EnemyCount { get; }
        public int EnemyHitPoints { get; }
        public float EnemyMoveSpeed { get; }
        public int AttackDamage { get; }
        public int AttackIntervalTicks { get; }
        public int BlockCount { get; }
        public int InitialCommandPoints { get; }
        public int MaxCommandPoints { get; }
        public int CommandPointRecoveryIntervalTicks { get; }
        public int PathfinderBaseDeploymentCost { get; }
        public int PathfinderMaxHitPoints { get; }
        public SkillDefinition PathfinderSkill { get; }
        public int RedeployCooldownTicks { get; }
        public int EnemyAttackDamage { get; }
        public int EnemyAttackIntervalTicks { get; }
        public AttackRange AttackRange { get; }
        public IReadOnlyList<EnemyDefinition> EnemyDefinitions { get; }

        public EnemyDefinition GetEnemyDefinition(EnemyKind enemyKind)
        {
            for (int i = 0; i < EnemyDefinitions.Count; i++)
            {
                if (EnemyDefinitions[i].EnemyKind == enemyKind)
                    return EnemyDefinitions[i];
            }

            throw new ArgumentOutOfRangeException(nameof(enemyKind));
        }

        public int GetPathfinderDeploymentCost(int completedDeployments)
        {
            if (completedDeployments < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(completedDeployments));
            }

            if (completedDeployments == 0)
            {
                return PathfinderBaseDeploymentCost;
            }

            return completedDeployments == 1
                ? PathfinderBaseDeploymentCost * 3 / 2
                : PathfinderBaseDeploymentCost * 2;
        }

        public static BattleRules CreatePrototype(BattleMapDefinition map)
        {
            if (map == null)
            {
                throw new ArgumentNullException(nameof(map));
            }

            return new BattleRules(map, new[]
            {
                new WaveDefinition(2, 45, 90),
                new WaveDefinition(2, 36, 90),
                new WaveDefinition(3, 27, 90)
            }, 90, 90);
        }

        internal static BattleRules CreateFromLevel(
            BattleMapDefinition map, IReadOnlyList<LevelWaveData> waves)
        {
            if (map == null) throw new ArgumentNullException(nameof(map));
            if (waves == null) throw new ArgumentNullException(nameof(waves));

            var definitions = new WaveDefinition[waves.Count];
            for (int i = 0; i < waves.Count; i++)
            {
                LevelWaveData wave = waves[i];
                var groups = new SpawnGroupDefinition[wave.SpawnGroups.Count];
                for (int groupIndex = 0; groupIndex < wave.SpawnGroups.Count; groupIndex++)
                {
                    LevelSpawnGroupData group = wave.SpawnGroups[groupIndex];
                    groups[groupIndex] = new SpawnGroupDefinition(
                        group.EnemyKind,
                        group.EnemyCount,
                        group.SpawnIntervalTicks,
                        group.DelayAfterPreviousGroupTicks);
                }

                definitions[i] = new WaveDefinition(groups, wave.StartDelayTicks);
            }

            return new BattleRules(map, definitions);
        }
    }
}
