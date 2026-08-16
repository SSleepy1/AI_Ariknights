using System;
using System.Collections;
using System.Globalization;
using System.IO;
using System.Reflection;
using Bastion.Core.Grid;
using Bastion.Core.Math;
using Bastion.Core.Time;
using Bastion.Gameplay.Battle;
using Bastion.Gameplay.Pathing;
using Bastion.Runtime.Battle;
using Bastion.Runtime.Bootstrap;
using Bastion.Runtime.Enemies;
using Bastion.Runtime.Levels;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace Bastion.Tests.PlayMode
{
    public sealed class RedeploymentCooldownPlayModeTests
    {
        [UnityTest]
        public IEnumerator RetreatCooldown_KeepsCardInspectableButNeverOpensPlacement()
        {
            using (HudFixture fixture = CreateHudFixture())
            {
                BattleSession session = fixture.Session;
                Assert.That(session.TryQueueDeploy(
                    new GridCoord(3, 2), GridDirection.West), Is.True);
                session.Tick();
                Assert.That(session.TryQueueRetreat(), Is.True);
                session.Tick();
                fixture.Refresh();

                Assert.That(fixture.CardStatus.text, Is.EqualTo("\u518d\u90e8\u7f72\u4e2d 12.0s"));
                Assert.That(fixture.Card.interactable, Is.True);
                fixture.Card.onClick.Invoke();
                Assert.That(fixture.OperatorDetail.activeSelf, Is.True);
                Assert.That(fixture.DetailStatus.text, Is.EqualTo("\u518d\u90e8\u7f72\u4e2d 12.0s"));
                AssertPlacementHidden(fixture);

                fixture.Input.BeginPlacement();
                AssertPlacementHidden(fixture);

                session.Tick();
                fixture.Refresh();
                Assert.That(session.State.Pathfinder.RemainingRedeployTicks, Is.EqualTo(359));
                Assert.That(fixture.CardStatus.text, Is.EqualTo("\u518d\u90e8\u7f72\u4e2d 12.0s"));

                AdvanceUntilRedeployReady(session);
                fixture.Refresh();
                fixture.Hud.CloseDetail();
                fixture.Card.onClick.Invoke();
                Assert.That(fixture.CardStatus.text, Is.EqualTo("\u53ef\u90e8\u7f72"));
                Assert.That(fixture.TileButton.gameObject.activeSelf, Is.True);
            }
            yield return null;
        }

        [UnityTest]
        public IEnumerator DefeatCooldown_ShowsDefeatContextInDetailAndBlocksPlacement()
        {
            using (HudFixture fixture = CreateHudFixture())
            {
                BattleSession session = fixture.Session;
                Assert.That(session.TryQueueDeploy(
                    new GridCoord(3, 2), GridDirection.West), Is.True);
                session.Tick();
                session.State.Pathfinder.TakeDamage(session.State.Pathfinder.HitPoints);
                session.Tick();
                fixture.Refresh();

                Assert.That(fixture.CardStatus.text, Is.EqualTo("\u518d\u90e8\u7f72\u4e2d 12.0s"));
                fixture.Card.onClick.Invoke();
                Assert.That(fixture.DetailStatus.text,
                    Is.EqualTo("\u5df2\u51fb\u5012 / \u518d\u90e8\u7f72\u4e2d 12.0s"));
                AssertPlacementHidden(fixture);
            }
            yield return null;
        }

        [UnityTest]
        public IEnumerator Pause_FreezesDomainAndDisplayedCooldownUntilResume()
        {
            using (HudFixture fixture = CreateHudFixture())
            using (RunnerFixture runner = new RunnerFixture(fixture.Session))
            {
                PrepareCooldown(fixture.Session);
                fixture.Refresh();
                runner.Runner.SetPaused(true);
                long pausedTick = fixture.Session.State.CurrentTick;
                int pausedCooldown = fixture.Session.State.Pathfinder.RemainingRedeployTicks;
                string pausedText = fixture.CardStatus.text;

                yield return new WaitForSecondsRealtime(0.1f);
                fixture.Refresh();

                Assert.That(fixture.Session.State.CurrentTick, Is.EqualTo(pausedTick));
                Assert.That(fixture.Session.State.Pathfinder.RemainingRedeployTicks,
                    Is.EqualTo(pausedCooldown));
                Assert.That(fixture.CardStatus.text, Is.EqualTo(pausedText));

                runner.Runner.SetPaused(false);
                yield return runner.WaitUntil(() =>
                    fixture.Session.State.Pathfinder.RemainingRedeployTicks <
                    pausedCooldown - 30);
                fixture.Refresh();
                Assert.That(fixture.CardStatus.text, Is.Not.EqualTo(pausedText));
            }
        }

        [UnityTest]
        public IEnumerator NormalAndFast_ConsumeTheSameThreeHundredSixtyTicksAndFastFinishesFirst()
        {
            using (RunnerFixture normal = CreateCooldownRunner(BattleTimeScale.Normal))
            using (RunnerFixture fast = CreateCooldownRunner(BattleTimeScale.Fast))
            {
                long normalStartTick = normal.Session.State.CurrentTick;
                long fastStartTick = fast.Session.State.CurrentTick;
                float deadline = Time.realtimeSinceStartup + 15f;

                while ((normal.RedeployFinishedAt < 0f || fast.RedeployFinishedAt < 0f) &&
                       Time.realtimeSinceStartup < deadline)
                    yield return null;

                Assert.That(normal.RedeployFinishedAt, Is.GreaterThanOrEqualTo(0f), normal.Describe());
                Assert.That(fast.RedeployFinishedAt, Is.GreaterThanOrEqualTo(0f), fast.Describe());
                Assert.That(normal.RedeployFinishedTick - normalStartTick, Is.EqualTo(360));
                Assert.That(fast.RedeployFinishedTick - fastStartTick, Is.EqualTo(360));
                Assert.That(fast.RedeployFinishedAt, Is.LessThan(normal.RedeployFinishedAt));
            }
        }

        [UnityTest]
        public IEnumerator DefaultAuthoredBattle_RetreatCooldownRedeploySequence_ReachesTerminalState()
        {
            foreach (BattlePrototypeInstaller existingInstaller in
                     Object.FindObjectsOfType<BattlePrototypeInstaller>())
                Object.Destroy(existingInstaller.gameObject);
            foreach (GameBootstrap existingBootstrap in
                     Object.FindObjectsOfType<GameBootstrap>())
                Object.Destroy(existingBootstrap.gameObject);
            yield return null;

            SceneManager.LoadScene("Bootstrap", LoadSceneMode.Single);
            float loadDeadline = Time.realtimeSinceStartup + 5f;
            while ((SceneManager.GetActiveScene().name != "BattlePrototype" ||
                    Object.FindObjectOfType<BattlePrototypeInstaller>() == null) &&
                   Time.realtimeSinceStartup < loadDeadline)
                yield return null;

            BattlePrototypeInstaller installer =
                Object.FindObjectOfType<BattlePrototypeInstaller>();
            BattleRunner runner = Object.FindObjectOfType<BattleRunner>();
            Assert.That(SceneManager.GetActiveScene().name, Is.EqualTo("BattlePrototype"));
            Assert.That(installer, Is.Not.Null);
            Assert.That(installer.enabled, Is.True);
            Assert.That(runner, Is.Not.Null);
            Assert.That(runner.IsInitialized, Is.True);
            Assert.That(runner.IsFaulted, Is.False);
            BattleSession session = GetField<BattleSession>(installer, "_session");
            Assert.That(session, Is.Not.Null);

            Screen.SetResolution(1920, 1080, false);
            float resolutionDeadline = Time.realtimeSinceStartup + 3f;
            while ((Screen.width != 1920 || Screen.height != 1080) &&
                   Time.realtimeSinceStartup < resolutionDeadline)
                yield return null;
            Assert.That(Screen.width, Is.EqualTo(1920));
            Assert.That(Screen.height, Is.EqualTo(1080));

            runner.SetScale(BattleTimeScale.Fast);
            Assert.That(installer.TryDeployForTests(new GridCoord(3, 2), GridDirection.West), Is.True);
            float deployDeadline = Time.realtimeSinceStartup + 5f;
            while (!session.State.Pathfinder.IsDeployed &&
                   session.State.Outcome == BattleOutcome.Running &&
                   Time.realtimeSinceStartup < deployDeadline)
                yield return null;
            Assert.That(session.State.Pathfinder.IsDeployed, Is.True,
                DescribeBattle(runner, session));

            Assert.That(session.TryQueueRetreat(), Is.True);
            float retreatDeadline = Time.realtimeSinceStartup + 5f;
            while ((session.State.Pathfinder.IsDeployed ||
                    session.State.Pathfinder.RemainingRedeployTicks == 0) &&
                   session.State.Outcome == BattleOutcome.Running &&
                   Time.realtimeSinceStartup < retreatDeadline)
                yield return null;
            Assert.That(session.State.Pathfinder.RemainingRedeployTicks, Is.GreaterThan(0),
                DescribeBattle(runner, session));

            runner.SetPaused(true);
            Canvas canvas = Object.FindObjectOfType<Canvas>();
            Assert.That(canvas, Is.Not.Null);
            Text cardStatus = canvas.transform.Find(
                "HUD/CommandDock/Card/Status")?.GetComponent<Text>();
            Text detailStatus = canvas.transform.Find(
                "HUD/OperatorDetail/Body/Status")?.GetComponent<Text>();
            Button card = canvas.transform.Find(
                "HUD/CommandDock/Card")?.GetComponent<Button>();
            Assert.That(cardStatus, Is.Not.Null);
            Assert.That(detailStatus, Is.Not.Null);
            Assert.That(card, Is.Not.Null);
            card.onClick.Invoke();
            yield return null;

            DeploymentInputController deploymentInput =
                Object.FindObjectOfType<DeploymentInputController>();
            Assert.That(deploymentInput, Is.Not.Null);
            AssertAuthoredPlacementHidden(deploymentInput);

            double shownSeconds = session.State.Pathfinder.RemainingRedeployTicks / 30.0;
            string expectedCard = "\u518d\u90e8\u7f72\u4e2d " +
                shownSeconds.ToString("0.0", CultureInfo.InvariantCulture) + "s";
            Assert.That(cardStatus.text, Is.EqualTo(expectedCard));
            Assert.That(detailStatus.text, Is.EqualTo(expectedCard));
            Canvas.ForceUpdateCanvases();
            Assert.That(cardStatus.preferredWidth,
                Is.LessThanOrEqualTo(cardStatus.rectTransform.rect.width),
                "Operator-card cooldown text must fit its authored text box.");
            Assert.That(detailStatus.preferredWidth,
                Is.LessThanOrEqualTo(detailStatus.rectTransform.rect.width),
                "Detail cooldown text must fit its authored text box.");
            runner.SetPaused(false);

            float cooldownDeadline = Time.realtimeSinceStartup + 10f;
            while (session.State.Pathfinder.RemainingRedeployTicks > 0 &&
                   session.State.Outcome == BattleOutcome.Running &&
                   Time.realtimeSinceStartup < cooldownDeadline)
                yield return null;
            Assert.That(session.State.Pathfinder.RemainingRedeployTicks, Is.Zero,
                DescribeBattle(runner, session));
            Assert.That(session.State.Outcome, Is.EqualTo(BattleOutcome.Running),
                DescribeBattle(runner, session));
            Assert.That(session.State.CommandPoints,
                Is.GreaterThanOrEqualTo(session.State.Pathfinder.NextDeploymentCost));

            Assert.That(installer.TryDeployForTests(new GridCoord(3, 2), GridDirection.West), Is.True);
            float redeployDeadline = Time.realtimeSinceStartup + 5f;
            while (!session.State.Pathfinder.IsDeployed &&
                   session.State.Outcome == BattleOutcome.Running &&
                   Time.realtimeSinceStartup < redeployDeadline)
                yield return null;
            Assert.That(session.State.Pathfinder.IsDeployed, Is.True,
                DescribeBattle(runner, session));
            Assert.That(session.State.Pathfinder.DeploymentCount, Is.EqualTo(2));

            bool queuedSkill = false;
            float outcomeDeadline = Time.realtimeSinceStartup + 45f;
            while (session.State.Outcome == BattleOutcome.Running &&
                   Time.realtimeSinceStartup < outcomeDeadline)
            {
                if (!queuedSkill && session.State.Pathfinder.IsDeployed &&
                    session.State.Pathfinder.Skill.Lifecycle == SkillLifecycleState.Ready &&
                    session.State.Pathfinder.HitPoints < session.State.Pathfinder.MaxHitPoints)
                {
                    queuedSkill = session.TryQueueSkillActivation();
                }
                yield return null;
            }

            Assert.That(session.State.Outcome, Is.Not.EqualTo(BattleOutcome.Running),
                DescribeBattle(runner, session));
            Assert.That(session.State.Pathfinder.DeploymentCount, Is.EqualTo(2));
            Assert.That(runner.IsFaulted, Is.False);
            Assert.That(session.State.WavePhase, Is.EqualTo(WavePhase.Completed));

            Object.Destroy(installer.gameObject);
            GameBootstrap cleanupBootstrap =
                Object.FindObjectOfType<GameBootstrap>();
            if (cleanupBootstrap != null)
                Object.Destroy(cleanupBootstrap.gameObject);
            yield return null;
        }

        [UnityTest]
        public IEnumerator RedeploymentRecovery_SavedLevelRealInstallerChain_RetreatsCooldownsRedeploysAndWins()
        {
            LevelDefinitionAsset recoveryAsset = LoadSavedLevelAsset(
                "Assets/Bastion/Tests/Fixtures/Levels/Level_RedeploymentRecovery.asset");
            Assert.That(recoveryAsset, Is.Not.Null);

            using (HudFixture ui = CreateHudFixture())
            {
                GameObject installerRoot = new GameObject("RedeploymentRecoveryInstaller");
                installerRoot.SetActive(false);
                BattlePrototypeInstaller installer =
                    installerRoot.AddComponent<BattlePrototypeInstaller>();
                SetField(installer, "levelDefinition", recoveryAsset);
                SetField(installer, "enemyRoot", new GameObject("EnemyRoot").transform);
                SetField(installer, "agentRoot", new GameObject("AgentRoot").transform);
                SetField(installer, "drifterPrefab", new GameObject("DrifterPrefab"));
                SetField(installer, "pathfinderPrefab", new GameObject("PathfinderPrefab"));
                SetField(installer, "worldY", 0.2f);
                SetField(installer, "hud", ui.Hud);
                SetField(installer, "deploymentInput", ui.Input);
                SetField(installer, "battleCamera",
                    GetField<Camera>(ui.Input, "battleCamera"));
                SetField(installer, "controls", CreateConfiguredControls(ui.Root));
                SetField(installer, "routeTelegraph",
                    CreateConfiguredRouteTelegraph(installerRoot.transform));

                try
                {
                    installerRoot.SetActive(true);
                    yield return null;

                    Assert.That(installer.enabled, Is.True);
                    BattleSession session = GetField<BattleSession>(installer, "_session");
                    BattleRunner runner = GetField<BattleRunner>(installer, "_runner");
                    Assert.That(runner, Is.Not.Null);
                    runner.SetScale(BattleTimeScale.Fast);
                    Assert.That(session.Rules.Waves.Count, Is.EqualTo(2));
                    Assert.That(session.Rules.EnemyCount, Is.EqualTo(2));

                    var firstCell = new GridCoord(1, 2);
                    Assert.That(installer.TryDeployForTests(firstCell, GridDirection.West), Is.True);
                    float firstDeployDeadline = Time.realtimeSinceStartup + 5f;
                    while (!session.State.Pathfinder.IsDeployed &&
                           session.State.Outcome == BattleOutcome.Running &&
                           Time.realtimeSinceStartup < firstDeployDeadline)
                        yield return null;
                    Assert.That(session.State.Pathfinder.IsDeployed, Is.True,
                        DescribeBattle(runner, session));

                    Assert.That(session.TryQueueRetreat(), Is.True);
                    float retreatDeadline = Time.realtimeSinceStartup + 5f;
                    while (session.State.Pathfinder.RemainingRedeployTicks == 0 &&
                           session.State.Outcome == BattleOutcome.Running &&
                           Time.realtimeSinceStartup < retreatDeadline)
                        yield return null;
                    Assert.That(session.State.Pathfinder.RemainingRedeployTicks,
                        Is.GreaterThan(0), DescribeBattle(runner, session));

                    float cooldownDeadline = Time.realtimeSinceStartup + 15f;
                    while (session.State.Pathfinder.RemainingRedeployTicks > 0 &&
                           session.State.Outcome == BattleOutcome.Running &&
                           Time.realtimeSinceStartup < cooldownDeadline)
                        yield return null;
                    Assert.That(session.State.Pathfinder.RemainingRedeployTicks, Is.Zero,
                        DescribeBattle(runner, session));
                    Assert.That(session.State.Outcome, Is.EqualTo(BattleOutcome.Running),
                        DescribeBattle(runner, session));

                    Assert.That(installer.TryDeployForTests(firstCell, GridDirection.West), Is.True);
                    float redeployDeadline = Time.realtimeSinceStartup + 5f;
                    while (!session.State.Pathfinder.IsDeployed &&
                           session.State.Outcome == BattleOutcome.Running &&
                           Time.realtimeSinceStartup < redeployDeadline)
                        yield return null;
                    Assert.That(session.State.Pathfinder.IsDeployed, Is.True,
                        DescribeBattle(runner, session));
                    Assert.That(session.State.Pathfinder.DeploymentCount, Is.EqualTo(2));

                    bool queuedSkill = false;
                    float outcomeDeadline = Time.realtimeSinceStartup + 45f;
                    while (session.State.Outcome == BattleOutcome.Running &&
                           Time.realtimeSinceStartup < outcomeDeadline)
                    {
                        if (!queuedSkill && session.State.Pathfinder.IsDeployed &&
                            session.State.Pathfinder.Skill.Lifecycle == SkillLifecycleState.Ready &&
                            session.State.Pathfinder.HitPoints < session.State.Pathfinder.MaxHitPoints)
                        {
                            queuedSkill = session.TryQueueSkillActivation();
                        }
                        yield return null;
                    }

                    Assert.That(session.State.Outcome, Is.EqualTo(BattleOutcome.Victory),
                        DescribeBattle(runner, session));
                    Assert.That(session.State.Pathfinder.DeploymentCount, Is.EqualTo(2));
                    Assert.That(session.State.SpawnedEnemyCount, Is.EqualTo(2));
                    Assert.That(session.State.SettledEnemyCount, Is.EqualTo(2));
                    Assert.That(session.State.Life, Is.GreaterThan(0));
                    Assert.That(session.State.WavePhase, Is.EqualTo(WavePhase.Completed));
                    Assert.That(runner.IsFaulted, Is.False);
                }
                finally
                {
                    installerRoot.SetActive(false);
                    Object.DestroyImmediate(installerRoot);
                }
            }
        }

        private static LevelDefinitionAsset LoadSavedLevelAsset(string path)
        {
            Type databaseType = Type.GetType("UnityEditor.AssetDatabase, UnityEditor") ??
                                Type.GetType("UnityEditor.AssetDatabase");
            Assert.That(databaseType, Is.Not.Null);
            MethodInfo load = databaseType.GetMethod(
                "LoadAssetAtPath",
                BindingFlags.Public | BindingFlags.Static,
                null,
                new[] { typeof(string) },
                null);
            Assert.That(load, Is.Not.Null);
            MethodInfo generic = load.MakeGenericMethod(typeof(LevelDefinitionAsset));
            return (LevelDefinitionAsset)generic.Invoke(null, new object[] { path });
        }

        private static BattleControlPresenter CreateConfiguredControls(GameObject host)
        {
            BattleControlPresenter controls = host.AddComponent<BattleControlPresenter>();
            Transform parent = host.transform;
            SetField(controls, "pauseButton", CreateButton("Pause", parent));
            SetField(controls, "normalButton", CreateButton("Normal", parent));
            SetField(controls, "fastButton", CreateButton("Fast", parent));
            SetField(controls, "normalSelection", CreateObject("NormalSelection", parent));
            SetField(controls, "fastSelection", CreateObject("FastSelection", parent));
            SetField(controls, "pauseOverlay", CreateObject("PauseOverlay", parent));
            SetField(controls, "pauseMenu", CreateObject("PauseMenu", parent));
            SetField(controls, "retryConfirmation", CreateObject("RetryConfirmation", parent));
            SetField(controls, "resumeButton", CreateButton("Resume", parent));
            SetField(controls, "openRetryButton", CreateButton("OpenRetry", parent));
            SetField(controls, "backButton", CreateButton("Back", parent));
            SetField(controls, "confirmRetryButton", CreateButton("ConfirmRetry", parent));
            SetField(controls, "outcomeShade", CreateObject("OutcomeShade", parent));
            SetField(controls, "outcomePanel", CreateObject("OutcomePanel", parent));
            SetField(controls, "outcomeTitleLabel", CreateText("OutcomeTitle", parent));
            SetField(controls, "outcomeLifeLabel", CreateText("OutcomeLife", parent));
            SetField(controls, "outcomeProgressLabel", CreateText("OutcomeProgress", parent));
            SetField(controls, "againButton", CreateButton("Again", parent));
            return controls;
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

        private static void AssertPlacementHidden(HudFixture fixture)
        {
            AssertPlacementHidden(fixture.TileButton, fixture.DirectionButtons,
                fixture.Highlight, fixture.RangePreviews);
        }

        private static void AssertPlacementHidden(Button tileButton,
            Button[] directionButtons, GameObject highlight, GameObject[] rangePreviews)
        {
            Assert.That(tileButton.gameObject.activeSelf, Is.False);
            Assert.That(highlight.activeSelf, Is.False);
            foreach (Button direction in directionButtons)
                Assert.That(direction.gameObject.activeSelf, Is.False);
            foreach (GameObject rangePreview in rangePreviews)
                Assert.That(rangePreview.activeSelf, Is.False);
        }

        private static void AssertAuthoredPlacementHidden(DeploymentInputController input)
        {
            Assert.That(
                GetField<BattlefieldInputSurface>(input, "battlefieldInputSurface").gameObject.activeSelf,
                Is.False);
            foreach (GameObject hint in GetField<GameObject[]>(input, "legalCellHints"))
                Assert.That(hint.activeSelf, Is.False);
            Assert.That(GetField<GameObject>(input, "highlight").activeSelf, Is.False);
            foreach (Button direction in GetField<Button[]>(input, "directionButtons"))
                Assert.That(direction.gameObject.activeSelf, Is.False);
            foreach (GameObject preview in GetField<GameObject[]>(input, "rangePreviews"))
                Assert.That(preview.activeSelf, Is.False);
        }

        private static void AdvanceUntilRedeployReady(BattleSession session)
        {
            int guard = session.Rules.RedeployCooldownTicks;
            while (session.State.Pathfinder.RemainingRedeployTicks > 0 && guard-- > 0)
                session.Tick();
            Assert.That(session.State.Pathfinder.RemainingRedeployTicks, Is.Zero);
        }

        private static void PrepareCooldown(BattleSession session)
        {
            Assert.That(session.TryQueueDeploy(
                new GridCoord(3, 2), GridDirection.West), Is.True);
            session.Tick();
            Assert.That(session.TryQueueRetreat(), Is.True);
            session.Tick();
            Assert.That(session.State.Pathfinder.RemainingRedeployTicks, Is.EqualTo(360));
        }

        private static RunnerFixture CreateCooldownRunner(BattleTimeScale scale)
        {
            BattleSession session = CreateSession();
            PrepareCooldown(session);
            var fixture = new RunnerFixture(session);
            fixture.Runner.SetScale(scale);
            return fixture;
        }

        private static T GetField<T>(object target, string name) =>
            (T)target.GetType().GetField(name,
                BindingFlags.Instance | BindingFlags.NonPublic).GetValue(target);

        private static string DescribeBattle(BattleRunner runner, BattleSession session)
        {
            PathfinderRuntimeState pathfinder = session.State.Pathfinder;
            return $"runnerTick={runner?.CurrentTick}, sessionTick={session.State.CurrentTick}, " +
                $"cooldown={pathfinder.RemainingRedeployTicks}, deployed={pathfinder.IsDeployed}, " +
                $"hp={pathfinder.HitPoints}/{pathfinder.MaxHitPoints}, cp={session.State.CommandPoints}, " +
                $"phase={session.State.WavePhase}, wave={session.State.CurrentWaveIndex}, " +
                $"spawned={session.State.SpawnedEnemyCount}, settled={session.State.SettledEnemyCount}, " +
                $"life={session.State.Life}, outcome={session.State.Outcome}";
        }

        private static HudFixture CreateHudFixture()
        {
            GameObject root = new GameObject("RedeploymentHudFixture");
            root.SetActive(false);
            BattleSession session = CreateSession();
            BattleHudPresenter hud = root.AddComponent<BattleHudPresenter>();
            DeploymentInputController input = root.AddComponent<DeploymentInputController>();

            Camera camera = CreateObject("Camera", root.transform).AddComponent<Camera>();
            camera.transform.SetPositionAndRotation(
                new Vector3(0f, 10f, 0f), Quaternion.Euler(90f, 0f, 0f));
            camera.orthographic = true;
            Transform deploymentTile = CreateObject("DeploymentTile", root.transform).transform;
            Float2 deploymentCenter = session.Rules.Map.Grid.GetWorldCenter(new GridCoord(3, 2));
            deploymentTile.position = new Vector3(deploymentCenter.X, 0f, deploymentCenter.Y);
            Button tileButton = CreateButton("DeploymentTileButton", root.transform);
            Button[] directions =
            {
                CreateButton("North", root.transform),
                CreateButton("East", root.transform),
                CreateButton("South", root.transform),
                CreateButton("West", root.transform)
            };
            GameObject highlight = CreateObject("Highlight", root.transform);
            GameObject[] previews =
            {
                CreateObject("RangePreview0", root.transform),
                CreateObject("RangePreview1", root.transform)
            };
            SetField(input, "tileButton", tileButton);
            SetField(input, "directionButtons", directions);
            SetField(input, "battleCamera", camera);
            SetField(input, "deploymentTile", deploymentTile);
            SetField(input, "highlight", highlight);
            SetField(input, "rangePreviews", previews);

            Transform hudRoot = CreateObject("HUD", root.transform).transform;
            Transform waveRoot = CreateObject("WaveStatus", hudRoot).transform;
            Text waveTitle = CreateText("WaveTitle", waveRoot);
            Text waveDetail = CreateText("WaveDetail", waveRoot);
            Image[] waveSegments =
            {
                CreateImage("WaveSegment_1", waveRoot),
                CreateImage("WaveSegment_2", waveRoot),
                CreateImage("WaveSegment_3", waveRoot)
            };
            Button card = CreateButton("Card", hudRoot);
            Text cardStatus = CreateText("Status", card.transform);
            Button retreat = CreateButton("Retreat", hudRoot);
            Button closeDetail = CreateButton("Close", hudRoot);
            Button dismissDetail = CreateButton("DetailDismissLayer", hudRoot);
            GameObject operatorDetail = CreateObject("OperatorDetail", hudRoot);
            GameObject cardSelection = CreateObject("Selection", card.transform);
            Text detailStatus = CreateText("Status", operatorDetail.transform);

            SetField(hud, "lifeLabel", CreateText("Life", hudRoot));
            SetField(hud, "progressLabel", CreateText("Progress", hudRoot));
            SetField(hud, "commandPointsLabel", CreateText("CommandPoints", hudRoot));
            SetField(hud, "deploymentCostLabel", CreateText("DeploymentCost", hudRoot));
            SetField(hud, "cardStatusLabel", cardStatus);
            SetField(hud, "cardButton", card);
            SetField(hud, "retreatButton", retreat);
            SetField(hud, "closeDetailButton", closeDetail);
            SetField(hud, "dismissDetailButton", dismissDetail);
            SetField(hud, "operatorDetail", operatorDetail);
            SetField(hud, "cardSelection", cardSelection);
            SetField(hud, "detailNameLabel", CreateText("Name", operatorDetail.transform));
            SetField(hud, "detailStatusLabel", detailStatus);
            SetField(hud, "detailCostLabel", CreateText("Cost", operatorDetail.transform));
            SetField(hud, "detailHitPointsLabel", CreateText("HitPoints", operatorDetail.transform));
            SetField(hud, "detailHitPointsFill", CreateImage("HitPointsFill", operatorDetail.transform));
            SetField(hud, "detailSkillNameLabel", CreateText("SkillName", operatorDetail.transform));
            SetField(hud, "detailSkillStatusLabel", CreateText("SkillStatus", operatorDetail.transform));
            SetField(hud, "detailSkillProgressFill", CreateImage("SkillFill", operatorDetail.transform));
            SetField(hud, "detailSkillButton", CreateButton("Activate", operatorDetail.transform));
            SetField(hud, "waveTitleLabel", waveTitle);
            SetField(hud, "waveDetailLabel", waveDetail);
            SetField(hud, "waveSegments", waveSegments);

            Assert.That(input.IsConfigured, Is.True);
            Assert.That(hud.IsConfigured, Is.True);
            root.SetActive(true);
            input.Bind(session, camera, deploymentTile);
            hud.Bind(session, input);
            return new HudFixture(root, hud, input, session, cardStatus, detailStatus,
                card, operatorDetail, tileButton, directions, highlight, previews);
        }

        private static BattleSession CreateSession() =>
            BattleSession.CreateWithoutAutomaticWavesForTests(
                LevelTestSessionFactory.CreateRules(LevelTestSessionFactory.CanonicalMap()));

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

        private static void SetField<T>(object target, string name, T value) =>
            target.GetType().GetField(name,
                BindingFlags.Instance | BindingFlags.NonPublic).SetValue(target, value);

        private sealed class HudFixture : IDisposable
        {
            public HudFixture(GameObject root, BattleHudPresenter hud,
                DeploymentInputController input, BattleSession session,
                Text cardStatus, Text detailStatus, Button card,
                GameObject operatorDetail, Button tileButton,
                Button[] directionButtons, GameObject highlight,
                GameObject[] rangePreviews)
            {
                Root = root;
                Hud = hud;
                Input = input;
                Session = session;
                CardStatus = cardStatus;
                DetailStatus = detailStatus;
                Card = card;
                OperatorDetail = operatorDetail;
                TileButton = tileButton;
                DirectionButtons = directionButtons;
                Highlight = highlight;
                RangePreviews = rangePreviews;
            }

            public GameObject Root { get; }
            public BattleHudPresenter Hud { get; }
            public DeploymentInputController Input { get; }
            public BattleSession Session { get; }
            public Text CardStatus { get; }
            public Text DetailStatus { get; }
            public Button Card { get; }
            public GameObject OperatorDetail { get; }
            public Button TileButton { get; }
            public Button[] DirectionButtons { get; }
            public GameObject Highlight { get; }
            public GameObject[] RangePreviews { get; }

            public void Refresh() => typeof(BattleHudPresenter).GetMethod(
                "Refresh", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(Hud, null);

            public void Dispose() => UnityEngine.Object.DestroyImmediate(Root);
        }

        private sealed class RunnerFixture : IDisposable
        {
            private readonly Action<long, double> _tickHandler;

            public RunnerFixture(BattleSession session)
            {
                Session = session;
                Root = new GameObject("RedeploymentRunnerFixture");
                Runner = Root.AddComponent<BattleRunner>();
                Runner.Initialize(30);
                _tickHandler = OnTick;
                Runner.Tick += _tickHandler;
            }

            public GameObject Root { get; }
            public BattleRunner Runner { get; }
            public BattleSession Session { get; }
            public long RedeployFinishedTick { get; private set; } = -1L;
            public float RedeployFinishedAt { get; private set; } = -1f;

            private void OnTick(long tick, double _)
            {
                bool cooldownWasActive =
                    Session.State.Pathfinder.RemainingRedeployTicks > 0;
                Session.Tick();
                if (cooldownWasActive && RedeployFinishedTick < 0L &&
                    Session.State.Pathfinder.RemainingRedeployTicks == 0)
                {
                    RedeployFinishedTick = Session.State.CurrentTick;
                    RedeployFinishedAt = Time.realtimeSinceStartup;
                }
            }

            public IEnumerator WaitUntil(Func<bool> condition)
            {
                float deadline = Time.realtimeSinceStartup + 5f;
                while (!condition() && Time.realtimeSinceStartup < deadline)
                    yield return null;
                Assert.That(condition(), Is.True, Describe());
            }

            public string Describe() =>
                $"runnerTick={Runner.CurrentTick}, sessionTick={Session.State.CurrentTick}, " +
                $"cooldown={Session.State.Pathfinder.RemainingRedeployTicks}, " +
                $"paused={Runner.IsPaused}, scale={Runner.CurrentScale}, " +
                $"outcome={Session.State.Outcome}";

            public void Dispose()
            {
                Runner.Tick -= _tickHandler;
                UnityEngine.Object.DestroyImmediate(Root);
            }
        }
    }
}
