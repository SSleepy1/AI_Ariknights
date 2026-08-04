using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using Bastion.Runtime.Battle;
using Bastion.Runtime.Enemies;
using Object = UnityEngine.Object;

namespace Bastion.Tests.EditMode.Battle
{
    public sealed class BattlePrototypeBuilderTests
    {
        private const BindingFlags PrivateStatic = BindingFlags.Static | BindingFlags.NonPublic;

        [Test]
        public void Rebuild_IsExposedAsAnEditorMenuCommand()
        {
            Type builderType = Type.GetType(
                "Bastion.Editor.Battle.BattlePrototypeBuilder, Bastion.Editor");
            Assert.That(
                builderType,
                Is.Not.Null,
                "Expected Bastion.Editor.Battle.BattlePrototypeBuilder in Bastion.Editor.");

            MethodInfo rebuild = builderType.GetMethod(
                "Rebuild",
                BindingFlags.Static | BindingFlags.NonPublic,
                binder: null,
                types: Type.EmptyTypes,
                modifiers: null);
            Assert.That(rebuild, Is.Not.Null, "Expected private static Rebuild method.");
            Assert.That(rebuild.IsPrivate, Is.True, "Expected Rebuild to be private.");
            Assert.That(rebuild.ReturnType, Is.EqualTo(typeof(void)), "Expected Rebuild to return void.");
            MenuItem menuItem = rebuild.GetCustomAttribute<MenuItem>();
            Assert.That(menuItem, Is.Not.Null, "Expected Rebuild to have a MenuItem attribute.");
            Assert.That(
                menuItem.menuItem,
                Is.EqualTo("Bastion/Battle/Rebuild Movement Prototype"),
                "Expected Rebuild to use the movement prototype menu path.");
        }

        [Test]
        public void ValidateInstallerProperties_MatchesCurrentInstallerContract()
        {
            Assert.DoesNotThrow(() => InvokeBuilderMethod("ValidateInstallerProperties"));
        }

