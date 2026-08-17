using System;
using System.Collections.Generic;
using System.Linq;
using Bastion.Gameplay.Battle;
using Bastion.Gameplay.Enemies;
using Bastion.Gameplay.Levels;
using Bastion.Tests.EditMode.Levels;
using NUnit.Framework;

namespace Bastion.Tests.EditMode.Battle
{
    public sealed class SpawnGroupScheduleTests
    {
        [Test]
        public void SpawnGroupDefinition_ExposesExactValues()
        {
            var group = new SpawnGroupDefinition(EnemyKind.Rusher, 4, 30, 60);

            Assert.That(group.EnemyKind, Is.EqualTo(EnemyKind.Rusher));
            Assert.That(group.EnemyCount, Is.EqualTo(4));
            Assert.That(group.SpawnIntervalTicks, Is.EqualTo(30));
            Assert.That(group.DelayAfterPreviousGroupTicks, Is.EqualTo(60));
        }

        [TestCase(0, 30, 0)]
        [TestCase(1, 0, 0)]
        [TestCase(1, 30, -1)]
        public void SpawnGroupDefinition_RejectsNonPositiveOrNegativeValues(
            int enemyCount, int spawnIntervalTicks, int delayTicks)
        {
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                new SpawnGroupDefinition(EnemyKind.Drifter, enemyCount, spawnIntervalTicks, delayTicks));
        }

        [Test]
        public void WaveDefinition_OwnsDefensiveReadOnlyGroupsAndCheckedTotal()
        {
            var groups = new List<SpawnGroupDefinition>
            {
                new SpawnGroupDefinition(EnemyKind.Drifter, 2, 45, 0),
                new SpawnGroupDefinition(EnemyKind.Rusher, 3, 30, 60)
            };
            var wave = new WaveDefinition(groups, 90);

            groups[0] = new SpawnGroupDefinition(EnemyKind.Rusher, 99, 1, 7);
            groups.RemoveAt(1);

            Assert.That(wave.StartDelayTicks, Is.EqualTo(90));
            Assert.That(wave.EnemyCount, Is.EqualTo(5));
            Assert.That(wave.SpawnGroups.Count, Is.EqualTo(2));
            Assert.That(wave.SpawnGroups[0].EnemyKind, Is.EqualTo(EnemyKind.Drifter));
            Assert.That(wave.SpawnGroups[1].EnemyKind, Is.EqualTo(EnemyKind.Rusher));
            Assert.That(wave.SpawnGroups[1].DelayAfterPreviousGroupTicks, Is.EqualTo(60));
        }

        [Test]
        public void CompatibilityWaveDefinition_CreatesSingleDrifterGroup()
        {
            var wave = new WaveDefinition(2, 45, 90);

            Assert.That(wave.StartDelayTicks, Is.EqualTo(90));
            Assert.That(wave.EnemyCount, Is.EqualTo(2));
            Assert.That(wave.SpawnIntervalTicks, Is.EqualTo(45));
            Assert.That(wave.SpawnGroups.Count, Is.EqualTo(1));
            Assert.That(wave.SpawnGroups[0].EnemyKind, Is.EqualTo(EnemyKind.Drifter));
            Assert.That(wave.SpawnGroups[0].DelayAfterPreviousGroupTicks, Is.EqualTo(0));
        }

