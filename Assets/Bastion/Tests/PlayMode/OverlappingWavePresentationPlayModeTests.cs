using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Bastion.Core.Grid;
using Bastion.Core.Time;
using Bastion.Gameplay.Battle;
using Bastion.Gameplay.Levels;
using Bastion.Runtime.Battle;
using Bastion.Runtime.Enemies;
using Bastion.Runtime.Levels;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace Bastion.Tests.PlayMode
{
    public sealed class OverlappingWavePresentationPlayModeTests
    {
        [Test]
        public void Hud_PresentsCountdownSpawnProgressAndFinalCleanupForAuthoredWaves()
        {
            using (HudWaveFixture fixture = CreateHudFixture())
            {
                BattleSession session = fixture.Session;
                fixture.Refresh();
                Assert.That(fixture.Title.text, Is.EqualTo("波次 1 / 2"));
                Assert.That(fixture.Detail.text, Is.EqualTo("下一波 1.0s"));

                session.State.WavePhase = WavePhase.Active;
                session.State.WaveRecords[0].SpawnedCount = 1;
                fixture.Refresh();
                Assert.That(fixture.Detail.text, Is.EqualTo("正在出怪 1 / 1"));

                session.State.CurrentWaveIndex = 1;
                session.State.WavePhase = WavePhase.Resting;
                session.State.RemainingPhaseTicks = 0;
                fixture.Refresh();
                Assert.That(fixture.Title.text, Is.EqualTo("波次 2 / 2"));
                Assert.That(fixture.Detail.text, Is.EqualTo("下一波 0.0s"));

                session.State.WavePhase = WavePhase.Completed;
                fixture.Refresh();
                Assert.That(fixture.Detail.text, Is.EqualTo("清理剩余敌人"));
            }
        }

        [Test]
        public void Hud_HidesSegmentsBeyondAuthoredWaveCount()
        {
            using (HudWaveFixture fixture = CreateHudFixture())
            {
                fixture.Refresh();
                Assert.That(fixture.Segments[0].gameObject.activeSelf, Is.True);
                Assert.That(fixture.Segments[1].gameObject.activeSelf, Is.True);
                Assert.That(fixture.Segments[2].gameObject.activeSelf, Is.False);
            }
        }

        [Test]
        public void RouteTelegraph_PlaysOnlyFirstWavePreparation()
        {
            using (TelegraphFixture fixture = CreateTelegraphFixture(TwoWaveRules()))
            {
                fixture.Session.State.WavePhase = WavePhase.Preparing;
                fixture.Session.State.CurrentWaveIndex = 0;
                fixture.Session.State.RemainingPhaseTicks = 15;
                fixture.View.AdvancePresentation(0f);
                Assert.That(fixture.View.IsVisible, Is.True);

                fixture.Session.State.WavePhase = WavePhase.Resting;
                fixture.Session.State.CurrentWaveIndex = 1;
                fixture.Session.State.RemainingPhaseTicks = 0;
                fixture.View.AdvancePresentation(0f);
                Assert.That(fixture.View.IsVisible, Is.False);
                Assert.That(fixture.View.NormalizedProgress, Is.Zero);
            }
        }

        [Test]
        public void RouteTelegraph_SkipsZeroDelayFirstWave()
        {
            BattleRules rules = new BattleRules(
                LevelTestSessionFactory.CanonicalMap(),
                new[] { new WaveDefinition(1, 15, 0) });
            using (TelegraphFixture fixture = CreateTelegraphFixture(rules))
            {
                Assert.That(fixture.Session.State.WavePhase, Is.EqualTo(WavePhase.Active));
                fixture.View.AdvancePresentation(0f);
                Assert.That(fixture.View.IsVisible, Is.False);
            }
        }

        [UnityTest]
        public IEnumerator Installer_UsesAuthoredTwoWavesInsteadOfPrototypeFallback()
        {
            GameObject root = new GameObject("TwoWaveInstallerFixture");
            root.SetActive(false);
            BattlePrototypeInstaller installer = root.AddComponent<BattlePrototypeInstaller>();

            LevelDefinitionAsset levelAsset = LevelDefinitionAsset.CreateFromData(TwoWaveData());
            SetField(installer, "levelDefinition", levelAsset);
            SetField(installer, "enemyRoot", new GameObject("EnemyRoot").transform);
            SetField(installer, "agentRoot", new GameObject("AgentRoot").transform);
            SetField(installer, "drifterPrefab", new GameObject("DrifterPrefab"));
            SetField(installer, "pathfinderPrefab", new GameObject("PathfinderPrefab"));
            SetField(installer, "worldY", 0.2f);

            GameObject ui = new GameObject("TwoWaveInstallerUi");
            ui.SetActive(false);
            DeploymentInputController input = ui.AddComponent<DeploymentInputController>();
            BattleHudPresenter hud = ui.AddComponent<BattleHudPresenter>();
            ConfigureHud(hud, ui.transform);
            ConfigureInput(input, ui.transform);
            Camera camera = new GameObject("TwoWaveCamera").AddComponent<Camera>();
            camera.transform.SetParent(ui.transform, false);
            SetField(installer, "hud", hud);
            SetField(installer, "deploymentInput", input);
            SetField(installer, "battleCamera", camera);
            SetField(installer, "controls", CreateConfiguredControls(ui));
            SetField(installer, "routeTelegraph", CreateConfiguredRouteTelegraph(root.transform));

            try
            {
                ui.SetActive(true);
                root.SetActive(true);
                yield return null;

                Assert.That(installer.enabled, Is.True);
                BattleSession session = GetField<BattleSession>(installer, "_session");
                Assert.That(session, Is.Not.Null);
                Assert.That(session.Rules.Waves.Count, Is.EqualTo(2));
                Assert.That(session.Rules.EnemyCount, Is.EqualTo(2));
                Assert.That(session.Rules.Waves[0].StartDelayTicks, Is.EqualTo(30));
                Assert.That(session.Rules.Waves[1].StartDelayTicks, Is.EqualTo(0));
                Assert.That(session.State.RemainingPhaseTicks, Is.EqualTo(30));

                BattleRunner runner = GetField<BattleRunner>(installer, "_runner");
                Assert.That(runner, Is.Not.Null);
                runner.SetScale(BattleTimeScale.Fast);

                float deadline = Time.realtimeSinceStartup + 20f;
                while (session.State.Outcome == BattleOutcome.Running &&
                       Time.realtimeSinceStartup < deadline)
                {
                    yield return null;
                }

                Assert.That(session.State.Outcome, Is.EqualTo(BattleOutcome.Victory),
                    Describe(session));
                Assert.That(session.State.SpawnedEnemyCount, Is.EqualTo(2));
                Assert.That(session.State.SettledEnemyCount, Is.EqualTo(2));
                Assert.That(session.State.WavePhase, Is.EqualTo(WavePhase.Completed));
            }
            finally
            {
                root.SetActive(false);
                ui.SetActive(false);
                Object.DestroyImmediate(root);
                Object.DestroyImmediate(ui);
                Object.DestroyImmediate(levelAsset);
            }
        }

        [Test]
        public void Hud_WaveIndicatorAdaptsToTwoAuthoredWaves()
        {
            using (HudWaveFixture fixture = CreateHudFixture())
            {
                Transform waveStatus = fixture.Segments[0].transform.parent;
                var activeSegments = waveStatus.GetComponentsInChildren<Image>(false)
                    .Where(image => image.gameObject.name.StartsWith("WaveSegment_"))
                    .OrderBy(image => image.transform.GetSiblingIndex())
                    .ToArray();

                Assert.That(activeSegments.Length, Is.EqualTo(2));
                Assert.That(activeSegments[0].rectTransform.sizeDelta.x, Is.EqualTo(200f).Within(0.1f));
                Assert.That(activeSegments[1].rectTransform.sizeDelta.x, Is.EqualTo(200f).Within(0.1f));
                Assert.That(activeSegments[1].rectTransform.anchoredPosition.x,
                    Is.EqualTo(222f).Within(0.1f));
                Assert.That(fixture.Segments[2].gameObject.activeSelf, Is.False);
            }
        }

        [Test]
        public void Hud_WaveIndicatorAdaptsToFourAuthoredWaves()
        {
            using (HudWaveFixture fixture = CreateHudFixture(FourWaveRules()))
            {
                Transform waveStatus = fixture.Segments[0].transform.parent;
                var activeSegments = waveStatus.GetComponentsInChildren<Image>(false)
                    .Where(image => image.gameObject.name.StartsWith("WaveSegment_"))
                    .OrderBy(image => image.transform.GetSiblingIndex())
                    .ToArray();

                Assert.That(activeSegments.Length, Is.EqualTo(4));
                Assert.That(activeSegments.All(image => image.gameObject.activeSelf), Is.True);
                for (int i = 0; i < activeSegments.Length; i++)
                    Assert.That(activeSegments[i].rectTransform.sizeDelta.x, Is.EqualTo(98f).Within(0.1f));
                Assert.That(activeSegments[0].color,
                    Is.EqualTo(new Color(1f, 0.55f, 0.2f, 1f)));
                Assert.That(activeSegments[3].color,
                    Is.EqualTo(new Color(0.24f, 0.27f, 0.30f, 1f)));
            }
        }

        [Test]
        public void Hud_UnbindDestroysGeneratedWaveIndicatorSegments()
        {
            HudWaveFixture fixture = CreateHudFixture(FourWaveRules());
            Transform waveStatus = fixture.Segments[0].transform.parent;
            fixture.Hud.Unbind();

            Assert.That(waveStatus.GetComponentsInChildren<Image>(false)
                .Count(image => image.gameObject.name.StartsWith("WaveSegment_")), Is.EqualTo(3));
            fixture.Dispose();
        }

        private static LevelDefinitionData TwoWaveData()
        {
            LevelDefinitionData canonical = LevelTestSessionFactory.CanonicalData();
            return new LevelDefinitionData(
                "phase2l-two-wave", "2L 双波 8x6", canonical.Width, canonical.Height,
                canonical.Cells, canonical.Route, canonical.Waits,
                new[]
                {
                    new LevelWaveData(30, 1, 15),
                    new LevelWaveData(0, 1, 15)
                });
        }

        private static BattleRules TwoWaveRules() =>
            new BattleRules(
                LevelTestSessionFactory.CanonicalMap(),
                new[]
                {
                    new WaveDefinition(1, 15, 30),
                    new WaveDefinition(1, 15, 0)
                });

        private static BattleRules FourWaveRules() =>
            new BattleRules(
                LevelTestSessionFactory.CanonicalMap(),
                new[]
                {
                    new WaveDefinition(1, 15, 30),
                    new WaveDefinition(1, 15, 60),
                    new WaveDefinition(1, 15, 60),
                    new WaveDefinition(1, 15, 60)
                });

        private static HudWaveFixture CreateHudFixture() => CreateHudFixture(TwoWaveRules());

        private static HudWaveFixture CreateHudFixture(BattleRules rules)
        {
            GameObject root = new GameObject("TwoWaveHudFixture");
            BattleHudPresenter hud = root.AddComponent<BattleHudPresenter>();
            DeploymentInputController input = root.AddComponent<DeploymentInputController>();
            ConfigureHud(hud, root.transform);
            BattleSession session = new BattleSession(rules);
            hud.Bind(session, input);
            return new HudWaveFixture(root, hud, session, input,
                GetField<Text>(hud, "waveTitleLabel"),
                GetField<Text>(hud, "waveDetailLabel"),
                GetField<Image[]>(hud, "waveSegments"));
        }

        private static TelegraphFixture CreateTelegraphFixture(BattleRules rules)
        {
            GameObject root = new GameObject("TwoWaveTelegraphFixture");
            BattleRunner runner = root.AddComponent<BattleRunner>();
            runner.Initialize(30);
            BattleSession session = new BattleSession(rules);
            RouteTelegraphView view = root.AddComponent<RouteTelegraphView>();
            LineRenderer baseLine = CreateLine("Base", root.transform);
            LineRenderer pulseLine = CreateLine("Pulse", root.transform);
            SetField(view, "baseLineRenderer", baseLine);
            SetField(view, "pulseLineRenderer", pulseLine);
            view.Bind(session, runner);
            return new TelegraphFixture(root, runner, session, view);
        }

        private static RouteTelegraphView CreateConfiguredRouteTelegraph(Transform parent)
        {
            GameObject routeObject = new GameObject("RouteTelegraph");
            routeObject.transform.SetParent(parent, false);
            RouteTelegraphView view = routeObject.AddComponent<RouteTelegraphView>();
            SetField(view, "baseLineRenderer", CreateLine("Base", routeObject.transform));
            SetField(view, "pulseLineRenderer", CreateLine("Pulse", routeObject.transform));
            return view;
        }

        private static LineRenderer CreateLine(string name, Transform parent)
        {
            GameObject lineObject = new GameObject(name);
            lineObject.transform.SetParent(parent, false);
            LineRenderer line = lineObject.AddComponent<LineRenderer>();
            line.useWorldSpace = true;
            return line;
        }

        private static void ConfigureInput(DeploymentInputController input, Transform parent)
        {
            Camera camera = new GameObject("InputCamera").AddComponent<Camera>();
            camera.transform.SetParent(parent, false);
            SetField(input, "battleCamera", camera);
            SetField(input, "tileButton", CreateButton("Tile", parent));
            SetField(input, "directionButtons", new[]
            {
                CreateButton("North", parent), CreateButton("East", parent),
                CreateButton("South", parent), CreateButton("West", parent)
            });
            SetField(input, "deploymentTile", new GameObject("DeploymentTile").transform);
            SetField(input, "highlight", new GameObject("Highlight"));
            SetField(input, "rangePreviews", new[]
                { new GameObject("Range0"), new GameObject("Range1") });
        }

        private static void ConfigureHud(BattleHudPresenter hud, Transform parent)
        {
            SetField(hud, "lifeLabel", CreateText("Life", parent));
            SetField(hud, "progressLabel", CreateText("Progress", parent));
            SetField(hud, "commandPointsLabel", CreateText("CP", parent));
            SetField(hud, "deploymentCostLabel", CreateText("Cost", parent));
            SetField(hud, "cardStatusLabel", CreateText("CardStatus", parent));
            SetField(hud, "cardButton", CreateButton("Card", parent));
            SetField(hud, "retreatButton", CreateButton("Retreat", parent));
            SetField(hud, "closeDetailButton", CreateButton("CloseDetail", parent));
            SetField(hud, "dismissDetailButton", CreateButton("DismissDetail", parent));
            SetField(hud, "operatorDetail", new GameObject("OperatorDetail"));
            SetField(hud, "cardSelection", new GameObject("CardSelection"));
            SetField(hud, "detailNameLabel", CreateText("DetailName", parent));
            SetField(hud, "detailStatusLabel", CreateText("DetailStatus", parent));
            SetField(hud, "detailCostLabel", CreateText("DetailCost", parent));
            SetField(hud, "detailHitPointsLabel", CreateText("DetailHP", parent));
            SetField(hud, "detailHitPointsFill", CreateImage("DetailHPFill", parent));
            SetField(hud, "detailSkillNameLabel", CreateText("SkillName", parent));
            SetField(hud, "detailSkillStatusLabel", CreateText("SkillStatus", parent));
            SetField(hud, "detailSkillProgressFill", CreateImage("SkillFill", parent));
            SetField(hud, "detailSkillButton", CreateButton("Skill", parent));

            Transform hudRoot = new GameObject("HUD").transform;
            hudRoot.SetParent(parent, false);
            Transform waveRoot = new GameObject("WaveStatus").transform;
            waveRoot.SetParent(hudRoot, false);
            SetField(hud, "waveTitleLabel", CreateText("WaveTitle", waveRoot));
            SetField(hud, "waveDetailLabel", CreateText("WaveDetail", waveRoot));
            SetField(hud, "waveSegments", new[]
            {
                CreateImage("WaveSegment_1", waveRoot),
                CreateImage("WaveSegment_2", waveRoot),
                CreateImage("WaveSegment_3", waveRoot)
            });
        }

        private static BattleControlPresenter CreateConfiguredControls(GameObject host)
        {
            BattleControlPresenter controls = host.AddComponent<BattleControlPresenter>();
            Transform parent = host.transform;
            SetField(controls, "pauseButton", CreateButton("Pause", parent));
            SetField(controls, "normalButton", CreateButton("Normal", parent));
            SetField(controls, "fastButton", CreateButton("Fast", parent));
            SetField(controls, "normalSelection", new GameObject("NormalSelection"));
            SetField(controls, "fastSelection", new GameObject("FastSelection"));
            SetField(controls, "pauseOverlay", new GameObject("PauseOverlay"));
            SetField(controls, "pauseMenu", new GameObject("PauseMenu"));
            SetField(controls, "retryConfirmation", new GameObject("RetryConfirmation"));
            SetField(controls, "resumeButton", CreateButton("Resume", parent));
            SetField(controls, "openRetryButton", CreateButton("OpenRetry", parent));
            SetField(controls, "backButton", CreateButton("Back", parent));
            SetField(controls, "confirmRetryButton", CreateButton("ConfirmRetry", parent));
            SetField(controls, "outcomeShade", new GameObject("OutcomeShade"));
            SetField(controls, "outcomePanel", new GameObject("OutcomePanel"));
            SetField(controls, "outcomeTitleLabel", CreateText("OutcomeTitle", parent));
            SetField(controls, "outcomeLifeLabel", CreateText("OutcomeLife", parent));
            SetField(controls, "outcomeProgressLabel", CreateText("OutcomeProgress", parent));
            SetField(controls, "againButton", CreateButton("Again", parent));
            return controls;
        }

        private static Button CreateButton(string name, Transform parent)
        {
            Button button = new GameObject(name, typeof(RectTransform),
                typeof(CanvasRenderer), typeof(Image), typeof(Button)).GetComponent<Button>();
            button.transform.SetParent(parent, false);
            return button;
        }

        private static Text CreateText(string name, Transform parent)
        {
            Text text = new GameObject(name, typeof(RectTransform),
                typeof(CanvasRenderer), typeof(Text)).GetComponent<Text>();
            text.transform.SetParent(parent, false);
            return text;
        }

        private static Image CreateImage(string name, Transform parent)
        {
            Image image = new GameObject(name, typeof(RectTransform),
                typeof(CanvasRenderer), typeof(Image)).GetComponent<Image>();
            image.transform.SetParent(parent, false);
            return image;
        }

        private static void SetField<T>(object target, string name, T value)
        {
            target.GetType().GetField(name,
                BindingFlags.Instance | BindingFlags.NonPublic).SetValue(target, value);
        }

        private static T GetField<T>(object target, string name)
        {
            return (T)target.GetType().GetField(name,
                BindingFlags.Instance | BindingFlags.NonPublic).GetValue(target);
        }

        private static string Describe(BattleSession session) =>
            $"tick={session.State.CurrentTick}, phase={session.State.WavePhase}, " +
            $"wave={session.State.CurrentWaveIndex}, spawned={session.State.SpawnedEnemyCount}, " +
            $"settled={session.State.SettledEnemyCount}, life={session.State.Life}, " +
            $"outcome={session.State.Outcome}";

        private sealed class HudWaveFixture : IDisposable
        {
            public HudWaveFixture(GameObject root, BattleHudPresenter hud,
                BattleSession session, DeploymentInputController input,
                Text title, Text detail, Image[] segments)
            {
                Root = root;
                Hud = hud;
                Session = session;
                Input = input;
                Title = title;
                Detail = detail;
                Segments = segments;
            }

            public GameObject Root { get; }
            public BattleHudPresenter Hud { get; }
            public BattleSession Session { get; }
            public DeploymentInputController Input { get; }
            public Text Title { get; }
            public Text Detail { get; }
            public Image[] Segments { get; }

            public void Refresh() => typeof(BattleHudPresenter).GetMethod(
                "Refresh", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(Hud, null);

            public void Dispose()
            {
                Hud.Unbind();
                Object.DestroyImmediate(Root);
            }
        }

        private sealed class TelegraphFixture : IDisposable
        {
            public TelegraphFixture(GameObject root, BattleRunner runner,
                BattleSession session, RouteTelegraphView view)
            {
                Root = root;
                Runner = runner;
                Session = session;
                View = view;
            }

            public GameObject Root { get; }
            public BattleRunner Runner { get; }
            public BattleSession Session { get; }
            public RouteTelegraphView View { get; }

            public void Dispose()
            {
                View.Unbind();
                Object.DestroyImmediate(Root);
            }
        }
    }
}
