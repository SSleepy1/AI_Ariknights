using System;
using System.Collections.Generic;
using System.Linq;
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
    }
}