        [Test]
        public void PopulateBattlePrototype_Twice_PreservesUniqueBattleHudContract()
        {
            Scene originalActiveScene = SceneManager.GetActiveScene();
            bool originalSceneWasDirty = originalActiveScene.isDirty;
            GameObject[] originalRootObjects = originalActiveScene.GetRootGameObjects();
            Scene temporaryScene = default;
            try
            {
                temporaryScene = EditorSceneManager.NewPreviewScene();

                var environment = new GameObject("[Environment]");
                SceneManager.MoveGameObjectToScene(environment, temporaryScene);
                var entry = new GameObject("Entry");
                SceneManager.MoveGameObjectToScene(entry, temporaryScene);
                entry.transform.SetParent(environment.transform, false);
                var goal = new GameObject("Goal");
                SceneManager.MoveGameObjectToScene(goal, temporaryScene);
                goal.transform.SetParent(environment.transform, false);
                var lighting = new GameObject("[Lighting]");
                SceneManager.MoveGameObjectToScene(lighting, temporaryScene);
                var cameraObject = new GameObject("[Camera]");
                SceneManager.MoveGameObjectToScene(cameraObject, temporaryScene);
                cameraObject.tag = "MainCamera";
                cameraObject.AddComponent<Camera>();
                var inactiveCameraObject = new GameObject("InactiveMainCamera");
                SceneManager.MoveGameObjectToScene(inactiveCameraObject, temporaryScene);
                inactiveCameraObject.tag = "MainCamera";
                inactiveCameraObject.SetActive(false);
                inactiveCameraObject.AddComponent<Camera>();

                GameObject drifterPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(
                    "Assets/Bastion/Art/Prefabs/Prototype/PFB_Enemy_Drifter.prefab");
                GameObject pathfinderPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(
                    "Assets/Bastion/Art/Prefabs/Prototype/PFB_Agent_Pathfinder.prefab");
                Assert.That(drifterPrefab, Is.Not.Null);
                Assert.That(pathfinderPrefab, Is.Not.Null);

                InvokeBuilderMethod(
                    "PopulateBattlePrototype", temporaryScene, drifterPrefab, pathfinderPrefab);
                GameObject firstBattleRoot = temporaryScene.GetRootGameObjects()
                    .Single(root => root.name == "[Battle]");

                InvokeBuilderMethod(
                    "PopulateBattlePrototype", temporaryScene, drifterPrefab, pathfinderPrefab);

                Quaternion rightFacingUprightMarker =
                    Quaternion.Euler(0f, 90f, 0f) * Quaternion.Euler(-90f, 0f, 0f);
                Assert.That(Quaternion.Angle(entry.transform.rotation, rightFacingUprightMarker),
                    Is.LessThan(0.01f), "Entry world rotation after second population");
                Assert.That(Quaternion.Angle(goal.transform.rotation, rightFacingUprightMarker),
                    Is.LessThan(0.01f), "Goal world rotation after second population");
                Assert.That(Mathf.Abs(Vector3.Dot(entry.transform.up, Vector3.up)),
                    Is.LessThan(0.01f), "Entry marker remains vertical after second population");
                Assert.That(Mathf.Abs(Vector3.Dot(goal.transform.up, Vector3.up)),
                    Is.LessThan(0.01f), "Goal marker remains vertical after second population");

                GameObject[] roots = temporaryScene.GetRootGameObjects();
                foreach (string name in new[] { "[Agents]", "[Enemies]", "[Battle]", "[Deployment]", "[UI]" })
                    Assert.That(roots.Count(root => root.name == name), Is.EqualTo(1), name);
                foreach (GameObject root in roots.Where(root =>
                             new[] { "[Agents]", "[Enemies]", "[Battle]", "[Deployment]", "[UI]" }
                                 .Contains(root.name)))
                {
                    foreach (Transform descendant in root.GetComponentsInChildren<Transform>(true))
                        Assert.That(descendant.gameObject.scene, Is.EqualTo(temporaryScene), descendant.name);
                }
                GameObject battle = roots.Single(root => root.name == "[Battle]");
                Assert.That(firstBattleRoot == null, Is.True,
                    "The second population must replace the first managed roots.");

                Transform hudRoot = roots.Single(root => root.name == "[UI]").transform.Find("HUD");
                Assert.That(hudRoot, Is.Not.Null);
                Assert.That(hudRoot.Find("Card"), Is.Null, "Legacy HUD/Card must not remain.");
                Assert.That(hudRoot.Cast<Transform>().Count(child => child.name == "CommandDock"),
                    Is.EqualTo(1));
                Assert.That(hudRoot.Cast<Transform>().Count(child => child.name == "StatusBar"),
                    Is.EqualTo(1));
                Transform statusBar = hudRoot.Find("StatusBar");
                Assert.That(statusBar.Cast<Transform>().Count(child => child.name == "Life"),
                    Is.EqualTo(1));
                Assert.That(statusBar.Cast<Transform>().Count(child => child.name == "Enemies"),
                    Is.EqualTo(1));

                RectTransform statusBarRect = statusBar.GetComponent<RectTransform>();
                Assert.That(statusBarRect.anchorMin, Is.EqualTo(Vector2.one));
                Assert.That(statusBarRect.anchorMax, Is.EqualTo(Vector2.one));
                Assert.That(statusBarRect.anchoredPosition, Is.EqualTo(new Vector2(-24f, -24f)));
                Assert.That(statusBarRect.sizeDelta, Is.EqualTo(new Vector2(308f, 64f)));
                RectTransform lifeCell = statusBar.Find("Life").GetComponent<RectTransform>();
                Assert.That(lifeCell.anchoredPosition, Is.EqualTo(Vector2.zero));
                Assert.That(lifeCell.sizeDelta, Is.EqualTo(new Vector2(112f, 64f)));
                RectTransform enemiesCell = statusBar.Find("Enemies").GetComponent<RectTransform>();
                Assert.That(enemiesCell.anchoredPosition, Is.EqualTo(new Vector2(114f, 0f)));
                Assert.That(enemiesCell.sizeDelta, Is.EqualTo(new Vector2(194f, 64f)));
                Text life = lifeCell.Find("Value").GetComponent<Text>();
                Text progress = enemiesCell.Find("Value").GetComponent<Text>();
                Text outcome = hudRoot.Find("Outcome").GetComponent<Text>();
                RectTransform canvasRect = roots.Single(root => root.name == "[UI]")
                    .GetComponent<RectTransform>();
                (Text commandPoints, Button card, Text deploymentCost, Text cardStatus,
                    Button retreat) = AssertCommandDock(
                    hudRoot, canvasRect, statusBarRect, outcome.rectTransform);

                var presenter = new SerializedObject(battle.GetComponent<BattleHudPresenter>());
                Assert.That(presenter.FindProperty("lifeLabel").objectReferenceValue, Is.SameAs(life));
                Assert.That(presenter.FindProperty("progressLabel").objectReferenceValue,
                    Is.SameAs(progress));
                Assert.That(presenter.FindProperty("outcomeLabel").objectReferenceValue,
                    Is.SameAs(outcome));
                Assert.That(presenter.FindProperty("cardButton").objectReferenceValue,
                    Is.SameAs(card));
                Assert.That(presenter.FindProperty("commandPointsLabel").objectReferenceValue,
                    Is.SameAs(commandPoints));
                Assert.That(presenter.FindProperty("deploymentCostLabel").objectReferenceValue,
                    Is.SameAs(deploymentCost));
                Assert.That(presenter.FindProperty("cardStatusLabel").objectReferenceValue,
                    Is.SameAs(cardStatus));
                Assert.That(presenter.FindProperty("retreatButton").objectReferenceValue,
                    Is.SameAs(retreat));
                Assert.That(SceneManager.GetActiveScene(), Is.EqualTo(originalActiveScene));
                Assert.That(originalActiveScene.GetRootGameObjects(), Is.EqualTo(originalRootObjects));
                Assert.That(originalActiveScene.isDirty, Is.EqualTo(originalSceneWasDirty));
            }
            finally
            {
                if (temporaryScene.IsValid() && temporaryScene.isLoaded)
                    EditorSceneManager.ClosePreviewScene(temporaryScene);
                if (originalActiveScene.IsValid() && originalActiveScene.isLoaded)
                {
                    SceneManager.SetActiveScene(originalActiveScene);
                    Assert.That(originalActiveScene.GetRootGameObjects(), Is.EqualTo(originalRootObjects));
                    Assert.That(originalActiveScene.isDirty, Is.EqualTo(originalSceneWasDirty));
                }
            }
        }

