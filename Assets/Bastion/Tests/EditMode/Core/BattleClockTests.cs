using System;
using Bastion.Core.Time;
using NUnit.Framework;

namespace Bastion.Tests.EditMode.Core
{
    public sealed class BattleClockTests
    {
        [Test]
        public void Advance_ProducesThirtyTicksPerSecond()
        {
            var clock = new BattleClock(30, maxTicksPerAdvance: 120);

            int ticks = clock.Advance(1.0);

            Assert.That(ticks, Is.EqualTo(30));
            Assert.That(clock.Tick, Is.EqualTo(30));
        }

        [Test]
        public void Advance_AccumulatesFractionalFrameTime()
        {
            var clock = new BattleClock(30);

            Assert.That(clock.Advance(0.01), Is.EqualTo(0));
            Assert.That(clock.Advance(0.01), Is.EqualTo(0));
            Assert.That(clock.Advance(0.02), Is.EqualTo(1));
        }

        [TestCase(BattleTimeScale.Tactical, 15)]
        [TestCase(BattleTimeScale.Normal, 30)]
        [TestCase(BattleTimeScale.Fast, 60)]
        public void Advance_UsesSelectedScale(BattleTimeScale scale, int expectedTicks)
        {
            var clock = new BattleClock(30, maxTicksPerAdvance: 120);
            clock.SetScale(scale);

            Assert.That(clock.Advance(1.0), Is.EqualTo(expectedTicks));
        }

        [Test]
        public void State_ReportsSelectedScaleAndPause()
        {
            var clock = new BattleClock(30);
            Assert.That(clock.Scale, Is.EqualTo(BattleTimeScale.Normal));
            Assert.That(clock.IsPaused, Is.False);

            clock.SetScale(BattleTimeScale.Fast);
            clock.SetPaused(true);

            Assert.That(clock.Scale, Is.EqualTo(BattleTimeScale.Fast));
            Assert.That(clock.IsPaused, Is.True);
        }

        [Test]
        public void SetScale_InvalidValueThrowsWithoutChangingSelectedScale()
        {
            var clock = new BattleClock(30);
            clock.SetScale(BattleTimeScale.Fast);

            Assert.Throws<ArgumentOutOfRangeException>(() =>
                clock.SetScale((BattleTimeScale)int.MaxValue));

            Assert.That(clock.Scale, Is.EqualTo(BattleTimeScale.Fast));
        }

        [Test]
        public void Reset_RestoresFreshBattleDefaults()
        {
            var clock = new BattleClock(30, maxTicksPerAdvance: 120);
            clock.SetScale(BattleTimeScale.Fast);
            clock.Advance(0.04);
            clock.SetPaused(true);

            clock.Reset();

            Assert.That(clock.Tick, Is.Zero);
            Assert.That(clock.PendingSeconds, Is.Zero);
            Assert.That(clock.Scale, Is.EqualTo(BattleTimeScale.Normal));
            Assert.That(clock.IsPaused, Is.False);
            Assert.That(clock.Advance(1.0 / 30.0), Is.EqualTo(1));
        }

        [Test]
        public void Advance_WhilePausedProducesNoTicksAndDoesNotAccumulate()
        {
            var clock = new BattleClock(30);
            clock.SetPaused(true);

            Assert.That(clock.Advance(2.0), Is.EqualTo(0));
            clock.SetPaused(false);
            Assert.That(clock.Advance(1.0 / 30.0), Is.EqualTo(1));
        }

        [Test]
        public void Advance_RejectsNegativeDelta()
        {
            var clock = new BattleClock(30);

            Assert.Throws<ArgumentOutOfRangeException>(() => clock.Advance(-0.1));
        }

        [TestCase(double.NaN)]
        [TestCase(double.PositiveInfinity)]
        [TestCase(double.NegativeInfinity)]
        public void Advance_RejectsNonFiniteDelta(double delta)
        {
            var clock = new BattleClock(30);

            Assert.Throws<ArgumentOutOfRangeException>(() => clock.Advance(delta));
        }

        [Test]
        public void Advance_HugeFiniteDeltaRemainsCappedAndMonotonic()
        {
            var clock = new BattleClock(30, maxTicksPerAdvance: 8);

            Assert.That(clock.Advance(double.MaxValue), Is.EqualTo(8));
            Assert.That(clock.Tick, Is.EqualTo(8));
            Assert.That(clock.PendingSeconds, Is.GreaterThanOrEqualTo(0.0));
            Assert.That(clock.PendingSeconds, Is.LessThan(clock.TickDuration));
            Assert.That(clock.Advance(clock.TickDuration), Is.EqualTo(1));
            Assert.That(clock.Tick, Is.EqualTo(9));
        }

        [Test]
        public void Advance_AtLimitPreservesFractionalRemainder()
        {
            var clock = new BattleClock(30, maxTicksPerAdvance: 8);
            double halfTick = 0.5 * clock.TickDuration;

            Assert.That(clock.Advance(8.5 * clock.TickDuration), Is.EqualTo(8));
            Assert.That(clock.Tick, Is.EqualTo(8));
            Assert.That(clock.PendingSeconds, Is.EqualTo(halfTick).Within(1e-12));
            Assert.That(clock.PendingSeconds, Is.GreaterThanOrEqualTo(0.0));
            Assert.That(clock.PendingSeconds, Is.LessThan(clock.TickDuration));
            Assert.That(clock.Advance(halfTick), Is.EqualTo(1));
            Assert.That(clock.Tick, Is.EqualTo(9));
        }

        [Test]
        public void Advance_BeyondLimitDropsBacklog()
        {
            var clock = new BattleClock(30, maxTicksPerAdvance: 8);

            Assert.That(clock.Advance(9.5 * clock.TickDuration), Is.EqualTo(8));
            Assert.That(clock.Tick, Is.EqualTo(8));
            Assert.That(clock.PendingSeconds, Is.EqualTo(0.0));
        }

        [Test]
        public void Advance_DoesNotTickBeforeBoundaryOrCreateNegativeRemainder()
        {
            var clock = new BattleClock(30, maxTicksPerAdvance: 120);

            Assert.That(clock.Advance(clock.TickDuration - 1e-10), Is.EqualTo(0));
            Assert.That(clock.PendingSeconds, Is.GreaterThanOrEqualTo(0.0));
            Assert.That(clock.Advance(1e-10), Is.EqualTo(1));
            Assert.That(clock.PendingSeconds, Is.GreaterThanOrEqualTo(0.0));
            Assert.That(clock.PendingSeconds, Is.LessThan(clock.TickDuration));
        }

        [Test]
        public void Advance_CapsTicksToPreventSpiralOfDeath()
        {
            var clock = new BattleClock(30, maxTicksPerAdvance: 8);

            Assert.That(clock.Advance(1.0), Is.EqualTo(8));
            Assert.That(clock.PendingSeconds, Is.LessThan(clock.TickDuration));
        }
    }
}
