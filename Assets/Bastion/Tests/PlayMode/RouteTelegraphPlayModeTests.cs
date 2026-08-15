using System.Collections.Generic;
using System.Reflection;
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
        public void LargeFirstFrameDelta_DoesNotFinishWhilePreparationTicksAreUnchanged()
        {
            using (TelegraphFixture fixture = CreateFixture())
            {
                fixture.View.AdvancePresentation(10f);

                Assert.That(fixture.Session.State.WavePhase, Is.EqualTo(WavePhase.Preparing));
                Assert.That(fixture.Session.State.RemainingPhaseTicks,
                    Is.EqualTo(fixture.Session.Rules.InitialPreparationTicks));
                Assert.That(fixture.View.NormalizedProgress, Is.Zero);
                Assert.That(fixture.View.IsVisible, Is.True);
            }
        }

        [Test]
        public void Bind_PreparingStartsHiddenUntilFirstStateProjection()
        {
            using (TelegraphFixture fixture = CreateFixture())
            {
                Assert.That(fixture.View.IsVisible, Is.False);
                Assert.That(fixture.View.NormalizedProgress, Is.Zero);

                fixture.View.AdvancePresentation(1f);

                Assert.That(fixture.View.NormalizedProgress, Is.Zero);
                Assert.That(fixture.View.IsVisible, Is.True);
                Assert.That(fixture.BaseLine.enabled, Is.True);
                Assert.That(fixture.PulseLine.enabled, Is.False);
            }
        }

        [Test]
        public void Bind_LegacyLineConfigurationIsMadeVisibleOnBattlefield()
        {
            using (TelegraphFixture fixture = CreateFixture())
            {
                Assert.That(fixture.BaseLine.alignment,
                    Is.EqualTo(LineAlignment.TransformZ));
                Assert.That(fixture.PulseLine.alignment,
                    Is.EqualTo(LineAlignment.TransformZ));
                Assert.That(Vector3.Dot(fixture.BaseLine.transform.forward, Vector3.up),
                    Is.LessThan(-0.999f));
                Assert.That(Vector3.Dot(fixture.PulseLine.transform.forward, Vector3.up),
                    Is.LessThan(-0.999f));

                float baseYOffset = GetField<float>(fixture.View, "baseYOffset");
                float pulseYOffset = GetField<float>(fixture.View, "pulseYOffset");
                Assert.That(baseYOffset, Is.GreaterThanOrEqualTo(0.20f));
                Assert.That(pulseYOffset, Is.GreaterThanOrEqualTo(baseYOffset + 0.02f));
            }
        }

        [Test]
        public void RemainingTicks_DrawHoldFadeUsesSeventyFifteenFifteenTimeline()
        {
            using (TelegraphFixture fixture = CreateFixture())
            {
                fixture.Session.State.RemainingPhaseTicks = 27;
                fixture.View.AdvancePresentation(100f);
                Assert.That(fixture.View.NormalizedProgress, Is.EqualTo(0.7f).Within(0.001f));
                Assert.That(fixture.BaseLine.startColor.a, Is.GreaterThan(0f));
                Assert.That(fixture.PulseLine.startColor.a,
                    Is.GreaterThan(fixture.BaseLine.startColor.a));

                fixture.Session.State.RemainingPhaseTicks = 14;
                fixture.View.AdvancePresentation(0f);
                Assert.That(fixture.View.NormalizedProgress, Is.LessThan(0.85f));
                Assert.That(fixture.BaseLine.startColor.a, Is.GreaterThan(0f));
                Assert.That(fixture.PulseLine.startColor.a,
                    Is.GreaterThan(fixture.BaseLine.startColor.a));
                float holdAlpha = fixture.BaseLine.startColor.a;

                fixture.Session.State.RemainingPhaseTicks = 13;
                fixture.View.AdvancePresentation(0f);
                Assert.That(fixture.View.NormalizedProgress, Is.GreaterThan(0.85f));
                Assert.That(fixture.BaseLine.startColor.a, Is.LessThan(holdAlpha));

                fixture.Session.State.RemainingPhaseTicks = 0;
                fixture.View.AdvancePresentation(0f);
                Assert.That(fixture.View.NormalizedProgress, Is.EqualTo(1f).Within(0.001f));
                Assert.That(fixture.BaseLine.startColor.a, Is.EqualTo(0f).Within(0.02f));
                Assert.That(fixture.PulseLine.startColor.a, Is.EqualTo(0f).Within(0.02f));
            }
        }

        [Test]
        public void RemainingTicks_ShowFullBaseAndMoveShortPulseFromEntryTowardGoal()
        {
            using (TelegraphFixture fixture = CreateFixture())
            {
                fixture.Session.State.RemainingPhaseTicks = 81;
                fixture.View.AdvancePresentation(100f);

                Assert.That(fixture.BaseLine.enabled, Is.True);
                Assert.That(fixture.BaseLine.positionCount, Is.GreaterThanOrEqualTo(2));
                Vector3 baseStart = fixture.BaseLine.GetPosition(0);
                Vector3 baseEnd = fixture.BaseLine.GetPosition(
                    fixture.BaseLine.positionCount - 1);
                Assert.That(baseStart.x, Is.LessThan(baseEnd.x));

                Assert.That(fixture.PulseLine.enabled, Is.True);
                Assert.That(fixture.PulseLine.positionCount, Is.GreaterThanOrEqualTo(2));
                Vector3 firstHead = fixture.PulseLine.GetPosition(
                    fixture.PulseLine.positionCount - 1);
                Assert.That(Vector3.Distance(fixture.PulseLine.GetPosition(0), firstHead),
                    Is.LessThanOrEqualTo(1.5f));

                fixture.Session.State.RemainingPhaseTicks = 72;
                fixture.View.AdvancePresentation(0f);
                Vector3 secondHead = fixture.PulseLine.GetPosition(
                    fixture.PulseLine.positionCount - 1);
                Assert.That(Vector3.Distance(baseStart, secondHead),
                    Is.GreaterThan(Vector3.Distance(baseStart, firstHead)));
                Assert.That(Vector3.Distance(secondHead, baseEnd),
                    Is.LessThan(Vector3.Distance(firstHead, baseEnd)));
            }
        }

        [Test]
        public void Advance_UnchangedTicksFreezeAndDomainTickChangeAdvances()
        {
            using (TelegraphFixture fixture = CreateFixture())
            {
                fixture.Runner.SetPaused(true);
                fixture.View.AdvancePresentation(100f);
                Assert.That(fixture.View.NormalizedProgress, Is.Zero);

                fixture.Runner.SetPaused(false);
                fixture.Session.State.RemainingPhaseTicks = 60;
                fixture.View.AdvancePresentation(0f);
                float projected = fixture.View.NormalizedProgress;

                fixture.View.AdvancePresentation(100f);
                Assert.That(fixture.View.NormalizedProgress, Is.EqualTo(projected));

                fixture.Session.Tick();
                fixture.View.AdvancePresentation(0f);
                Assert.That(fixture.View.NormalizedProgress, Is.GreaterThan(projected));
            }
        }

        [Test]
        public void PhaseChange_RestingResetsOnceAndActiveHidesImmediately()
        {
            using (TelegraphFixture fixture = CreateFixture())
            {
                fixture.Session.State.RemainingPhaseTicks = 60;
                fixture.View.AdvancePresentation(1f);
                Assert.That(fixture.View.NormalizedProgress, Is.GreaterThan(0f));

                fixture.Session.State.WavePhase = WavePhase.Resting;
                fixture.Session.State.CurrentWaveIndex = 1;
                fixture.Session.State.RemainingPhaseTicks =
                    fixture.Session.Rules.InterWaveRestTicks;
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
                fixture.Session.State.RemainingPhaseTicks = 60;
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
                fixture.Session.State.RemainingPhaseTicks = 60;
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
                LevelTestSessionFactory.CreateRules(LevelTestSessionFactory.CanonicalMap()));
            var view = root.AddComponent<RouteTelegraphView>();
            LineRenderer baseLine = CreateLine("RouteBase", root.transform);
            LineRenderer pulseLine = CreateLine("RoutePulse", root.transform);
            SetField(view, "baseLineRenderer", baseLine);
            SetField(view, "pulseLineRenderer", pulseLine);
            SetField(view, "baseYOffset", 0.08f);
            SetField(view, "pulseYOffset", 0.12f);
            view.Bind(session, runner);
            return new TelegraphFixture(root, runner, session, view, baseLine, pulseLine);
        }

        private static LineRenderer CreateLine(string name, Transform parent)
        {
            var lineObject = new GameObject(name);
            lineObject.transform.SetParent(parent, false);
            LineRenderer line = lineObject.AddComponent<LineRenderer>();
            line.useWorldSpace = true;
            return line;
        }

        private static void SetField<T>(object target, string name, T value)
        {
            FieldInfo field = target.GetType().GetField(name,
                BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.That(field, Is.Not.Null, $"Missing layered route field {name}");
            field.SetValue(target, value);
        }

        private static T GetField<T>(object target, string name)
        {
            FieldInfo field = target.GetType().GetField(name,
                BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.That(field, Is.Not.Null, $"Missing layered route field {name}");
            return (T)field.GetValue(target);
        }

        private sealed class TelegraphFixture : System.IDisposable
        {
            public TelegraphFixture(GameObject root, BattleRunner runner,
                BattleSession session, RouteTelegraphView view,
                LineRenderer baseLine, LineRenderer pulseLine)
            {
                Root = root;
                Runner = runner;
                Session = session;
                View = view;
                BaseLine = baseLine;
                PulseLine = pulseLine;
            }

            public GameObject Root { get; }
            public BattleRunner Runner { get; }
            public BattleSession Session { get; }
            public RouteTelegraphView View { get; }
            public LineRenderer BaseLine { get; }
            public LineRenderer PulseLine { get; }

            public void Dispose() => Object.DestroyImmediate(Root);
        }
    }
}
