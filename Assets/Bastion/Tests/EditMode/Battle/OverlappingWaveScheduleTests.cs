using System;
using System.Collections.Generic;
using System.Linq;
using Bastion.Gameplay.Battle;
using Bastion.Tests.EditMode.Levels;
using NUnit.Framework;

namespace Bastion.Tests.EditMode.Battle
{
    public sealed class OverlappingWaveScheduleTests
    {
        [Test]
        public void FirstWaveZeroDelay_SpawnsFirstEnemyOnTickOne()
        {
            BattleSession session = CreateSession(
                new WaveDefinition(2, 10, 0),
                new WaveDefinition(1, 10, 5));

            Assert.That(session.State.WavePhase, Is.EqualTo(WavePhase.Active));
            Assert.That(session.State.RemainingPhaseTicks, Is.Zero);

            session.Tick();

            Assert.That(session.State.CurrentTick, Is.EqualTo(1));
            Assert.That(session.State.SpawnedEnemyCount, Is.EqualTo(1));
            Assert.That(session.State.WaveRecords[0].SpawnedCount, Is.EqualTo(1));
        }

        [Test]
        public void FinalSpawnAtTick100_StartsNextDelayWithoutDecrementingThatTick()
        {
            BattleSession session = CreateSession(
                new WaveDefinition(2, 5, 95),
                new WaveDefinition(1, 10, 60));

            TickUntil(session, state => state.CurrentTick == 99, 120);
            Assert.That(session.State.SpawnedEnemyCount, Is.EqualTo(1));

            session.Tick();

            Assert.That(session.State.CurrentTick, Is.EqualTo(100));
            Assert.That(session.State.SpawnedEnemyCount, Is.EqualTo(2));
            Assert.That(session.State.CurrentWaveIndex, Is.EqualTo(1));
            Assert.That(session.State.WavePhase, Is.EqualTo(WavePhase.Resting));
            Assert.That(session.State.RemainingPhaseTicks, Is.EqualTo(60));
            Assert.That(session.State.WaveRecords[1].SpawnedCount, Is.Zero);

            TickUntil(session, state => state.CurrentTick == 159, 80);
            Assert.That(session.State.RemainingPhaseTicks, Is.EqualTo(1));
            Assert.That(session.State.WaveRecords[1].SpawnedCount, Is.Zero);

            session.Tick();

            Assert.That(session.State.CurrentTick, Is.EqualTo(160));
            Assert.That(session.State.WaveRecords[1].SpawnedCount, Is.EqualTo(1));
            Assert.That(session.State.SpawnedEnemyCount, Is.EqualTo(3));
        }

        [Test]
        public void ZeroDelayNextWave_SpawnsOnTheFollowingTick()
        {
            BattleSession session = CreateSession(
                new WaveDefinition(2, 5, 95),
                new WaveDefinition(1, 10, 0));

            TickUntil(session, state => state.CurrentTick == 100, 120);
            Assert.That(session.State.SpawnedEnemyCount, Is.EqualTo(2));
            Assert.That(session.State.CurrentWaveIndex, Is.EqualTo(1));
            Assert.That(session.State.RemainingPhaseTicks, Is.Zero);

            session.Tick();

            Assert.That(session.State.CurrentTick, Is.EqualTo(101));
            Assert.That(session.State.WaveRecords[1].SpawnedCount, Is.EqualTo(1));
            Assert.That(session.State.SpawnedEnemyCount, Is.EqualTo(3));
        }

        [Test]
        public void NextWaveStartsWhilePreviousWaveEnemyRemainsAlive()
        {
            BattleSession session = CreateSession(
                new WaveDefinition(1, 10, 5),
                new WaveDefinition(2, 10, 10));

            TickUntil(session, state => state.CurrentTick == 15, 30);

            Assert.That(session.State.SpawnedEnemyCount, Is.EqualTo(2));
            Assert.That(session.State.CurrentWaveIndex, Is.EqualTo(1));
            Assert.That(session.State.WavePhase, Is.EqualTo(WavePhase.Active));
            Assert.That(session.State.Enemies[0].IsAlive, Is.True);
            Assert.That(session.State.Enemies[0].WaveIndex, Is.Zero);
            Assert.That(session.State.Enemies[1].WaveIndex, Is.EqualTo(1));
            Assert.That(session.State.WaveRecords[0].SpawnedCount, Is.EqualTo(1));
            Assert.That(session.State.WaveRecords[1].SpawnedCount, Is.EqualTo(1));
        }