        [Test]
        public void BattlePrototypeScene_HasCompleteAuthoredCombatContract()
        {
            SceneSetup[] originalSetup = EditorSceneManager.GetSceneManagerSetup();
            Scene scene = EditorSceneManager.OpenScene(
                "Assets/Bastion/Scenes/BattlePrototype.unity", OpenSceneMode.Single);
            try
            {
                Assert.That(scene.GetRootGameObjects().Select(root => root.name), Is.EquivalentTo(new[]
                {
                    "[Environment]", "[Agents]", "[Enemies]", "[Lighting]", "[Camera]", "[Battle]",
                    "[Deployment]", "[UI]"
                }));

                GameObject battle = scene.GetRootGameObjects().Single(root => root.name == "[Battle]");
                Assert.That(battle.GetComponents<BattlePrototypeInstaller>(), Has.Length.EqualTo(1));
                Assert.That(Object.FindObjectsOfType<BattleRunner>(), Is.Empty);
                Assert.That(battle.GetComponents<DeploymentInputController>(), Has.Length.EqualTo(1));
                Assert.That(battle.GetComponents<BattleHudPresenter>(), Has.Length.EqualTo(1));

                Quaternion rightFacingUprightMarker =
                    Quaternion.Euler(0f, 90f, 0f) * Quaternion.Euler(-90f, 0f, 0f);
                Transform environment = scene.GetRootGameObjects()
                    .Single(root => root.name == "[Environment]").transform;
                Transform entry = environment.Find("Entry");
                Transform goal = environment.Find("Goal");
                Assert.That(Quaternion.Angle(entry.rotation, rightFacingUprightMarker),
                    Is.LessThan(0.01f), "Entry world rotation");
                Assert.That(Quaternion.Angle(goal.rotation, rightFacingUprightMarker),
                    Is.LessThan(0.01f), "Goal world rotation");
                Assert.That(Mathf.Abs(Vector3.Dot(entry.up, Vector3.up)),
                    Is.LessThan(0.01f), "Entry marker remains vertical");
                Assert.That(Mathf.Abs(Vector3.Dot(goal.up, Vector3.up)),
                    Is.LessThan(0.01f), "Goal marker remains vertical");

                Transform deployment = scene.GetRootGameObjects().Single(root => root.name == "[Deployment]").transform;
                Assert.That(deployment.Find("Tile_3_2"), Is.Not.Null);
                Assert.That(deployment.Find("Tile_3_2").position, Is.EqualTo(new Vector3(-0.75f, 0.2f, -0.75f)));
                Assert.That(scene.GetRootGameObjects().Single(root => root.name == "[Agents]")
                    .transform.childCount, Is.EqualTo(0));
                Assert.That(scene.GetRootGameObjects().Single(root => root.name == "[Enemies]")
                    .transform.childCount, Is.EqualTo(0));
                Assert.That(deployment.Find("Tile_3_2/Highlight"), Is.Not.Null);
                Assert.That(deployment.Find("Tile_3_2/RangePreview0"), Is.Not.Null);
                Assert.That(deployment.Find("Tile_3_2/RangePreview1"), Is.Not.Null);
                foreach (string name in new[] { "Highlight", "RangePreview0", "RangePreview1" })
                {
                    Material material = deployment.Find("Tile_3_2/" + name).GetComponent<Renderer>().sharedMaterial;
                    Assert.That(material, Is.Not.Null, name);
                    Assert.That(material.renderQueue, Is.EqualTo((int)UnityEngine.Rendering.RenderQueue.Transparent), name);
                    Assert.That(material.GetColor("_BaseColor").a, Is.LessThan(1f), name);
                }

                Assert.That(Object.FindObjectsOfType<EventSystem>(), Has.Length.EqualTo(1));
                Canvas canvas = Object.FindObjectOfType<Canvas>();
                Assert.That(canvas, Is.Not.Null);
                Assert.That(canvas.renderMode, Is.EqualTo(RenderMode.ScreenSpaceOverlay));
                CanvasScaler canvasScaler = canvas.GetComponent<CanvasScaler>();
                Assert.That(canvasScaler.uiScaleMode,
                    Is.EqualTo(CanvasScaler.ScaleMode.ScaleWithScreenSize));
                Assert.That(canvasScaler.referenceResolution, Is.EqualTo(new Vector2(1920f, 1080f)));
                Assert.That(canvasScaler.matchWidthOrHeight, Is.EqualTo(0.5f));

                RectTransform canvasRect = canvas.GetComponent<RectTransform>();
                RectTransform hudRect = canvas.transform.Find("HUD").GetComponent<RectTransform>();
                Assert.That(hudRect.anchorMin, Is.EqualTo(Vector2.zero));
                Assert.That(hudRect.anchorMax, Is.EqualTo(Vector2.one));
                Assert.That(hudRect.offsetMin, Is.EqualTo(Vector2.zero));
                Assert.That(hudRect.offsetMax, Is.EqualTo(Vector2.zero));

                RectTransform statusBarRect = canvas.transform.Find("HUD/StatusBar")
                    .GetComponent<RectTransform>();
                Assert.That(statusBarRect.anchorMin, Is.EqualTo(Vector2.one));
                Assert.That(statusBarRect.anchorMax, Is.EqualTo(Vector2.one));
                Assert.That(statusBarRect.pivot, Is.EqualTo(Vector2.one));
                Assert.That(statusBarRect.anchoredPosition, Is.EqualTo(new Vector2(-24f, -24f)));
                Assert.That(statusBarRect.sizeDelta, Is.EqualTo(new Vector2(308f, 64f)));

                Text life = AssertStatusCell(
                    statusBarRect,
                    "Life",
                    0f,
                    112f,
                    "LIFE",
                    "3",
                    new Color(0.32f, 0.84f, 0.88f, 1f));
                Text progress = AssertStatusCell(
                    statusBarRect,
                    "Enemies",
                    114f,
                    194f,
                    "ENEMIES",
                    "0 / 5",
                    new Color(1f, 0.62f, 0.11f, 1f));
                RectTransform lifeCellRect = life.transform.parent.GetComponent<RectTransform>();
                RectTransform enemiesCellRect = progress.transform.parent.GetComponent<RectTransform>();
                Assert.That(
                    enemiesCellRect.anchoredPosition.x -
                    (lifeCellRect.anchoredPosition.x + lifeCellRect.sizeDelta.x),
                    Is.EqualTo(2f),
                    "Status cells require a 2px gap.");

                Text outcome = canvas.transform.Find("HUD/Outcome").GetComponent<Text>();
                Assert.That(outcome.text, Is.Empty);
                Assert.That(outcome.alignment, Is.EqualTo(TextAnchor.MiddleCenter));
                Assert.That(outcome.rectTransform.anchorMin, Is.EqualTo(new Vector2(0.5f, 0.5f)));
                Assert.That(outcome.rectTransform.anchorMax, Is.EqualTo(new Vector2(0.5f, 0.5f)));
                Assert.That(outcome.rectTransform.pivot, Is.EqualTo(new Vector2(0.5f, 0.5f)));
                Assert.That(outcome.rectTransform.sizeDelta, Is.EqualTo(new Vector2(360f, 80f)));

                Transform hudRoot = canvas.transform.Find("HUD");
                Assert.That(hudRoot.Find("Card"), Is.Null, "Legacy HUD/Card must not remain.");
                Assert.That(hudRoot.Cast<Transform>().Count(child => child.name == "CommandDock"),
                    Is.EqualTo(1));
                (Text commandPoints, Button card, Text deploymentCost, Text cardStatus,
                    Button retreat) = AssertCommandDock(
                    hudRoot, canvasRect, statusBarRect, outcome.rectTransform);

                Assert.That(canvas.transform.Find("DeploymentTileButton"), Is.Not.Null);
                Assert.That(canvas.transform.Find("North"), Is.Not.Null);
                Assert.That(canvas.transform.Find("East"), Is.Not.Null);
                Assert.That(canvas.transform.Find("South"), Is.Not.Null);
                Assert.That(canvas.transform.Find("West"), Is.Not.Null);
                var violations = new List<string>();
                Transform marker = deployment.Find("Tile_3_2/Marker");
                if (marker == null || !marker.gameObject.activeSelf) violations.Add("active Marker");
                foreach (string name in new[] { "DeploymentTileButton", "North", "East", "South", "West" })
                    if (canvas.transform.Find(name).GetComponent<RectTransform>().pivot != new Vector2(0.5f, 0.5f))
                        violations.Add(name + " center pivot");
                Assert.That(violations, Is.Empty);
                Assert.That(canvas.transform.Find("DeploymentTileButton").GetComponent<Image>().color.a,
                    Is.LessThan(0.02f));

                SerializedObject installer = new SerializedObject(battle.GetComponent<BattlePrototypeInstaller>());
                foreach (string property in new[]
                         { "drifterPrefab", "pathfinderPrefab", "enemyRoot", "agentRoot", "hud",
                           "deploymentInput", "battleCamera", "deploymentTile" })
                    Assert.That(installer.FindProperty(property).objectReferenceValue, Is.Not.Null, property);
                GameObject drifterPrefab = installer.FindProperty("drifterPrefab")
                    .objectReferenceValue as GameObject;
                Assert.That(Quaternion.Angle(drifterPrefab.transform.localRotation, Quaternion.identity),
                    Is.LessThan(0.01f), "Drifter prefab root local rotation");
                Transform drifterVisualRoot = drifterPrefab.transform.Cast<Transform>()
                    .SingleOrDefault(child => child.name == "VisualRoot");
                Assert.That(drifterVisualRoot, Is.Not.Null, "Drifter prefab direct child VisualRoot");
                Quaternion rightFacing = Quaternion.Euler(0f, 90f, 0f);
                Assert.That(Quaternion.Angle(drifterVisualRoot.localRotation, rightFacing),
                    Is.LessThan(0.01f), "Drifter VisualRoot local rotation");
                Assert.That(AssetDatabase.GetAssetPath(installer.FindProperty("pathfinderPrefab")
                    .objectReferenceValue), Is.EqualTo(
                    "Assets/Bastion/Art/Prefabs/Prototype/PFB_Agent_Pathfinder.prefab"));

                SerializedObject input = new SerializedObject(battle.GetComponent<DeploymentInputController>());
                foreach (string property in new[]
                         { "tileButton", "battleCamera", "deploymentTile", "highlight" })
                    Assert.That(input.FindProperty(property).objectReferenceValue, Is.Not.Null, property);
                Assert.That(input.FindProperty("directionButtons").arraySize, Is.EqualTo(4));
                Assert.That(input.FindProperty("rangePreviews").arraySize, Is.EqualTo(2));
                for (int index = 0; index < 4; index++)
                    Assert.That(input.FindProperty("directionButtons").GetArrayElementAtIndex(index)
                        .objectReferenceValue, Is.Not.Null);
                for (int index = 0; index < 2; index++)
                    Assert.That(input.FindProperty("rangePreviews").GetArrayElementAtIndex(index)
                        .objectReferenceValue, Is.Not.Null);

                SerializedObject hud = new SerializedObject(battle.GetComponent<BattleHudPresenter>());
                foreach (string property in new[]
                         {
                             "lifeLabel", "progressLabel", "outcomeLabel", "cardButton",
                             "commandPointsLabel", "deploymentCostLabel", "cardStatusLabel",
                             "retreatButton"
                         })
                    Assert.That(hud.FindProperty(property).objectReferenceValue, Is.Not.Null, property);
                Assert.That(hud.FindProperty("lifeLabel").objectReferenceValue, Is.SameAs(life));
                Assert.That(hud.FindProperty("progressLabel").objectReferenceValue, Is.SameAs(progress));
                Assert.That(hud.FindProperty("outcomeLabel").objectReferenceValue, Is.SameAs(outcome));
                Assert.That(hud.FindProperty("cardButton").objectReferenceValue, Is.SameAs(card));
                Assert.That(hud.FindProperty("commandPointsLabel").objectReferenceValue,
                    Is.SameAs(commandPoints));
                Assert.That(hud.FindProperty("deploymentCostLabel").objectReferenceValue,
                    Is.SameAs(deploymentCost));
                Assert.That(hud.FindProperty("cardStatusLabel").objectReferenceValue,
                    Is.SameAs(cardStatus));
                Assert.That(hud.FindProperty("retreatButton").objectReferenceValue,
                    Is.SameAs(retreat));
            }
            finally
            {
                if (originalSetup.Length > 0)
                    EditorSceneManager.RestoreSceneManagerSetup(originalSetup);
                else
                    EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            }
        }

