using System;
using System.Collections;
using System.Reflection;
using Bastion.Core.Grid;
using Bastion.Core.Math;
using Bastion.Core.Time;
using Bastion.Gameplay.Battle;
using Bastion.Gameplay.Pathing;
using Bastion.Runtime.Battle;
using Bastion.Runtime.Bootstrap;
using Bastion.Runtime.Enemies;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.TestTools;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace Bastion.Tests.PlayMode
{
    public sealed class MinimalCombatPlayModeTests
    {
        [UnitySetUp]
        public IEnumerator RemoveAuthoredSceneState()
        {
            foreach (BattlePrototypeInstaller installer in Object.FindObjectsOfType<BattlePrototypeInstaller>())
                Object.Destroy(installer.gameObject);
            foreach (GameBootstrap bootstrap in Object.FindObjectsOfType<GameBootstrap>())
                Object.Destroy(bootstrap.gameObject);
            foreach (EventSystem eventSystem in Object.FindObjectsOfType<EventSystem>())
                Object.Destroy(eventSystem.gameObject);
            yield return null;
        }

        [UnityTest]
        public IEnumerator CardTileAndWestButtons_DeployPathfinderOnNextTick()
        {
            BattleSession session = CreateSession();
            GameObject root = new GameObject("DeploymentUi");
            root.SetActive(false);
            DeploymentInputController controller = root.AddComponent<DeploymentInputController>();
            BattleHudPresenter hud = root.AddComponent<BattleHudPresenter>();
            Camera camera = new GameObject("Camera").AddComponent<Camera>();
            camera.transform.SetPositionAndRotation(new Vector3(0f, 10f, 0f), Quaternion.Euler(90f, 0f, 0f));
            camera.orthographic = true;
            Button card = CreateButton("Card");
            Button tile = CreateButton("Tile");
            Button north = CreateButton("North");
            Button east = CreateButton("East");
            Button south = CreateButton("South");
            Button west = CreateButton("West");
            GameObject highlight = new GameObject("Highlight");
            GameObject[] previews = { new GameObject("Range0"), new GameObject("Range1") };
            Transform deploymentTile = new GameObject("DeploymentTile").transform;
            Text life = CreateText("Life");
            Text progress = CreateText("Progress");
            Text outcome = CreateText("Outcome");
            EventSystem eventSystem = new GameObject("EventSystem").AddComponent<EventSystem>();
            Float2 deploymentCenter = BattleGrid.GetWorldCenter(session.Rules.DeploymentCell);
            deploymentTile.position = new Vector3(deploymentCenter.X, 0f, deploymentCenter.Y);

            SetField(controller, "tileButton", tile);
            SetField(controller, "directionButtons", new[] { north, east, south, west });
            SetField(controller, "battleCamera", camera);
            SetField(controller, "deploymentTile", deploymentTile);
            SetField(controller, "highlight", highlight);
            SetField(controller, "rangePreviews", previews);
            SetField(hud, "cardButton", card);
            SetField(hud, "lifeLabel", life);
            SetField(hud, "progressLabel", progress);
            SetField(hud, "outcomeLabel", outcome);

            try
            {
                root.SetActive(true);
                controller.Bind(session);
                hud.Bind(session, controller);
                Assert.That(life.text, Is.EqualTo("LIFE 3"));
                Assert.That(progress.text, Is.EqualTo("ENEMIES 0 / 5"));
                Assert.That(outcome.text, Is.Empty);

                card.onClick.Invoke();
                Assert.That(tile.gameObject.activeSelf, Is.True);
                Assert.That(tile.transform.position, Is.EqualTo(camera.WorldToScreenPoint(deploymentTile.position)));
                Assert.That(highlight.transform.position, Is.EqualTo(deploymentTile.position));

                tile.onClick.Invoke();
                Assert.That(north.gameObject.activeSelf, Is.True);
                Assert.That(east.transform.position.x, Is.GreaterThan(tile.transform.position.x));
                Assert.That(south.transform.position.y, Is.LessThan(tile.transform.position.y));
                Assert.That(west.transform.position.x, Is.LessThan(tile.transform.position.x));

                deploymentTile.position += Vector3.right;
                yield return null;
                Vector3 projectedTile = camera.WorldToScreenPoint(deploymentTile.position);
                Assert.That(tile.transform.position, Is.EqualTo(projectedTile));
                Assert.That(west.transform.position, Is.EqualTo(projectedTile + Vector3.left * 64f));
                Assert.That(highlight.transform.position, Is.EqualTo(deploymentTile.position));

                ExecuteEvents.Execute(west.gameObject, new PointerEventData(eventSystem),
                    ExecuteEvents.pointerEnterHandler);
                Assert.That(previews[0].activeSelf, Is.True);
                ExecuteEvents.Execute(west.gameObject, new PointerEventData(eventSystem),
                    ExecuteEvents.pointerExitHandler);
                Assert.That(previews[0].activeSelf, Is.False);
                west.onClick.Invoke();
                Assert.That(session.State.Pathfinder.IsDeployed, Is.False);
                GridCoord[] expectedRange = session.Rules.AttackRange.GetCells(
                    session.Rules.DeploymentCell, GridDirection.West);
                for (int index = 0; index < previews.Length; index++)
                {
                    Float2 center = BattleGrid.GetWorldCenter(expectedRange[index]);
                    Assert.That(previews[index].transform.position,
                        Is.EqualTo(new Vector3(center.X, deploymentTile.position.y, center.Y)));
                }

                session.Tick();
                yield return null;

                Assert.That(session.State.Pathfinder.IsDeployed, Is.True);
                Assert.That(session.State.Pathfinder.Facing, Is.EqualTo(GridDirection.West));
                Assert.That(card.interactable, Is.False);
                Assert.That(progress.text, Is.EqualTo("ENEMIES 0 / 5"));
                Assert.That(tile.gameObject.activeSelf, Is.False);
                Assert.That(west.gameObject.activeSelf, Is.False);
                Assert.That(previews[0].activeSelf, Is.False);

                for (int index = 0; index < session.Rules.EnemyCount; index++)
                {
                    if (index > 0) session.SpawnEnemyForTests();
                    session.ApplyDamageForTests(index, 999);
                }
                session.Tick();
                yield return null;

                Assert.That(progress.text, Is.EqualTo("ENEMIES 5 / 5"));
                Assert.That(outcome.text, Is.EqualTo("VICTORY"));
            }
            finally
            {
                Object.Destroy(root);
                Object.Destroy(camera.gameObject);
                Object.Destroy(card.gameObject);
                Object.Destroy(tile.gameObject);
                Object.Destroy(north.gameObject);
                Object.Destroy(east.gameObject);
                Object.Destroy(south.gameObject);
                Object.Destroy(west.gameObject);
                Object.Destroy(highlight);
                Object.Destroy(previews[0]);
                Object.Destroy(previews[1]);
                Object.Destroy(deploymentTile.gameObject);
                Object.Destroy(life.gameObject);
                Object.Destroy(progress.gameObject);
                Object.Destroy(outcome.gameObject);
                Object.Destroy(eventSystem.gameObject);
            }
        }

        [UnityTest]
        public IEnumerator Hud_ShowsSettledProgressAndDefeat()
        {
            BattleSession session = CreateSession();
            GameObject root = new GameObject("DefeatHud");
            root.SetActive(false);
            BattleHudPresenter hud = root.AddComponent<BattleHudPresenter>();
            DeploymentInputController controller = root.AddComponent<DeploymentInputController>();
            controller.enabled = false;
            Text life = CreateText("Life");
            Text progress = CreateText("Progress");
            Text outcome = CreateText("Outcome");
            SetField(hud, "cardButton", CreateButton("Card"));
            SetField(hud, "lifeLabel", life);
            SetField(hud, "progressLabel", progress);
            SetField(hud, "outcomeLabel", outcome);

            root.SetActive(true);
            hud.Bind(session, controller);
            for (int index = 0; index < session.Rules.InitialLife; index++)
            {
                session.SpawnEnemyForTests();
                session.LeakForTests(index);
            }
            session.Tick();
            yield return null;

            Assert.That(life.text, Is.EqualTo("LIFE 0"));
            Assert.That(progress.text, Is.EqualTo("ENEMIES 3 / 5"));
            Assert.That(outcome.text, Is.EqualTo("DEFEAT"));
            Object.Destroy(root);
            Object.Destroy(life.gameObject);
            Object.Destroy(progress.gameObject);
            Object.Destroy(outcome.gameObject);
        }

        [UnityTest]
        public IEnumerator DeploymentUi_HidesAndStaysHiddenAfterBattleEnds()
        {
            BattleSession session = CreateSession();
            GameObject root = new GameObject("TerminalDeploymentUi");
            root.SetActive(false);
            DeploymentInputController controller = root.AddComponent<DeploymentInputController>();
            Button tile = CreateButton("Tile");
            Button[] directions =
                { CreateButton("North"), CreateButton("East"), CreateButton("South"), CreateButton("West") };
            GameObject highlight = new GameObject("Highlight");
            GameObject[] previews = { new GameObject("Range0"), new GameObject("Range1") };
            SetField(controller, "tileButton", tile);
            SetField(controller, "directionButtons", directions);
            SetField(controller, "battleCamera", new GameObject("Camera").AddComponent<Camera>());
            SetField(controller, "deploymentTile", new GameObject("DeploymentTile").transform);
            SetField(controller, "highlight", highlight);
            SetField(controller, "rangePreviews", previews);

            root.SetActive(true);
            controller.Bind(session);
            controller.BeginPlacement();
            tile.onClick.Invoke();
            ExecuteEvents.Execute(directions[(int)GridDirection.West].gameObject,
                new PointerEventData(new GameObject("EventSystem").AddComponent<EventSystem>()),
                ExecuteEvents.pointerEnterHandler);
            for (int index = 0; index < session.Rules.InitialLife; index++)
            {
                session.SpawnEnemyForTests();
                session.LeakForTests(index);
            }
            session.Tick();
            yield return null;

            Assert.That(tile.gameObject.activeSelf, Is.False);
            Assert.That(highlight.activeSelf, Is.False);
            foreach (Button direction in directions) Assert.That(direction.gameObject.activeSelf, Is.False);
            foreach (GameObject preview in previews) Assert.That(preview.activeSelf, Is.False);

            controller.BeginPlacement();
            directions[(int)GridDirection.West].onClick.Invoke();
            Assert.That(tile.gameObject.activeSelf, Is.False);
            foreach (GameObject preview in previews) Assert.That(preview.activeSelf, Is.False);
            Object.Destroy(root);
            Object.Destroy(tile.gameObject);
            foreach (Button direction in directions) Object.Destroy(direction.gameObject);
            Object.Destroy(highlight);
            foreach (GameObject preview in previews) Object.Destroy(preview);
        }

        [UnityTest]
        public IEnumerator Disable_RemovesUiListenersAndStopsInstallerTicks()
        {
            GameObject runnerObject = new GameObject("Runner");
            BattleRunner runner = runnerObject.AddComponent<BattleRunner>();
            runner.Initialize();
            GameObject installerObject = new GameObject("Installer");
            installerObject.SetActive(false);
            BattlePrototypeInstaller installer = installerObject.AddComponent<BattlePrototypeInstaller>();
            GameObject uiRoot = new GameObject("Ui");
            uiRoot.SetActive(false);
            DeploymentInputController controller = uiRoot.AddComponent<DeploymentInputController>();
            BattleHudPresenter hud = uiRoot.AddComponent<BattleHudPresenter>();
            Camera camera = new GameObject("Camera").AddComponent<Camera>();
            Transform deploymentTile = new GameObject("DeploymentTile").transform;
            Button card = CreateButton("Card");
            Button tile = CreateButton("Tile");
            Button[] directions =
                { CreateButton("North"), CreateButton("East"), CreateButton("South"), CreateButton("West") };
            GameObject highlight = new GameObject("Highlight");
            GameObject[] previews = { new GameObject("Range0"), new GameObject("Range1") };
            SetField(controller, "tileButton", tile);
            SetField(controller, "directionButtons", directions);
            SetField(controller, "battleCamera", camera);
            SetField(controller, "deploymentTile", deploymentTile);
            SetField(controller, "highlight", highlight);
            SetField(controller, "rangePreviews", previews);
            SetField(hud, "cardButton", card);
            SetField(hud, "lifeLabel", CreateText("Life"));
            SetField(hud, "progressLabel", CreateText("Progress"));
            SetField(hud, "outcomeLabel", CreateText("Outcome"));
            SetField(installer, "enemyRoot", new GameObject("EnemyRoot").transform);
            SetField(installer, "agentRoot", new GameObject("AgentRoot").transform);
            SetField(installer, "drifterPrefab", new GameObject("DrifterPrefab"));
            SetField(installer, "pathfinderPrefab", new GameObject("PathfinderPrefab"));
            ConfigureInstaller(installer, hud, controller, camera, deploymentTile);

            try
            {
                uiRoot.SetActive(true);
                installerObject.SetActive(true);
                yield return null;
                BattleSession session = GetField<BattleSession>(installer, "_session");

                uiRoot.SetActive(false);
                card.onClick.Invoke();
                tile.onClick.Invoke();
                directions[(int)GridDirection.West].onClick.Invoke();
                session.Tick();
                Assert.That(session.State.Pathfinder.IsDeployed, Is.False);

                installer.enabled = false;
                long stoppedTick = session.State.CurrentTick;
                yield return new WaitForSecondsRealtime(0.1f);
                Assert.That(session.State.CurrentTick, Is.EqualTo(stoppedTick));
            }
            finally
            {
                Object.Destroy(installerObject);
                Object.Destroy(runnerObject);
                Object.Destroy(uiRoot);
                Object.Destroy(camera.gameObject);
                Object.Destroy(deploymentTile.gameObject);
                Object.Destroy(card.gameObject);
                Object.Destroy(tile.gameObject);
                foreach (Button direction in directions) Object.Destroy(direction.gameObject);
                Object.Destroy(highlight);
                foreach (GameObject preview in previews) Object.Destroy(preview);
            }
        }

        [Test]
        public void PathfinderView_RefreshesGridCenterAndCardinalRotation()
        {
            var state = new PathfinderRuntimeState();
            var gameObject = new GameObject("PathfinderViewTest");
            var view = gameObject.AddComponent<PathfinderView>();

            try
            {
                foreach (GridDirection direction in Enum.GetValues(typeof(GridDirection)))
                {
                    state.Deploy(new GridCoord(3, 2), direction, 0);
                    view.Bind(state, 0.4f);
                    view.Refresh();

                    Float2 center = BattleGrid.GetWorldCenter(state.Cell);
                    Assert.That(gameObject.transform.position,
                        Is.EqualTo(new Vector3(center.X, 0.4f, center.Y)));
                    Assert.That(gameObject.transform.eulerAngles.y,
                        Is.EqualTo((int)direction * 90f).Within(0.01f));
                }
            }
            finally
            {
                Object.DestroyImmediate(gameObject);
            }
        }

        [UnityTest]
        public IEnumerator Installer_DisablesItselfWhenCombatReferencesAreMissing()
        {
            LogAssert.Expect(LogType.Error,
                "BattlePrototypeInstaller requires combat prefabs, roots, HUD, deployment input, camera, and deployment tile.");
            var gameObject = new GameObject("InstallerTest");
            gameObject.AddComponent<BattlePrototypeInstaller>();

            yield return null;

            Assert.That(gameObject.GetComponent<BattlePrototypeInstaller>().enabled, Is.False);
            Object.Destroy(gameObject);
        }

        [UnityTest]
        public IEnumerator Installer_DisablesItselfWhenCombatUiReferencesAreMissing()
        {
            LogAssert.Expect(LogType.Error,
                "BattlePrototypeInstaller requires configured deployment input and HUD references.");
            GameObject runnerObject = new GameObject("Runner");
            runnerObject.AddComponent<BattleRunner>().Initialize();
            GameObject uiObject = new GameObject("Ui");
            uiObject.SetActive(false);
            DeploymentInputController controller = uiObject.AddComponent<DeploymentInputController>();
            BattleHudPresenter hud = uiObject.AddComponent<BattleHudPresenter>();
            GameObject installerObject = new GameObject("Installer");
            installerObject.SetActive(false);
            BattlePrototypeInstaller installer = installerObject.AddComponent<BattlePrototypeInstaller>();
            SetField(installer, "enemyRoot", new GameObject("EnemyRoot").transform);
            SetField(installer, "agentRoot", new GameObject("AgentRoot").transform);
            SetField(installer, "drifterPrefab", new GameObject("DrifterPrefab"));
            SetField(installer, "pathfinderPrefab", new GameObject("PathfinderPrefab"));
            ConfigureInstaller(installer, hud, controller,
                new GameObject("Camera").AddComponent<Camera>(),
                new GameObject("DeploymentTile").transform);

            installerObject.SetActive(true);
            yield return null;

            Assert.That(installer.enabled, Is.False);
            Object.Destroy(installerObject);
            Object.Destroy(runnerObject);
            Object.Destroy(uiObject);
        }

        [UnityTest]
        public IEnumerator UnconfiguredCombatUiComponentsRemainSafeWhenEnabled()
        {
            GameObject inputObject = new GameObject("UnconfiguredInput");
            GameObject hudObject = new GameObject("UnconfiguredHud");

            try
            {
                DeploymentInputController input = inputObject.AddComponent<DeploymentInputController>();
                BattleHudPresenter hud = hudObject.AddComponent<BattleHudPresenter>();
                yield return null;

                Assert.That(input.enabled, Is.True);
                Assert.That(hud.enabled, Is.True);
            }
            finally
            {
                Object.Destroy(inputObject);
                Object.Destroy(hudObject);
            }
        }

        [UnityTest]
        public IEnumerator Installer_DoesNotCreateViewForSettledEnemy()
        {
            GameObject runnerObject = new GameObject("Runner");
            BattleRunner runner = runnerObject.AddComponent<BattleRunner>();
            runner.Initialize();
            GameObject enemyRoot = new GameObject("EnemyRoot");
            GameObject agentRoot = new GameObject("AgentRoot");
            GameObject drifterPrefab = new GameObject("DrifterPrefab");
            GameObject pathfinderPrefab = new GameObject("PathfinderPrefab");
            GameObject installerObject = new GameObject("Installer");
            installerObject.SetActive(false);
            BattlePrototypeInstaller installer = installerObject.AddComponent<BattlePrototypeInstaller>();
            SetField(installer, "enemyRoot", enemyRoot.transform);
            SetField(installer, "agentRoot", agentRoot.transform);
            SetField(installer, "drifterPrefab", drifterPrefab);
            SetField(installer, "pathfinderPrefab", pathfinderPrefab);
            ConfigureInstallerUi(installer);

            try
            {
                installerObject.SetActive(true);
                Assert.That(installer.enabled, Is.True);
                BattleSession session = GetField<BattleSession>(installer, "_session");
                session.SpawnEnemyForTests();
                session.ApplyDamageForTests(0, 999);
                Invoke(installer, "SyncEnemyViews");

                Assert.That(enemyRoot.transform.childCount, Is.EqualTo(0));
            }
            finally
            {
                Object.Destroy(installerObject);
                Object.Destroy(runnerObject);
                Object.Destroy(enemyRoot);
                Object.Destroy(agentRoot);
                Object.Destroy(drifterPrefab);
                Object.Destroy(pathfinderPrefab);
            }

            yield return null;
        }

        [UnityTest]
        public IEnumerator Installer_DoesNotCreatePathfinderViewBeforeDeployment()
        {
            GameObject runnerObject = new GameObject("Runner");
            BattleRunner runner = runnerObject.AddComponent<BattleRunner>();
            runner.Initialize();
            GameObject enemyRoot = new GameObject("EnemyRoot");
            GameObject agentRoot = new GameObject("AgentRoot");
            GameObject drifterPrefab = new GameObject("DrifterPrefab");
            GameObject pathfinderPrefab = new GameObject("PathfinderPrefab");
            GameObject installerObject = new GameObject("Installer");
            installerObject.SetActive(false);
            BattlePrototypeInstaller installer = installerObject.AddComponent<BattlePrototypeInstaller>();
            SetField(installer, "enemyRoot", enemyRoot.transform);
            SetField(installer, "agentRoot", agentRoot.transform);
            SetField(installer, "drifterPrefab", drifterPrefab);
            SetField(installer, "pathfinderPrefab", pathfinderPrefab);
            ConfigureInstallerUi(installer);

            try
            {
                installerObject.SetActive(true);
                Assert.That(installer.enabled, Is.True);

                Assert.That(agentRoot.transform.childCount, Is.EqualTo(0));
            }
            finally
            {
                Object.Destroy(installerObject);
                Object.Destroy(runnerObject);
                Object.Destroy(enemyRoot);
                Object.Destroy(agentRoot);
                Object.Destroy(drifterPrefab);
                Object.Destroy(pathfinderPrefab);
            }

            yield return null;
        }

        [UnityTest]
        public IEnumerator AuthoredBattlePrototype_WestDeploymentReachesVictoryAndBlocksEnemy()
        {
            yield return LoadAuthoredBattle();
            BattlePrototypeInstaller installer = Object.FindObjectOfType<BattlePrototypeInstaller>();
            Assert.That(installer, Is.Not.Null);
            Object.FindObjectOfType<BattleRunner>().SetScale(BattleTimeScale.Fast);
            Assert.That(installer.TryDeployForTests(GridDirection.West), Is.True);

            yield return WaitForOutcome(installer, BattleOutcome.Victory, 12f);

            Assert.That(installer.ObservedBlockedEnemy, Is.True);
            Assert.That(installer.Life, Is.GreaterThan(0));
            yield return CleanupAuthoredBattle(installer);
        }

        [UnityTest]
        public IEnumerator AuthoredBattlePrototype_WithoutDeploymentReachesDefeatAtZeroLife()
        {
            yield return LoadAuthoredBattle();
            BattlePrototypeInstaller installer = Object.FindObjectOfType<BattlePrototypeInstaller>();
            Assert.That(installer, Is.Not.Null);
            Object.FindObjectOfType<BattleRunner>().SetScale(BattleTimeScale.Fast);

            yield return WaitForOutcome(installer, BattleOutcome.Defeat, 12f);

            Assert.That(installer.Life, Is.EqualTo(0));
            Assert.That(installer.ObservedBlockedEnemy, Is.False);
            yield return CleanupAuthoredBattle(installer);
        }

        private static IEnumerator LoadAuthoredBattle()
        {
            foreach (BattlePrototypeInstaller installer in Object.FindObjectsOfType<BattlePrototypeInstaller>())
                Object.Destroy(installer.gameObject);
            foreach (GameBootstrap bootstrap in Object.FindObjectsOfType<GameBootstrap>())
                Object.Destroy(bootstrap.gameObject);
            yield return null;

            SceneManager.LoadScene("Bootstrap", LoadSceneMode.Single);
            float deadline = Time.realtimeSinceStartup + 5f;
            while ((SceneManager.GetActiveScene().name != "BattlePrototype" ||
                    Object.FindObjectOfType<BattlePrototypeInstaller>() == null) &&
                   Time.realtimeSinceStartup < deadline)
                yield return null;
            Assert.That(SceneManager.GetActiveScene().name, Is.EqualTo("BattlePrototype"));
            Assert.That(Object.FindObjectOfType<BattlePrototypeInstaller>(), Is.Not.Null);
            yield return null;
        }

        private static IEnumerator WaitForOutcome(
            BattlePrototypeInstaller installer,
            BattleOutcome expected,
            float timeoutSeconds)
        {
            float deadline = Time.realtimeSinceStartup + timeoutSeconds;
            while (installer.Outcome == BattleOutcome.Running && Time.realtimeSinceStartup < deadline)
                yield return null;
            Assert.That(installer.Outcome, Is.EqualTo(expected));
        }

        private static IEnumerator CleanupAuthoredBattle(BattlePrototypeInstaller installer)
        {
            if (installer != null) Object.Destroy(installer.gameObject);
            GameBootstrap bootstrap = Object.FindObjectOfType<GameBootstrap>();
            if (bootstrap != null) Object.Destroy(bootstrap.gameObject);
            yield return null;
        }

        private static Button CreateButton(string name)
        {
            return new GameObject(name, typeof(RectTransform), typeof(Button)).GetComponent<Button>();
        }

        private static Text CreateText(string name)
        {
            return new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Text))
                .GetComponent<Text>();
        }

        private static void ConfigureInstallerUi(BattlePrototypeInstaller installer)
        {
            GameObject ui = new GameObject("InstallerUi");
            ui.SetActive(false);
            DeploymentInputController controller = ui.AddComponent<DeploymentInputController>();
            BattleHudPresenter hud = ui.AddComponent<BattleHudPresenter>();
            SetField(hud, "cardButton", CreateButton("InstallerCard"));
            SetField(hud, "lifeLabel", CreateText("InstallerLife"));
            SetField(hud, "progressLabel", CreateText("InstallerProgress"));
            SetField(hud, "outcomeLabel", CreateText("InstallerOutcome"));
            Camera camera = new GameObject("InstallerCamera").AddComponent<Camera>();
            Transform tile = new GameObject("InstallerDeploymentTile").transform;
            SetField(controller, "tileButton", CreateButton("InstallerTile"));
            SetField(controller, "directionButtons", new[]
            {
                CreateButton("InstallerNorth"), CreateButton("InstallerEast"),
                CreateButton("InstallerSouth"), CreateButton("InstallerWest")
            });
            SetField(controller, "battleCamera", camera);
            SetField(controller, "deploymentTile", tile);
            SetField(controller, "highlight", new GameObject("InstallerHighlight"));
            SetField(controller, "rangePreviews", new[]
                { new GameObject("InstallerRange0"), new GameObject("InstallerRange1") });
            ConfigureInstaller(installer, hud, controller, camera, tile);
        }

        private static void ConfigureInstaller(BattlePrototypeInstaller installer, BattleHudPresenter hud,
            DeploymentInputController controller, Camera camera, Transform deploymentTile)
        {
            SetField(installer, "hud", hud);
            SetField(installer, "deploymentInput", controller);
            SetField(installer, "battleCamera", camera);
            SetField(installer, "deploymentTile", deploymentTile);
        }

        private static BattleSession CreateSession()
        {
            return new BattleSession(BattleRules.CreatePrototype(new BattlePath("ui-test", new[]
            {
                PathNode.Move(new Float2(-6f, -0.75f)),
                PathNode.Move(new Float2(-1.5f, -0.75f)),
                PathNode.Stop(new Float2(-1.5f, -0.75f), 1f),
                PathNode.Move(new Float2(-0.75f, -0.75f)),
                PathNode.Move(new Float2(-0.75f, 0.75f)),
                PathNode.Move(new Float2(6f, 0.75f))
            })));
        }

        private static void SetField<T>(object target, string name, T value)
        {
            target.GetType().GetField(name,
                BindingFlags.Instance | BindingFlags.NonPublic).SetValue(target, value);
        }

        private static T GetField<T>(BattlePrototypeInstaller installer, string name)
        {
            return (T)typeof(BattlePrototypeInstaller).GetField(name,
                BindingFlags.Instance | BindingFlags.NonPublic).GetValue(installer);
        }

        private static void Invoke(BattlePrototypeInstaller installer, string name)
        {
            typeof(BattlePrototypeInstaller).GetMethod(name,
                BindingFlags.Instance | BindingFlags.NonPublic).Invoke(installer, null);
        }
    }
}
