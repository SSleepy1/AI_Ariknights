using System;
using System.Collections;
using System.Collections.Generic;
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
using UnityEngine.EventSystems;
using UnityEngine.TestTools;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace Bastion.Tests.PlayMode
{
    public sealed class MinimalCombatPlayModeTests
    {
        // The Test Runner can advance at one fast battle tick per rendered frame.
        private const float AuthoredOutcomeTestTimeoutSeconds = 45f;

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
            Text commandPoints = CreateText("CommandPoints");
            Text deploymentCost = CreateText("DeploymentCost");
            Text cardStatus = CreateText("CardStatus");
            Button retreat = CreateButton("Retreat");
            Button closeDetail = CreateButton("CloseDetail");
            Button dismissDetail = CreateButton("DismissDetail");
            GameObject operatorDetail = new GameObject("OperatorDetail");
            GameObject cardSelection = new GameObject("CardSelection");
            Text detailName = CreateText("DetailName");
            Text detailStatus = CreateText("DetailStatus");
            Text detailCost = CreateText("DetailCost");
            Text detailHitPoints = CreateText("DetailHitPoints");
            Image detailHitPointsFill = CreateImage("DetailHitPointsFill");
            EventSystem eventSystem = new GameObject("EventSystem").AddComponent<EventSystem>();
            Float2 deploymentCenter = session.Rules.Map.Grid.GetWorldCenter(new GridCoord(3, 2));
            deploymentTile.position = new Vector3(deploymentCenter.X, 0f, deploymentCenter.Y);

            SetField(controller, "tileButton", tile);
            SetField(controller, "directionButtons", new[] { north, east, south, west });
            SetField(controller, "battleCamera", camera);
            SetField(controller, "deploymentTile", deploymentTile);
            SetField(controller, "highlight", highlight);
            SetField(controller, "rangePreviews", previews);
            ConfigureHud(hud, card, retreat, closeDetail, dismissDetail, life, progress,
                commandPoints, deploymentCost, cardStatus, operatorDetail, cardSelection,
                detailName, detailStatus, detailCost, detailHitPoints, detailHitPointsFill);

            try
            {
                root.SetActive(true);
                controller.Bind(session);
                hud.Bind(session, controller);
                Assert.That(life.text, Is.EqualTo("3"));
                Assert.That(progress.text, Is.EqualTo("0 / 7"));
                Assert.That(commandPoints.text, Is.EqualTo("10"));
                Assert.That(deploymentCost.text, Is.EqualTo("8"));
                Assert.That(cardStatus.text, Is.EqualTo("可部署"));
                Assert.That(operatorDetail.activeSelf, Is.False);
                Assert.That(retreat.gameObject.activeSelf, Is.False);
                Assert.That(card.interactable, Is.True);

                card.onClick.Invoke();
                Assert.That(operatorDetail.activeSelf, Is.True);
                Assert.That(cardSelection.activeSelf, Is.True);
                Assert.That(detailName.text, Is.EqualTo("干员：寻路者"));
                Assert.That(detailStatus.text, Is.EqualTo("可部署"));
                Assert.That(detailCost.text, Is.EqualTo("下次费用  8"));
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
                GridCoord tileCell = session.Rules.Map.Grid.GetCell(new Float2(
                    deploymentTile.position.x, deploymentTile.position.z));
                GridCoord[] expectedRange = session.Rules.AttackRange.GetCells(
                    tileCell, GridDirection.West);
                for (int index = 0; index < previews.Length; index++)
                {
                    Float2 center = session.Rules.Map.Grid.GetWorldCenter(expectedRange[index]);
                    Assert.That(previews[index].transform.position,
                        Is.EqualTo(new Vector3(center.X, deploymentTile.position.y, center.Y)));
                }

                session.Tick();
                yield return null;

                Assert.That(session.State.Pathfinder.IsDeployed, Is.True);
                Assert.That(session.State.Pathfinder.Facing, Is.EqualTo(GridDirection.West));
                Assert.That(session.State.CommandPoints, Is.EqualTo(2));
                Assert.That(commandPoints.text, Is.EqualTo("2"));
                Assert.That(deploymentCost.text, Is.EqualTo("12"));
                Assert.That(cardStatus.text, Is.EqualTo("已部署"));
                Assert.That(detailStatus.text, Is.EqualTo("已部署"));
                Assert.That(retreat.gameObject.activeSelf, Is.True);
                Assert.That(retreat.interactable, Is.True);
                Assert.That(card.interactable, Is.True);
                Assert.That(progress.text, Is.EqualTo("0 / 7"));
                Assert.That(tile.gameObject.activeSelf, Is.False);
                Assert.That(west.gameObject.activeSelf, Is.False);
                Assert.That(previews[0].activeSelf, Is.False);

                dismissDetail.onClick.Invoke();
                Assert.That(operatorDetail.activeSelf, Is.False);
                Assert.That(cardSelection.activeSelf, Is.False);
                Assert.That(tile.gameObject.activeSelf, Is.False);
                foreach (Button direction in new[] { north, east, south, west })
                    Assert.That(direction.gameObject.activeSelf, Is.False);
                foreach (GameObject preview in previews)
                    Assert.That(preview.activeSelf, Is.False);
                card.onClick.Invoke();
                Assert.That(operatorDetail.activeSelf, Is.True);
                Assert.That(tile.gameObject.activeSelf, Is.False);

                retreat.onClick.Invoke();
                Assert.That(session.State.Pathfinder.IsDeployed, Is.True);
                Assert.That(session.State.CommandPoints, Is.EqualTo(2));

                session.Tick();
                yield return null;

                Assert.That(session.State.Pathfinder.IsDeployed, Is.False);
                Assert.That(session.State.CommandPoints, Is.EqualTo(6));
                Assert.That(commandPoints.text, Is.EqualTo("6"));
                Assert.That(deploymentCost.text, Is.EqualTo("12"));
                Assert.That(cardStatus.text, Is.EqualTo("再部署中 12.0s"));
                Assert.That(retreat.gameObject.activeSelf, Is.False);
                Assert.That(card.interactable, Is.True);
                card.onClick.Invoke();
                Assert.That(operatorDetail.activeSelf, Is.True);
                Assert.That(detailStatus.text, Is.EqualTo("再部署中 12.0s"));
                Assert.That(tile.gameObject.activeSelf, Is.False);
                dismissDetail.onClick.Invoke();
                Assert.That(operatorDetail.activeSelf, Is.False);
                Assert.That(cardSelection.activeSelf, Is.False);
                Assert.That(tile.gameObject.activeSelf, Is.False);
                foreach (Button direction in new[] { north, east, south, west })
                    Assert.That(direction.gameObject.activeSelf, Is.False);
                foreach (GameObject preview in previews)
                    Assert.That(preview.activeSelf, Is.False);

                for (int index = 0; index < session.Rules.EnemyCount; index++)
                {
                    BattleEnemy enemy = session.SpawnEnemyForTests();
                    session.ApplyDamageForTests(enemy.Sequence, 999);
                }
                session.Tick();
                yield return null;

                Assert.That(progress.text, Is.EqualTo("7 / 7"));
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
                Object.Destroy(commandPoints.gameObject);
                Object.Destroy(deploymentCost.gameObject);
                Object.Destroy(cardStatus.gameObject);
                Object.Destroy(retreat.gameObject);
                Object.Destroy(closeDetail.gameObject);
                Object.Destroy(dismissDetail.gameObject);
                Object.Destroy(operatorDetail);
                Object.Destroy(cardSelection);
                Object.Destroy(detailName.gameObject);
                Object.Destroy(detailStatus.gameObject);
                Object.Destroy(detailCost.gameObject);
                Object.Destroy(detailHitPoints.gameObject);
                Object.Destroy(detailHitPointsFill.gameObject);
                Object.Destroy(eventSystem.gameObject);
            }
        }

        [Test]
        public void Hud_ToggleOperatorDetailSharesCardBehaviorAndHonorsGuards()
        {
            BattleSession session = CreateSession();
            GameObject root = new GameObject("GuardedDetailHud");
            root.SetActive(false);
            BattleHudPresenter hud = root.AddComponent<BattleHudPresenter>();
            DeploymentInputController controller = root.AddComponent<DeploymentInputController>();
            controller.enabled = false;
            Button card = CreateButton("Card");
            Button retreat = CreateButton("Retreat");
            Button closeDetail = CreateButton("CloseDetail");
            Button dismissDetail = CreateButton("DismissDetail");
            Text life = CreateText("Life");
            Text progress = CreateText("Progress");
            Text commandPoints = CreateText("CommandPoints");
            Text deploymentCost = CreateText("DeploymentCost");
            Text cardStatus = CreateText("CardStatus");
            GameObject operatorDetail = new GameObject("OperatorDetail");
            GameObject cardSelection = new GameObject("CardSelection");
            Text detailName = CreateText("DetailName");
            Text detailStatus = CreateText("DetailStatus");
            Text detailCost = CreateText("DetailCost");
            Text detailHitPoints = CreateText("DetailHitPoints");
            Image detailHitPointsFill = CreateImage("DetailHitPointsFill");
            ConfigureHud(hud, card, retreat, closeDetail, dismissDetail, life, progress,
                commandPoints, deploymentCost, cardStatus, operatorDetail, cardSelection,
                detailName, detailStatus, detailCost, detailHitPoints, detailHitPointsFill);

            try
            {
                root.SetActive(true);
                hud.Bind(session, controller);

                hud.ToggleOperatorDetail();
                Assert.That(operatorDetail.activeSelf, Is.True);
                Assert.That(detailName.text, Is.EqualTo("干员：寻路者"));

                card.onClick.Invoke();
                Assert.That(operatorDetail.activeSelf, Is.False);

                hud.SetInteractionEnabled(false);
                hud.ToggleOperatorDetail();
                Assert.That(operatorDetail.activeSelf, Is.False);

                hud.SetInteractionEnabled(true);
                for (int index = 0; index < session.Rules.InitialLife; index++)
                {
                    session.SpawnEnemyForTests();
                    session.LeakForTests(index);
                }
                session.Tick();

                hud.ToggleOperatorDetail();
                Assert.That(operatorDetail.activeSelf, Is.False);
            }
            finally
            {
                Object.DestroyImmediate(root);
                Object.DestroyImmediate(card.gameObject);
                Object.DestroyImmediate(retreat.gameObject);
                Object.DestroyImmediate(closeDetail.gameObject);
                Object.DestroyImmediate(dismissDetail.gameObject);
                Object.DestroyImmediate(life.gameObject);
                Object.DestroyImmediate(progress.gameObject);
                Object.DestroyImmediate(commandPoints.gameObject);
                Object.DestroyImmediate(deploymentCost.gameObject);
                Object.DestroyImmediate(cardStatus.gameObject);
                Object.DestroyImmediate(operatorDetail);
                Object.DestroyImmediate(cardSelection);
                Object.DestroyImmediate(detailName.gameObject);
                Object.DestroyImmediate(detailStatus.gameObject);
                Object.DestroyImmediate(detailCost.gameObject);
                Object.DestroyImmediate(detailHitPoints.gameObject);
                Object.DestroyImmediate(detailHitPointsFill.gameObject);
            }
        }

        [UnityTest]
        public IEnumerator Hud_RefreshesPathfinderHitPointsAndDefeatState()
        {
            yield return null;
            BattleSession session = CreateSession();
            GameObject root = new GameObject("PathfinderHitPointsHud");
            root.SetActive(false);
            BattleHudPresenter hud = root.AddComponent<BattleHudPresenter>();
            DeploymentInputController controller = root.AddComponent<DeploymentInputController>();
            controller.enabled = false;
            Button card = CreateButton("Card");
            Button retreat = CreateButton("Retreat");
            Button closeDetail = CreateButton("CloseDetail");
            Button dismissDetail = CreateButton("DismissDetail");
            Text life = CreateText("Life");
            Text progress = CreateText("Progress");
            Text commandPoints = CreateText("CommandPoints");
            Text deploymentCost = CreateText("DeploymentCost");
            Text cardStatus = CreateText("CardStatus");
            GameObject operatorDetail = new GameObject("OperatorDetail");
            GameObject cardSelection = new GameObject("CardSelection");
            Text detailName = CreateText("DetailName");
            Text detailStatus = CreateText("DetailStatus");
            Text detailCost = CreateText("DetailCost");
            Text detailHitPoints = CreateText("DetailHitPoints");
            Image detailHitPointsFill = CreateImage("DetailHitPointsFill");
            ConfigureHud(hud, card, retreat, closeDetail, dismissDetail, life, progress,
                commandPoints, deploymentCost, cardStatus, operatorDetail, cardSelection,
                detailName, detailStatus, detailCost, detailHitPoints, detailHitPointsFill);

            try
            {
                root.SetActive(true);
                hud.Bind(session, controller);

                Assert.That(detailHitPoints.text, Is.EqualTo("生命  360 / 360"));
                Assert.That(detailHitPointsFill.fillAmount, Is.EqualTo(1f));

                Assert.That(session.TryQueueDeploy(
                    new GridCoord(3, 2), GridDirection.West), Is.True);
                session.Tick();
                hud.ToggleOperatorDetail();
                session.State.Pathfinder.TakeDamage(160);
                InvokeHudRefresh(hud);

                Assert.That(detailHitPoints.text, Is.EqualTo("生命  200 / 360"));
                Assert.That(detailHitPointsFill.fillAmount, Is.EqualTo(200f / 360f).Within(1e-6f));
                Assert.That(retreat.gameObject.activeSelf, Is.True);

                session.State.Pathfinder.TakeDamage(200);
                session.State.Pathfinder.Defeat(session.Rules.RedeployCooldownTicks);
                InvokeHudRefresh(hud);

                Assert.That(detailHitPoints.text, Is.EqualTo("生命  0 / 360"));
                Assert.That(detailStatus.text, Is.EqualTo("已击倒 / 再部署中 12.0s"));
                Assert.That(detailHitPointsFill.fillAmount, Is.Zero);
                Assert.That(retreat.gameObject.activeSelf, Is.False);
            }
            finally
            {
                Object.DestroyImmediate(root);
                Object.DestroyImmediate(card.gameObject);
                Object.DestroyImmediate(retreat.gameObject);
                Object.DestroyImmediate(closeDetail.gameObject);
                Object.DestroyImmediate(dismissDetail.gameObject);
                Object.DestroyImmediate(life.gameObject);
                Object.DestroyImmediate(progress.gameObject);
                Object.DestroyImmediate(commandPoints.gameObject);
                Object.DestroyImmediate(deploymentCost.gameObject);
                Object.DestroyImmediate(cardStatus.gameObject);
                Object.DestroyImmediate(operatorDetail);
                Object.DestroyImmediate(cardSelection);
                Object.DestroyImmediate(detailName.gameObject);
                Object.DestroyImmediate(detailStatus.gameObject);
                Object.DestroyImmediate(detailCost.gameObject);
                Object.DestroyImmediate(detailHitPoints.gameObject);
                Object.DestroyImmediate(detailHitPointsFill.gameObject);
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
            Button card = CreateButton("Card");
            Button retreat = CreateButton("Retreat");
            Button closeDetail = CreateButton("CloseDetail");
            Button dismissDetail = CreateButton("DismissDetail");
            Text life = CreateText("Life");
            Text progress = CreateText("Progress");
            Text commandPoints = CreateText("CommandPoints");
            Text deploymentCost = CreateText("DeploymentCost");
            Text cardStatus = CreateText("CardStatus");
            GameObject operatorDetail = new GameObject("OperatorDetail");
            GameObject cardSelection = new GameObject("CardSelection");
            Text detailName = CreateText("DetailName");
            Text detailStatus = CreateText("DetailStatus");
            Text detailCost = CreateText("DetailCost");
            Text detailHitPoints = CreateText("DetailHitPoints");
            Image detailHitPointsFill = CreateImage("DetailHitPointsFill");
            ConfigureHud(hud, card, retreat, closeDetail, dismissDetail, life, progress,
                commandPoints, deploymentCost, cardStatus, operatorDetail, cardSelection,
                detailName, detailStatus, detailCost, detailHitPoints, detailHitPointsFill);

            root.SetActive(true);
            hud.Bind(session, controller);
            for (int index = 0; index < session.Rules.InitialLife; index++)
            {
                session.SpawnEnemyForTests();
                session.LeakForTests(index);
            }
            session.Tick();
            yield return null;

            Assert.That(life.text, Is.EqualTo("0"));
            Assert.That(progress.text, Is.EqualTo("3 / 7"));
            Object.Destroy(root);
            Object.Destroy(card.gameObject);
            Object.Destroy(retreat.gameObject);
            Object.Destroy(closeDetail.gameObject);
            Object.Destroy(dismissDetail.gameObject);
            Object.Destroy(life.gameObject);
            Object.Destroy(progress.gameObject);
            Object.Destroy(commandPoints.gameObject);
            Object.Destroy(deploymentCost.gameObject);
            Object.Destroy(cardStatus.gameObject);
            Object.Destroy(operatorDetail);
            Object.Destroy(cardSelection);
            Object.Destroy(detailName.gameObject);
            Object.Destroy(detailStatus.gameObject);
            Object.Destroy(detailCost.gameObject);
            Object.Destroy(detailHitPoints.gameObject);
            Object.Destroy(detailHitPointsFill.gameObject);
        }

        [UnityTest]
        public IEnumerator DeploymentInput_DisableCancelsAndRejectsUntilExplicitlyReenabled()
        {
            BattleSession session = CreateSession();
            GameObject root = new GameObject("PauseSafeDeploymentInput");
            root.SetActive(false);
            DeploymentInputController controller = root.AddComponent<DeploymentInputController>();
            Button tile = CreateButton("PauseTile");
            Button[] directions =
            {
                CreateButton("PauseNorth"), CreateButton("PauseEast"),
                CreateButton("PauseSouth"), CreateButton("PauseWest")
            };
            GameObject highlight = new GameObject("PauseHighlight");
            GameObject[] previews = { new GameObject("PauseRange0"), new GameObject("PauseRange1") };
            Camera camera = new GameObject("PauseCamera").AddComponent<Camera>();
            Transform deploymentTile = new GameObject("PauseDeploymentTile").transform;
            SetField(controller, "tileButton", tile);
            SetField(controller, "directionButtons", directions);
            SetField(controller, "battleCamera", camera);
            SetField(controller, "deploymentTile", deploymentTile);
            SetField(controller, "highlight", highlight);
            SetField(controller, "rangePreviews", previews);

            try
            {
                root.SetActive(true);
                controller.Bind(session);
                controller.BeginPlacement();
                Assert.That(tile.gameObject.activeSelf, Is.True);

                controller.SetInteractionEnabled(false);
                Assert.That(tile.gameObject.activeSelf, Is.False);
                Assert.That(highlight.activeSelf, Is.False);
                foreach (Button button in directions)
                    Assert.That(button.gameObject.activeSelf, Is.False);
                foreach (GameObject preview in previews)
                    Assert.That(preview.activeSelf, Is.False);

                controller.BeginPlacement();
                Assert.That(tile.gameObject.activeSelf, Is.False);
                controller.SetInteractionEnabled(true);
                Assert.That(tile.gameObject.activeSelf, Is.False,
                    "Resume must not reopen an abandoned placement.");
                controller.BeginPlacement();
                Assert.That(tile.gameObject.activeSelf, Is.True);
            }
            finally
            {
                Object.Destroy(root);
                Object.Destroy(tile.gameObject);
                foreach (Button button in directions) Object.Destroy(button.gameObject);
                Object.Destroy(highlight);
                foreach (GameObject preview in previews) Object.Destroy(preview);
                Object.Destroy(camera.gameObject);
                Object.Destroy(deploymentTile.gameObject);
            }

            yield return null;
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
            Button retreat = CreateButton("Retreat");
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
            ConfigureHud(hud, card, retreat, CreateButton("CloseDetail"),
                CreateButton("DismissDetail"), CreateText("Life"), CreateText("Progress"),
                CreateText("CommandPoints"), CreateText("DeploymentCost"),
                CreateText("CardStatus"), new GameObject("OperatorDetail"),
                new GameObject("CardSelection"), CreateText("DetailName"),
                CreateText("DetailStatus"), CreateText("DetailCost"),
                CreateText("DetailHitPoints"), CreateImage("DetailHitPointsFill"));
            SetField(installer, "enemyRoot", new GameObject("EnemyRoot").transform);
            SetField(installer, "agentRoot", new GameObject("AgentRoot").transform);
            SetField(installer, "drifterPrefab", new GameObject("DrifterPrefab"));
            SetField(installer, "pathfinderPrefab", new GameObject("PathfinderPrefab"));
            SetField(installer, "levelDefinition", LevelTestSessionFactory.CreateRuntimeAsset());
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
                Object.Destroy(retreat.gameObject);
                Object.Destroy(tile.gameObject);
                foreach (Button direction in directions) Object.Destroy(direction.gameObject);
                Object.Destroy(highlight);
                foreach (GameObject preview in previews) Object.Destroy(preview);
            }
        }

        [Test]
        public void PathfinderView_ClickSelectionUsesOneTriggerAndLeftButtonOnly()
        {
            var state = new PathfinderRuntimeState(8, 360);
            state.Deploy(new GridCoord(3, 2), GridDirection.West, 0, 8, 12);
            var root = new GameObject("PathfinderViewSelectionTest");
            new GameObject("VisualRoot").transform.SetParent(root.transform, false);
            var view = root.AddComponent<PathfinderView>();
            EventSystem eventSystem = new GameObject("EventSystem").AddComponent<EventSystem>();
            int selectedCount = 0;

            try
            {
                view.Bind(state, 0.2f, () => selectedCount++);
                view.Bind(state, 0.2f, () => selectedCount++);

                BoxCollider[] colliders = root.GetComponents<BoxCollider>();
                Assert.That(colliders, Has.Length.EqualTo(1));
                Assert.That(colliders[0].isTrigger, Is.True);
                Assert.That(colliders[0].center, Is.EqualTo(new Vector3(0f, 0.75f, 0f)));
                Assert.That(colliders[0].size, Is.EqualTo(new Vector3(1.1f, 1.5f, 1.1f)));

                view.OnPointerClick(null);
                Assert.That(selectedCount, Is.EqualTo(0));

                view.OnPointerClick(new PointerEventData(eventSystem)
                {
                    button = PointerEventData.InputButton.Right
                });
                Assert.That(selectedCount, Is.EqualTo(0));

                view.OnPointerClick(new PointerEventData(eventSystem)
                {
                    button = PointerEventData.InputButton.Left
                });
                Assert.That(selectedCount, Is.EqualTo(1));

                view.Bind(state, 0.2f);
                view.OnPointerClick(new PointerEventData(eventSystem)
                {
                    button = PointerEventData.InputButton.Left
                });
                Assert.That(selectedCount, Is.EqualTo(1));
            }
            finally
            {
                Object.DestroyImmediate(root);
                Object.DestroyImmediate(eventSystem.gameObject);
            }
        }

        [Test]
        public void PathfinderView_RefreshesGridCenterAndCardinalRotation()
        {
            var gameObject = new GameObject("PathfinderViewTest");
            var view = gameObject.AddComponent<PathfinderView>();

            try
            {
                var grid = LevelTestSessionFactory.CanonicalMap().Grid;
                foreach (GridDirection direction in Enum.GetValues(typeof(GridDirection)))
                {
                    var state = new PathfinderRuntimeState(8, 360);
                    state.Deploy(new GridCoord(3, 2), direction, 0, 8, 12);
                    view.Bind(state, 0.4f, grid, null);
                    view.Refresh();

                    Float2 center = grid.GetWorldCenter(state.Cell);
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
        public IEnumerator PathfinderView_PlayAttackMovesVisualRootAndRestoresAuthoredPose()
        {
            var state = new PathfinderRuntimeState(8, 360);
            state.Deploy(new GridCoord(3, 2), GridDirection.West, 0, 8, 12);
            var root = new GameObject("PathfinderViewTest");
            var visualRoot = new GameObject("VisualRoot").transform;
            visualRoot.SetParent(root.transform, false);
            var authoredLocalPosition = new Vector3(0.07f, 0.11f, -0.05f);
            visualRoot.localPosition = authoredLocalPosition;
            var view = root.AddComponent<PathfinderView>();

            try
            {
                var grid = LevelTestSessionFactory.CanonicalMap().Grid;
                view.Bind(state, 0.4f, grid, null);
                Float2 center = grid.GetWorldCenter(state.Cell);
                var expectedRootPosition = new Vector3(center.X, 0.4f, center.Y);
                Vector3 authoredWorldPosition = visualRoot.position;
                float peakDistance = 0f;
                float elapsed = 0f;

                view.PlayAttack();
                while (elapsed < 0.16f)
                {
                    yield return null;
                    elapsed += Time.unscaledDeltaTime;
                    Assert.That(root.transform.position, Is.EqualTo(expectedRootPosition));
                    peakDistance = Mathf.Max(peakDistance,
                        Vector3.Distance(visualRoot.position, authoredWorldPosition));
                }

                yield return null;

                Assert.That(root.transform.position, Is.EqualTo(expectedRootPosition));
                Assert.That(peakDistance, Is.EqualTo(0.18f).Within(0.01f));
                Assert.That(Vector3.Distance(visualRoot.localPosition, authoredLocalPosition),
                    Is.LessThanOrEqualTo(0.01f));
            }
            finally
            {
                Object.Destroy(root);
            }
        }

        [UnityTest]
        public IEnumerator PathfinderView_PresentDamageAndDefeatLockSelectionAndRestoreIndexedState()
        {
            GameObject root = null;
            Material material = null;
            EventSystem eventSystem = null;

            try
            {
                var state = new PathfinderRuntimeState(8, 360);
                state.Deploy(new GridCoord(3, 2), GridDirection.West, 0, 8, 12);
                root = new GameObject("PathfinderViewDamageDefeatTest");
                Transform visualRoot = new GameObject("VisualRoot").transform;
                visualRoot.SetParent(root.transform, false);
                Vector3 authoredLocalPosition = new Vector3(0.07f, 0.11f, -0.05f);
                visualRoot.localPosition = authoredLocalPosition;
                GameObject mesh = GameObject.CreatePrimitive(PrimitiveType.Cube);
                mesh.transform.SetParent(visualRoot, false);
                Renderer renderer = mesh.GetComponent<Renderer>();
                Shader shader = Shader.Find("Universal Render Pipeline/Lit");
                Assert.That(shader, Is.Not.Null);
                material = new Material(shader);
                renderer.sharedMaterial = material;
                int baseColorId = Shader.PropertyToID("_BaseColor");
                int smoothnessId = Shader.PropertyToID("_Smoothness");
                Color originalColor = new Color(0.18f, 0.42f, 0.67f, 0.9f);
                var originalBlock = new MaterialPropertyBlock();
                originalBlock.SetColor(baseColorId, originalColor);
                originalBlock.SetFloat(smoothnessId, 0.37f);
                renderer.SetPropertyBlock(originalBlock, 0);
                PathfinderView view = root.AddComponent<PathfinderView>();
                eventSystem = new GameObject("EventSystem").AddComponent<EventSystem>();
                int selectionCount = 0;
                bool defeatCompleted = false;

                view.Bind(state, 0.2f, () => selectionCount++);
                Vector3 logicalRootPosition = root.transform.position;
                var displayedBlock = new MaterialPropertyBlock();
                view.PlayAttack();
                view.PresentDamage(root.transform.right);
                Assert.That(view.IsAttackPlaying, Is.True);
                Assert.That(view.IsDamagePlaying, Is.True);

                bool observedWhite = false;
                bool observedComposedAxes = false;
                float feedbackDeadline = Time.realtimeSinceStartup + 0.75f;
                while ((view.IsAttackPlaying || view.IsDamagePlaying) &&
                       Time.realtimeSinceStartup < feedbackDeadline)
                {
                    yield return null;
                    Assert.That(root.transform.position, Is.EqualTo(logicalRootPosition));
                    renderer.GetPropertyBlock(displayedBlock, 0);
                    observedWhite |= MaximumColorChannelDistance(
                        displayedBlock.GetColor(baseColorId), Color.white) <= 0.02f;
                    if (view.IsAttackPlaying && view.IsDamagePlaying)
                    {
                        observedComposedAxes |=
                            Mathf.Abs(visualRoot.localPosition.x - authoredLocalPosition.x) > 0.001f &&
                            Mathf.Abs(visualRoot.localPosition.z - authoredLocalPosition.z) > 0.001f;
                    }
                }

                Assert.That(view.IsAttackPlaying, Is.False,
                    $"Feedback deadline expired; attack={view.IsAttackPlaying}, " +
                    $"damage={view.IsDamagePlaying}, pose={visualRoot.localPosition}");
                Assert.That(view.IsDamagePlaying, Is.False,
                    $"Feedback deadline expired; attack={view.IsAttackPlaying}, " +
                    $"damage={view.IsDamagePlaying}, pose={visualRoot.localPosition}");
                Assert.That(observedWhite, Is.True);
                Assert.That(observedComposedAxes, Is.True);
                Assert.That(Vector3.Distance(visualRoot.localPosition, authoredLocalPosition),
                    Is.LessThanOrEqualTo(0.01f));
                renderer.GetPropertyBlock(displayedBlock, 0);
                Assert.That(MaximumColorChannelDistance(
                    displayedBlock.GetColor(baseColorId), originalColor), Is.LessThanOrEqualTo(0.01f));
                Assert.That(displayedBlock.GetFloat(smoothnessId), Is.EqualTo(0.37f).Within(0.001f));

                int defeatCompletionCount = 0;
                int ignoredCompletionCount = 0;
                view.PlayDefeat(() =>
                {
                    defeatCompletionCount++;
                    defeatCompleted = true;
                });
                view.PlayDefeat(() => ignoredCompletionCount++);
                view.OnPointerClick(new PointerEventData(eventSystem)
                {
                    button = PointerEventData.InputButton.Left
                });
                Assert.That(selectionCount, Is.Zero, "Defeated View must reject field selection.");

                bool observedRed = false;
                bool observedSink = false;
                float defeatDeadline = Time.realtimeSinceStartup + 1f;
                while (!defeatCompleted && Time.realtimeSinceStartup < defeatDeadline)
                {
                    yield return null;
                    Assert.That(root.transform.position, Is.EqualTo(logicalRootPosition));
                    observedSink |= visualRoot.localPosition.y < authoredLocalPosition.y;
                    renderer.GetPropertyBlock(displayedBlock, 0);
                    Color displayedColor = displayedBlock.GetColor(baseColorId);
                    observedRed |= displayedColor.r > displayedColor.g + 0.2f;
                }

                Assert.That(defeatCompleted, Is.True,
                    $"Defeat deadline expired; attack={view.IsAttackPlaying}, " +
                    $"damage={view.IsDamagePlaying}, defeat={view.IsDefeatPlaying}, " +
                    $"pose={visualRoot.localPosition}");
                Assert.That(defeatCompletionCount, Is.EqualTo(1));
                Assert.That(ignoredCompletionCount, Is.Zero);
                Assert.That(view.IsDefeatPlaying, Is.False);
                Assert.That(observedRed, Is.True);
                Assert.That(observedSink, Is.True);
                Assert.That(Vector3.Distance(visualRoot.localPosition, authoredLocalPosition),
                    Is.LessThanOrEqualTo(0.01f));
                renderer.GetPropertyBlock(displayedBlock, 0);
                Assert.That(displayedBlock.GetFloat(smoothnessId), Is.EqualTo(0.37f).Within(0.001f));
                Assert.That(MaximumColorChannelDistance(
                    displayedBlock.GetColor(baseColorId), originalColor), Is.LessThanOrEqualTo(0.01f));

                bool bindCancelledDefeat = false;
                view.PlayDefeat(() => bindCancelledDefeat = true);
                view.Bind(state, 0.2f, () => selectionCount++);
                Assert.That(view.IsDefeatPlaying, Is.False);
                Assert.That(bindCancelledDefeat, Is.False);
                view.OnPointerClick(new PointerEventData(eventSystem)
                {
                    button = PointerEventData.InputButton.Left
                });
                Assert.That(selectionCount, Is.EqualTo(1));

                bool disableCancelledDefeat = false;
                view.PlayDefeat(() => disableCancelledDefeat = true);
                yield return null;
                Assert.That(view.IsDefeatPlaying, Is.True);
                view.enabled = false;
                Assert.That(view.IsDefeatPlaying, Is.False);
                Assert.That(disableCancelledDefeat, Is.False);
                Assert.That(Vector3.Distance(visualRoot.localPosition, authoredLocalPosition),
                    Is.LessThanOrEqualTo(0.01f));
                renderer.GetPropertyBlock(displayedBlock, 0);
                Assert.That(displayedBlock.GetFloat(smoothnessId), Is.EqualTo(0.37f).Within(0.001f));
                Assert.That(MaximumColorChannelDistance(
                    displayedBlock.GetColor(baseColorId), originalColor), Is.LessThanOrEqualTo(0.01f));
            }
            finally
            {
                if (root != null)
                    Object.Destroy(root);
                if (material != null)
                    Object.Destroy(material);
                if (eventSystem != null)
                    Object.Destroy(eventSystem.gameObject);
            }
        }

        [UnityTest]
        public IEnumerator EnemyView_SimultaneousAttackAndDamageOffsetsRestoreAuthoredPose()
        {
            EnemyRuntimeState state = CreateEnemyRuntimeState();
            var enemy = new BattleEnemy(0, 0, state, 10);
            GameObject root = null;
            Transform visualRoot = null;
            GameObject mesh = null;
            Material material = null;

            try
            {
                root = new GameObject("EnemyViewSimultaneousFeedbackTest");
                visualRoot = new GameObject("VisualRoot").transform;
                visualRoot.SetParent(root.transform, false);
                Vector3 authoredLocalPosition = new Vector3(0.04f, 0.09f, -0.06f);
                visualRoot.localPosition = authoredLocalPosition;
                mesh = GameObject.CreatePrimitive(PrimitiveType.Cube);
                mesh.transform.SetParent(visualRoot, false);
                Renderer renderer = mesh.GetComponent<Renderer>();
                Shader shader = Shader.Find("Universal Render Pipeline/Lit");
                Assert.That(shader, Is.Not.Null);
                material = new Material(shader);
                renderer.sharedMaterial = material;
                EnemyView view = root.AddComponent<EnemyView>();
                view.Bind(enemy, 0.2f);
                Vector3 logicalPosition = root.transform.position;
                bool observedVisualOffset = false;
                bool observedOrthogonalAxes = false;
                bool observedAttackAfterDamage = false;
                float deadline = Time.realtimeSinceStartup + 0.75f;

                view.PresentAttack(Vector3.forward);
                InvokePresentDamage(view, Vector3.right);

                Assert.That(view.IsAttackPlaying, Is.True);
                Assert.That(view.IsDamagePlaying, Is.True);
                while ((view.IsAttackPlaying || view.IsDamagePlaying) &&
                       Time.realtimeSinceStartup < deadline)
                {
                    yield return null;
                    Assert.That(root.transform.position, Is.EqualTo(logicalPosition));
                    observedVisualOffset |= Vector3.Distance(
                        visualRoot.localPosition, authoredLocalPosition) > 0.001f;
                    if (view.IsAttackPlaying && view.IsDamagePlaying)
                    {
                        observedOrthogonalAxes |=
                            Mathf.Abs(visualRoot.localPosition.x - authoredLocalPosition.x) > 0.001f &&
                            Mathf.Abs(visualRoot.localPosition.z - authoredLocalPosition.z) > 0.001f;
                    }
                    if (!view.IsDamagePlaying && view.IsAttackPlaying)
                    {
                        observedAttackAfterDamage |=
                            Mathf.Abs(visualRoot.localPosition.z - authoredLocalPosition.z) > 0.001f;
                    }
                }

                Assert.That(view.IsAttackPlaying, Is.False);
                Assert.That(view.IsDamagePlaying, Is.False);
                Assert.That(observedVisualOffset, Is.True);
                Assert.That(observedOrthogonalAxes, Is.True);
                Assert.That(observedAttackAfterDamage, Is.True);
                Assert.That(Vector3.Distance(visualRoot.localPosition, authoredLocalPosition),
                    Is.LessThanOrEqualTo(0.01f));
            }
            finally
            {
                if (root != null)
                    Object.Destroy(root);
                if (material != null)
                    Object.Destroy(material);
            }
        }

        [UnityTest]
        public IEnumerator EnemyView_PresentDamageRecoilsFlashesAndRestoresEmptyIndexedBlock()
        {
            EnemyRuntimeState state = CreateEnemyRuntimeState();
            GameObject root = new GameObject("EnemyViewDamageTest");
            Transform visualRoot = new GameObject("VisualRoot").transform;
            visualRoot.SetParent(root.transform, false);
            Vector3 authoredLocalPosition = new Vector3(0.03f, 0.08f, -0.04f);
            Quaternion authoredLocalRotation = Quaternion.Euler(0f, 90f, 0f);
            visualRoot.localPosition = authoredLocalPosition;
            visualRoot.localRotation = authoredLocalRotation;
            GameObject mesh = GameObject.CreatePrimitive(PrimitiveType.Cube);
            mesh.transform.SetParent(visualRoot, false);
            Renderer renderer = mesh.GetComponent<Renderer>();
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            Assert.That(shader, Is.Not.Null);
            var material = new Material(shader) { color = new Color(0.2f, 0.35f, 0.5f, 1f) };
            renderer.sharedMaterial = material;
            var view = root.AddComponent<EnemyView>();

            try
            {
                view.Bind(state, 0.2f);
                Vector3 logicalPosition = root.transform.position;
                Vector3 authoredWorldPosition = visualRoot.position;
                float peakRecoil = 0f;
                float closestWhiteDistance = float.PositiveInfinity;
                float deadline = Time.realtimeSinceStartup + 0.5f;
                int baseColorId = Shader.PropertyToID("_BaseColor");
                var displayedBlock = new MaterialPropertyBlock();

                InvokePresentDamage(view, Vector3.right);
                while (view.IsDamagePlaying && Time.realtimeSinceStartup < deadline)
                {
                    yield return null;
                    Assert.That(root.transform.position, Is.EqualTo(logicalPosition));
                    Assert.That(Quaternion.Angle(visualRoot.localRotation, authoredLocalRotation),
                        Is.LessThan(0.01f));
                    peakRecoil = Mathf.Max(peakRecoil,
                        Vector3.Distance(visualRoot.position, authoredWorldPosition));
                    renderer.GetPropertyBlock(displayedBlock, 0);
                    Color displayedColor = displayedBlock.GetColor(baseColorId);
                    closestWhiteDistance = Mathf.Min(closestWhiteDistance,
                        MaximumColorChannelDistance(displayedColor, Color.white));
                }

                Assert.That(view.IsDamagePlaying, Is.False);
                Assert.That(peakRecoil, Is.EqualTo(0.12f).Within(0.01f));
                Assert.That(closestWhiteDistance, Is.LessThanOrEqualTo(0.01f));
                Assert.That(Vector3.Distance(visualRoot.localPosition, authoredLocalPosition),
                    Is.LessThanOrEqualTo(0.01f));
                Assert.That(Quaternion.Angle(visualRoot.localRotation, authoredLocalRotation),
                    Is.LessThan(0.01f));
                var restoredBlock = new MaterialPropertyBlock();
                renderer.GetPropertyBlock(restoredBlock, 0);
                Assert.That(restoredBlock.isEmpty, Is.True);
            }
            finally
            {
                Object.Destroy(root);
                Object.Destroy(material);
            }
        }

        [UnityTest]
        public IEnumerator EnemyView_RepeatedDamageRestartsAndRestoresSavedIndexedBlock()
        {
            EnemyRuntimeState state = CreateEnemyRuntimeState();
            GameObject root = new GameObject("EnemyViewRepeatedDamageTest");
            Transform visualRoot = new GameObject("VisualRoot").transform;
            visualRoot.SetParent(root.transform, false);
            Vector3 authoredLocalPosition = new Vector3(-0.02f, 0.06f, 0.05f);
            visualRoot.localPosition = authoredLocalPosition;
            GameObject mesh = GameObject.CreatePrimitive(PrimitiveType.Cube);
            mesh.transform.SetParent(visualRoot, false);
            Renderer renderer = mesh.GetComponent<Renderer>();
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            Assert.That(shader, Is.Not.Null);
            var material = new Material(shader);
            renderer.sharedMaterial = material;
            int baseColorId = Shader.PropertyToID("_BaseColor");
            int smoothnessId = Shader.PropertyToID("_Smoothness");
            var originalBlock = new MaterialPropertyBlock();
            var displayedBlock = new MaterialPropertyBlock();
            var originalColor = new Color(0.18f, 0.42f, 0.67f, 0.9f);
            originalBlock.SetColor(baseColorId, originalColor);
            originalBlock.SetFloat(smoothnessId, 0.37f);
            renderer.SetPropertyBlock(originalBlock, 0);
            var view = root.AddComponent<EnemyView>();

            try
            {
                view.Bind(state, 0.2f);
                InvokePresentDamage(view, Vector3.right);
                bool observedFirstDamageOffset = false;
                float firstDamageDeadline = Time.realtimeSinceStartup + 0.5f;
                while (view.IsDamagePlaying && !observedFirstDamageOffset &&
                       Time.realtimeSinceStartup < firstDamageDeadline)
                {
                    yield return null;
                    renderer.GetPropertyBlock(displayedBlock, 0);
                    Assert.That(displayedBlock.GetFloat(smoothnessId), Is.EqualTo(0.37f).Within(0.001f));
                    observedFirstDamageOffset = Vector3.Distance(
                        visualRoot.localPosition, authoredLocalPosition) > 0.001f;
                }
                Assert.That(observedFirstDamageOffset, Is.True);
                Assert.That(view.IsDamagePlaying, Is.True);

                InvokePresentDamage(view, Vector3.right);
                float deadline = Time.realtimeSinceStartup + 0.5f;
                while (view.IsDamagePlaying && Time.realtimeSinceStartup < deadline)
                {
                    yield return null;
                    renderer.GetPropertyBlock(displayedBlock, 0);
                    Assert.That(displayedBlock.GetFloat(smoothnessId), Is.EqualTo(0.37f).Within(0.001f));
                }

                Assert.That(view.IsDamagePlaying, Is.False);
                Assert.That(Vector3.Distance(visualRoot.localPosition, authoredLocalPosition),
                    Is.LessThanOrEqualTo(0.01f));
                var restoredBlock = new MaterialPropertyBlock();
                renderer.GetPropertyBlock(restoredBlock, 0);
                Assert.That(restoredBlock.isEmpty, Is.False);
                Assert.That(MaximumColorChannelDistance(
                    restoredBlock.GetColor(baseColorId), originalColor), Is.LessThanOrEqualTo(0.01f));
                Assert.That(restoredBlock.GetFloat(smoothnessId), Is.EqualTo(0.37f).Within(0.001f));

                InvokePresentDamage(view, Vector3.right);
                float replayElapsed = 0f;
                float replayClosestWhiteDistance = float.PositiveInfinity;
                while (replayElapsed < 0.14f)
                {
                    yield return null;
                    replayElapsed += Time.unscaledDeltaTime;
                    var replayBlock = new MaterialPropertyBlock();
                    renderer.GetPropertyBlock(replayBlock, 0);
                    Assert.That(replayBlock.GetFloat(smoothnessId), Is.EqualTo(0.37f).Within(0.001f));
                    replayClosestWhiteDistance = Mathf.Min(replayClosestWhiteDistance,
                        MaximumColorChannelDistance(replayBlock.GetColor(baseColorId), Color.white));
                }
                Assert.That(replayClosestWhiteDistance, Is.LessThanOrEqualTo(0.01f));
            }
            finally
            {
                Object.Destroy(root);
                Object.Destroy(material);
            }
        }

        [Test]
        public void Installer_RoutesDamageFeedbackWithoutFurtherDomainMutation()
        {
            BattleSession session = CreateSession();
            Assert.That(session.TryQueueDeploy(new GridCoord(3, 2), GridDirection.West), Is.True);
            session.Tick();
            BattleEnemy target = session.SpawnEnemyForTests();
            session.SetProgressForTests(target.Sequence, GetBlockingNode(session.Rules, new GridCoord(3, 2)), 0.0);
            session.BlockForTests(target.Sequence);

            GameObject installerObject = new GameObject("DamagePresentationInstaller");
            installerObject.SetActive(false);
            BattlePrototypeInstaller installer = installerObject.AddComponent<BattlePrototypeInstaller>();
            GameObject pathfinderObject = new GameObject("PathfinderView");
            new GameObject("VisualRoot").transform.SetParent(pathfinderObject.transform, false);
            PathfinderView pathfinderView = pathfinderObject.AddComponent<PathfinderView>();
            pathfinderView.Bind(session.State.Pathfinder, 0.2f);
            GameObject enemyObject = new GameObject("EnemyView");
            new GameObject("VisualRoot").transform.SetParent(enemyObject.transform, false);
            EnemyView enemyView = enemyObject.AddComponent<EnemyView>();
            enemyView.Bind(target, 0.2f);

            try
            {
                SetField(installer, "_session", session);
                SetField(installer, "_pathfinderView", pathfinderView);
                GetField<Dictionary<int, EnemyView>>(installer, "_enemyViews")
                    .Add(target.Sequence, enemyView);

                IReadOnlyList<BattlePresentationResult> results = session.Tick();
                bool damageResolved = false;
                for (int index = 0; index < results.Count; index++)
                    damageResolved |= results[index].Kind == BattlePresentationResultKind.DamageResolved;
                Assert.That(damageResolved, Is.True);
                int hpAfterTick = target.HP;
                Float2 positionAfterTick = target.Position;

                InvokePresentationResults(installer, results);

                Assert.That(target.HP, Is.EqualTo(hpAfterTick));
                Assert.That(target.Position, Is.EqualTo(positionAfterTick));
                Assert.That(pathfinderView.IsAttackPlaying, Is.True);
                Assert.That(enemyView.IsDamagePlaying, Is.True);
            }
            finally
            {
                Object.DestroyImmediate(installerObject);
                Object.DestroyImmediate(pathfinderObject);
                Object.DestroyImmediate(enemyObject);
            }
        }

        [Test]
        public void Installer_RoutesLethalEnemyCounterattackWithoutFurtherDomainMutation()
        {
            BattleSession session = CreateSession();
            Assert.That(session.TryQueueDeploy(
                new GridCoord(3, 2), GridDirection.West), Is.True);
            session.Tick();
            BattleEnemy attacker = session.SpawnEnemyForTests();
            session.SetProgressForTests(attacker.Sequence, GetBlockingNode(session.Rules, new GridCoord(3, 2)), 0.0);
            session.BlockForTests(attacker.Sequence);
            session.State.Pathfinder.TakeDamage(session.State.Pathfinder.HitPoints - 20);
            attacker.NextAttackTick = session.State.CurrentTick + 1;

            GameObject fixtureRoot = new GameObject("LethalCounterattackPresentationFixture");
            GameObject installerObject = new GameObject("Installer");
            installerObject.transform.SetParent(fixtureRoot.transform);
            installerObject.SetActive(false);
            BattlePrototypeInstaller installer = installerObject.AddComponent<BattlePrototypeInstaller>();
            GameObject pathfinderObject = new GameObject("PathfinderView");
            pathfinderObject.transform.SetParent(fixtureRoot.transform);
            new GameObject("VisualRoot").transform.SetParent(pathfinderObject.transform, false);
            PathfinderView oldPathfinderView = pathfinderObject.AddComponent<PathfinderView>();
            oldPathfinderView.Bind(session.State.Pathfinder, 0.2f);
            GameObject enemyObject = new GameObject("EnemyView");
            enemyObject.transform.SetParent(fixtureRoot.transform);
            new GameObject("VisualRoot").transform.SetParent(enemyObject.transform, false);
            EnemyView enemyView = enemyObject.AddComponent<EnemyView>();
            enemyView.Bind(attacker, 0.2f);

            try
            {
                SetField(installer, "_session", session);
                SetField(installer, "_pathfinderView", oldPathfinderView);
                GetField<Dictionary<int, EnemyView>>(installer, "_enemyViews")
                    .Add(attacker.Sequence, enemyView);

                IReadOnlyList<BattlePresentationResult> results = session.Tick();
                int enemyDamageCount = 0;
                int defeatCount = 0;
                for (int index = 0; index < results.Count; index++)
                {
                    enemyDamageCount += results[index].Kind ==
                        BattlePresentationResultKind.EnemyDamageResolved ? 1 : 0;
                    defeatCount += results[index].Kind ==
                        BattlePresentationResultKind.PathfinderDefeated ? 1 : 0;
                }
                Assert.That(enemyDamageCount, Is.EqualTo(1));
                Assert.That(defeatCount, Is.EqualTo(1));
                int pathfinderHpAfterTick = session.State.Pathfinder.HitPoints;
                Float2 enemyPositionAfterTick = attacker.Position;
                bool pathfinderDefeatedAfterTick = session.State.Pathfinder.IsDefeated;
                int resultCountAfterTick = results.Count;

                InvokePresentationResults(installer, results);

                Assert.That(enemyView.IsAttackPlaying, Is.True);
                Assert.That(oldPathfinderView.IsDefeatPlaying, Is.True);
                Assert.That(GetField<PathfinderView>(installer, "_pathfinderView"), Is.Null);
                Assert.That(GetField<List<PathfinderView>>(
                    installer, "_retiringPathfinderViews").Count, Is.EqualTo(1));
                Assert.That(session.State.Pathfinder.HitPoints, Is.EqualTo(pathfinderHpAfterTick));
                Assert.That(attacker.Position, Is.EqualTo(enemyPositionAfterTick));
                Assert.That(session.State.Pathfinder.IsDefeated,
                    Is.EqualTo(pathfinderDefeatedAfterTick));
                Assert.That(results.Count, Is.EqualTo(resultCountAfterTick));
            }
            finally
            {
                Object.DestroyImmediate(fixtureRoot);
            }
        }

        [UnityTest]
        public IEnumerator Installer_RapidRedeployKeepsRetiringDefeatViewUntilAnimationCompletes()
        {
            BattleSession session = CreateSession();
            Assert.That(session.TryQueueDeploy(
                new GridCoord(3, 2), GridDirection.West), Is.True);
            session.Tick();
            BattleEnemy attacker = session.SpawnEnemyForTests();
            session.SetProgressForTests(attacker.Sequence, GetBlockingNode(session.Rules, new GridCoord(3, 2)), 0.0);
            session.BlockForTests(attacker.Sequence);
            session.State.Pathfinder.TakeDamage(session.State.Pathfinder.HitPoints - 20);
            attacker.NextAttackTick = session.State.CurrentTick + 1;

            GameObject fixtureRoot = new GameObject("RapidRedeployPresentationFixture");
            GameObject agentRoot = new GameObject("AgentRoot");
            agentRoot.transform.SetParent(fixtureRoot.transform);
            GameObject pathfinderPrefab = new GameObject("PathfinderPrefab");
            pathfinderPrefab.transform.SetParent(fixtureRoot.transform);
            new GameObject("VisualRoot").transform.SetParent(pathfinderPrefab.transform, false);
            GameObject hudObject = new GameObject("Hud");
            hudObject.transform.SetParent(fixtureRoot.transform);
            hudObject.SetActive(false);
            BattleHudPresenter hud = hudObject.AddComponent<BattleHudPresenter>();
            GameObject installerObject = new GameObject("Installer");
            installerObject.transform.SetParent(fixtureRoot.transform);
            installerObject.SetActive(false);
            BattlePrototypeInstaller installer = installerObject.AddComponent<BattlePrototypeInstaller>();
            GameObject oldPathfinderObject = new GameObject("OldPathfinderView");
            oldPathfinderObject.transform.SetParent(agentRoot.transform);
            new GameObject("VisualRoot").transform.SetParent(oldPathfinderObject.transform, false);
            PathfinderView oldPathfinderView = oldPathfinderObject.AddComponent<PathfinderView>();
            oldPathfinderView.Bind(session.State.Pathfinder, 0.2f);
            GameObject enemyObject = new GameObject("EnemyView");
            enemyObject.transform.SetParent(fixtureRoot.transform);
            new GameObject("VisualRoot").transform.SetParent(enemyObject.transform, false);
            EnemyView enemyView = enemyObject.AddComponent<EnemyView>();
            enemyView.Bind(attacker, 0.2f);

            try
            {
                SetField(installer, "agentRoot", agentRoot.transform);
                SetField(installer, "pathfinderPrefab", pathfinderPrefab);
                SetField(installer, "hud", hud);
                SetField(installer, "_session", session);
                SetField(installer, "_pathfinderView", oldPathfinderView);
                GetField<Dictionary<int, EnemyView>>(installer, "_enemyViews")
                    .Add(attacker.Sequence, enemyView);

                IReadOnlyList<BattlePresentationResult> results = session.Tick();
                InvokePresentationResults(installer, results);
                Assert.That(oldPathfinderView.IsDefeatPlaying, Is.True);

                int redeployGuard = session.Rules.RedeployCooldownTicks;
                while (session.State.Pathfinder.RemainingRedeployTicks > 0 && redeployGuard-- > 0)
                    session.Tick();
                Assert.That(session.State.Pathfinder.RemainingRedeployTicks, Is.Zero,
                    $"Cooldown did not finish at Tick {session.State.CurrentTick}.");
                session.State.CommandPoints = session.State.Pathfinder.NextDeploymentCost;
                Assert.That(session.TryQueueDeploy(
                    new GridCoord(3, 2), GridDirection.North), Is.True);
                session.Tick();
                Invoke(installer, "SyncPathfinderView");

                PathfinderView activePathfinderView =
                    GetField<PathfinderView>(installer, "_pathfinderView");
                Assert.That(activePathfinderView, Is.Not.Null);
                Assert.That(activePathfinderView.isActiveAndEnabled, Is.True);
                Assert.That(activePathfinderView, Is.Not.SameAs(oldPathfinderView));
                Assert.That(oldPathfinderView.IsDefeatPlaying, Is.True,
                    "Rapid redeploy must not interrupt the old view's defeat animation.");

                float deadline = Time.realtimeSinceStartup + 2f;
                while (oldPathfinderView != null && Time.realtimeSinceStartup < deadline)
                    yield return null;

                Assert.That(oldPathfinderView == null, Is.True,
                    $"Retiring defeat view exceeded its realtime deadline; " +
                    $"active={activePathfinderView != null}, " +
                    $"retiring={GetField<List<PathfinderView>>(installer, "_retiringPathfinderViews").Count}.");
                Assert.That(GetField<List<PathfinderView>>(
                    installer, "_retiringPathfinderViews").Count, Is.Zero);
            }
            finally
            {
                if (installer != null)
                    Invoke(installer, "CleanupRuntime");
                Object.DestroyImmediate(fixtureRoot);
            }
        }

        [UnityTest]
        public IEnumerator Installer_DisablesItselfWhenCombatReferencesAreMissing()
        {
            LogAssert.Expect(LogType.Error,
                "BattlePrototypeInstaller requires combat prefabs, roots, HUD, deployment input, camera, and route telegraph.");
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
            SetField(installer, "levelDefinition", LevelTestSessionFactory.CreateRuntimeAsset());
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
        public IEnumerator Installer_DisablesItselfWhenAnyEmergencyRepairHudReferenceIsMissing()
        {
            string[] requiredSkillReferences =
            {
                "detailSkillNameLabel",
                "detailSkillStatusLabel",
                "detailSkillProgressFill",
                "detailSkillButton"
            };

            foreach (string missingReference in requiredSkillReferences)
            {
                LogAssert.Expect(LogType.Error,
                    "BattlePrototypeInstaller requires configured deployment input and HUD references.");
                GameObject runnerObject = new GameObject("Runner_" + missingReference);
                runnerObject.AddComponent<BattleRunner>().Initialize();
                GameObject installerObject = new GameObject("Installer_" + missingReference);
                installerObject.SetActive(false);
                BattlePrototypeInstaller installer =
                    installerObject.AddComponent<BattlePrototypeInstaller>();
                Transform enemyRoot = new GameObject("EnemyRoot").transform;
                enemyRoot.SetParent(installerObject.transform, false);
                Transform agentRoot = new GameObject("AgentRoot").transform;
                agentRoot.SetParent(installerObject.transform, false);
                GameObject drifterPrefab = new GameObject("DrifterPrefab");
                drifterPrefab.transform.SetParent(installerObject.transform, false);
                GameObject pathfinderPrefab = new GameObject("PathfinderPrefab");
                pathfinderPrefab.transform.SetParent(installerObject.transform, false);
                SetField(installer, "enemyRoot", enemyRoot);
                SetField(installer, "agentRoot", agentRoot);
                SetField(installer, "drifterPrefab", drifterPrefab);
                SetField(installer, "pathfinderPrefab", pathfinderPrefab);
                GameObject ui = ConfigureInstallerUi(installer);
                BattleHudPresenter hud = ui.GetComponent<BattleHudPresenter>();
                Assert.That(hud.IsConfigured, Is.True,
                    $"Fixture must start configured before removing {missingReference}.");
                SetField<UnityEngine.Object>(hud, missingReference, null);
                Assert.That(hud.IsConfigured, Is.False, missingReference);

                ui.SetActive(true);
                installerObject.SetActive(true);
                yield return null;

                Assert.That(installer.enabled, Is.False, missingReference);
                Object.Destroy(installerObject);
                Object.Destroy(runnerObject);
                Object.Destroy(ui);
                yield return null;
            }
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

        [Test]
        public void RetryFromUnloadableTestScene_DoesNotResetRunner()
        {
            GameObject root = new GameObject("UnloadableRetryFixture");
            root.SetActive(false);
            var runner = root.AddComponent<BattleRunner>();
            var installer = root.AddComponent<BattlePrototypeInstaller>();
            Scene unloadableScene = SceneManager.CreateScene("UnloadableRetryScene");
            SceneManager.MoveGameObjectToScene(root, unloadableScene);
            runner.Initialize(30);
            runner.SetScale(BattleTimeScale.Fast);
            runner.SetPaused(true);
            SetField(installer, "_runner", runner);
            MethodInfo requestRestart = typeof(BattlePrototypeInstaller).GetMethod(
                "RequestRestart", BindingFlags.Instance | BindingFlags.NonPublic);

            try
            {
                Assert.That(requestRestart, Is.Not.Null,
                    "Installer must expose a guarded restart request for the controls presenter.");
                LogAssert.Expect(LogType.Error,
                    "BattlePrototype retry requires a loadable active battle scene.");

                bool accepted = (bool)requestRestart.Invoke(installer, null);

                Assert.That(accepted, Is.False);
                Assert.That(runner.IsPaused, Is.True);
                Assert.That(runner.CurrentScale, Is.EqualTo(BattleTimeScale.Fast));
            }
            finally
            {
                Object.DestroyImmediate(root);
                SceneManager.UnloadSceneAsync(unloadableScene);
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
            SetField(installer, "levelDefinition", LevelTestSessionFactory.CreateRuntimeAsset());
            GameObject uiOwner = ConfigureInstallerUi(installer);

            try
            {
                installerObject.SetActive(true);
                Assert.That(installer.enabled, Is.True);
                BattleSession session = CreateSession();
                SetField(installer, "_session", session);
                session.SpawnEnemyForTests();
                session.ApplyDamageForTests(0, 999);
                Invoke(installer, "SyncEnemyViews");

                Assert.That(enemyRoot.transform.childCount, Is.EqualTo(0));
            }
            finally
            {
                Object.Destroy(uiOwner);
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
            SetField(installer, "levelDefinition", LevelTestSessionFactory.CreateRuntimeAsset());
            GameObject uiOwner = ConfigureInstallerUi(installer);

            try
            {
                installerObject.SetActive(true);
                Assert.That(installer.enabled, Is.True);

                Assert.That(agentRoot.transform.childCount, Is.EqualTo(0));
            }
            finally
            {
                Object.Destroy(uiOwner);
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
        public IEnumerator Installer_SyncPathfinderViewMatchesDeploymentLifecycle()
        {
            GameObject fixtureRoot = new GameObject("PathfinderLifecycleFixture");
            EventSystem eventSystem = new GameObject("InstallerSelectionEventSystem").AddComponent<EventSystem>();
            eventSystem.transform.SetParent(fixtureRoot.transform);
            GameObject runnerObject = new GameObject("Runner");
            runnerObject.transform.SetParent(fixtureRoot.transform);
            BattleRunner runner = runnerObject.AddComponent<BattleRunner>();
            runner.Initialize();
            GameObject enemyRoot = new GameObject("EnemyRoot");
            enemyRoot.transform.SetParent(fixtureRoot.transform);
            GameObject agentRoot = new GameObject("AgentRoot");
            agentRoot.transform.SetParent(fixtureRoot.transform);
            GameObject drifterPrefab = new GameObject("DrifterPrefab");
            drifterPrefab.transform.SetParent(fixtureRoot.transform);
            GameObject pathfinderPrefab = new GameObject("PathfinderPrefab");
            pathfinderPrefab.transform.SetParent(fixtureRoot.transform);
            GameObject uiObject = new GameObject("InstallerUi");
            uiObject.transform.SetParent(fixtureRoot.transform);
            uiObject.SetActive(false);
            DeploymentInputController controller = uiObject.AddComponent<DeploymentInputController>();
            BattleHudPresenter hud = uiObject.AddComponent<BattleHudPresenter>();
            Camera camera = new GameObject("InstallerCamera").AddComponent<Camera>();
            Transform deploymentTile = new GameObject("InstallerDeploymentTile").transform;
            Button card = CreateButton("InstallerCard");
            Button retreat = CreateButton("InstallerRetreat");
            Button tile = CreateButton("InstallerTile");
            Button[] directions =
            {
                CreateButton("InstallerNorth"), CreateButton("InstallerEast"),
                CreateButton("InstallerSouth"), CreateButton("InstallerWest")
            };
            GameObject highlight = new GameObject("InstallerHighlight");
            GameObject[] previews =
                { new GameObject("InstallerRange0"), new GameObject("InstallerRange1") };
            Text life = CreateText("InstallerLife");
            Text progress = CreateText("InstallerProgress");
            Text commandPoints = CreateText("InstallerCommandPoints");
            Text deploymentCost = CreateText("InstallerDeploymentCost");
            Text cardStatus = CreateText("InstallerCardStatus");
            Button closeDetail = CreateButton("InstallerCloseDetail");
            Button dismissDetail = CreateButton("InstallerDismissDetail");
            GameObject operatorDetail = new GameObject("InstallerOperatorDetail");
            GameObject cardSelection = new GameObject("InstallerCardSelection");
            Text detailName = CreateText("InstallerDetailName");
            Text detailStatus = CreateText("InstallerDetailStatus");
            Text detailCost = CreateText("InstallerDetailCost");
            Text detailHitPoints = CreateText("InstallerDetailHitPoints");
            Image detailHitPointsFill = CreateImage("InstallerDetailHitPointsFill");
            Transform[] fixtureChildren =
            {
                camera.transform, deploymentTile, card.transform, retreat.transform, tile.transform,
                directions[0].transform, directions[1].transform, directions[2].transform,
                directions[3].transform, highlight.transform, previews[0].transform,
                previews[1].transform, life.transform, progress.transform, commandPoints.transform,
                deploymentCost.transform, cardStatus.transform, closeDetail.transform,
                dismissDetail.transform, operatorDetail.transform, cardSelection.transform,
                detailName.transform, detailStatus.transform, detailCost.transform,
                detailHitPoints.transform, detailHitPointsFill.transform
            };
            foreach (Transform child in fixtureChildren)
                child.SetParent(fixtureRoot.transform);

            SetField(controller, "tileButton", tile);
            SetField(controller, "directionButtons", directions);
            SetField(controller, "battleCamera", camera);
            SetField(controller, "deploymentTile", deploymentTile);
            SetField(controller, "highlight", highlight);
            SetField(controller, "rangePreviews", previews);
            ConfigureHud(hud, card, retreat, closeDetail, dismissDetail, life, progress,
                commandPoints, deploymentCost, cardStatus, operatorDetail, cardSelection,
                detailName, detailStatus, detailCost, detailHitPoints, detailHitPointsFill);

            GameObject installerObject = new GameObject("Installer");
            installerObject.transform.SetParent(fixtureRoot.transform);
            installerObject.SetActive(false);
            BattlePrototypeInstaller installer = installerObject.AddComponent<BattlePrototypeInstaller>();
            SetField(installer, "enemyRoot", enemyRoot.transform);
            SetField(installer, "agentRoot", agentRoot.transform);
            SetField(installer, "drifterPrefab", drifterPrefab);
            SetField(installer, "pathfinderPrefab", pathfinderPrefab);
            SetField(installer, "levelDefinition", LevelTestSessionFactory.CreateRuntimeAsset());
            ConfigureInstaller(installer, hud, controller, camera, deploymentTile);

            try
            {
                installerObject.SetActive(true);
                Assert.That(installer.enabled, Is.True);
                runner.enabled = false;
                BattleSession session = GetField<BattleSession>(installer, "_session");

                Assert.That(session.TryQueueDeploy(
                    new GridCoord(3, 2), GridDirection.West), Is.True);
                session.Tick();
                Invoke(installer, "SyncPathfinderView");
                Assert.That(agentRoot.transform.childCount, Is.EqualTo(1));
                PathfinderView firstView = agentRoot.GetComponentInChildren<PathfinderView>();
                Assert.That(firstView, Is.Not.Null);
                hud.CloseDetail();
                Assert.That(operatorDetail.activeSelf, Is.False);
                PointerEventData leftClick = new PointerEventData(eventSystem)
                {
                    button = PointerEventData.InputButton.Left
                };
                firstView.OnPointerClick(leftClick);
                Assert.That(operatorDetail.activeSelf, Is.True);
                firstView.OnPointerClick(leftClick);
                Assert.That(operatorDetail.activeSelf, Is.False);

                Assert.That(session.TryQueueRetreat(), Is.True);
                session.Tick();
                Invoke(installer, "SyncPathfinderView");
                yield return null;
                Assert.That(agentRoot.transform.childCount, Is.EqualTo(0),
                    "Withdrawn Pathfinder view should be destroyed.");
                Assert.That(firstView == null, Is.True,
                    "Old collider/callback should leave with the old Pathfinder view.");

                int redeployGuard = session.Rules.RedeployCooldownTicks;
                while ((session.State.CommandPoints < session.State.Pathfinder.NextDeploymentCost ||
                        session.State.Pathfinder.RemainingRedeployTicks > 0) && redeployGuard-- > 0)
                    session.Tick();
                Assert.That(session.State.Pathfinder.RemainingRedeployTicks, Is.Zero,
                    $"Cooldown did not finish at Tick {session.State.CurrentTick}.");
                Assert.That(session.State.CommandPoints,
                    Is.GreaterThanOrEqualTo(session.State.Pathfinder.NextDeploymentCost));
                Assert.That(session.TryQueueDeploy(
                    new GridCoord(3, 2), GridDirection.North), Is.True);
                session.Tick();
                Invoke(installer, "SyncPathfinderView");

                Assert.That(agentRoot.transform.childCount, Is.EqualTo(1));
                PathfinderView secondView = agentRoot.GetComponentInChildren<PathfinderView>();
                Assert.That(secondView, Is.Not.Null);
                Assert.That(secondView, Is.Not.SameAs(firstView));
                secondView.OnPointerClick(leftClick);
                Assert.That(operatorDetail.activeSelf, Is.True);
            }
            finally
            {
                Object.DestroyImmediate(fixtureRoot);
            }
        }

        [UnityTest]
        public IEnumerator AuthoredBattlePrototype_DirectScenePlayInitializesLocalRunner()
        {
            foreach (BattlePrototypeInstaller installer in Object.FindObjectsOfType<BattlePrototypeInstaller>())
                Object.Destroy(installer.gameObject);
            foreach (GameBootstrap bootstrap in Object.FindObjectsOfType<GameBootstrap>())
                Object.Destroy(bootstrap.gameObject);
            yield return null;

            SceneManager.LoadScene("BattlePrototype", LoadSceneMode.Single);
            yield return null;

            BattlePrototypeInstaller authoredInstaller = Object.FindObjectOfType<BattlePrototypeInstaller>();
            BattleRunner[] runners = Object.FindObjectsOfType<BattleRunner>();
            Assert.That(authoredInstaller, Is.Not.Null);
            Assert.That(authoredInstaller.enabled, Is.True);
            Assert.That(runners, Has.Length.EqualTo(1));
            Assert.That(runners[0].IsInitialized, Is.True);
            Assert.That(runners[0].IsFaulted, Is.False);

            yield return CleanupAuthoredBattle(authoredInstaller);
        }

        [UnityTest]
        public IEnumerator AuthoredBattlePrototype_WestDeploymentAndRepairReachThreeWaveVictory()
        {
            const string screenshotPath = "Assets/Screenshots/phase-2f-enemy-counterattack.png";
            if (!File.Exists(screenshotPath))
                File.WriteAllBytes(screenshotPath, new byte[] { 0 });
            File.SetLastWriteTimeUtc(screenshotPath, DateTime.UtcNow.AddMinutes(-5));
            Assert.That(File.Exists(screenshotPath), Is.True,
                "The freshness regression must begin with stale screenshot evidence.");
            File.Delete(screenshotPath);
            Assert.That(File.Exists(screenshotPath), Is.False,
                "Stale screenshot evidence must be cleared before the battle starts.");

            yield return LoadAuthoredBattle();
            BattlePrototypeInstaller installer = Object.FindObjectOfType<BattlePrototypeInstaller>();
            Assert.That(installer, Is.Not.Null);
            Object.FindObjectOfType<BattleRunner>().SetScale(BattleTimeScale.Fast);
            Assert.That(installer.TryDeployForTests(new GridCoord(3, 2), GridDirection.West), Is.True);

            BattleSession session = GetField<BattleSession>(installer, "_session");
            float deploymentDeadline = Time.realtimeSinceStartup + AuthoredOutcomeTestTimeoutSeconds;
            while (!session.State.Pathfinder.IsDeployed && installer.Outcome == BattleOutcome.Running)
            {
                if (Time.realtimeSinceStartup >= deploymentDeadline)
                    Assert.Fail($"Pathfinder deployment deadline expired at session tick " +
                        $"{session.State.CurrentTick}, outcome {installer.Outcome}.");
                yield return null;
            }
            Assert.That(session.State.Pathfinder.IsDeployed, Is.True);

            BattleHudPresenter hud = Object.FindObjectOfType<BattleHudPresenter>();
            Assert.That(hud, Is.Not.Null);
            Transform hudRoot = Object.FindObjectOfType<Canvas>()?.transform.Find("HUD");
            Assert.That(hudRoot, Is.Not.Null);
            Button detailCard = hudRoot.Find("CommandDock/Card")?.GetComponent<Button>();
            Assert.That(detailCard, Is.Not.Null);
            detailCard.onClick.Invoke();
            Transform operatorDetail = hudRoot.Find("OperatorDetail");
            Text detailHitPoints = operatorDetail?.Find("Body/HitPoints")?.GetComponent<Text>();
            Assert.That(operatorDetail, Is.Not.Null);
            Assert.That(detailHitPoints, Is.Not.Null);
            Assert.That(operatorDetail.gameObject.activeSelf, Is.True);

            bool observedAttack = false;
            bool observedDamage = false;
            bool screenshotRequested = false;
            bool queuedSkill = false;
            DateTime screenshotRequestUtc = DateTime.MinValue;
            float deadline = Time.realtimeSinceStartup + AuthoredOutcomeTestTimeoutSeconds;
            while (installer.Outcome == BattleOutcome.Running)
            {
                if (Time.realtimeSinceStartup >= deadline)
                    Assert.Fail($"Outcome deadline expired; runner tick " +
                        $"{Object.FindObjectOfType<BattleRunner>()?.CurrentTick}, session tick " +
                        $"{session.State.CurrentTick}, outcome {installer.Outcome}, " +
                        $"attack {observedAttack}, damage {observedDamage}, " +
                        $"pathfinder HP {session.State.Pathfinder.HitPoints}/{session.State.Pathfinder.MaxHitPoints}.");

                PathfinderView pathfinder = Object.FindObjectOfType<PathfinderView>();
                EnemyView[] enemyViews = Object.FindObjectsOfType<EnemyView>();
                bool attackPlaying = enemyViews.Any(enemyView => enemyView.IsAttackPlaying);
                observedAttack |= attackPlaying;
                bool damagePlaying = pathfinder != null && pathfinder.IsDamagePlaying;
                observedDamage |= damagePlaying;
                int currentHitPoints = session.State.Pathfinder.HitPoints;
                bool reducedHitPoints = currentHitPoints > 0 &&
                    currentHitPoints < session.State.Pathfinder.MaxHitPoints;
                if (!queuedSkill &&
                    session.State.Pathfinder.IsDeployed &&
                    session.State.Pathfinder.Skill.Lifecycle == SkillLifecycleState.Ready &&
                    session.State.Pathfinder.HitPoints < session.State.Pathfinder.MaxHitPoints)
                {
                    queuedSkill = session.TryQueueSkillActivation();
                }
                string expectedHitPoints = "生命  " + currentHitPoints + " / " +
                    session.State.Pathfinder.MaxHitPoints;
                if (observedAttack && observedDamage && operatorDetail.gameObject.activeSelf &&
                    reducedHitPoints && detailHitPoints.text == expectedHitPoints &&
                    !screenshotRequested)
                {
                    Assert.That(File.Exists(screenshotPath), Is.False,
                        "Stale screenshot evidence must be removed before requesting a fresh capture.");
                    screenshotRequestUtc = DateTime.UtcNow;
                    ScreenCapture.CaptureScreenshot(screenshotPath);
                    screenshotRequested = true;
                }
                yield return null;
            }

            BattleRunner runner = Object.FindObjectOfType<BattleRunner>();
            Assert.That(installer.Outcome, Is.EqualTo(BattleOutcome.Victory),
                $"Runner tick {runner?.CurrentTick}, session tick {session?.State.CurrentTick}, " +
                $"paused {runner?.IsPaused}, scale {runner?.CurrentScale}, life {session?.State.Life}, " +
                $"spawned {session?.State.SpawnedEnemyCount}, settled {session?.State.SettledEnemyCount}.");
            Assert.That(installer.ObservedBlockedEnemy, Is.True);
            Assert.That(installer.Life, Is.GreaterThan(0));
            Assert.That(session.State.SettledEnemyCount, Is.EqualTo(7));
            Assert.That(session.State.SpawnedEnemyCount, Is.EqualTo(7));
            Assert.That(observedAttack, Is.True);
            Assert.That(observedDamage, Is.True);
            Assert.That(session.State.Pathfinder.HitPoints, Is.GreaterThan(0));
            Assert.That(session.State.Pathfinder.HitPoints,
                Is.LessThan(session.State.Pathfinder.MaxHitPoints));
            Assert.That(detailHitPoints.text,
                Is.EqualTo("生命  " + session.State.Pathfinder.HitPoints + " / 360"));
            Assert.That(screenshotRequested, Is.True);
            Assert.That(screenshotRequestUtc, Is.Not.EqualTo(DateTime.MinValue));
            float screenshotDeadline = Time.realtimeSinceStartup + 2f;
            while (Time.realtimeSinceStartup < screenshotDeadline &&
                   (!File.Exists(screenshotPath) ||
                    File.GetLastWriteTimeUtc(screenshotPath) < screenshotRequestUtc))
                yield return null;
            Assert.That(File.Exists(screenshotPath), Is.True,
                $"Fresh screenshot was not written before deadline; requested at " +
                $"{screenshotRequestUtc:O} UTC.");
            Assert.That(File.GetLastWriteTimeUtc(screenshotPath),
                Is.GreaterThanOrEqualTo(screenshotRequestUtc),
                $"Screenshot must be newer than its capture request at {screenshotRequestUtc:O} UTC.");
            yield return CleanupAuthoredBattle(installer);
        }

        [UnityTest]
        public IEnumerator AuthoredBattlePrototype_WithoutDeploymentReachesDefeatAtZeroLife()
        {
            yield return LoadAuthoredBattle();
            BattlePrototypeInstaller installer = Object.FindObjectOfType<BattlePrototypeInstaller>();
            Assert.That(installer, Is.Not.Null);
            Object.FindObjectOfType<BattleRunner>().SetScale(BattleTimeScale.Fast);

            yield return WaitForOutcome(installer, BattleOutcome.Defeat,
                AuthoredOutcomeTestTimeoutSeconds);

            Assert.That(installer.Life, Is.EqualTo(0));
            Assert.That(installer.ObservedBlockedEnemy, Is.False);
            yield return CleanupAuthoredBattle(installer);
        }

        [UnityTest]
        public IEnumerator AuthoredBattlePrototype_ConfirmedRetryCreatesFreshSingleBattle()
        {
            SceneManager.LoadScene("Bootstrap", LoadSceneMode.Single);
            yield return WaitForAuthoredBattle();
            BattleRunner runner = Object.FindObjectOfType<BattleRunner>();
            BattlePrototypeInstaller oldInstaller = Object.FindObjectOfType<BattlePrototypeInstaller>();
            EnemyView[] oldEnemyViews = Object.FindObjectsOfType<EnemyView>();
            PathfinderView oldPathfinder = Object.FindObjectOfType<PathfinderView>();
            runner.SetScale(BattleTimeScale.Fast);

            BattleSession oldSession = GetField<BattleSession>(oldInstaller, "_session");
            Assert.That(oldInstaller.TryDeployForTests(new GridCoord(3, 2), GridDirection.West), Is.True);
            yield return WaitForCondition(
                () => oldSession.State.Pathfinder.IsDeployed,
                () => $"Deploy did not apply at Tick {oldSession.State.CurrentTick}.");
            Assert.That(oldSession.TryQueueRetreat(), Is.True);
            yield return WaitForCondition(
                () => !oldSession.State.Pathfinder.IsDeployed &&
                      oldSession.State.Pathfinder.RemainingRedeployTicks > 0,
                () => $"Retreat did not start cooldown at Tick {oldSession.State.CurrentTick}.");

            Transform canvas = Object.FindObjectOfType<Canvas>().transform;
            Button pause = canvas.Find("HUD/BattleControls/Pause")?.GetComponent<Button>();
            Button openRetry = canvas.Find("HUD/PauseOverlay/PauseMenu/Retry")?.GetComponent<Button>();
            Button confirm = canvas.Find("HUD/PauseOverlay/RetryConfirmation/Confirm")?.GetComponent<Button>();
            Assert.That(pause, Is.Not.Null);
            Assert.That(openRetry, Is.Not.Null);
            Assert.That(confirm, Is.Not.Null);
            pause.onClick.Invoke();
            openRetry.onClick.Invoke();
            confirm.onClick.Invoke();

            float deadline = Time.realtimeSinceStartup + 5f;
            while ((Object.FindObjectOfType<BattlePrototypeInstaller>() == null ||
                    Object.FindObjectOfType<BattlePrototypeInstaller>() == oldInstaller) &&
                   Time.realtimeSinceStartup < deadline)
                yield return null;

            Assert.That(Object.FindObjectsOfType<BattleRunner>(), Has.Length.EqualTo(1));
            Assert.That(Object.FindObjectsOfType<BattlePrototypeInstaller>(), Has.Length.EqualTo(1));
            Assert.That(Object.FindObjectOfType<BattleRunner>(), Is.SameAs(runner));
            Assert.That(runner.IsPaused, Is.False);
            Assert.That(runner.CurrentScale, Is.EqualTo(BattleTimeScale.Normal));

            BattleSession newSession = GetField<BattleSession>(
                Object.FindObjectOfType<BattlePrototypeInstaller>(), "_session");
            Assert.That(newSession.State.WavePhase, Is.EqualTo(WavePhase.Preparing));
            Assert.That(newSession.State.CurrentWaveIndex, Is.Zero);
            Assert.That(newSession.State.RemainingPhaseTicks, Is.EqualTo(90));
            Assert.That(newSession.State.CurrentWaveSpawnedCount, Is.Zero);
            Assert.That(newSession.State.CurrentWaveSettledCount, Is.Zero);
            Assert.That(newSession.State.SpawnedEnemyCount, Is.Zero);
            Assert.That(newSession.State.SettledEnemyCount, Is.Zero);
            Assert.That(oldSession.State.Pathfinder.RemainingRedeployTicks, Is.GreaterThan(0));
            Assert.That(newSession.State.Pathfinder.RemainingRedeployTicks, Is.Zero);

            foreach (EnemyView oldView in oldEnemyViews)
                Assert.That(oldView == null, Is.True, "Old enemy View must be destroyed.");
            if (oldPathfinder != null)
                Assert.That(oldPathfinder == null, Is.True, "Old Pathfinder View must be destroyed.");

            yield return CleanupAuthoredBattle(Object.FindObjectOfType<BattlePrototypeInstaller>());
        }

        private static IEnumerator WaitForCondition(Func<bool> condition, Func<string> diagnostic)
        {
            float deadline = Time.realtimeSinceStartup + 5f;
            while (!condition() && Time.realtimeSinceStartup < deadline)
                yield return null;
            Assert.That(condition(), Is.True, diagnostic());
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

        private static IEnumerator WaitForAuthoredBattle()
        {
            float deadline = Time.realtimeSinceStartup + 5f;
            while ((SceneManager.GetActiveScene().name != "BattlePrototype" ||
                    Object.FindObjectOfType<BattlePrototypeInstaller>() == null) &&
                   Time.realtimeSinceStartup < deadline)
                yield return null;
            Assert.That(SceneManager.GetActiveScene().name, Is.EqualTo("BattlePrototype"));
            Assert.That(Object.FindObjectOfType<BattlePrototypeInstaller>(), Is.Not.Null);
        }

        private static IEnumerator WaitForOutcome(
            BattlePrototypeInstaller installer,
            BattleOutcome expected,
            float timeoutSeconds)
        {
            float deadline = Time.realtimeSinceStartup + timeoutSeconds;
            while (installer.Outcome == BattleOutcome.Running && Time.realtimeSinceStartup < deadline)
                yield return null;

            BattleRunner runner = Object.FindObjectOfType<BattleRunner>();
            BattleSession session = GetField<BattleSession>(installer, "_session");
            Assert.That(installer.Outcome, Is.EqualTo(expected),
                $"Runner tick {runner?.CurrentTick}, session tick {session?.State.CurrentTick}, " +
                $"paused {runner?.IsPaused}, scale {runner?.CurrentScale}, life {session?.State.Life}, " +
                $"phase {session?.State.WavePhase}, wave {session?.State.CurrentWaveIndex}, " +
                $"remaining {session?.State.RemainingPhaseTicks}, " +
                $"waveSpawned {session?.State.CurrentWaveSpawnedCount}, " +
                $"waveSettled {session?.State.CurrentWaveSettledCount}, " +
                $"nextSpawn {session?.State.NextWaveSpawnTick?.ToString() ?? "none"}, " +
                $"spawned {session?.State.SpawnedEnemyCount}, settled {session?.State.SettledEnemyCount}.");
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

        private static Image CreateImage(string name)
        {
            return new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image))
                .GetComponent<Image>();
        }

        private static BattleControlPresenter CreateConfiguredControls(GameObject host)
        {
            BattleControlPresenter controls = host.AddComponent<BattleControlPresenter>();
            Transform parent = host.transform;
            SetField(controls, "pauseButton", CreateChildButton("Pause", parent));
            SetField(controls, "normalButton", CreateChildButton("Normal", parent));
            SetField(controls, "fastButton", CreateChildButton("Fast", parent));
            SetField(controls, "normalSelection", CreateChildObject("NormalSelection", parent));
            SetField(controls, "fastSelection", CreateChildObject("FastSelection", parent));
            SetField(controls, "pauseOverlay", CreateChildObject("PauseOverlay", parent));
            SetField(controls, "pauseMenu", CreateChildObject("PauseMenu", parent));
            SetField(controls, "retryConfirmation", CreateChildObject("RetryConfirmation", parent));
            SetField(controls, "resumeButton", CreateChildButton("Resume", parent));
            SetField(controls, "openRetryButton", CreateChildButton("OpenRetry", parent));
            SetField(controls, "backButton", CreateChildButton("Back", parent));
            SetField(controls, "confirmRetryButton", CreateChildButton("ConfirmRetry", parent));
            SetField(controls, "outcomeShade", CreateChildObject("OutcomeShade", parent));
            SetField(controls, "outcomePanel", CreateChildObject("OutcomePanel", parent));
            SetField(controls, "outcomeTitleLabel", CreateChildText("OutcomeTitle", parent));
            SetField(controls, "outcomeLifeLabel", CreateChildText("OutcomeLife", parent));
            SetField(controls, "outcomeProgressLabel", CreateChildText("OutcomeProgress", parent));
            SetField(controls, "againButton", CreateChildButton("Again", parent));
            return controls;
        }

        private static Button CreateChildButton(string name, Transform parent)
        {
            Button button = CreateButton(name);
            button.transform.SetParent(parent, false);
            return button;
        }

        private static Text CreateChildText(string name, Transform parent)
        {
            Text text = CreateText(name);
            text.transform.SetParent(parent, false);
            return text;
        }

        private static Image CreateChildImage(string name, Transform parent)
        {
            Image image = CreateImage(name);
            image.transform.SetParent(parent, false);
            return image;
        }

        private static GameObject CreateChildObject(string name, Transform parent)
        {
            var child = new GameObject(name);
            child.transform.SetParent(parent, false);
            return child;
        }

        private static GameObject ConfigureInstallerUi(BattlePrototypeInstaller installer)
        {
            GameObject ui = new GameObject("InstallerUi");
            ui.SetActive(false);
            DeploymentInputController controller = ui.AddComponent<DeploymentInputController>();
            BattleHudPresenter hud = ui.AddComponent<BattleHudPresenter>();
            Transform owner = ui.transform;
            ConfigureHud(hud, CreateChildButton("InstallerCard", owner),
                CreateChildButton("InstallerRetreat", owner),
                CreateChildButton("InstallerCloseDetail", owner),
                CreateChildButton("InstallerDismissDetail", owner),
                CreateChildText("InstallerLife", owner), CreateChildText("InstallerProgress", owner),
                CreateChildText("InstallerCommandPoints", owner),
                CreateChildText("InstallerDeploymentCost", owner),
                CreateChildText("InstallerCardStatus", owner),
                CreateChildObject("InstallerOperatorDetail", owner),
                CreateChildObject("InstallerCardSelection", owner),
                CreateChildText("InstallerDetailName", owner),
                CreateChildText("InstallerDetailStatus", owner),
                CreateChildText("InstallerDetailCost", owner),
                CreateChildText("InstallerDetailHitPoints", owner),
                CreateChildImage("InstallerDetailHitPointsFill", owner));
            Camera camera = new GameObject("InstallerCamera").AddComponent<Camera>();
            camera.transform.SetParent(owner, false);
            Transform tile = new GameObject("InstallerDeploymentTile").transform;
            tile.SetParent(owner, false);
            SetField(controller, "tileButton", CreateChildButton("InstallerTile", owner));
            SetField(controller, "directionButtons", new[]
            {
                CreateChildButton("InstallerNorth", owner), CreateChildButton("InstallerEast", owner),
                CreateChildButton("InstallerSouth", owner), CreateChildButton("InstallerWest", owner)
            });
            SetField(controller, "battleCamera", camera);
            SetField(controller, "deploymentTile", tile);
            SetField(controller, "highlight", CreateChildObject("InstallerHighlight", owner));
            SetField(controller, "rangePreviews", new[]
                { CreateChildObject("InstallerRange0", owner),
                    CreateChildObject("InstallerRange1", owner) });
            ConfigureInstaller(installer, hud, controller, camera, tile);
            return ui;
        }

        private static void ConfigureInstaller(BattlePrototypeInstaller installer, BattleHudPresenter hud,
            DeploymentInputController controller, Camera camera, Transform deploymentTile)
        {
            SetField(installer, "hud", hud);
            SetField(installer, "deploymentInput", controller);
            SetField(installer, "controls", CreateConfiguredControls(hud.gameObject));
            SetField(installer, "battleCamera", camera);
            SetField(installer, "routeTelegraph", CreateConfiguredRouteTelegraph(installer.transform));
        }

        private static RouteTelegraphView CreateConfiguredRouteTelegraph(Transform parent)
        {
            var routeObject = new GameObject("RouteTelegraph");
            routeObject.transform.SetParent(parent, false);
            LineRenderer baseLine = CreateRouteLine("RouteBase", routeObject.transform);
            LineRenderer pulseLine = CreateRouteLine("RoutePulse", routeObject.transform);
            var view = routeObject.AddComponent<RouteTelegraphView>();
            SetField(view, "baseLineRenderer", baseLine);
            SetField(view, "pulseLineRenderer", pulseLine);
            return view;
        }

        private static LineRenderer CreateRouteLine(string name, Transform parent)
        {
            var lineObject = new GameObject(name);
            lineObject.transform.SetParent(parent, false);
            LineRenderer line = lineObject.AddComponent<LineRenderer>();
            line.useWorldSpace = true;
            return line;
        }

        private static void ConfigureHud(
            BattleHudPresenter hud,
            Button card,
            Button retreat,
            Button closeDetail,
            Button dismissDetail,
            Text life,
            Text progress,
            Text commandPoints,
            Text deploymentCost,
            Text cardStatus,
            GameObject operatorDetail,
            GameObject cardSelection,
            Text detailName,
            Text detailStatus,
            Text detailCost,
            Text detailHitPointsLabel,
            Image detailHitPointsFill)
        {
            SetField(hud, "cardButton", card);
            SetField(hud, "retreatButton", retreat);
            SetField(hud, "closeDetailButton", closeDetail);
            SetField(hud, "dismissDetailButton", dismissDetail);
            SetField(hud, "lifeLabel", life);
            SetField(hud, "progressLabel", progress);
            SetField(hud, "commandPointsLabel", commandPoints);
            SetField(hud, "deploymentCostLabel", deploymentCost);
            SetField(hud, "cardStatusLabel", cardStatus);
            SetField(hud, "operatorDetail", operatorDetail);
            SetField(hud, "cardSelection", cardSelection);
            SetField(hud, "detailNameLabel", detailName);
            SetField(hud, "detailStatusLabel", detailStatus);
            SetField(hud, "detailCostLabel", detailCost);
            SetField(hud, "detailHitPointsLabel", detailHitPointsLabel);
            SetField(hud, "detailHitPointsFill", detailHitPointsFill);
            SetField(hud, "detailSkillNameLabel", CreateChildText("DetailSkillName", operatorDetail.transform));
            SetField(hud, "detailSkillStatusLabel", CreateChildText("DetailSkillStatus", operatorDetail.transform));
            SetField(hud, "detailSkillProgressFill", CreateChildImage("DetailSkillProgressFill", operatorDetail.transform));
            SetField(hud, "detailSkillButton", CreateChildButton("DetailSkillButton", operatorDetail.transform));

            Transform hudRoot = new GameObject("HUD").transform;
            hudRoot.SetParent(hud.transform, false);
            Transform waveRoot = new GameObject("WaveStatus").transform;
            waveRoot.SetParent(hudRoot, false);
            SetField(hud, "waveTitleLabel", CreateChildText("WaveTitle", waveRoot));
            SetField(hud, "waveDetailLabel", CreateChildText("WaveDetail", waveRoot));
            SetField(hud, "waveSegments", new[]
            {
                CreateChildImage("WaveSegment_1", waveRoot),
                CreateChildImage("WaveSegment_2", waveRoot),
                CreateChildImage("WaveSegment_3", waveRoot)
            });
        }

        private static BattleSession CreateSession()
        {
            return BattleSession.CreateWithoutAutomaticWavesForTests(
                LevelTestSessionFactory.CreateRules(LevelTestSessionFactory.CanonicalMap()));
        }

        private static int GetBlockingNode(BattleRules rules, GridCoord cell)
        {
            Assert.That(rules.Map.TryGetBlockingMoveNodeIndex(cell, out int nodeIndex), Is.True);
            return nodeIndex;
        }

        private static EnemyRuntimeState CreateEnemyRuntimeState()
        {
            return new EnemyRuntimeState(new BattlePath("damage-view", new[]
            {
                PathNode.Move(new Float2(1f, 2f)),
                PathNode.Move(new Float2(3f, 4f))
            }), 1f);
        }

        private static void InvokePresentDamage(EnemyView view, Vector3 recoilDirection)
        {
            MethodInfo method = typeof(EnemyView).GetMethod(
                "PresentDamage", BindingFlags.Instance | BindingFlags.Public,
                null, new[] { typeof(Vector3) }, null);
            Assert.That(method, Is.Not.Null, "EnemyView must expose PresentDamage(Vector3).");
            method.Invoke(view, new object[] { recoilDirection });
        }

        private static void InvokePresentationResults(
            BattlePrototypeInstaller installer,
            IReadOnlyList<BattlePresentationResult> results)
        {
            MethodInfo method = typeof(BattlePrototypeInstaller).GetMethod(
                "PresentResults", BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.That(method, Is.Not.Null,
                "BattlePrototypeInstaller must isolate presentation routing in PresentResults.");
            method.Invoke(installer, new object[] { results });
        }

        private static void InvokeHudRefresh(BattleHudPresenter hud)
        {
            MethodInfo method = typeof(BattleHudPresenter).GetMethod(
                "Refresh", BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.That(method, Is.Not.Null, "BattleHudPresenter must keep Refresh available.");
            method.Invoke(hud, null);
        }

        private static float MaximumColorChannelDistance(Color left, Color right)
        {
            return Mathf.Max(
                Mathf.Abs(left.r - right.r),
                Mathf.Abs(left.g - right.g),
                Mathf.Abs(left.b - right.b),
                Mathf.Abs(left.a - right.a));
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