        private static Text AssertStatusCell(
            Transform statusBar,
            string name,
            float x,
            float width,
            string caption,
            string initialValue,
            Color accentColor)
        {
            Transform cell = statusBar.Find(name);
            Assert.That(cell, Is.Not.Null, name);
            RectTransform cellRect = cell.GetComponent<RectTransform>();
            Assert.That(cellRect.anchoredPosition, Is.EqualTo(new Vector2(x, 0f)), name);
            Assert.That(cellRect.sizeDelta, Is.EqualTo(new Vector2(width, 64f)), name);
            Assert.That(cell.GetComponent<Image>().color,
                Is.EqualTo(new Color(0.067f, 0.078f, 0.09f, 0.9f)), name);

            Transform accent = cell.Find("Accent");
            Assert.That(accent, Is.Not.Null, name + " Accent");
            Assert.That(accent.GetComponent<RectTransform>().sizeDelta.x,
                Is.EqualTo(3f), name + " Accent width");
            Assert.That(accent.GetComponent<Image>().color, Is.EqualTo(accentColor), name + " Accent");

            Text label = cell.Find("Label").GetComponent<Text>();
            Assert.That(label.text, Is.EqualTo(caption), name + " Label");
            Assert.That(label.fontSize, Is.EqualTo(11), name + " Label");
            Assert.That(label.color, Is.EqualTo(new Color(0.67f, 0.7f, 0.72f, 1f)), name + " Label");
            Assert.That(label.rectTransform.anchoredPosition,
                Is.EqualTo(new Vector2(12f, -7f)), name + " Label");
            Assert.That(label.rectTransform.sizeDelta,
                Is.EqualTo(new Vector2(width - 20f, 16f)), name + " Label");

            Text value = cell.Find("Value").GetComponent<Text>();
            Assert.That(value.text, Is.EqualTo(initialValue), name + " Value");
            Assert.That(value.fontSize, Is.EqualTo(28), name + " Value");
            Assert.That(value.rectTransform.anchoredPosition,
                Is.EqualTo(new Vector2(12f, -23f)), name + " Value");
            Assert.That(value.rectTransform.sizeDelta,
                Is.EqualTo(new Vector2(width - 20f, 36f)), name + " Value");
            return value;
        }

