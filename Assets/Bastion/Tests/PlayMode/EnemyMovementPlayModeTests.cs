using System.Collections;
using System;
using System.Reflection;
using Bastion.Core.Math;
using Bastion.Gameplay.Enemies;
using Bastion.Gameplay.Pathing;
using Bastion.Runtime.Battle;
using Bastion.Runtime.Enemies;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace Bastion.Tests.PlayMode
{
    public sealed class EnemyMovementPlayModeTests
    {
        [Test]
        public void EnemyView_ShowsLatestLogicalPositionWithoutChangingState()
        {
            var path = new BattlePath("view", new[]
            {
                PathNode.Move(new Float2(1f, 2f)),
                PathNode.Move(new Float2(3f, 4f))
            });
            var state = new EnemyRuntimeState(path, 1f);
            var gameObject = new GameObject("EnemyViewTest");
            var view = gameObject.AddComponent<EnemyView>();

            try
            {
                view.Bind(state, 0.2f);
                new EnemyMovementSystem().Advance(state, 0.5);
                Float2 logicalPosition = state.Position;
                view.Refresh();

                Assert.That(gameObject.transform.position,
                    Is.EqualTo(new Vector3(logicalPosition.X, 0.2f, logicalPosition.Y)));
                Assert.That(state.Position, Is.EqualTo(logicalPosition));
            }
            finally
            {
                Object.DestroyImmediate(gameObject);
            }
        }

        [Test]
        public void EnemyView_BindBattleEnemyStillTracksMovementState()
        {
            var path = new BattlePath("view", new[]
            {
                PathNode.Move(new Float2(1f, 2f)),
                PathNode.Move(new Float2(3f, 4f))
            });
            var enemy = new Bastion.Gameplay.Battle.BattleEnemy(
                0, 0, new EnemyRuntimeState(path, 1f), 10);
            var gameObject = new GameObject("EnemyViewTest");
            var view = gameObject.AddComponent<EnemyView>();

            try
            {
                view.Bind(enemy, 0.2f);
                Assert.That(gameObject.transform.position.y, Is.EqualTo(0.2f));
            }
            finally
            {
                Object.DestroyImmediate(gameObject);
            }
        }

        [Test]
        public void EnemyView_MissingStateReferencesAreSafe()
        {
            var gameObject = new GameObject("EnemyViewTest");
            var view = gameObject.AddComponent<EnemyView>();
            Assert.DoesNotThrow(view.Refresh);
            Object.DestroyImmediate(gameObject);
        }

        [UnityTest]
        public IEnumerator Installer_DisableDuringTickDoesNotFaultRunner()
        {
            var runnerObject = new GameObject("Runner");
            var runner = runnerObject.AddComponent<BattleRunner>();
            runner.Initialize();
            var installerObject = new GameObject("Installer");
            installerObject.SetActive(false);
            var installer = installerObject.AddComponent<BattlePrototypeInstaller>();

            SetField(installer, "enemyRoot", new GameObject("EnemyRoot").transform);
            SetField(installer, "agentRoot", new GameObject("AgentRoot").transform);
            SetField(installer, "drifterPrefab", new GameObject("DrifterPrefab"));
            SetField(installer, "pathfinderPrefab", new GameObject("PathfinderPrefab"));
            var uiObject = new GameObject("Ui");
            uiObject.SetActive(false);
            var hud = uiObject.AddComponent<BattleHudPresenter>();
            var input = uiObject.AddComponent<DeploymentInputController>();
            SetField(hud, "cardButton", CreateButton("Card"));
            SetField(hud, "lifeLabel", CreateText("Life"));
            SetField(hud, "progressLabel", CreateText("Progress"));
            SetField(hud, "commandPointsLabel", CreateText("CommandPoints"));
            SetField(hud, "deploymentCostLabel", CreateText("DeploymentCost"));
            SetField(hud, "cardStatusLabel", CreateText("CardStatus"));
            SetField(hud, "retreatButton", CreateButton("Retreat"));
            SetField(hud, "closeDetailButton", CreateButton("CloseDetail"));
            SetField(hud, "dismissDetailButton", CreateButton("DismissDetail"));
            SetField(hud, "operatorDetail", new GameObject("OperatorDetail"));
            SetField(hud, "cardSelection", new GameObject("CardSelection"));
            SetField(hud, "detailNameLabel", CreateText("DetailName"));
            SetField(hud, "detailStatusLabel", CreateText("DetailStatus"));
            SetField(hud, "detailCostLabel", CreateText("DetailCost"));
            Text detailHitPoints = CreateText("DetailHitPoints");
            Image detailHitPointsFill = CreateImage("DetailHitPointsFill");
            SetField(hud, "detailHitPointsLabel", detailHitPoints);
            SetField(hud, "detailHitPointsFill", detailHitPointsFill);
            SetField(hud, "detailSkillNameLabel", CreateText("DetailSkillName"));
            SetField(hud, "detailSkillStatusLabel", CreateText("DetailSkillStatus"));
            SetField(hud, "detailSkillProgressFill", CreateImage("DetailSkillProgressFill"));
            SetField(hud, "detailSkillButton", CreateButton("DetailSkillButton"));

            Transform hudRoot = new GameObject("HUD").transform;
            hudRoot.SetParent(uiObject.transform, false);
            Transform waveRoot = new GameObject("WaveStatus").transform;
            waveRoot.SetParent(hudRoot, false);
            Text waveTitle = CreateText("WaveTitle");
            waveTitle.transform.SetParent(waveRoot, false);
            Text waveDetail = CreateText("WaveDetail");
            waveDetail.transform.SetParent(waveRoot, false);
            Image[] waveSegments = new[]
            {
                CreateImage("WaveSegment_1"),
                CreateImage("WaveSegment_2"),
                CreateImage("WaveSegment_3")
            };
            foreach (Image segment in waveSegments)
                segment.transform.SetParent(waveRoot, false);
            SetField(hud, "waveTitleLabel", waveTitle);
            SetField(hud, "waveDetailLabel", waveDetail);
            SetField(hud, "waveSegments", waveSegments);

            BattleControlPresenter controls = CreateConfiguredControls(uiObject);
            Camera camera = new GameObject("Camera").AddComponent<Camera>();
            Transform tile = new GameObject("DeploymentTile").transform;
            SetField(input, "tileButton", CreateButton("Tile"));
            SetField(input, "directionButtons", new[]
                { CreateButton("North"), CreateButton("East"), CreateButton("South"), CreateButton("West") });
            SetField(input, "battleCamera", camera);
            SetField(input, "deploymentTile", tile);
            SetField(input, "highlight", new GameObject("Highlight"));
            SetField(input, "rangePreviews", new[] { new GameObject("Range0"), new GameObject("Range1") });
            SetField(installer, "hud", hud);
            SetField(installer, "deploymentInput", input);
            SetField(installer, "controls", controls);
            SetField(installer, "battleCamera", camera);
            var routeObject = new GameObject("RouteTelegraph");
            routeObject.transform.SetParent(installerObject.transform, false);
            LineRenderer routeBase = CreateRouteLine("RouteBase", routeObject.transform);
            LineRenderer routePulse = CreateRouteLine("RoutePulse", routeObject.transform);
            var routeTelegraph = routeObject.AddComponent<RouteTelegraphView>();
            SetField(routeTelegraph, "baseLineRenderer", routeBase);
            SetField(routeTelegraph, "pulseLineRenderer", routePulse);
            SetField(installer, "routeTelegraph", routeTelegraph);
            SetField(installer, "levelDefinition", LevelTestSessionFactory.CreateRuntimeAsset());
            installerObject.SetActive(true);
            yield return null;
            installer.enabled = false;
            yield return null;

            Assert.That(runner.IsFaulted, Is.False);
            Object.Destroy(detailHitPoints.gameObject);
            Object.Destroy(detailHitPointsFill.gameObject);
            Object.Destroy(runnerObject);
        }

        private static LineRenderer CreateRouteLine(string name, Transform parent)
        {
            var lineObject = new GameObject(name);
            lineObject.transform.SetParent(parent, false);
            LineRenderer line = lineObject.AddComponent<LineRenderer>();
            line.useWorldSpace = true;
            return line;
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

        private static Image CreateImage(string name)
        {
            return new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image))
                .GetComponent<Image>();
        }

        private static BattleControlPresenter CreateConfiguredControls(GameObject host)
        {
            BattleControlPresenter controls = host.AddComponent<BattleControlPresenter>();
            SetField(controls, "pauseButton", CreateButton("Pause"));
            SetField(controls, "normalButton", CreateButton("Normal"));
            SetField(controls, "fastButton", CreateButton("Fast"));
            SetField(controls, "normalSelection", new GameObject("NormalSelection"));
            SetField(controls, "fastSelection", new GameObject("FastSelection"));
            SetField(controls, "pauseOverlay", new GameObject("PauseOverlay"));
            SetField(controls, "pauseMenu", new GameObject("PauseMenu"));
            SetField(controls, "retryConfirmation", new GameObject("RetryConfirmation"));
            SetField(controls, "resumeButton", CreateButton("Resume"));
            SetField(controls, "openRetryButton", CreateButton("OpenRetry"));
            SetField(controls, "backButton", CreateButton("Back"));
            SetField(controls, "confirmRetryButton", CreateButton("ConfirmRetry"));
            SetField(controls, "outcomeShade", new GameObject("OutcomeShade"));
            SetField(controls, "outcomePanel", new GameObject("OutcomePanel"));
            SetField(controls, "outcomeTitleLabel", CreateText("OutcomeTitle"));
            SetField(controls, "outcomeLifeLabel", CreateText("OutcomeLife"));
            SetField(controls, "outcomeProgressLabel", CreateText("OutcomeProgress"));
            SetField(controls, "againButton", CreateButton("Again"));
            return controls;
        }

        private static void SetField<T>(object target, string name, T value)
        {
            target.GetType().GetField(name,
                BindingFlags.Instance | BindingFlags.NonPublic).SetValue(target, value);
        }
    }
}
