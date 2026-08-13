using System;
using System.Collections.Generic;
using System.Linq;
using Bastion.Core.Grid;
using Bastion.Core.Math;
using Bastion.Gameplay.Battle;
using Bastion.Gameplay.Pathing;
using NUnit.Framework;

namespace Bastion.Tests.EditMode.Battle
{
    public sealed class WaveRhythmTests
    {
        [Test]
        public void PrototypeRules_ExposeApprovedThreeWaveScheduleAndDerivedTotal()
        {
            BattleRules rules = CreateRules();

            Assert.That(rules.InitialPreparationTicks, Is.EqualTo(90));
            Assert.That(rules.InterWaveRestTicks, Is.EqualTo(90));
            Assert.That(rules.Waves, Has.Count.EqualTo(3));
            Assert.That(rules.Waves.Select(wave => wave.EnemyCount),
                Is.EqualTo(new[] { 2, 2, 3 }));
            Assert.That(rules.Waves.Select(wave => wave.SpawnIntervalTicks),
                Is.EqualTo(new[] { 45, 36, 27 }));
            Assert.That(rules.EnemyCount, Is.EqualTo(7));
            Assert.That(rules.Waves, Is.AssignableTo<IReadOnlyList<WaveDefinition>>());
            var mutable = rules.Waves as IList<WaveDefinition>;
            Assert.That(mutable, Is.Not.Null);
            Assert.Throws<NotSupportedException>(() => mutable.Add(new WaveDefinition(1, 1)));
        }

        [TestCase(0, 1)]
        [TestCase(-1, 1)]
        [TestCase(1, 0)]
        [TestCase(1, -1)]
        public void WaveDefinition_RejectsNonPositiveValues(int enemyCount, int interval)
        {
            Assert.Throws<ArgumentOutOfRangeException>(
                () => new WaveDefinition(enemyCount, interval));
        }

        [Test]
        public void Rules_RejectEmptyNullOrMalformedWaveLists()
        {
            BattlePath path = CreatePath();
            Assert.Throws<ArgumentException>(() =>
                new BattleRules(path, Array.Empty<WaveDefinition>(), 90, 90));
            Assert.Throws<ArgumentNullException>(() =>
                new BattleRules(path, null, 90, 90));
            Assert.Throws<ArgumentException>(() =>
                new BattleRules(path, new WaveDefinition[] { null }, 90, 90));
        }

        [Test]
        public void NewProductionSession_StartsAtFirstWavePreparingForNinetyTicks()
        {
            var session = new BattleSession(CreateRules());

            Assert.That(session.State.WavePhase, Is.EqualTo(WavePhase.Preparing));
            Assert.That(session.State.CurrentWaveIndex, Is.Zero);
            Assert.That(session.State.RemainingPhaseTicks, Is.EqualTo(90));
            Assert.That(session.State.CurrentWaveSpawnedCount, Is.Zero);
            Assert.That(session.State.CurrentWaveSettledCount, Is.Zero);
            Assert.That(session.State.NextWaveSpawnTick, Is.Null);
        }

        [Test]
        public void IsolatedFixture_DoesNotScheduleEnemiesWhileLocalRulesAdvance()
        {
            BattleSession session = BattleSession.CreateWithoutAutomaticWavesForTests(CreateRules());

            for (int tick = 0; tick < 200; tick++) session.Tick();

            Assert.That(session.State.SpawnedEnemyCount, Is.Zero);
            Assert.That(session.State.Outcome, Is.EqualTo(BattleOutcome.Running));
            Assert.That(session.State.CommandPoints, Is.GreaterThan(10));
            Assert.That(session.State.WavePhase, Is.EqualTo(WavePhase.Active));
        }

        [Test]
        public void ProductionSession_RejectsManualEnemyInjection()
        {
            var session = new BattleSession(CreateRules());
            Assert.Throws<InvalidOperationException>(() => session.SpawnEnemyForTests());
        }

        [Test]
        public void Preparation_SpawnsNothingForEightyNineTicksThenStartsWaveOnTickNinety()
        {
            var session = new BattleSession(CreateRules());
            for (int tick = 0; tick < 89; tick++) session.Tick();
            Assert.That(session.State.WavePhase, Is.EqualTo(WavePhase.Preparing));
            Assert.That(session.State.RemainingPhaseTicks, Is.EqualTo(1));
            Assert.That(session.State.SpawnedEnemyCount, Is.Zero);

            session.Tick();

            Assert.That(session.State.CurrentTick, Is.EqualTo(90));
            Assert.That(session.State.WavePhase, Is.EqualTo(WavePhase.Active));
            Assert.That(session.State.CurrentWaveSpawnedCount, Is.EqualTo(1));
            Assert.That(session.State.SpawnedEnemyCount, Is.EqualTo(1));
            Assert.That(session.State.NextWaveSpawnTick, Is.EqualTo(135));
        }

