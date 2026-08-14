using System.Collections.Generic;
using System.Reflection;
using Bastion.Core.Time;
using Bastion.Gameplay.Battle;
using Bastion.Runtime.Battle;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Bastion.Tests.PlayMode
{
    public sealed class RouteTelegraphPlayModeTests
    {
        [Test]
        public void Bind_PreparingStartsHiddenToGrowingEntryFirstLine()
        {
            using (TelegraphFixture fixture = CreateFixture())
            {
                Assert.That(fixture.View.IsVisible, Is.False);
                Assert.That(fixture.View.NormalizedProgress, Is.Zero);

                fixture.View.AdvancePresentation(1f);

                Assert.That(fixture.View.NormalizedProgress, Is.GreaterThan(0f));
                Assert.That(fixture.View.IsVisible, Is.True);
            }
        }

        [Test]
        public void Advance_DrawHoldFadeUsesSeventyFifteenFifteenTimeline()
        {
            using (TelegraphFixture fixture = CreateFixture())
            {
                fixture.View.AdvancePresentation(2.1f);
                Assert.That(fixture.View.NormalizedProgress, Is.EqualTo(0.7f).Within(0.001f));
                Assert.That(fixture.Line.startColor.a, Is.EqualTo(0.9f).Within(0.02f));

                fixture.View.AdvancePresentation(0.45f);
                Assert.That(fixture.View.NormalizedProgress, Is.EqualTo(0.85f).Within(0.001f));
                Assert.That(fixture.Line.startColor.a, Is.EqualTo(0.9f).Within(0.02f));

                fixture.View.AdvancePresentation(0.45f);
                Assert.That(fixture.View.NormalizedProgress, Is.EqualTo(1f).Within(0.001f));
                Assert.That(fixture.Line.startColor.a, Is.EqualTo(0f).Within(0.02f));
            }
        }

        [Test]
        public void Advance_PauseFreezesAndTacticalNormalFastUseHalfOneTwoScale()
        {
            using (TelegraphFixture fixture = CreateFixture())
            {
                fixture.Runner.SetPaused(true);
                fixture.View.AdvancePresentation(1f);
                Assert.That(fixture.View.NormalizedProgress, Is.Zero);

                fixture.Runner.SetPaused(false);
                fixture.Runner.SetScale(BattleTimeScale.Tactical);
                fixture.View.AdvancePresentation(1f);
                float tactical = fixture.View.NormalizedProgress;
                fixture.View.Unbind();
                fixture.View.Bind(fixture.Session, fixture.Runner);
                fixture.Runner.SetScale(BattleTimeScale.Normal);
                fixture.View.AdvancePresentation(1f);
                float normal = fixture.View.NormalizedProgress;
                fixture.View.Unbind();
                fixture.View.Bind(fixture.Session, fixture.Runner);
                fixture.Runner.SetScale(BattleTimeScale.Fast);
                fixture.View.AdvancePresentation(1f);
                float fast = fixture.View.NormalizedProgress;

                Assert.That(tactical, Is.LessThan(normal));
                Assert.That(normal, Is.LessThan(fast));
            }
        }

        [Test]
        public void PhaseChange_RestingResetsOnceAndActiveHidesImmediately()
        {
            using (TelegraphFixture fixture = CreateFixture())
            {
                fixture.View.AdvancePresentation(1f);
                Assert.That(fixture.View.NormalizedProgress, Is.GreaterThan(0f));

                fixture.Session.State.WavePhase = WavePhase.Resting;
                fixture.Session.State.CurrentWaveIndex = 1;
                fixture.View.AdvancePresentation(0f);
                Assert.That(fixture.View.NormalizedProgress, Is.Zero);
                Assert.That(fixture.View.IsVisible, Is.True);

                fixture.Session.State.WavePhase = WavePhase.Active;
                fixture.View.AdvancePresentation(0f);
                Assert.That(fixture.View.NormalizedProgress, Is.Zero);
                Assert.That(fixture.View.IsVisible, Is.False);
            }
        }

        [Test]
        public void TerminalUnbindDisableAndRetryResetHideAndClearProgress()
        {
            using (TelegraphFixture fixture = CreateFixture())
            {
                fixture.View.AdvancePresentation(1f);
                Assert.That(fixture.View.NormalizedProgress, Is.GreaterThan(0f));

                fixture.Session.State.Outcome = BattleOutcome.Defeat;
                fixture.View.AdvancePresentation(0f);
                Assert.That(fixture.View.IsVisible, Is.False);
                Assert.That(fixture.View.NormalizedProgress, Is.Zero);

                fixture.Session.State.Outcome = BattleOutcome.Running;
                fixture.View.AdvancePresentation(1f);
                fixture.View.Unbind();
                Assert.That(fixture.View.NormalizedProgress, Is.Zero);
                Assert.That(fixture.View.IsVisible, Is.False);
            }
        }

        [Test]
        public void Advance_NeverMutatesWavePathEnemyOrOutcomeState()
        {
            using (TelegraphFixture fixture = CreateFixture())
            {
                long tick = fixture.Session.State.CurrentTick;
                WavePhase phase = fixture.Session.State.WavePhase;
                int remaining = fixture.Session.State.RemainingPhaseTicks;
                BattleOutcome outcome = fixture.Session.State.Outcome;
                int enemies = fixture.Session.State.Enemies.Count;
                int nodeCount = fixture.Session.Rules.Path.NodeCount;

                fixture.View.AdvancePresentation(1f);
                fixture.View.AdvancePresentation(1f);

                Assert.That(fixture.Session.State.CurrentTick, Is.EqualTo(tick));
                Assert.That(fixture.Session.State.WavePhase, Is.EqualTo(phase));
                Assert.That(fixture.Session.State.RemainingPhaseTicks, Is.EqualTo(remaining));
                Assert.That(fixture.Session.State.Outcome, Is.EqualTo(outcome));
                Assert.That(fixture.Session.State.Enemies.Count, Is.EqualTo(enemies));
                Assert.That(fixture.Session.Rules.Path.NodeCount, Is.EqualTo(nodeCount));
            }
        }

        private static TelegraphFixture CreateFixture()
        {
            var root = new GameObject("RouteTelegraphFixture");
            var runner = root.AddComponent<BattleRunner>();
            runner.Initialize(30);
            BattleSession session = new BattleSession(
                BattleRules.CreatePrototype(PrototypeBattleMap.CreatePath()));
            var view = root.AddComponent<RouteTelegraphView>();
            var lineObject = new GameObject("RouteLine");
            lineObject.transform.SetParent(root.transform, false);
            LineRenderer line = lineObject.AddComponent<LineRenderer>();
            line.useWorldSpace = true;
            SetField(view, "lineRenderer", line);
            SetField(view, "yOffset", 0.08f);
            view.Bind(session, runner);
            return new TelegraphFixture(root, runner, session, view, line);
        }

        private static void SetField<T>(object target, string name, T value) =>
            target.GetType().GetField(name,
                BindingFlags.Instance | BindingFlags.NonPublic).SetValue(target, value);

        private sealed class TelegraphFixture : System.IDisposable
        {
            public TelegraphFixture(GameObject root, BattleRunner runner,
                BattleSession session, RouteTelegraphView view, LineRenderer line)
            {
                Root = root;
                Runner = runner;
                Session = session;
                View = view;
                Line = line;
            }

            public GameObject Root { get; }
            public BattleRunner Runner { get; }
            public BattleSession Session { get; }
            public RouteTelegraphView View { get; }
            public LineRenderer Line { get; }

            public void Dispose() => Object.DestroyImmediate(Root);
        }
    }
}