        private static Rect GetCanvasLocalRect(RectTransform rectTransform, RectTransform canvasRect)
        {
            var corners = new Vector3[4];
            rectTransform.GetWorldCorners(corners);
            Vector3 min = canvasRect.InverseTransformPoint(corners[0]);
            Vector3 max = canvasRect.InverseTransformPoint(corners[2]);
            return Rect.MinMaxRect(min.x, min.y, max.x, max.y);
        }

        private static (Text commandPoints, Button card, Text deploymentCost, Text cardStatus,
            Button retreat) AssertCommandDock(
            Transform hudRoot,
            RectTransform canvasRect,
            RectTransform statusBarRect,
            RectTransform outcomeRect)
        {
            Transform commandDock = hudRoot.Find("CommandDock");
            Assert.That(commandDock, Is.Not.Null);
            RectTransform dockRect = commandDock.GetComponent<RectTransform>();
            Assert.That(commandDock.GetComponent<Image>().color,
                Is.EqualTo(new Color(0.067f, 0.078f, 0.09f, 0.9f)));
            Assert.That(dockRect.anchorMin, Is.EqualTo(new Vector2(1f, 0f)));
            Assert.That(dockRect.anchorMax, Is.EqualTo(new Vector2(1f, 0f)));
            Assert.That(dockRect.pivot, Is.EqualTo(new Vector2(1f, 0f)));
            Assert.That(dockRect.anchoredPosition, Is.EqualTo(new Vector2(-24f, 24f)));
            Assert.That(dockRect.sizeDelta, Is.EqualTo(new Vector2(280f, 116f)));

            Transform commandPointsCell = commandDock.Find("CP");
            Assert.That(commandPointsCell, Is.Not.Null);
            AssertBottomLeftRect(commandPointsCell.GetComponent<RectTransform>(), Vector2.zero,
                new Vector2(80f, 72f), "CP");
            Assert.That(commandPointsCell.GetComponent<Image>().color,
                Is.EqualTo(new Color(0.32f, 0.84f, 0.88f, 1f)));
            Assert.That(commandPointsCell.Find("Label").GetComponent<Text>().text, Is.EqualTo("CP"));
            Text commandPoints = commandPointsCell.Find("Value").GetComponent<Text>();
            Assert.That(commandPoints.text, Is.EqualTo("10"));

            Transform cardTransform = commandDock.Find("Card");
            Assert.That(cardTransform, Is.Not.Null);
            Button card = cardTransform.GetComponent<Button>();
            Assert.That(card, Is.Not.Null);
            AssertBottomLeftRect(card.GetComponent<RectTransform>(), new Vector2(88f, 0f),
                new Vector2(192f, 72f), "Card");
            Text cardStatus = cardTransform.Find("Label").GetComponent<Text>();
            Assert.That(cardStatus.text, Is.EqualTo("PATHFINDER"));

            Transform cost = cardTransform.Find("Cost");
            Assert.That(cost, Is.Not.Null);
            AssertBottomLeftRect(cost.GetComponent<RectTransform>(), Vector2.zero,
                new Vector2(44f, 72f), "Cost");
            Assert.That(cost.GetComponent<Image>().color,
                Is.EqualTo(new Color(1f, 0.62f, 0.11f, 1f)));
            Text deploymentCost = cost.Find("Value").GetComponent<Text>();
            Assert.That(deploymentCost.text, Is.EqualTo("8"));

            Transform retreatTransform = commandDock.Find("Retreat");
            Assert.That(retreatTransform, Is.Not.Null);
            Button retreat = retreatTransform.GetComponent<Button>();
            Assert.That(retreat, Is.Not.Null);
            AssertBottomLeftRect(retreat.GetComponent<RectTransform>(), new Vector2(168f, 80f),
                new Vector2(112f, 36f), "Retreat");
            Assert.That(retreatTransform.GetComponent<Image>().color,
                Is.EqualTo(new Color(1f, 0.62f, 0.11f, 1f)));
            Assert.That(retreatTransform.Find("Label").GetComponent<Text>().text,
                Is.EqualTo("RETREAT"));

            Rect commandDockBounds = GetCanvasLocalRect(dockRect, canvasRect);
            Assert.That(commandDockBounds.Overlaps(GetCanvasLocalRect(statusBarRect, canvasRect)),
                Is.False, "CommandDock must not overlap StatusBar.");
            Assert.That(commandDockBounds.Overlaps(GetCanvasLocalRect(outcomeRect, canvasRect)),
                Is.False, "CommandDock must not overlap Outcome.");
            return (commandPoints, card, deploymentCost, cardStatus, retreat);
        }