        [Test]
        public void ActiveWave_DoesNotClearBeforeAllConfiguredEnemiesSpawnAndSettle()
        {
            BattleSession session = AdvanceToActiveWave(0);
            session.ApplyDamageForTests(0, 999);
            session.Tick();

            Assert.That(session.State.WavePhase, Is.EqualTo(WavePhase.Active));
            Assert.That(session.State.CurrentWaveSpawnedCount, Is.EqualTo(1));
            Assert.That(session.State.CurrentWaveSettledCount, Is.EqualTo(1));

            TickUntil(session, state => state.CurrentWaveSpawnedCount == 2, 60);
            Assert.That(session.State.WavePhase, Is.EqualTo(WavePhase.Active));
            Assert.That(session.State.CurrentWaveSettledCount, Is.EqualTo(1));
        }

        [Test]
        public void LastSettlement_StartsFullRestAndNinetiethFollowingTickStartsNextWave()
        {
            BattleSession session = AdvanceToActiveWave(0);
            TickUntil(session, state => state.CurrentWaveSpawnedCount == 2, 60);
            session.ApplyDamageForTests(0, 999);
            session.ApplyDamageForTests(1, 999);
            session.Tick();

            Assert.That(session.State.WavePhase, Is.EqualTo(WavePhase.Resting));
            Assert.That(session.State.CurrentWaveIndex, Is.EqualTo(1));
            Assert.That(session.State.RemainingPhaseTicks, Is.EqualTo(90));
            Assert.That(session.State.CurrentWaveSpawnedCount, Is.Zero);
            Assert.That(session.State.CurrentWaveSettledCount, Is.Zero);

            for (int tick = 0; tick < 89; tick++) session.Tick();
            Assert.That(session.State.RemainingPhaseTicks, Is.EqualTo(1));
            Assert.That(session.State.SpawnedEnemyCount, Is.EqualTo(2));
            session.Tick();
            Assert.That(session.State.WavePhase, Is.EqualTo(WavePhase.Active));
            Assert.That(session.State.CurrentWaveIndex, Is.EqualTo(1));
            Assert.That(session.State.CurrentWaveSpawnedCount, Is.EqualTo(1));
            Assert.That(session.State.SpawnedEnemyCount, Is.EqualTo(3));
        }

        [Test]
        public void EachWave_UsesItsOwnFortyFiveThirtySixAndTwentySevenTickInterval()
        {
            BattleSession session = AdvanceToActiveWave(0);
            long firstSpawnTick = session.State.CurrentTick;
            TickUntil(session, state => state.CurrentWaveSpawnedCount == 2, 60);
            Assert.That(session.State.CurrentTick - firstSpawnTick, Is.EqualTo(45));

            session.ApplyDamageForTests(0, 999);
            session.ApplyDamageForTests(1, 999);
            session.Tick();
            TickUntil(session, state =>
                state.WavePhase == WavePhase.Active && state.CurrentWaveIndex == 1, 200);
            firstSpawnTick = session.State.CurrentTick;
            TickUntil(session, state => state.CurrentWaveSpawnedCount == 2, 60);
            Assert.That(session.State.CurrentTick - firstSpawnTick, Is.EqualTo(36));

            session.ApplyDamageForTests(2, 999);
            session.ApplyDamageForTests(3, 999);
            session.Tick();
            TickUntil(session, state =>
                state.WavePhase == WavePhase.Active && state.CurrentWaveIndex == 2, 200);
            firstSpawnTick = session.State.CurrentTick;
            TickUntil(session, state => state.CurrentWaveSpawnedCount == 2, 60);
            Assert.That(session.State.CurrentTick - firstSpawnTick, Is.EqualTo(27));
        }

        [Test]
        public void ThreeWaves_SpawnTwoTwoThreeAndFinalClearWinsWithoutRest()
        {
            BattleSession session = new BattleSession(CreateRules());
            int[] waveCounts = { 2, 2, 3 };
            int nextSequence = 0;

            for (int wave = 0; wave < 3; wave++)
            {
                TickUntil(session, state =>
                    state.WavePhase == WavePhase.Active && state.CurrentWaveIndex == wave, 800);
                Assert.That(session.State.CurrentWaveSpawnedCount, Is.EqualTo(1));
                TickUntil(session, state => state.CurrentWaveSpawnedCount == waveCounts[wave], 400);
                for (int index = 0; index < waveCounts[wave]; index++)
                    session.ApplyDamageForTests(nextSequence + index, 999);
                nextSequence += waveCounts[wave];
                session.Tick();
            }

            Assert.That(session.State.Outcome, Is.EqualTo(BattleOutcome.Victory),
                DescribeWaveState(session));
            Assert.That(session.State.WavePhase, Is.EqualTo(WavePhase.Completed));
            Assert.That(session.State.SpawnedEnemyCount, Is.EqualTo(7));
            Assert.That(session.State.SettledEnemyCount, Is.EqualTo(7));
        }

