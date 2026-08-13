using System;
using System.Linq;
using System.Reflection;
using Bastion.Core.Math;
using Bastion.Gameplay.Battle;
using Bastion.Gameplay.Pathing;
using Bastion.Runtime.Battle;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace Bastion.Tests.PlayMode
{
    public sealed class WaveRhythmPlayModeTests
    {
        [Test]
        public void Hud_MapsPreparingActiveRestingAndCompletedFromDomainState()
        {
            using (HudFixture fixture = CreateHudFixture())
            {
                BattleSession session = fixture.Session;
                fixture.Refresh();
                Assert.That(fixture.Title.text, Is.EqualTo("\u7b2c 1 / 3 \u6ce2"));
                Assert.That(fixture.Detail.text, Is.EqualTo("\u51c6\u5907 3.0s"));

                session.State.RemainingPhaseTicks = 72;
                fixture.Refresh();
                Assert.That(fixture.Detail.text, Is.EqualTo("\u51c6\u5907 2.4s"));

                session.State.WavePhase = WavePhase.Active;
                session.State.CurrentWaveIndex = 1;
                session.State.CurrentWaveSettledCount = 0;
                fixture.Refresh();
                Assert.That(fixture.Title.text, Is.EqualTo("\u7b2c 2 / 3 \u6ce2"));
                Assert.That(fixture.Detail.text, Is.EqualTo("\u672c\u6ce2\u5269\u4f59 2"));

                session.State.WavePhase = WavePhase.Resting;
                session.State.CurrentWaveIndex = 2;
                session.State.RemainingPhaseTicks = 72;
                fixture.Refresh();
                Assert.That(fixture.Title.text, Is.EqualTo("\u7b2c 3 / 3 \u6ce2"));
                Assert.That(fixture.Detail.text, Is.EqualTo("\u4f11\u6574 2.4s"));

                session.State.WavePhase = WavePhase.Completed;
                fixture.Refresh();
                Assert.That(fixture.Detail.text, Is.EqualTo("\u5168\u90e8\u5b8c\u6210"));
            }
        }

        [Test]
        public void Hud_ActiveRemainingIncludesEnemiesNotYetSpawned()
        {
            using (HudFixture fixture = CreateHudFixture())
            {
                BattleSession session = fixture.Session;
                session.State.WavePhase = WavePhase.Active;
                session.State.CurrentWaveIndex = 0;
                session.State.CurrentWaveSpawnedCount = 0;
                session.State.CurrentWaveSettledCount = 0;
                fixture.Refresh();
                Assert.That(fixture.Detail.text, Is.EqualTo("\u672c\u6ce2\u5269\u4f59 2"));

                session.State.CurrentWaveSettledCount = 1;
                fixture.Refresh();
                Assert.That(fixture.Detail.text, Is.EqualTo("\u672c\u6ce2\u5269\u4f59 1"));
            }
        }

        [Test]
        public void Hud_ColorsCompletedCurrentAndFutureSegments()
        {
            using (HudFixture fixture = CreateHudFixture())
            {
                BattleSession session = fixture.Session;
                session.State.WavePhase = WavePhase.Active;
                session.State.CurrentWaveIndex = 1;
                fixture.Refresh();

                Assert.That(fixture.Segments[0].color,
                    Is.EqualTo(new Color(0.32f, 0.84f, 0.88f, 1f)));
                Assert.That(fixture.Segments[1].color,
                    Is.EqualTo(new Color(1f, 0.55f, 0.2f, 1f)));
                Assert.That(fixture.Segments[2].color,
                    Is.EqualTo(new Color(0.24f, 0.27f, 0.30f, 1f)));
            }
        }

        [Test]
        public void IsConfigured_RejectsMissingDuplicateWrongCountOrWrongParentWaveReferences()
        {
            using (HudFixture fixture = CreateHudFixture())
            {
                Assert.That(fixture.Hud.IsConfigured, Is.True);

                FieldInfo titleField = typeof(BattleHudPresenter).GetField(
                    "waveTitleLabel", BindingFlags.Instance | BindingFlags.NonPublic);
                FieldInfo detailField = typeof(BattleHudPresenter).GetField(
                    "waveDetailLabel", BindingFlags.Instance | BindingFlags.NonPublic);
                FieldInfo segmentsField = typeof(BattleHudPresenter).GetField(
                    "waveSegments", BindingFlags.Instance | BindingFlags.NonPublic);

                titleField.SetValue(fixture.Hud, null);
                Assert.That(fixture.Hud.IsConfigured, Is.False);
                titleField.SetValue(fixture.Hud, fixture.Title);
                Assert.That(fixture.Hud.IsConfigured, Is.True);

                detailField.SetValue(fixture.Hud, null);
                Assert.That(fixture.Hud.IsConfigured, Is.False);
                detailField.SetValue(fixture.Hud, fixture.Detail);
                Assert.That(fixture.Hud.IsConfigured, Is.True);

                Image[] originalSegments = fixture.Segments;
                segmentsField.SetValue(fixture.Hud, new Image[2]);
                Assert.That(fixture.Hud.IsConfigured, Is.False);
                segmentsField.SetValue(fixture.Hud, originalSegments);
                Assert.That(fixture.Hud.IsConfigured, Is.True);

                segmentsField.SetValue(fixture.Hud, new[]
                    { originalSegments[0], originalSegments[0], originalSegments[2] });
                Assert.That(fixture.Hud.IsConfigured, Is.False);
                segmentsField.SetValue(fixture.Hud, originalSegments);
                Assert.That(fixture.Hud.IsConfigured, Is.True);

                GameObject stray = new GameObject("StrayParent");
                Transform originalParent = fixture.Title.transform.parent;
                fixture.Title.transform.SetParent(stray.transform, false);
                Assert.That(fixture.Hud.IsConfigured, Is.False);
                fixture.Title.transform.SetParent(originalParent, false);
                Object.DestroyImmediate(stray);
                Assert.That(fixture.Hud.IsConfigured, Is.True);
            }
        }

        private static HudFixture CreateHudFixture()
        {
            GameObject root = new GameObject("WaveHudFixture");
            root.SetActive(false);
            var hud = root.AddComponent<BattleHudPresenter>();
            var input = root.AddComponent<DeploymentInputController>();
            input.enabled = false;

            Transform hudRoot = new GameObject("HUD").transform;
            hudRoot.SetParent(root.transform, false);
            Transform waveRoot = new GameObject("WaveStatus").transform;
            waveRoot.SetParent(hudRoot, false);
            Text title = CreateText("WaveTitle", waveRoot);
            Text detail = CreateText("WaveDetail", waveRoot);
            Image[] segments = Enumerable.Range(1, 3)
                .Select(index => CreateImage("WaveSegment_" + index, waveRoot))
                .ToArray();

            GameObject operatorDetail = CreateObject("OperatorDetail", root.transform);
            SetField(hud, "lifeLabel", CreateText("Life", root.transform));
            SetField(hud, "progressLabel", CreateText("Progress", root.transform));
            SetField(hud, "commandPointsLabel", CreateText("CP", root.transform));
            SetField(hud, "deploymentCostLabel", CreateText("Cost", root.transform));
            SetField(hud, "cardStatusLabel", CreateText("CardStatus", root.transform));
            SetField(hud, "cardButton", CreateButton("Card", root.transform));
            SetField(hud, "retreatButton", CreateButton("Retreat", root.transform));
            SetField(hud, "closeDetailButton", CreateButton("Close", root.transform));
            SetField(hud, "dismissDetailButton", CreateButton("Dismiss", root.transform));
            SetField(hud, "operatorDetail", operatorDetail);
            SetField(hud, "cardSelection", CreateObject("Selection", root.transform));
            SetField(hud, "detailNameLabel", CreateText("Name", root.transform));
            SetField(hud, "detailStatusLabel", CreateText("Status", root.transform));
            SetField(hud, "detailCostLabel", CreateText("DetailCost", root.transform));
            SetField(hud, "detailHitPointsLabel", CreateText("HP", root.transform));
            SetField(hud, "detailHitPointsFill", CreateImage("HPFill", root.transform));
            SetField(hud, "detailSkillNameLabel", CreateText("SkillName", root.transform));
            SetField(hud, "detailSkillStatusLabel", CreateText("SkillStatus", root.transform));
            SetField(hud, "detailSkillProgressFill", CreateImage("SkillFill", root.transform));
            SetField(hud, "detailSkillButton", CreateButton("Skill", root.transform));
            SetField(hud, "waveTitleLabel", title);
            SetField(hud, "waveDetailLabel", detail);
            SetField(hud, "waveSegments", segments);

            BattleSession session = new BattleSession(CreateRules());
            root.SetActive(true);
            hud.Bind(session, input);
            return new HudFixture(root, hud, session, title, detail, segments);
        }

        private static GameObject CreateObject(string name, Transform parent)
        {
            var value = new GameObject(name);
            value.transform.SetParent(parent, false);
            return value;
        }

        private static Text CreateText(string name, Transform parent)
        {
            Text value = new GameObject(name, typeof(RectTransform),
                typeof(CanvasRenderer), typeof(Text)).GetComponent<Text>();
            value.transform.SetParent(parent, false);
            return value;
        }

        private static Image CreateImage(string name, Transform parent)
        {
            Image value = new GameObject(name, typeof(RectTransform),
                typeof(CanvasRenderer), typeof(Image)).GetComponent<Image>();
            value.transform.SetParent(parent, false);
            return value;
        }

        private static Button CreateButton(string name, Transform parent)
        {
            Button value = new GameObject(name, typeof(RectTransform),
                typeof(CanvasRenderer), typeof(Image), typeof(Button)).GetComponent<Button>();
            value.transform.SetParent(parent, false);
            return value;
        }

        private static void SetField<T>(object target, string name, T value)
        {
            target.GetType().GetField(name,
                BindingFlags.Instance | BindingFlags.NonPublic).SetValue(target, value);
        }

        private static BattleRules CreateRules() => BattleRules.CreatePrototype(new BattlePath(
            "wave-hud", new[]
            {
                PathNode.Move(new Float2(-6f, -0.75f)),
                PathNode.Move(new Float2(-1.5f, -0.75f)),
                PathNode.Stop(new Float2(-1.5f, -0.75f), 1f),
                PathNode.Move(new Float2(-0.75f, -0.75f)),
                PathNode.Move(new Float2(-0.75f, 0.75f)),
                PathNode.Move(new Float2(6f, 0.75f))
            }));

        private sealed class HudFixture : IDisposable
        {
            public HudFixture(GameObject root, BattleHudPresenter hud, BattleSession session,
                Text title, Text detail, Image[] segments)
            {
                Root = root;
                Hud = hud;
                Session = session;
                Title = title;
                Detail = detail;
                Segments = segments;
            }

            public GameObject Root { get; }
            public BattleHudPresenter Hud { get; }
            public BattleSession Session { get; }
            public Text Title { get; }
            public Text Detail { get; }
            public Image[] Segments { get; }

            public void Refresh() => typeof(BattleHudPresenter).GetMethod(
                "Refresh", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(Hud, null);

            public void Dispose() => Object.DestroyImmediate(Root);
        }
    }
}