        [Test]
        public void SettlementAfterSchedulingIndexAdvances_CountsOriginalWave()
        {
            BattleSession session = CreateSession(
                new WaveDefinition(1, 10, 5),
                new WaveDefinition(2, 10, 10));
            TickUntil(session, state => state.CurrentTick == 15, 30);

            session.ApplyDamageForTests(0, 999);
            session.Tick();

            Assert.That(session.State.WaveRecords[0].SettledCount, Is.EqualTo(1));
            Assert.That(session.State.WaveRecords[1].SettledCount, Is.Zero);
            Assert.That(session.State.SettledEnemyCount, Is.EqualTo(1));
            Assert.That(session.State.CurrentWaveIndex, Is.EqualTo(1));
        }

        [Test]
        public void FinalWaveSpawnCompletion_DoesNotWinEarly()
        {
            BattleSession session = CreateSession(
                new WaveDefinition(1, 10, 0),
                new WaveDefinition(1, 10, 0));

            session.Tick();
            session.Tick();

            Assert.That(session.State.CurrentTick, Is.EqualTo(2));
            Assert.That(session.State.WavePhase, Is.EqualTo(WavePhase.Completed));
            Assert.That(session.State.Outcome, Is.EqualTo(BattleOutcome.Running));
            Assert.That(session.State.SpawnedEnemyCount, Is.EqualTo(2));
            Assert.That(session.State.Enemies.All(enemy => enemy.IsAlive), Is.True);
        }

        [Test]
        public void Victory_RequiresEveryAuthoredEnemySpawnedAndSettled()
        {
            BattleSession session = CreateSession(
                new WaveDefinition(1, 10, 0),
                new WaveDefinition(1, 10, 0));
            session.Tick();
            session.Tick();

            session.ApplyDamageForTests(0, 999);
            session.ApplyDamageForTests(1, 999);
            IReadOnlyList<BattlePresentationResult> results = session.Tick();

            Assert.That(session.State.SettledEnemyCount, Is.EqualTo(2));
            Assert.That(session.State.Outcome, Is.EqualTo(BattleOutcome.Victory));
            Assert.That(results.Count(result =>
                result.Kind == BattlePresentationResultKind.BattleEnded), Is.EqualTo(1));
        }

        [Test]
        public void OneTick_NeverCrossesTwoWavesEvenWithZeroDelays()
        {
            BattleSession session = CreateSession(
                new WaveDefinition(1, 10, 0),
                new WaveDefinition(1, 10, 0),
                new WaveDefinition(1, 10, 0));

            session.Tick();
            Assert.That(session.State.SpawnedEnemyCount, Is.EqualTo(1));
            Assert.That(session.State.CurrentWaveIndex, Is.EqualTo(1));

            session.Tick();
            Assert.That(session.State.SpawnedEnemyCount, Is.EqualTo(2));
            Assert.That(session.State.CurrentWaveIndex, Is.EqualTo(2));

            session.Tick();
            Assert.That(session.State.SpawnedEnemyCount, Is.EqualTo(3));
            Assert.That(session.State.CurrentWaveIndex, Is.EqualTo(2));
            Assert.That(session.State.WavePhase, Is.EqualTo(WavePhase.Completed));
        }

        [Test]
        public void WaveDefinition_RejectsNegativeStartDelay()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new WaveDefinition(1, 1, -1));
        }

        [Test]
        public void WaveRecords_ExistForEveryAuthoredWaveAndStartAtZero()
        {
            BattleSession session = CreateSession(
                new WaveDefinition(2, 5, 95),
                new WaveDefinition(1, 10, 60));

            Assert.That(session.State.WaveRecords.Count, Is.EqualTo(2));
            Assert.That(session.State.WaveRecords[0].WaveIndex, Is.Zero);
            Assert.That(session.State.WaveRecords[0].SpawnedCount, Is.Zero);
            Assert.That(session.State.WaveRecords[0].SettledCount, Is.Zero);
            Assert.That(session.State.WaveRecords[1].WaveIndex, Is.EqualTo(1));
        }

        private static BattleSession CreateSession(params WaveDefinition[] waves)
        {
            return new BattleSession(new BattleRules(
                LevelTestMaps.CanonicalPrototype(), waves));
        }

        private static void TickUntil(
            BattleSession session,
            Func<BattleState, bool> condition,
            int tickBudget)
        {
            long deadlineTick = session.State.CurrentTick + tickBudget;
            while (!condition(session.State) &&
                   session.State.Outcome == BattleOutcome.Running &&
                   session.State.CurrentTick < deadlineTick)
            {
                session.Tick();
            }

            Assert.That(condition(session.State), Is.True, () =>
                $"tick={session.State.CurrentTick}, phase={session.State.WavePhase}, " +
                $"wave={session.State.CurrentWaveIndex}, remaining={session.State.RemainingPhaseTicks}, " +
                $"spawned={session.State.SpawnedEnemyCount}, settled={session.State.SettledEnemyCount}, " +
                $"life={session.State.Life}, outcome={session.State.Outcome}");
        }
    }
}