        private static void AssertBottomLeftRect(
            RectTransform rect,
            Vector2 position,
            Vector2 size,
            string name)
        {
            Assert.That(rect.anchorMin, Is.EqualTo(Vector2.zero), name + " anchorMin");
            Assert.That(rect.anchorMax, Is.EqualTo(Vector2.zero), name + " anchorMax");
            Assert.That(rect.pivot, Is.EqualTo(Vector2.zero), name + " pivot");
            Assert.That(rect.anchoredPosition, Is.EqualTo(position), name + " position");
            Assert.That(rect.sizeDelta, Is.EqualTo(size), name + " size");
        }

        [Test]
        public void ConfigureBuildSettings_PreservesNonTargetEntriesByIdentityAndOrder()
        {
            var first = new EditorBuildSettingsScene("Assets/Tests/PreservedDisabled.unity", false);
            var bootstrap = new EditorBuildSettingsScene(
                "Assets/Bastion/Scenes/Bootstrap.unity",
                false);
            var second = new EditorBuildSettingsScene("Assets/Tests/PreservedEnabled.unity", true);
            var duplicateTarget = new EditorBuildSettingsScene(
                "Assets/Bastion/Scenes/BattlePrototype.unity",
                false);

            var configured = (EditorBuildSettingsScene[])InvokeBuilderMethod(
                "CreateBuildSettings",
                new object[]
                {
                    new[]
                    {
                        first,
                        bootstrap,
                        second,
                        duplicateTarget,
                        duplicateTarget
                    }
                });

            Assert.That(configured[0].path, Is.EqualTo("Assets/Bastion/Scenes/Bootstrap.unity"));
            Assert.That(configured[0].enabled, Is.True);
            Assert.That(configured[1], Is.SameAs(first));
            Assert.That(configured[1].guid, Is.EqualTo(first.guid));
            Assert.That(configured[1].enabled, Is.False);
            Assert.That(configured[2], Is.SameAs(second));
            Assert.That(configured[2].guid, Is.EqualTo(second.guid));
            Assert.That(configured[2].enabled, Is.True);
            Assert.That(
                configured.Count(scene =>
                    scene.path == "Assets/Bastion/Scenes/BattlePrototype.unity"),
                Is.EqualTo(1));
            Assert.That(configured[3].enabled, Is.True);
        }

        [Test]
        public void RemoveManagedRoots_RemovesEveryManagedRootDuplicate()
        {
            SceneSetup[] originalSetup = EditorSceneManager.GetSceneManagerSetup();
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            try
            {
                foreach (string name in new[]
                         {
                             "[Environment]",
                             "[Agents]",
                             "[Agents]",
                             "[Enemies]",
                             "[Enemies]",
                             "[Battle]",
                             "[Battle]",
                             "[Deployment]",
                             "[Deployment]",
                             "[UI]",
                             "[UI]"
                         })
                {
                    SceneManager.MoveGameObjectToScene(new GameObject(name), scene);
                }

                InvokeBuilderMethod("RemoveManagedRoots", scene);

                string[] remaining = scene.GetRootGameObjects().Select(root => root.name).ToArray();
                Assert.That(remaining, Is.EqualTo(new[] { "[Environment]" }));
            }
            finally
            {
                EditorSceneManager.RestoreSceneManagerSetup(originalSetup);
            }
        }