        [Test]
        public void LethalAttackOnLastEnemy_StartsRestOnThatSameTick()
        {
            BattleSession session = AdvanceToActiveWave(0);
            TickUntil(session, state => state.CurrentWaveSpawnedCount == 2, 60);
            session.ApplyDamageForTests(0, 999);

            Assert.That(session.TryQueueDeploy(
                session.Rules.DeploymentCell, GridDirection.West), Is.True);
            session.Tick();

            BattleEnemy last = session.State.Enemies[1];
            session.SetProgressForTests(last.Sequence, session.Rules.DeploymentNodeIndex, 0.0);
            session.BlockForTests(last.Sequence);
            last.HP = session.Rules.AttackDamage;
            session.State.Pathfinder.SetNextAttackTick(session.State.CurrentTick + 1);

            IReadOnlyList<BattlePresentationResult> results = session.Tick();

            Assert.That(results.Any(result =>
                result.Kind == BattlePresentationResultKind.EnemyDied), Is.True);
            Assert.That(session.State.WavePhase, Is.EqualTo(WavePhase.Resting));
            Assert.That(session.State.CurrentWaveIndex, Is.EqualTo(1));
            Assert.That(session.State.RemainingPhaseTicks, Is.EqualTo(90));
            Assert.That(session.State.CurrentWaveSpawnedCount, Is.Zero);
            Assert.That(session.State.CurrentWaveSettledCount, Is.Zero);
        }

        [Test]
        public void LifeZero_TakesPriorityOverRestOnTheLastLeakTick()
        {
            BattleSession session = AdvanceToActiveWave(0);
            TickUntil(session, state => state.CurrentWaveSpawnedCount == 2, 60);
            session.ApplyDamageForTests(0, 999);
            session.State.Life = 1;

            BattleEnemy last = session.State.Enemies[1];
            session.SetProgressForTests(last.Sequence, 4, 6.74);

            IReadOnlyList<BattlePresentationResult> results = session.Tick();

            Assert.That(results.Any(result =>
                result.Kind == BattlePresentationResultKind.EnemyLeaked), Is.True);
            Assert.That(results.Any(result =>
                result.Kind == BattlePresentationResultKind.BattleEnded &&
                result.Outcome == BattleOutcome.Defeat), Is.True);
            Assert.That(session.State.Life, Is.Zero);
            Assert.That(session.State.Outcome, Is.EqualTo(BattleOutcome.Defeat));
            Assert.That(session.State.WavePhase, Is.EqualTo(WavePhase.Active));
        }

        [Test]
        public void WaveAndGlobalCounters_StayInRangeAndEveryScheduledEnemyHasOneWave()
        {
            BattleSession session = new BattleSession(CreateRules());

            while (session.State.Outcome == BattleOutcome.Running &&
                   session.State.CurrentTick < 1200)
                session.Tick();

            Assert.That(session.State.Outcome, Is.EqualTo(BattleOutcome.Defeat));
            Assert.That(session.State.SpawnedEnemyCount,
                Is.InRange(0, session.Rules.EnemyCount));
            Assert.That(session.State.SettledEnemyCount,
                Is.InRange(0, session.Rules.EnemyCount));
            Assert.That(session.State.SettledEnemyCount,
                Is.LessThanOrEqualTo(session.State.SpawnedEnemyCount));
            foreach (BattleEnemy enemy in session.State.Enemies)
                Assert.That(enemy.WaveIndex, Is.InRange(0, session.Rules.Waves.Count - 1));
        }

        private static BattlePath CreatePath() => new BattlePath("wave-rhythm", new[]
        {
            PathNode.Move(new Float2(-6f, -0.75f)),
            PathNode.Move(new Float2(-1.5f, -0.75f)),
            PathNode.Stop(new Float2(-1.5f, -0.75f), 1f),
            PathNode.Move(new Float2(-0.75f, -0.75f)),
            PathNode.Move(new Float2(-0.75f, 0.75f)),
            PathNode.Move(new Float2(6f, 0.75f))
        });

        private static BattleRules CreateRules() => BattleRules.CreatePrototype(CreatePath());

        private static BattleSession AdvanceToActiveWave(int expectedWaveIndex)
        {
            var session = new BattleSession(CreateRules());
            TickUntil(session,
                state => state.WavePhase == WavePhase.Active &&
                         state.CurrentWaveIndex == expectedWaveIndex,
                400);
            return session;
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

            Assert.That(condition(session.State), Is.True, DescribeWaveState(session));
        }

        private static string DescribeWaveState(BattleSession session) =>
            $"tick={session.State.CurrentTick}, phase={session.State.WavePhase}, " +
            $"wave={session.State.CurrentWaveIndex}, remaining={session.State.RemainingPhaseTicks}, " +
            $"waveSpawned={session.State.CurrentWaveSpawnedCount}, " +
            $"waveSettled={session.State.CurrentWaveSettledCount}, " +
            $"nextSpawn={session.State.NextWaveSpawnTick?.ToString() ?? "none"}, " +
            $"spawned={session.State.SpawnedEnemyCount}, " +
            $"settled={session.State.SettledEnemyCount}, life={session.State.Life}, " +
            $"outcome={session.State.Outcome}";
    }
}
