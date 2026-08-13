using System;
using System.Collections;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using Bastion.Core.Grid;
using Bastion.Core.Math;
using Bastion.Core.Time;
using Bastion.Gameplay.Battle;
using Bastion.Gameplay.Enemies;
using Bastion.Gameplay.Pathing;
using Bastion.Runtime.Battle;
using Bastion.Runtime.Bootstrap;
using Bastion.Runtime.Enemies;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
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

        [UnityTest]
        public IEnumerator Pause_FreezesWaveTickCountdownCpAndSkillThenResumeContinues()
        {
            using (RunnerFixture fixture = CreateRunnerFixture())
            {
                Assert.That(fixture.Session.TryQueueDeploy(
                    fixture.Session.Rules.DeploymentCell, GridDirection.West), Is.True);
                yield return fixture.WaitUntil(() => fixture.Session.State.CurrentTick >= 5);
                Assert.That(fixture.Session.State.Pathfinder.IsDeployed, Is.True);
                Assert.That(fixture.Session.State.Pathfinder.Skill.Energy, Is.GreaterThan(0));
                fixture.Runner.SetPaused(true);
                long pausedTick = fixture.Session.State.CurrentTick;
                int pausedCountdown = fixture.Session.State.RemainingPhaseTicks;
                int pausedCp = fixture.Session.State.CommandPoints;
                SkillLifecycleState pausedSkill = fixture.Session.State.Pathfinder.Skill.Lifecycle;
                int pausedEnergy = fixture.Session.State.Pathfinder.Skill.Energy;
                int pausedDuration = fixture.Session.State.Pathfinder.Skill.RemainingActiveTicks;
                yield return new WaitForSecondsRealtime(0.1f);
                Assert.That(fixture.Session.State.CurrentTick, Is.EqualTo(pausedTick));
                Assert.That(fixture.Session.State.RemainingPhaseTicks, Is.EqualTo(pausedCountdown));
                Assert.That(fixture.Session.State.CommandPoints, Is.EqualTo(pausedCp));
                Assert.That(fixture.Session.State.Pathfinder.Skill.Lifecycle, Is.EqualTo(pausedSkill));
                Assert.That(fixture.Session.State.Pathfinder.Skill.Energy, Is.EqualTo(pausedEnergy));
                Assert.That(fixture.Session.State.Pathfinder.Skill.RemainingActiveTicks,
                    Is.EqualTo(pausedDuration));

                fixture.Runner.SetPaused(false);
                yield return fixture.WaitUntil(() => fixture.Session.State.CurrentTick > pausedTick);
                Assert.That(fixture.Session.State.RemainingPhaseTicks,
                    Is.LessThan(pausedCountdown));
            }
        }

        [UnityTest]
        public IEnumerator Normal_StartsFirstWaveOnTheNinetiethBattleTick() =>
            AssertFirstWaveStartsOnTickNinety(BattleTimeScale.Normal);

        [UnityTest]
        public IEnumerator Fast_StartsFirstWaveOnTheNinetiethBattleTick() =>
            AssertFirstWaveStartsOnTickNinety(BattleTimeScale.Fast);

        private static RunnerFixture CreateRunnerFixture()
        {
            var root = new GameObject("WaveRunnerFixture");
            BattleRunner runner = root.AddComponent<BattleRunner>();
            runner.Initialize(30);
            return new RunnerFixture(root, runner, new BattleSession(CreateRules()));
        }

        private static IEnumerator AssertFirstWaveStartsOnTickNinety(BattleTimeScale scale)
        {
            GameObject root = new GameObject("WaveScaleFixture");
            BattleRunner runner = root.AddComponent<BattleRunner>();
            runner.Initialize(30);
            BattleSession session = new BattleSession(CreateRules());
            long activeAtTick = -1;
            Action<long, double> handler = (_, __) =>
            {
                session.Tick();
                if (activeAtTick < 0 && session.State.WavePhase == WavePhase.Active)
                    activeAtTick = session.State.CurrentTick;
            };
            runner.Tick += handler;
            try
            {
                runner.SetScale(scale);
                float deadline = Time.realtimeSinceStartup + 6f;
                while (activeAtTick < 0 && Time.realtimeSinceStartup < deadline)
                    yield return null;

                Assert.That(activeAtTick, Is.EqualTo(90), DescribeBattle(runner, session));
                Assert.That(session.State.CurrentWaveSpawnedCount, Is.GreaterThanOrEqualTo(1));
            }
            finally
            {
                runner.Tick -= handler;
                Object.DestroyImmediate(root);
            }
        }

        private static string DescribeBattle(BattleRunner runner, BattleSession session) =>
            $"runnerTick={runner.CurrentTick}, sessionTick={session.State.CurrentTick}, " +
            $"phase={session.State.WavePhase}, wave={session.State.CurrentWaveIndex}, " +
            $"remaining={session.State.RemainingPhaseTicks}, " +
            $"waveSpawned={session.State.CurrentWaveSpawnedCount}, " +
            $"waveSettled={session.State.CurrentWaveSettledCount}, " +
            $"nextSpawn={session.State.NextWaveSpawnTick?.ToString() ?? "none"}, " +
            $"spawned={session.State.SpawnedEnemyCount}, " +
            $"settled={session.State.SettledEnemyCount}, life={session.State.Life}, " +
            $"outcome={session.State.Outcome}";

        [UnityTest]
        public IEnumerator AuthoredBootstrap_ObservesThreeWaveRhythmAndReachesVictory()
        {
            const string screenshotPath = "Assets/Screenshots/phase-2h-wave-rhythm.png";
            foreach (BattlePrototypeInstaller installer in Object.FindObjectsOfType<BattlePrototypeInstaller>())
                Object.Destroy(installer.gameObject);
            foreach (GameBootstrap bootstrap in Object.FindObjectsOfType<GameBootstrap>())
                Object.Destroy(bootstrap.gameObject);
            yield return null;

            SceneManager.LoadScene("Bootstrap", LoadSceneMode.Single);
            float loadDeadline = Time.realtimeSinceStartup + 5f;
            while ((SceneManager.GetActiveScene().name != "BattlePrototype" ||
                    Object.FindObjectOfType<BattlePrototypeInstaller>() == null) &&
                   Time.realtimeSinceStartup < loadDeadline)
                yield return null;

            BattlePrototypeInstaller authoredInstaller =
                Object.FindObjectOfType<BattlePrototypeInstaller>();
            BattleRunner runner = Object.FindObjectOfType<BattleRunner>();
            Assert.That(SceneManager.GetActiveScene().name, Is.EqualTo("BattlePrototype"));
            Assert.That(authoredInstaller, Is.Not.Null);
            Assert.That(authoredInstaller.enabled, Is.True);
            Assert.That(runner, Is.Not.Null);

            BattleSession session = GetField<BattleSession>(authoredInstaller, "_session");
            Assert.That(session, Is.Not.Null);
            Assert.That(session.State.WavePhase, Is.EqualTo(WavePhase.Preparing));
            bool observedPreparing = true;
            runner.SetScale(BattleTimeScale.Fast);
            Assert.That(authoredInstaller.TryDeployForTests(GridDirection.West), Is.True);

            bool observedWave1Active = false;
            bool observedWave2Resting = false;
            bool observedWave2Active = false;
            bool observedWave3Resting = false;
            bool observedWave3Active = false;
            bool observedCompleted = false;
            bool queuedSkill = false;
            bool screenshotRequested = false;
            DateTime screenshotRequestUtc = DateTime.MinValue;

            Canvas canvas = Object.FindObjectOfType<Canvas>();
            Assert.That(canvas, Is.Not.Null);
            Text waveTitle = canvas.transform.Find("HUD/WaveStatus/WaveTitle")?.GetComponent<Text>();
            Text waveDetail = canvas.transform.Find("HUD/WaveStatus/WaveDetail")?.GetComponent<Text>();
            Assert.That(waveTitle, Is.Not.Null);
            Assert.That(waveDetail, Is.Not.Null);

            float deadline = Time.realtimeSinceStartup + 45f;
            while (session.State.Outcome == BattleOutcome.Running &&
                   Time.realtimeSinceStartup < deadline)
            {
                observedWave1Active |= session.State.WavePhase == WavePhase.Active &&
                    session.State.CurrentWaveIndex == 0;
                observedWave2Resting |= session.State.WavePhase == WavePhase.Resting &&
                    session.State.CurrentWaveIndex == 1;
                observedWave2Active |= session.State.WavePhase == WavePhase.Active &&
                    session.State.CurrentWaveIndex == 1;
                observedWave3Resting |= session.State.WavePhase == WavePhase.Resting &&
                    session.State.CurrentWaveIndex == 2;
                observedWave3Active |= session.State.WavePhase == WavePhase.Active &&
                    session.State.CurrentWaveIndex == 2;
                observedCompleted |= session.State.WavePhase == WavePhase.Completed;

                if (!queuedSkill &&
                    session.State.Pathfinder.IsDeployed &&
                    session.State.Pathfinder.Skill.Lifecycle == SkillLifecycleState.Ready &&
                    session.State.Pathfinder.HitPoints < session.State.Pathfinder.MaxHitPoints)
                {
                    queuedSkill = session.TryQueueSkillActivation();
                }

                if (!screenshotRequested &&
                    session.State.WavePhase == WavePhase.Resting &&
                    session.State.CurrentWaveIndex == 1)
                {
                    double expectedSeconds = session.State.RemainingPhaseTicks / 30.0;
                    string expectedTitle = "\u7b2c 2 / 3 \u6ce2";
                    string expectedDetail = "\u4f11\u6574 " +
                        expectedSeconds.ToString("0.0", CultureInfo.InvariantCulture) + "s";
                    Assert.That(waveTitle.text, Is.EqualTo(expectedTitle));
                    Assert.That(waveDetail.text, Is.EqualTo(expectedDetail));
                    screenshotRequestUtc = DateTime.UtcNow;
                    ScreenCapture.CaptureScreenshot(screenshotPath);
                    screenshotRequested = true;
                }

                yield return null;
            }

            observedCompleted |= session.State.WavePhase == WavePhase.Completed;
            Assert.That(session.State.Outcome, Is.EqualTo(BattleOutcome.Victory),
                DescribeBattle(runner, session));
            Assert.That(session.State.WavePhase, Is.EqualTo(WavePhase.Completed));
            Assert.That(session.State.SpawnedEnemyCount, Is.EqualTo(7));
            Assert.That(session.State.SettledEnemyCount, Is.EqualTo(7));
            Assert.That(observedPreparing, Is.True);
            Assert.That(observedWave1Active, Is.True);
            Assert.That(observedWave2Resting, Is.True);
            Assert.That(observedWave2Active, Is.True);
            Assert.That(observedWave3Resting, Is.True);
            Assert.That(observedWave3Active, Is.True);
            Assert.That(observedCompleted, Is.True);
            Assert.That(screenshotRequested, Is.True);

            float screenshotDeadline = Time.realtimeSinceStartup + 3f;
            while ((!File.Exists(screenshotPath) ||
                    File.GetLastWriteTimeUtc(screenshotPath) < screenshotRequestUtc) &&
                   Time.realtimeSinceStartup < screenshotDeadline)
                yield return null;
            Assert.That(File.Exists(screenshotPath), Is.True);
            Assert.That(File.GetLastWriteTimeUtc(screenshotPath),
                Is.GreaterThanOrEqualTo(screenshotRequestUtc));

            Object.Destroy(authoredInstaller.gameObject);
            GameBootstrap cleanupBootstrap = Object.FindObjectOfType<GameBootstrap>();
            if (cleanupBootstrap != null) Object.Destroy(cleanupBootstrap.gameObject);
            yield return null;
        }

        private static T GetField<T>(BattlePrototypeInstaller installer, string name) =>
            (T)typeof(BattlePrototypeInstaller).GetField(name,
                BindingFlags.Instance | BindingFlags.NonPublic).GetValue(installer);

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

        private sealed class RunnerFixture : IDisposable
        {
            private readonly Action<long, double> _tickHandler;

            public RunnerFixture(GameObject root, BattleRunner runner, BattleSession session)
            {
                Root = root;
                Runner = runner;
                Session = session;
                _tickHandler = (_, __) => Session.Tick();
                Runner.Tick += _tickHandler;
            }

            public GameObject Root { get; }
            public BattleRunner Runner { get; }
            public BattleSession Session { get; }

            public IEnumerator WaitUntil(Func<bool> condition)
            {
                float deadline = Time.realtimeSinceStartup + 5f;
                while (!condition() && Time.realtimeSinceStartup < deadline)
                    yield return null;

                Assert.That(condition(), Is.True, DescribeBattle(Runner, Session));
            }

            public void Dispose()
            {
                Runner.Tick -= _tickHandler;
                Object.DestroyImmediate(Root);
            }
        }
    }
}