        [Test]
        public void CreateTemporaryScenePath_UsesAssetDatabaseVisibleName()
        {
            const string suffix = "0123456789abcdef";

            string path = (string)InvokeBuilderMethod("CreateTemporaryScenePath", "backup", suffix);

            Assert.That(path, Is.EqualTo(
                "Assets/Bastion/Scenes/BattlePrototype_backup_0123456789abcdef.unity"));
            Assert.That(System.IO.Path.GetFileName(path), Does.Not.StartWith("."));
        }

        [TestCase(true, false, true)]
        [TestCase(false, true, true)]
        [TestCase(false, false, false)]
        public void ShouldCleanupBackups_RequiresCommitOrCompleteRollback(
            bool transactionSucceeded,
            bool rollbackSucceeded,
            bool expected)
        {
            bool actual = (bool)InvokeBuilderMethod(
                "ShouldCleanupBackups",
                transactionSucceeded,
                rollbackSucceeded);

            Assert.That(actual, Is.EqualTo(expected));
        }

        [Test]
        public void CreateRecoveryAssetMessage_ListsExistingBackupPaths()
        {
            string[] backupPaths =
            {
                "Assets/Bastion/Scenes/BattlePrototype_backup_test.unity",
                "Assets/Bastion/Scenes/Bootstrap_backup_test.unity",
                "Assets/Bastion/Scenes/Missing_backup_test.unity"
            };
            Func<string, bool> exists = path => path != backupPaths[2];

            string message = (string)InvokeBuilderMethod(
                "CreateRecoveryAssetMessage",
                backupPaths,
                exists);

            Assert.That(message, Does.Contain(backupPaths[0]));
            Assert.That(message, Does.Contain(backupPaths[1]));
            Assert.That(message, Does.Not.Contain(backupPaths[2]));
            Assert.That(message, Does.Contain("manual recovery"));
        }

        [TestCase(false, false, 0)]
        [TestCase(true, false, 0)]
        [TestCase(false, true, 1)]
        [TestCase(true, true, 1)]
        public void TryDeleteCreatedTarget_UsesAssetAbsenceAsSuccessCondition(
            bool deleteResult,
            bool stillExists,
            int expectedErrorCount)
        {
            var errors = new List<Exception>();
            Func<string, bool> deleteAsset = _ => deleteResult;
            Func<string, bool> assetExists = _ => stillExists;

            InvokeBuilderMethod(
                "TryDeleteCreatedTarget",
                "Assets/Bastion/Scenes/BattlePrototype.unity",
                deleteAsset,
                assetExists,
                errors);

            Assert.That(errors, Has.Count.EqualTo(expectedErrorCount));
            if (stillExists)
            {
                Assert.That(errors[0].Message, Does.Contain("BattlePrototype.unity"));
                Assert.That(errors[0].Message, Does.Contain("strict rollback deletion"));
            }
        }

        [Test]
        public void RestoreTransaction_RestoresExistingSceneAssetsAndBuildSettings()
        {
            EditorBuildSettingsScene[] originalProjectSettings = EditorBuildSettings.scenes;
            string folder = CreateTransactionTestFolder();
            string targetPath = $"{folder}/Target.unity";
            string targetBackupPath = $"{folder}/TargetBackup.unity";
            string bootstrapPath = $"{folder}/Bootstrap.unity";
            string bootstrapBackupPath = $"{folder}/BootstrapBackup.unity";
            EditorBuildSettingsScene[] snapshot = null;

            try
            {
                CreateSceneAsset(targetPath, "TargetOriginal");
                CreateSceneAsset(bootstrapPath, "BootstrapOriginal");
                EditorBuildSettings.scenes = new[]
                {
                    new EditorBuildSettingsScene(targetPath, false),
                    new EditorBuildSettingsScene(bootstrapPath, true)
                };
                snapshot = EditorBuildSettings.scenes;
                Assert.That(AssetDatabase.CopyAsset(targetPath, targetBackupPath), Is.True);
                Assert.That(AssetDatabase.CopyAsset(bootstrapPath, bootstrapBackupPath), Is.True);
                CreateSceneAsset(targetPath, "TargetModified");
                CreateSceneAsset(bootstrapPath, "BootstrapModified");
                EditorBuildSettings.scenes = new[]
                {
                    new EditorBuildSettingsScene(bootstrapBackupPath, false)
                };

                var errors = (IReadOnlyList<Exception>)InvokeBuilderMethod(
                    "RestoreTransaction",
                    true,
                    targetPath,
                    targetBackupPath,
                    bootstrapPath,
                    bootstrapBackupPath,
                    snapshot);

                Assert.That(errors, Is.Empty);
                Assert.That(ReadSceneMarker(targetPath), Is.EqualTo("TargetOriginal"));
                Assert.That(ReadSceneMarker(bootstrapPath), Is.EqualTo("BootstrapOriginal"));
                AssertBuildSettingsEqual(EditorBuildSettings.scenes, snapshot);
                Assert.That((bool)InvokeBuilderMethod("ShouldCleanupBackups", false, true), Is.True);
                Assert.That(AssetDatabase.DeleteAsset(targetBackupPath), Is.True);
                Assert.That(AssetDatabase.DeleteAsset(bootstrapBackupPath), Is.True);
                Assert.That(AssetDatabase.LoadMainAssetAtPath(targetBackupPath), Is.Null);
                Assert.That(AssetDatabase.LoadMainAssetAtPath(bootstrapBackupPath), Is.Null);
            }
            finally
            {
                EditorBuildSettings.scenes = originalProjectSettings;
                AssetDatabase.SaveAssets();
                EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                AssetDatabase.DeleteAsset(folder);
                DeleteEmptyTransactionTestFolders();
            }
        }