        [Test]
        public void WaveDefinition_RejectsEmptyFirstDelayAndOverflowingGroups()
        {
            Assert.Throws<ArgumentException>(() =>
                new WaveDefinition(Array.Empty<SpawnGroupDefinition>(), 0));
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                new WaveDefinition(new[] { new SpawnGroupDefinition(EnemyKind.Drifter, 1, 30, 0) }, -1));
            Assert.Throws<ArgumentException>(() =>
                new WaveDefinition(new[] { new SpawnGroupDefinition(EnemyKind.Drifter, 1, 30, 5) }, 0));
            Assert.Throws<OverflowException>(() =>
                new WaveDefinition(new[]
                {
                    new SpawnGroupDefinition(EnemyKind.Drifter, int.MaxValue, 30, 0),
                    new SpawnGroupDefinition(EnemyKind.Drifter, 1, 30, 1)
                }, 0));
        }

        [Test]
        public void CompiledRules_CarryAuthoredGroupOrderAndCheckedTotal()
        {
            BattleRules rules = BattleRules.CreateFromLevel(LevelTestMaps.CanonicalPrototype(), new[]
            {
                new LevelWaveData(30, new[]
                {
                    new LevelSpawnGroupData(EnemyKind.Drifter, 2, 15, 0),
                    new LevelSpawnGroupData(EnemyKind.Rusher, 3, 10, 60)
                }),
                new LevelWaveData(0, new[]
                {
                    new LevelSpawnGroupData(EnemyKind.Rusher, 1, 27, 0)
                })
            });

            Assert.That(rules.EnemyCount, Is.EqualTo(6));
            Assert.That(rules.Waves[0].SpawnGroups.Select(g => g.EnemyKind),
                Is.EqualTo(new[] { EnemyKind.Drifter, EnemyKind.Rusher }));
            Assert.That(rules.Waves[0].SpawnGroups[1].DelayAfterPreviousGroupTicks, Is.EqualTo(60));
            Assert.That(rules.Waves[1].SpawnGroups.Single().SpawnIntervalTicks, Is.EqualTo(27));
        }

        [Test]
        public void Preparation_SpawnsFirstGroupFirstEnemyOnExactDelayBoundary()
        {
            BattleSession session = CreateSingleWaveSession(
                new WaveDefinition(new[]
                {
                    new SpawnGroupDefinition(EnemyKind.Drifter, 2, 5, 0)
                }, 3),
                initialPreparationTicks: 3);

            session.Tick();
            Assert.That(session.State.RemainingPhaseTicks, Is.EqualTo(2));
            Assert.That(session.State.SpawnedEnemyCount, Is.Zero);
            session.Tick();
            Assert.That(session.State.RemainingPhaseTicks, Is.EqualTo(1));
            Assert.That(session.State.SpawnedEnemyCount, Is.Zero);

            session.Tick();

            Assert.That(session.State.CurrentTick, Is.EqualTo(3));
            Assert.That(session.State.WavePhase, Is.EqualTo(WavePhase.Active));
            Assert.That(session.State.CurrentSpawnGroupIndex, Is.Zero);
            Assert.That(session.State.CurrentSpawnGroupSpawnedCount, Is.EqualTo(1));
            Assert.That(session.State.CurrentWaveSpawnedCount, Is.EqualTo(1));
            Assert.That(session.State.SpawnedEnemyCount, Is.EqualTo(1));
            Assert.That(session.State.NextWaveSpawnTick, Is.EqualTo(8));
        }

        [Test]
        public void SameGroupInterval_SpacesEnemiesAtExactTicks()
        {
            BattleSession session = CreateSingleWaveSession(
                new WaveDefinition(new[]
                {
                    new SpawnGroupDefinition(EnemyKind.Drifter, 3, 5, 0)
                }));

            TickAndSettleSpawnedEnemies(session);
            Assert.That(session.State.CurrentTick, Is.EqualTo(1));
            Assert.That(session.State.SpawnedEnemyCount, Is.EqualTo(1));

            TickAndSettleSpawnedEnemies(session);
            TickAndSettleSpawnedEnemies(session);
            TickAndSettleSpawnedEnemies(session);
            TickAndSettleSpawnedEnemies(session);
            Assert.That(session.State.CurrentTick, Is.EqualTo(5));
            Assert.That(session.State.SpawnedEnemyCount, Is.EqualTo(1));

            TickAndSettleSpawnedEnemies(session);
            Assert.That(session.State.CurrentTick, Is.EqualTo(6));
            Assert.That(session.State.SpawnedEnemyCount, Is.EqualTo(2));

            TickAndSettleSpawnedEnemies(session);
            TickAndSettleSpawnedEnemies(session);
            TickAndSettleSpawnedEnemies(session);
            TickAndSettleSpawnedEnemies(session);
            TickAndSettleSpawnedEnemies(session);
            Assert.That(session.State.CurrentTick, Is.EqualTo(11));
            Assert.That(session.State.SpawnedEnemyCount, Is.EqualTo(3));
            Assert.That(session.State.WavePhase, Is.EqualTo(WavePhase.Completed));
        }

        [Test]
        public void PositiveGroupDelay_StartsOnFinalSpawnTickWithoutDecrementingThatTick()
        {
            BattleSession session = CreateSingleWaveSession(
                new WaveDefinition(new[]
                {
                    new SpawnGroupDefinition(EnemyKind.Drifter, 2, 4, 0),
                    new SpawnGroupDefinition(EnemyKind.Rusher, 1, 5, 6)
                }));

            TickAndSettleSpawnedEnemies(session);
            TickAndSettleSpawnedEnemies(session);
            TickAndSettleSpawnedEnemies(session);
            TickAndSettleSpawnedEnemies(session);
            Assert.That(session.State.CurrentTick, Is.EqualTo(4));
            Assert.That(session.State.SpawnedEnemyCount, Is.EqualTo(1));

            TickAndSettleSpawnedEnemies(session);
            Assert.That(session.State.CurrentTick, Is.EqualTo(5));
            Assert.That(session.State.WaveRecords[0].SpawnedCount, Is.EqualTo(2));
            Assert.That(session.State.CurrentWaveSpawnedCount, Is.EqualTo(2));
            Assert.That(session.State.CurrentSpawnGroupIndex, Is.EqualTo(1));
            Assert.That(session.State.CurrentSpawnGroupSpawnedCount, Is.Zero);
            Assert.That(session.State.IsGroupDelayActive, Is.True);
            Assert.That(session.State.RemainingGroupDelayTicks, Is.EqualTo(6));

            TickAndSettleSpawnedEnemies(session);
            Assert.That(session.State.CurrentTick, Is.EqualTo(6));
            Assert.That(session.State.RemainingGroupDelayTicks, Is.EqualTo(5));
            Assert.That(session.State.SpawnedEnemyCount, Is.EqualTo(2));

            for (int i = 0; i < 4; i++) TickAndSettleSpawnedEnemies(session);
            Assert.That(session.State.CurrentTick, Is.EqualTo(10));
            Assert.That(session.State.RemainingGroupDelayTicks, Is.EqualTo(1));
            Assert.That(session.State.SpawnedEnemyCount, Is.EqualTo(2));

            TickAndSettleSpawnedEnemies(session);
            Assert.That(session.State.CurrentTick, Is.EqualTo(11));
            Assert.That(session.State.RemainingGroupDelayTicks, Is.Zero);
            Assert.That(session.State.IsGroupDelayActive, Is.False);
            Assert.That(session.State.SpawnedEnemyCount, Is.EqualTo(3));
            Assert.That(session.State.CurrentSpawnGroupSpawnedCount, Is.EqualTo(1));
        }

        [Test]
        public void ZeroGroupDelay_StillSpawnsNextGroupFirstEnemyOnNextTick()
        {
            BattleSession session = CreateSingleWaveSession(
                new WaveDefinition(new[]
                {
                    new SpawnGroupDefinition(EnemyKind.Drifter, 1, 30, 0),
                    new SpawnGroupDefinition(EnemyKind.Rusher, 1, 30, 0)
                }));

            TickAndSettleSpawnedEnemies(session);

            Assert.That(session.State.CurrentTick, Is.EqualTo(1));
            Assert.That(session.State.CurrentSpawnGroupIndex, Is.EqualTo(1));
            Assert.That(session.State.IsGroupDelayActive, Is.True);
            Assert.That(session.State.RemainingGroupDelayTicks, Is.Zero);
            Assert.That(session.State.CurrentSpawnGroupSpawnedCount, Is.Zero);
            Assert.That(session.State.SpawnedEnemyCount, Is.EqualTo(1));

            TickAndSettleSpawnedEnemies(session);

            Assert.That(session.State.CurrentTick, Is.EqualTo(2));
            Assert.That(session.State.SpawnedEnemyCount, Is.EqualTo(2));
            Assert.That(session.State.CurrentSpawnGroupSpawnedCount, Is.EqualTo(1));
        }

        [Test]
        public void FinalGroupFinishing_StartsNextWaveDelaySameTickWithoutMapClear()
        {
            BattleRules rules = CreateRules(new[]
            {
                new WaveDefinition(new[]
                {
                    new SpawnGroupDefinition(EnemyKind.Drifter, 1, 30, 0)
                }, 0),
                new WaveDefinition(new[]
                {
                    new SpawnGroupDefinition(EnemyKind.Rusher, 2, 30, 0)
                }, 5)
            });
            var session = new BattleSession(rules);

            session.Tick();
            Assert.That(session.State.CurrentTick, Is.EqualTo(1));
            Assert.That(session.State.WavePhase, Is.EqualTo(WavePhase.Resting));
            Assert.That(session.State.CurrentWaveIndex, Is.EqualTo(1));
            Assert.That(session.State.RemainingPhaseTicks, Is.EqualTo(5));
            Assert.That(session.State.Enemies.Single().WaveIndex, Is.Zero);
            Assert.That(session.State.WaveRecords[0].SpawnedCount, Is.EqualTo(1));

            for (int i = 0; i < 4; i++) session.Tick();
            Assert.That(session.State.CurrentTick, Is.EqualTo(5));
            Assert.That(session.State.RemainingPhaseTicks, Is.EqualTo(1));
            Assert.That(session.State.SpawnedEnemyCount, Is.EqualTo(1));

            session.Tick();
            Assert.That(session.State.CurrentTick, Is.EqualTo(6));
            Assert.That(session.State.WavePhase, Is.EqualTo(WavePhase.Active));
            Assert.That(session.State.CurrentWaveIndex, Is.EqualTo(1));
            Assert.That(session.State.CurrentSpawnGroupIndex, Is.Zero);
            Assert.That(session.State.SpawnedEnemyCount, Is.EqualTo(2));
            Assert.That(session.State.WaveRecords[1].SpawnedCount, Is.EqualTo(1));
            Assert.That(session.State.Enemies[0].WaveIndex, Is.Zero);
        }

        [Test]
        public void ZeroNextWaveDelay_StillWaitsForFollowingTick()
        {
            BattleRules rules = CreateRules(new[]
            {
                new WaveDefinition(new[]
                {
                    new SpawnGroupDefinition(EnemyKind.Drifter, 1, 30, 0)
                }, 0),
                new WaveDefinition(new[]
                {
                    new SpawnGroupDefinition(EnemyKind.Rusher, 1, 30, 0)
                }, 0)
            });
            var session = new BattleSession(rules);

            session.Tick();
            Assert.That(session.State.SpawnedEnemyCount, Is.EqualTo(1));
            Assert.That(session.State.CurrentWaveIndex, Is.EqualTo(1));
            Assert.That(session.State.WavePhase, Is.EqualTo(WavePhase.Resting));
            Assert.That(session.State.RemainingPhaseTicks, Is.Zero);

            session.Tick();
            Assert.That(session.State.CurrentTick, Is.EqualTo(2));
            Assert.That(session.State.SpawnedEnemyCount, Is.EqualTo(2));
            Assert.That(session.State.CurrentWaveIndex, Is.EqualTo(1));
        }

        [Test]
        public void WaveAndGlobalCounters_SumGroupsAcrossWavesUntilOneShotVictory()
        {
            BattleRules rules = CreateRules(new[]
            {
                new WaveDefinition(new[]
                {
                    new SpawnGroupDefinition(EnemyKind.Drifter, 2, 3, 0),
                    new SpawnGroupDefinition(EnemyKind.Rusher, 3, 3, 2)
                }, 0),
                new WaveDefinition(new[]
                {
                    new SpawnGroupDefinition(EnemyKind.Rusher, 1, 3, 0)
                }, 2)
            });
            Assert.That(rules.EnemyCount, Is.EqualTo(6));
            var session = new BattleSession(rules);

            while (session.State.WavePhase != WavePhase.Completed &&
                   session.State.CurrentTick < 120)
            {
                TickAndSettleSpawnedEnemies(session);
            }

            Assert.That(session.State.SpawnedEnemyCount, Is.EqualTo(6));
            Assert.That(session.State.WaveRecords[0].SpawnedCount, Is.EqualTo(5));
            Assert.That(session.State.WaveRecords[1].SpawnedCount, Is.EqualTo(1));
            Assert.That(session.State.SettledEnemyCount, Is.EqualTo(6));
            Assert.That(session.State.Outcome, Is.EqualTo(BattleOutcome.Running),
                "Settlement and victory must wait for the following domain Tick.");

            session.Tick();
            Assert.That(session.State.Outcome, Is.EqualTo(BattleOutcome.Victory));
        }

        [Test]
        public void DefeatStillTakesPriorityWhenGroupSchedulingHasProducedEveryEnemy()
        {
            BattleSession session = CreateSingleWaveSession(
                new WaveDefinition(new[]
                {
                    new SpawnGroupDefinition(EnemyKind.Drifter, 1, 30, 0)
                }));

            session.Tick();
            Assert.That(session.State.SpawnedEnemyCount, Is.EqualTo(1));
            Assert.That(session.State.SettledEnemyCount, Is.Zero);

            session.State.Life = 1;
            session.LeakForTests(0);
            Assert.That(session.State.Life, Is.Zero);
            Assert.That(session.State.SettledEnemyCount, Is.EqualTo(1));

            session.Tick();

            Assert.That(session.State.Outcome, Is.EqualTo(BattleOutcome.Defeat));
        }

        private static BattleSession CreateSingleWaveSession(
            WaveDefinition wave, int initialPreparationTicks = 0)
        {
            return new BattleSession(new BattleRules(
                LevelTestMaps.CanonicalPrototype(),
                new[] { wave },
                initialPreparationTicks,
                0));
        }

        private static BattleRules CreateRules(IReadOnlyList<WaveDefinition> waves)
        {
            return new BattleRules(LevelTestMaps.CanonicalPrototype(), waves, 0, 0);
        }

        private static void TickAndSettleSpawnedEnemies(BattleSession session)
        {
            session.Tick();
            BattleEnemy[] enemies = session.State.Enemies.ToArray();
            foreach (BattleEnemy enemy in enemies)
            {
                if (enemy.IsAlive)
                {
                    session.ApplyDamageForTests(enemy.Sequence, 999);
                }
            }
        }
    }
}