        [Test]
        public void RestoreTransaction_RemovesTargetCreatedDuringFailedTransaction()
        {
            EditorBuildSettingsScene[] originalProjectSettings = EditorBuildSettings.scenes;
            string folder = CreateTransactionTestFolder();
            string targetPath = $"{folder}/CreatedTarget.unity";
            string targetBackupPath = $"{folder}/UnusedTargetBackup.unity";
            string bootstrapPath = $"{folder}/Bootstrap.unity";
            string bootstrapBackupPath = $"{folder}/BootstrapBackup.unity";
            EditorBuildSettingsScene[] snapshot = null;

            try
            {
                CreateSceneAsset(bootstrapPath, "BootstrapOriginal");
                EditorBuildSettings.scenes = new[]
                {
                    new EditorBuildSettingsScene(bootstrapPath, false)
                };
                snapshot = EditorBuildSettings.scenes;
                Assert.That(AssetDatabase.CopyAsset(bootstrapPath, bootstrapBackupPath), Is.True);
                CreateSceneAsset(targetPath, "CreatedDuringTransaction");
                CreateSceneAsset(bootstrapPath, "BootstrapModified");
                EditorBuildSettings.scenes = Array.Empty<EditorBuildSettingsScene>();

                var errors = (IReadOnlyList<Exception>)InvokeBuilderMethod(
                    "RestoreTransaction",
                    false,
                    targetPath,
                    targetBackupPath,
                    bootstrapPath,
                    bootstrapBackupPath,
                    snapshot);

                Assert.That(errors, Is.Empty);
                Assert.That(AssetDatabase.LoadMainAssetAtPath(targetPath), Is.Null);
                Assert.That(ReadSceneMarker(bootstrapPath), Is.EqualTo("BootstrapOriginal"));
                AssertBuildSettingsEqual(EditorBuildSettings.scenes, snapshot);
            }
            finally
            {
                EditorBuildSettings.scenes = originalProjectSettings;
                AssetDatabase.SaveAssets();
                EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                AssetDatabase.DeleteAsset(folder);
                DeleteEmptyTransactionTestFolders();
            }
        }

        private static string CreateTransactionTestFolder()
        {
            EnsureFolder("Assets/Bastion/Temp");
            EnsureFolder("Assets/Bastion/Temp/BuilderTransactionTests");
            string folder = $"Assets/Bastion/Temp/BuilderTransactionTests/{Guid.NewGuid():N}";
            EnsureFolder(folder);
            return folder;
        }

        private static void EnsureFolder(string path)
        {
            string parent = System.IO.Path.GetDirectoryName(path)?.Replace('\\', '/');
            if (!AssetDatabase.IsValidFolder(parent))
                EnsureFolder(parent);
            if (!AssetDatabase.IsValidFolder(path))
                AssetDatabase.CreateFolder(parent, System.IO.Path.GetFileName(path));
        }

        private static void DeleteEmptyTransactionTestFolders()
        {
            const string testRoot = "Assets/Bastion/Temp/BuilderTransactionTests";
            if (AssetDatabase.IsValidFolder(testRoot) &&
                AssetDatabase.FindAssets(string.Empty, new[] { testRoot }).Length == 0)
            {
                AssetDatabase.DeleteAsset(testRoot);
            }

            const string tempRoot = "Assets/Bastion/Temp";
            if (AssetDatabase.IsValidFolder(tempRoot) &&
                AssetDatabase.FindAssets(string.Empty, new[] { tempRoot }).Length == 0)
            {
                AssetDatabase.DeleteAsset(tempRoot);
            }
        }

        private static void CreateSceneAsset(string path, string marker)
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            new GameObject(marker);
            Assert.That(EditorSceneManager.SaveScene(scene, path), Is.True);
        }

        private static string ReadSceneMarker(string path)
        {
            Scene scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
            GameObject[] roots = scene.GetRootGameObjects();
            Assert.That(roots, Has.Length.EqualTo(1));
            return roots[0].name;
        }

        private static void AssertBuildSettingsEqual(
            EditorBuildSettingsScene[] actual,
            EditorBuildSettingsScene[] expected)
        {
            Assert.That(actual, Has.Length.EqualTo(expected.Length));
            for (int index = 0; index < expected.Length; index++)
            {
                Assert.That(actual[index].path, Is.EqualTo(expected[index].path));
                Assert.That(actual[index].guid, Is.EqualTo(expected[index].guid));
                Assert.That(actual[index].enabled, Is.EqualTo(expected[index].enabled));
            }
        }

        private static object InvokeBuilderMethod(string name, params object[] arguments)
        {
            Type builderType = Type.GetType(
                "Bastion.Editor.Battle.BattlePrototypeBuilder, Bastion.Editor");
            Assert.That(builderType, Is.Not.Null);
            MethodInfo method = builderType.GetMethods(PrivateStatic)
                .SingleOrDefault(candidate =>
                    candidate.Name == name &&
                    candidate.GetParameters().Length == arguments.Length);
            Assert.That(method, Is.Not.Null, $"Expected private static {name} method.");
            return method.Invoke(null, arguments);
        }
    }
}
