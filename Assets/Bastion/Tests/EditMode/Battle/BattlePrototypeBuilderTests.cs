using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using Bastion.Core.Grid;
using Bastion.Gameplay.Levels;
using Bastion.Runtime.Levels;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using Bastion.Editor.Levels;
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
        public void ValidatePathfinderPrefabRejectsMissingPersistentRepairEffect()
        {
            var incompletePrefab = new GameObject("IncompletePathfinder");
            new GameObject("VisualRoot").transform.SetParent(
                incompletePrefab.transform, false);
            incompletePrefab.AddComponent<PathfinderView>();
            try
            {
                TargetInvocationException exception =
                    Assert.Throws<TargetInvocationException>(() =>
                        InvokeBuilderMethod(
                            "ValidatePathfinderPrefab", incompletePrefab));

                Assert.That(exception.InnerException,
                    Is.TypeOf<InvalidOperationException>());
                StringAssert.Contains(
                    "persistent repair effect",
                    exception.InnerException.Message.ToLowerInvariant());
            }
            finally
            {
                Object.DestroyImmediate(incompletePrefab);
            }
        }

        [Test]
        public void ValidatePathfinderPrefabAcceptsGeneratedContract()
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(
                "Assets/Bastion/Art/Prefabs/Prototype/PFB_Agent_Pathfinder.prefab");
            Assert.That(prefab, Is.Not.Null);

            Assert.DoesNotThrow(() =>
                InvokeBuilderMethod("ValidatePathfinderPrefab", prefab));
        }

        [Test]
        public void ValidatePathfinderPrefabRejectsRepairReferencesUnderVisualRoot()
        {
            var malformedPrefab = new GameObject("MalformedPathfinder");
            Transform visualRoot = new GameObject("VisualRoot").transform;
            visualRoot.SetParent(malformedPrefab.transform, false);
            Transform repairEffectRoot = new GameObject("RepairEffectRoot").transform;
            repairEffectRoot.SetParent(malformedPrefab.transform, false);
            malformedPrefab.AddComponent<PathfinderView>();
            PathfinderRepairEffectView effect =
                malformedPrefab.AddComponent<PathfinderRepairEffectView>();

            LineRenderer outerRing = CreateRepairLine("RepairRingOuter", visualRoot);
            LineRenderer innerRing = CreateRepairLine("RepairRingInner", visualRoot);
            var markerRoots = new Transform[3];
            var markerStrokes = new LineRenderer[6];
            for (int index = 0; index < markerRoots.Length; index++)
            {
                markerRoots[index] = new GameObject("RepairPlus" + index).transform;
                markerRoots[index].SetParent(visualRoot, false);
                markerStrokes[index * 2] =
                    CreateRepairLine("Horizontal", markerRoots[index]);
                markerStrokes[index * 2 + 1] =
                    CreateRepairLine("Vertical", markerRoots[index]);
            }

            SetPrivateField(effect, "repairEffectRoot", repairEffectRoot);
            SetPrivateField(effect, "outerRing", outerRing);
            SetPrivateField(effect, "innerRing", innerRing);
            SetPrivateField(effect, "markerRoots", markerRoots);
            SetPrivateField(effect, "markerStrokes", markerStrokes);

            try
            {
                TargetInvocationException exception =
                    Assert.Throws<TargetInvocationException>(() =>
                        InvokeBuilderMethod("ValidatePathfinderPrefab", malformedPrefab));

                Assert.That(exception.InnerException,
                    Is.TypeOf<InvalidOperationException>());
                StringAssert.Contains(
                    "persistent repair effect",
                    exception.InnerException.Message.ToLowerInvariant());
            }
            finally
            {
                Object.DestroyImmediate(malformedPrefab);
            }
        }

        [Test]
        public void CreateRouteTelegraph_UsesGroundAlignedLinesAtCorners()
        {
            var parent = new GameObject("RouteTelegraphTestRoot");
            try
            {
                RouteTelegraphView view = (RouteTelegraphView)InvokeBuilderMethod(
                    "CreateRouteTelegraph", parent.transform);
                Assert.That(view, Is.Not.Null);

                AssertRouteLineStaysFlatOnBattlefield(
                    view.transform.Find("RouteBase").GetComponent<LineRenderer>());
                AssertRouteLineStaysFlatOnBattlefield(
                    view.transform.Find("RoutePulse").GetComponent<LineRenderer>());

                var serializedView = new SerializedObject(view);
                float baseYOffset = serializedView.FindProperty("baseYOffset").floatValue;
                float pulseYOffset = serializedView.FindProperty("pulseYOffset").floatValue;
                Assert.That(baseYOffset, Is.GreaterThanOrEqualTo(0.20f));
                Assert.That(pulseYOffset, Is.GreaterThanOrEqualTo(baseYOffset + 0.02f));
            }
            finally
            {
                Object.DestroyImmediate(parent);
            }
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
                Camera mainCamera = cameraObject.AddComponent<Camera>();
                mainCamera.fieldOfView = 38f;
                mainCamera.aspect = 16f / 9f;
                cameraObject.transform.SetPositionAndRotation(
                    new Vector3(0f, 9.5f, -11f), Quaternion.Euler(35f, 0f, 0f));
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

                LevelDefinitionAsset levelAsset = LoadCanonicalAsset();
                BattleMapDefinition map = CompileAsset(levelAsset);
                InvokeBuilderMethod(
                    "PopulateBattlePrototype", temporaryScene, drifterPrefab, pathfinderPrefab, map, levelAsset);
                GameObject firstBattleRoot = temporaryScene.GetRootGameObjects()
                    .Single(root => root.name == "[Battle]");

                InvokeBuilderMethod(
                    "PopulateBattlePrototype", temporaryScene, drifterPrefab, pathfinderPrefab, map, levelAsset);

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
                Assert.That(cameraObject.GetComponents<PhysicsRaycaster>(), Has.Length.EqualTo(1),
                    "Two Builder runs must leave exactly one 3D UI raycaster on the active battle camera.");

                Transform hudRoot = roots.Single(root => root.name == "[UI]").transform.Find("HUD");
                Assert.That(hudRoot, Is.Not.Null);
                Assert.That(hudRoot.Find("Card"), Is.Null, "Legacy HUD/Card must not remain.");
                Assert.That(hudRoot.Cast<Transform>().Count(child => child.name == "CommandDock"),
                    Is.EqualTo(1));
                Assert.That(hudRoot.Cast<Transform>().Count(child => child.name == "StatusBar"),
                    Is.EqualTo(1));
                Transform statusBar = hudRoot.Find("StatusBar");
                RectTransform statusBarRect = statusBar.GetComponent<RectTransform>();
                Assert.That(statusBarRect.anchorMin, Is.EqualTo(Vector2.one));
                Assert.That(statusBarRect.anchorMax, Is.EqualTo(Vector2.one));
                Assert.That(statusBarRect.anchoredPosition, Is.EqualTo(new Vector2(-24f, -24f)));
                Assert.That(statusBarRect.sizeDelta, Is.EqualTo(new Vector2(396f, 84f)));
                RectTransform lifeCell = statusBar.Find("Life").GetComponent<RectTransform>();
                Assert.That(lifeCell.anchoredPosition, Is.EqualTo(Vector2.zero));
                Assert.That(lifeCell.sizeDelta, Is.EqualTo(new Vector2(136f, 84f)));
                RectTransform enemiesCell = statusBar.Find("Enemies").GetComponent<RectTransform>();
                Assert.That(enemiesCell.anchoredPosition, Is.EqualTo(new Vector2(138f, 0f)));
                Assert.That(enemiesCell.sizeDelta, Is.EqualTo(new Vector2(258f, 84f)));
                Text life = lifeCell.Find("Value").GetComponent<Text>();
                Text progress = enemiesCell.Find("Value").GetComponent<Text>();
                Assert.That(lifeCell.Find("Label").GetComponent<Text>().text, Is.EqualTo("生命"));
                Assert.That(enemiesCell.Find("Label").GetComponent<Text>().text, Is.EqualTo("敌人"));
                Assert.That(hudRoot.Find("Outcome"), Is.Null);
                Button card = hudRoot.Find("CommandDock/Card").GetComponent<Button>();
                Text commandPoints = hudRoot.Find("CommandDock/Points/Value").GetComponent<Text>();
                Assert.That(commandPoints.preferredHeight,
                    Is.LessThanOrEqualTo(commandPoints.rectTransform.rect.height),
                    "Builder output must give the deployment-point value enough vertical space.");
                Text deploymentCost = hudRoot.Find("CommandDock/Card/Cost").GetComponent<Text>();
                Text cardStatus = hudRoot.Find("CommandDock/Card/Status").GetComponent<Text>();
                RectTransform dock =
                    hudRoot.Find("CommandDock").GetComponent<RectTransform>();
                RectTransform points =
                    hudRoot.Find("CommandDock/Points").GetComponent<RectTransform>();
                AssertOperatorCardFooterLayout(
                    dock, card.GetComponent<RectTransform>(), points, cardStatus, deploymentCost);
                Button retreat = hudRoot.Find("OperatorDetail/Actions/Retreat").GetComponent<Button>();
                (Text detailHitPoints, Image detailHitPointsFill) =
                    AssertOperatorHitPointsContract(hudRoot);
                (Text detailSkillName, Text detailSkillStatus, Image detailSkillProgressFill,
                    Button detailSkillButton) = AssertEmergencyRepairSkillStrip(hudRoot);
                Assert.That(battle.GetComponents<BattleControlPresenter>(), Has.Length.EqualTo(1));

                var presenter = new SerializedObject(battle.GetComponent<BattleHudPresenter>());
                Assert.That(presenter.FindProperty("lifeLabel").objectReferenceValue, Is.SameAs(life));
                Assert.That(presenter.FindProperty("progressLabel").objectReferenceValue,
                    Is.SameAs(progress));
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
                Assert.That(presenter.FindProperty("detailHitPointsLabel").objectReferenceValue,
                    Is.SameAs(detailHitPoints));
                Assert.That(presenter.FindProperty("detailHitPointsFill").objectReferenceValue,
                    Is.SameAs(detailHitPointsFill));

                Transform waveStatus = hudRoot.Find("WaveStatus");
                Assert.That(waveStatus, Is.Not.Null);
                Assert.That(hudRoot.Cast<Transform>().Count(child => child.name == "WaveStatus"),
                    Is.EqualTo(1));

                RectTransform waveRect = waveStatus.GetComponent<RectTransform>();
                Assert.That(waveRect.anchorMin, Is.EqualTo(new Vector2(0.5f, 1f)));
                Assert.That(waveRect.anchorMax, Is.EqualTo(new Vector2(0.5f, 1f)));
                Assert.That(waveRect.pivot, Is.EqualTo(new Vector2(0.5f, 1f)));
                Assert.That(waveRect.anchoredPosition, Is.EqualTo(new Vector2(0f, -24f)));
                Assert.That(waveRect.sizeDelta, Is.EqualTo(new Vector2(440f, 80f)));

                Text waveTitle = waveStatus.Find("WaveTitle").GetComponent<Text>();
                Text waveDetail = waveStatus.Find("WaveDetail").GetComponent<Text>();
                Image[] waveSegments = Enumerable.Range(1, 3)
                    .Select(index => waveStatus.Find("WaveSegment_" + index).GetComponent<Image>())
                    .ToArray();
                Assert.That(waveTitle.text, Is.EqualTo("\u7b2c 1 / 3 \u6ce2"));
                Assert.That(waveDetail.text, Is.EqualTo("\u51c6\u5907 3.0s"));
                Assert.That(waveSegments.Distinct().Count(), Is.EqualTo(3));

                Assert.That(presenter.FindProperty("waveTitleLabel").objectReferenceValue,
                    Is.SameAs(waveTitle));
                Assert.That(presenter.FindProperty("waveDetailLabel").objectReferenceValue,
                    Is.SameAs(waveDetail));
                SerializedProperty waveSegmentsProperty = presenter.FindProperty("waveSegments");
                Assert.That(waveSegmentsProperty.arraySize, Is.EqualTo(3));
                for (int index = 0; index < 3; index++)
                    Assert.That(waveSegmentsProperty.GetArrayElementAtIndex(index).objectReferenceValue,
                        Is.SameAs(waveSegments[index]));

                string fontPath = "Assets/Bastion/UI/Fonts/SourceHanSansCN-Medium.otf";
                Assert.That(AssetDatabase.GetAssetPath(waveTitle.font), Is.EqualTo(fontPath));
                Assert.That(AssetDatabase.GetAssetPath(waveDetail.font), Is.EqualTo(fontPath));
                AssertReadableChineseTextHeight(waveTitle, "HUD/WaveStatus/WaveTitle");

                Assert.That(GetWorldRect(waveRect).Overlaps(GetWorldRect(
                    hudRoot.Find("BattleControls").GetComponent<RectTransform>())), Is.False);
                Assert.That(GetWorldRect(waveRect).Overlaps(GetWorldRect(
                    hudRoot.Find("StatusBar").GetComponent<RectTransform>())), Is.False);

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
                Assert.That(deployment.Find("Selection"), Is.Not.Null);
                Assert.That(scene.GetRootGameObjects().Single(root => root.name == "[Agents]")
                    .transform.childCount, Is.EqualTo(0));
                Assert.That(scene.GetRootGameObjects().Single(root => root.name == "[Enemies]")
                    .transform.childCount, Is.EqualTo(0));
                Assert.That(deployment.Find("Highlight"), Is.Not.Null);
                Assert.That(deployment.Find("RangePreview0"), Is.Not.Null);
                Assert.That(deployment.Find("RangePreview1"), Is.Not.Null);
                Assert.That(deployment.Find("LegalHints"), Is.Not.Null);
                BattlePrototypeInstaller installerComponent =
                    battle.GetComponent<BattlePrototypeInstaller>();
                var installer = new SerializedObject(installerComponent);
                LevelDefinitionAsset levelAsset = installer.FindProperty("levelDefinition")
                    .objectReferenceValue as LevelDefinitionAsset;
                Assert.That(levelAsset, Is.Not.Null,
                    "Authored scene must reference the level that generated its deployment hints.");
                BattleMapDefinition map = CompileAsset(levelAsset);
                int legalCount = 0;
                for (int z = 0; z < map.Height; z++)
                    for (int x = 0; x < map.Width; x++)
                        if (map.IsPathfinderLegal(new GridCoord(x, z))) legalCount++;
                Assert.That(deployment.Find("LegalHints").childCount, Is.EqualTo(legalCount),
                    "Legal hints must match the level referenced by the authored scene.");
                AssertDeploymentVisualHierarchy(deployment);

                Transform route = battle.transform.Find("RouteTelegraph");
                Assert.That(route, Is.Not.Null);
                AssertRouteTelegraphVisualHierarchy(route);

                Assert.That(Object.FindObjectsOfType<EventSystem>(), Has.Length.EqualTo(1));
                Camera battleCamera = scene.GetRootGameObjects()
                    .SelectMany(root => root.GetComponentsInChildren<Camera>(true))
                    .Single(camera => camera.CompareTag("MainCamera") && camera.isActiveAndEnabled);
                Assert.That(battleCamera.GetComponents<PhysicsRaycaster>(), Has.Length.EqualTo(1));
                Canvas canvas = Object.FindObjectOfType<Canvas>();
                Assert.That(canvas, Is.Not.Null);
                Assert.That(canvas.renderMode, Is.EqualTo(RenderMode.ScreenSpaceOverlay));
                CanvasScaler canvasScaler = canvas.GetComponent<CanvasScaler>();
                Assert.That(canvasScaler.uiScaleMode,
                    Is.EqualTo(CanvasScaler.ScaleMode.ScaleWithScreenSize));
                Assert.That(canvasScaler.referenceResolution, Is.EqualTo(new Vector2(1920f, 1080f)));
                Assert.That(canvasScaler.matchWidthOrHeight, Is.EqualTo(0.5f));

                RectTransform hudRect = canvas.transform.Find("HUD").GetComponent<RectTransform>();
                Assert.That(hudRect.anchorMin, Is.EqualTo(Vector2.zero));
                Assert.That(hudRect.anchorMax, Is.EqualTo(Vector2.one));
                Assert.That(hudRect.offsetMin, Is.EqualTo(Vector2.zero));
                Assert.That(hudRect.offsetMax, Is.EqualTo(Vector2.zero));

                Transform hudRoot = canvas.transform.Find("HUD");
                Assert.That(hudRoot.Find("Card"), Is.Null, "Legacy HUD/Card must not remain.");
                Assert.That(hudRoot.Cast<Transform>().Count(child => child.name == "CommandDock"),
                    Is.EqualTo(1));
                Assert.That(hudRoot.Find("Outcome"), Is.Null, "Legacy HUD/Outcome must not remain.");
                Assert.That(hudRoot.Find("BattleControls/Normal/Label").GetComponent<Text>().text,
                    Is.EqualTo("1倍"));
                Assert.That(hudRoot.Find("CommandDock/Card/Name").GetComponent<Text>().text,
                    Is.EqualTo("寻路者"));
                Assert.That(hudRoot.Find("OperatorDetail").gameObject.activeSelf, Is.False);
                Assert.That(hudRoot.Find("PauseOverlay").gameObject.activeSelf, Is.False);
                (Text detailHitPoints, Image detailHitPointsFill) =
                    AssertOperatorHitPointsContract(hudRoot);
                (Text detailSkillName, Text detailSkillStatus, Image detailSkillProgressFill,
                    Button detailSkillButton) = AssertEmergencyRepairSkillStrip(hudRoot);

                Transform inputSurface = canvas.transform.Find("BattlefieldInputSurface");
                Assert.That(inputSurface, Is.Not.Null);
                Assert.That(inputSurface.GetComponent<BattlefieldInputSurface>(), Is.Not.Null);
                Assert.That(inputSurface.GetSiblingIndex(), Is.EqualTo(0));
                Assert.That(canvas.transform.Find("North"), Is.Not.Null);
                Assert.That(canvas.transform.Find("East"), Is.Not.Null);
                Assert.That(canvas.transform.Find("South"), Is.Not.Null);
                Assert.That(canvas.transform.Find("West"), Is.Not.Null);
                var violations = new List<string>();
                foreach (string name in new[] { "North", "East", "South", "West" })
                    if (canvas.transform.Find(name).GetComponent<RectTransform>().pivot != new Vector2(0.5f, 0.5f))
                        violations.Add(name + " center pivot");
                Assert.That(violations, Is.Empty);

                foreach (string property in new[]
                         { "drifterPrefab", "pathfinderPrefab", "enemyRoot", "agentRoot", "hud",
                           "deploymentInput", "controls", "battleCamera", "routeTelegraph" })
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
                         { "battlefieldInputSurface", "selectionRoot", "battleCamera", "highlight" })
                    Assert.That(input.FindProperty(property).objectReferenceValue, Is.Not.Null, property);
                Assert.That(input.FindProperty("directionButtons").arraySize, Is.EqualTo(4));
                Assert.That(input.FindProperty("rangePreviews").arraySize, Is.EqualTo(2));
                Assert.That(input.FindProperty("legalCellHints").arraySize, Is.EqualTo(legalCount));
                for (int index = 0; index < 4; index++)
                    Assert.That(input.FindProperty("directionButtons").GetArrayElementAtIndex(index)
                        .objectReferenceValue, Is.Not.Null);
                for (int index = 0; index < 2; index++)
                    Assert.That(input.FindProperty("rangePreviews").GetArrayElementAtIndex(index)
                        .objectReferenceValue, Is.Not.Null);
                for (int index = 0; index < legalCount; index++)
                    Assert.That(input.FindProperty("legalCellHints").GetArrayElementAtIndex(index)
                        .objectReferenceValue, Is.Not.Null);

                SerializedObject hud = new SerializedObject(battle.GetComponent<BattleHudPresenter>());
                AssertSerializedReferences(hud,
                    "lifeLabel", "progressLabel", "commandPointsLabel", "deploymentCostLabel",
                    "cardStatusLabel", "cardButton", "retreatButton", "closeDetailButton",
                     "dismissDetailButton", "operatorDetail", "cardSelection", "detailNameLabel",
                     "detailStatusLabel", "detailCostLabel", "detailHitPointsLabel",
                     "detailHitPointsFill", "detailSkillNameLabel", "detailSkillStatusLabel",
                     "detailSkillProgressFill", "detailSkillButton");
                Assert.That(hud.FindProperty("detailHitPointsLabel").objectReferenceValue,
                    Is.SameAs(detailHitPoints));
                Assert.That(hud.FindProperty("detailHitPointsFill").objectReferenceValue,
                    Is.SameAs(detailHitPointsFill));
                Assert.That(hud.FindProperty("detailSkillNameLabel").objectReferenceValue,
                    Is.SameAs(detailSkillName));
                Assert.That(hud.FindProperty("detailSkillStatusLabel").objectReferenceValue,
                    Is.SameAs(detailSkillStatus));
                Assert.That(hud.FindProperty("detailSkillProgressFill").objectReferenceValue,
                    Is.SameAs(detailSkillProgressFill));
                Assert.That(hud.FindProperty("detailSkillButton").objectReferenceValue,
                    Is.SameAs(detailSkillButton));

                Transform waveStatus = hudRoot.Find("WaveStatus");
                Assert.That(waveStatus, Is.Not.Null);
                Text waveTitle = waveStatus.Find("WaveTitle").GetComponent<Text>();
                Text waveDetail = waveStatus.Find("WaveDetail").GetComponent<Text>();
                Image[] waveSegments = Enumerable.Range(1, 3)
                    .Select(index => waveStatus.Find("WaveSegment_" + index).GetComponent<Image>())
                    .ToArray();
                Assert.That(waveTitle.text, Is.EqualTo("\u7b2c 1 / 3 \u6ce2"));
                Assert.That(waveDetail.text, Is.EqualTo("\u51c6\u5907 3.0s"));
                Assert.That(waveSegments.Distinct().Count(), Is.EqualTo(3));
                Assert.That(hud.FindProperty("waveTitleLabel").objectReferenceValue,
                    Is.SameAs(waveTitle));
                Assert.That(hud.FindProperty("waveDetailLabel").objectReferenceValue,
                    Is.SameAs(waveDetail));
                SerializedProperty waveSegmentsProperty = hud.FindProperty("waveSegments");
                Assert.That(waveSegmentsProperty.arraySize, Is.EqualTo(3));
                for (int index = 0; index < 3; index++)
                    Assert.That(waveSegmentsProperty.GetArrayElementAtIndex(index).objectReferenceValue,
                        Is.SameAs(waveSegments[index]));
            }
            finally
            {
                if (originalSetup.Length > 0)
                    EditorSceneManager.RestoreSceneManagerSetup(originalSetup);
                else
                    EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            }
        }

        [Test]
        public void BattlePrototypeScene_UsesApprovedChineseHudAndProjectFont()
        {
            SceneSetup[] originalSetup = EditorSceneManager.GetSceneManagerSetup();
            Scene scene = EditorSceneManager.OpenScene(
                "Assets/Bastion/Scenes/BattlePrototype.unity", OpenSceneMode.Single);
            try
            {
                Canvas canvas = Object.FindObjectOfType<Canvas>();
                Assert.That(canvas, Is.Not.Null);
                Transform hud = canvas.transform.Find("HUD");
                Assert.That(hud, Is.Not.Null);
                Assert.That(hud.Find("Outcome"), Is.Null, "The legacy Outcome label must be removed.");

                RectTransform controls = hud.Find("BattleControls")?.GetComponent<RectTransform>();
                Assert.That(controls, Is.Not.Null);
                AssertTopLeftRect(controls, new Vector2(24f, -24f), new Vector2(140f, 42f));
                Assert.That(hud.Find("BattleControls/Pause")?.GetComponent<Button>(), Is.Not.Null);
                Assert.That(hud.Find("BattleControls/Normal/Label").GetComponent<Text>().text,
                    Is.EqualTo("1倍"));
                Assert.That(hud.Find("BattleControls/Fast/Label").GetComponent<Text>().text,
                    Is.EqualTo("2倍"));

                RectTransform status = hud.Find("StatusBar")?.GetComponent<RectTransform>();
                Assert.That(status, Is.Not.Null);
                Assert.That(status.anchoredPosition, Is.EqualTo(new Vector2(-24f, -24f)));
                Assert.That(status.sizeDelta, Is.EqualTo(new Vector2(396f, 84f)));
                Assert.That(hud.Find("StatusBar/Life/Label").GetComponent<Text>().text,
                    Is.EqualTo("生命"));
                Assert.That(hud.Find("StatusBar/Enemies/Label").GetComponent<Text>().text,
                    Is.EqualTo("敌人"));

                RectTransform dock = hud.Find("CommandDock")?.GetComponent<RectTransform>();
                Assert.That(dock, Is.Not.Null);
                Assert.That(dock.anchoredPosition, Is.EqualTo(new Vector2(-24f, 24f)));
                Assert.That(dock.sizeDelta, Is.EqualTo(new Vector2(264f, 128f)));
                Assert.That(hud.Find("CommandDock/Card/Name").GetComponent<Text>().text,
                    Is.EqualTo("寻路者"));
                Assert.That(hud.Find("CommandDock/Points/Label").GetComponent<Text>().text,
                    Is.EqualTo("部署点"));
                Text commandPoints =
                    hud.Find("CommandDock/Points/Value").GetComponent<Text>();
                Assert.That(commandPoints.preferredHeight,
                    Is.LessThanOrEqualTo(commandPoints.rectTransform.rect.height),
                    "Authored deployment-point value must fit instead of being truncated.");
                RectTransform operatorCard =
                    hud.Find("CommandDock/Card").GetComponent<RectTransform>();
                RectTransform points =
                    hud.Find("CommandDock/Points").GetComponent<RectTransform>();
                Text cardStatus =
                    hud.Find("CommandDock/Card/Status").GetComponent<Text>();
                Text deploymentCost =
                    hud.Find("CommandDock/Card/Cost").GetComponent<Text>();
                AssertOperatorCardFooterLayout(
                    dock, operatorCard, points, cardStatus, deploymentCost);

                AssertInactiveFullStretch(hud.Find("DetailDismissLayer"), "DetailDismissLayer");
                RectTransform detail = hud.Find("OperatorDetail")?.GetComponent<RectTransform>();
                Assert.That(detail, Is.Not.Null);
                Assert.That(detail.anchoredPosition, Is.EqualTo(new Vector2(24f, 24f)));
                Assert.That(detail.sizeDelta, Is.EqualTo(new Vector2(392f, 432f)));
                Assert.That(detail.gameObject.activeSelf, Is.False);
                Assert.That(hud.Find("OperatorDetail/Body/Name").GetComponent<Text>().text,
                    Is.EqualTo("干员：寻路者"));
                (Text detailHitPoints, Image detailHitPointsFill) =
                    AssertOperatorHitPointsContract(hud);
                (Text detailSkillName, Text detailSkillStatus, Image detailSkillProgressFill,
                    Button detailSkillButton) = AssertEmergencyRepairSkillStrip(hud);
                AssertInactiveFullStretch(hud.Find("PauseOverlay"), "PauseOverlay");
                Assert.That(hud.Find("PauseOverlay/PauseMenu")?.GetComponent<RectTransform>().sizeDelta,
                    Is.EqualTo(new Vector2(460f, 300f)));
                Assert.That(hud.Find("PauseOverlay/PauseMenu/Resume")?.GetComponent<Button>(), Is.Not.Null);
                Assert.That(hud.Find("PauseOverlay/PauseMenu/Retry")?.GetComponent<Button>(), Is.Not.Null);
                RectTransform retry = hud.Find("PauseOverlay/RetryConfirmation")?.GetComponent<RectTransform>();
                Assert.That(retry, Is.Not.Null);
                Assert.That(retry.sizeDelta, Is.EqualTo(new Vector2(480f, 260f)));
                Assert.That(retry.gameObject.activeSelf, Is.False);
                AssertInactiveFullStretch(hud.Find("OutcomeShade"), "OutcomeShade");
                RectTransform outcome = hud.Find("OutcomePanel")?.GetComponent<RectTransform>();
                Assert.That(outcome, Is.Not.Null);
                Assert.That(outcome.sizeDelta, Is.EqualTo(new Vector2(480f, 300f)));
                Assert.That(outcome.gameObject.activeSelf, Is.False);
                Text outcomeTitle = hud.Find("OutcomePanel/Title")?.GetComponent<Text>();
                Assert.That(outcomeTitle, Is.Not.Null);
                Assert.That(outcomeTitle.text, Is.EqualTo("任务完成"));
                Assert.That(outcomeTitle.rectTransform.sizeDelta.y, Is.GreaterThanOrEqualTo(42f),
                    "The 30px Chinese outcome title needs a text box tall enough to avoid clipping.");

                string[] glyphs = { "↑", "→", "↓", "←" };
                string[] directions = { "North", "East", "South", "West" };
                for (int index = 0; index < directions.Length; index++)
                    Assert.That(canvas.transform.Find(directions[index] + "/Label").GetComponent<Text>().text,
                        Is.EqualTo(glyphs[index]));

                string fontPath = "Assets/Bastion/UI/Fonts/SourceHanSansCN-Medium.otf";
                foreach (Text text in canvas.GetComponentsInChildren<Text>(true))
                    Assert.That(AssetDatabase.GetAssetPath(text.font), Is.EqualTo(fontPath), text.name);

                GameObject battle = scene.GetRootGameObjects().Single(root => root.name == "[Battle]");
                Assert.That(battle.GetComponents<BattleHudPresenter>(), Has.Length.EqualTo(1));
                Assert.That(battle.GetComponents<BattleControlPresenter>(), Has.Length.EqualTo(1));
                Assert.That(Object.FindObjectsOfType<EventSystem>(), Has.Length.EqualTo(1));
                AssertSerializedReferences(new SerializedObject(battle.GetComponent<BattlePrototypeInstaller>()),
                    "drifterPrefab", "pathfinderPrefab", "enemyRoot", "agentRoot", "hud",
                    "deploymentInput", "controls", "battleCamera", "routeTelegraph");
                var hudPresenter = new SerializedObject(battle.GetComponent<BattleHudPresenter>());
                AssertSerializedReferences(hudPresenter,
                    "lifeLabel", "progressLabel", "commandPointsLabel", "deploymentCostLabel",
                    "cardStatusLabel", "cardButton", "retreatButton", "closeDetailButton",
                     "dismissDetailButton", "operatorDetail", "cardSelection", "detailNameLabel",
                     "detailStatusLabel", "detailCostLabel", "detailHitPointsLabel",
                     "detailHitPointsFill", "detailSkillNameLabel", "detailSkillStatusLabel",
                     "detailSkillProgressFill", "detailSkillButton");
                Assert.That(hudPresenter.FindProperty("detailHitPointsLabel").objectReferenceValue,
                    Is.SameAs(detailHitPoints));
                Assert.That(hudPresenter.FindProperty("detailHitPointsFill").objectReferenceValue,
                    Is.SameAs(detailHitPointsFill));
                Assert.That(hudPresenter.FindProperty("detailSkillNameLabel").objectReferenceValue,
                    Is.SameAs(detailSkillName));
                Assert.That(hudPresenter.FindProperty("detailSkillStatusLabel").objectReferenceValue,
                    Is.SameAs(detailSkillStatus));
                Assert.That(hudPresenter.FindProperty("detailSkillProgressFill").objectReferenceValue,
                    Is.SameAs(detailSkillProgressFill));
                Assert.That(hudPresenter.FindProperty("detailSkillButton").objectReferenceValue,
                    Is.SameAs(detailSkillButton));
                AssertSerializedReferences(new SerializedObject(battle.GetComponent<BattleControlPresenter>()),
                    "pauseButton", "normalButton", "fastButton", "normalSelection", "fastSelection",
                    "pauseOverlay", "pauseMenu", "retryConfirmation", "resumeButton", "openRetryButton",
                    "backButton", "confirmRetryButton", "outcomeShade", "outcomePanel",
                    "outcomeTitleLabel", "outcomeLifeLabel", "outcomeProgressLabel", "againButton");

                Assert.That(hud.Find("DetailDismissLayer").GetSiblingIndex(),
                    Is.LessThan(hud.Find("OperatorDetail").GetSiblingIndex()));
                Assert.That(hud.Find("OperatorDetail").GetSiblingIndex(),
                    Is.LessThan(hud.Find("CommandDock").GetSiblingIndex()));
                Assert.That(hud.Find("CommandDock").GetSiblingIndex(),
                    Is.LessThan(hud.Find("PauseOverlay").GetSiblingIndex()));
                Assert.That(hud.Find("PauseOverlay").GetSiblingIndex(),
                    Is.LessThan(hud.Find("OutcomeShade").GetSiblingIndex()));
                Assert.That(hud.Find("OutcomeShade").GetSiblingIndex(),
                    Is.LessThan(hud.Find("OutcomePanel").GetSiblingIndex()));

                AssertCornerAndModalBounds(canvas.GetComponent<RectTransform>(), controls, status, dock, outcome);
            }
            finally
            {
                if (originalSetup.Length > 0)
                    EditorSceneManager.RestoreSceneManagerSetup(originalSetup);
                else
                    EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            }
        }

        private static void AssertTopLeftRect(RectTransform rect, Vector2 position, Vector2 size)
        {
            Assert.That(rect.anchorMin, Is.EqualTo(new Vector2(0f, 1f)));
            Assert.That(rect.anchorMax, Is.EqualTo(new Vector2(0f, 1f)));
            Assert.That(rect.pivot, Is.EqualTo(new Vector2(0f, 1f)));
            Assert.That(rect.anchoredPosition, Is.EqualTo(position));
            Assert.That(rect.sizeDelta, Is.EqualTo(size));
        }

        private static void AssertDeploymentVisualHierarchy(Transform deployment)
        {
            Transform legalHints = deployment.Find("LegalHints");
            Mesh sharedCornerMesh = null;
            foreach (Transform hint in legalHints)
            {
                MeshFilter filter = hint.GetComponent<MeshFilter>();
                MeshRenderer renderer = hint.GetComponent<MeshRenderer>();
                Assert.That(filter, Is.Not.Null, hint.name + " MeshFilter");
                Assert.That(renderer, Is.Not.Null, hint.name + " MeshRenderer");
                Assert.That(hint.GetComponent<LineRenderer>(), Is.Null,
                    hint.name + " must use restrained corner geometry");
                Assert.That(hint.GetComponent<Collider>(), Is.Null, hint.name + " collider");
                Assert.That(AssetDatabase.GetAssetPath(renderer.sharedMaterial),
                    Is.EqualTo("Assets/Bastion/Art/Materials/Prototype/MAT_DeploymentHint.mat"));
                Assert.That(hint.position.y, Is.InRange(0.205f, 0.24f),
                    hint.name + " must sit above the authored tile surface");
                Assert.That(renderer.sharedMaterial.GetColor("_BaseColor").a,
                    Is.InRange(0.32f, 0.45f), hint.name + " restrained alpha");
                if (sharedCornerMesh == null) sharedCornerMesh = filter.sharedMesh;
                Assert.That(filter.sharedMesh, Is.SameAs(sharedCornerMesh));
                Assert.That(hint.gameObject.activeSelf, Is.False);
            }
            Assert.That(AssetDatabase.GetAssetPath(sharedCornerMesh), Is.EqualTo(
                "Assets/Bastion/Art/Models/Environment/Prototype/MSH_DeploymentCorner.asset"));

            Transform highlight = deployment.Find("Highlight");
            Assert.That(deployment.Find("Selection").position.y, Is.InRange(0.21f, 0.25f));
            Assert.That(highlight.Find("Fill")?.GetComponent<MeshRenderer>(), Is.Not.Null);
            Assert.That(highlight.Find("Outline")?.GetComponent<LineRenderer>(), Is.Not.Null);
            Assert.That(highlight.GetComponentsInChildren<Collider>(true), Is.Empty);
            Assert.That(highlight.gameObject.activeSelf, Is.False);

            foreach (string name in new[] { "RangePreview0", "RangePreview1" })
            {
                Transform preview = deployment.Find(name);
                Assert.That(preview.Find("Fill")?.GetComponent<MeshRenderer>(), Is.Not.Null, name);
                Assert.That(preview.GetComponentsInChildren<Collider>(true), Is.Empty, name);
                Assert.That(preview.gameObject.activeSelf, Is.False, name);
            }
        }

        private static void AssertRouteTelegraphVisualHierarchy(Transform route)
        {
            LineRenderer baseLine = route.Find("RouteBase")?.GetComponent<LineRenderer>();
            LineRenderer pulseLine = route.Find("RoutePulse")?.GetComponent<LineRenderer>();
            Assert.That(baseLine, Is.Not.Null);
            Assert.That(pulseLine, Is.Not.Null);
            Assert.That(baseLine, Is.Not.SameAs(pulseLine));
            Assert.That(baseLine.widthMultiplier, Is.GreaterThan(pulseLine.widthMultiplier));
            AssertRouteLineStaysFlatOnBattlefield(baseLine);
            AssertRouteLineStaysFlatOnBattlefield(pulseLine);
            Assert.That(AssetDatabase.GetAssetPath(baseLine.sharedMaterial), Is.EqualTo(
                "Assets/Bastion/Art/Materials/Prototype/MAT_RouteTelegraphBase.mat"));
            Assert.That(AssetDatabase.GetAssetPath(pulseLine.sharedMaterial), Is.EqualTo(
                "Assets/Bastion/Art/Materials/Prototype/MAT_RouteTelegraph.mat"));
            Assert.That(baseLine.shadowCastingMode,
                Is.EqualTo(UnityEngine.Rendering.ShadowCastingMode.Off));
            Assert.That(pulseLine.shadowCastingMode,
                Is.EqualTo(UnityEngine.Rendering.ShadowCastingMode.Off));
            Assert.That(baseLine.enabled, Is.False);
            Assert.That(pulseLine.enabled, Is.False);
        }

        private static void AssertRouteLineStaysFlatOnBattlefield(LineRenderer line)
        {
            Assert.That(line.alignment, Is.EqualTo(LineAlignment.TransformZ), line.name);
            Assert.That(Vector3.Dot(line.transform.forward, Vector3.up),
                Is.LessThan(-0.999f), line.name);
        }

        private static void AssertOperatorCardFooterLayout(
            RectTransform dock,
            RectTransform card,
            RectTransform points,
            Text status,
            Text cost)
        {
            Assert.That(dock, Is.Not.Null, "CommandDock");
            Assert.That(card, Is.Not.Null, "CommandDock/Card");
            Assert.That(points, Is.Not.Null, "CommandDock/Points");
            Assert.That(status, Is.Not.Null, "CommandDock/Card/Status");
            Assert.That(cost, Is.Not.Null, "CommandDock/Card/Cost");

            Assert.That(dock.sizeDelta, Is.EqualTo(new Vector2(264f, 128f)));
            Assert.That(card.sizeDelta, Is.EqualTo(new Vector2(158f, 128f)));
            AssertTopLeftRect(status.rectTransform, new Vector2(8f, -92f),
                new Vector2(142f, 28f));
            Assert.That(status.alignment, Is.EqualTo(TextAnchor.MiddleCenter));
            Assert.That(status.fontSize, Is.EqualTo(15));
            Assert.That(status.color,
                Is.EqualTo(new Color(0.67f, 0.7f, 0.72f, 1f)));
            AssertTopLeftRect(cost.rectTransform, new Vector2(118f, -58f),
                new Vector2(30f, 30f));
            Assert.That(cost.alignment, Is.EqualTo(TextAnchor.MiddleRight));
            Assert.That(cost.fontSize, Is.EqualTo(20),
                "The deployment cost must use the approved readable font size.");
            Assert.That(cost.color,
                Is.EqualTo(new Color(1f, 0.55f, 0.2f, 1f)));

            string originalCost = cost.text;
            try
            {
                cost.text = "12";
                Canvas.ForceUpdateCanvases();
                Assert.That(cost.preferredWidth,
                    Is.LessThanOrEqualTo(cost.rectTransform.rect.width),
                    "The current deployment cost must fit horizontally.");
                Assert.That(cost.preferredHeight,
                    Is.LessThanOrEqualTo(cost.rectTransform.rect.height),
                    "The current deployment cost must fit vertically.");
            }
            finally
            {
                cost.text = originalCost;
            }

            string originalStatus = status.text;
            try
            {
                status.text = "再部署中 12.0s";
                Canvas.ForceUpdateCanvases();
                Assert.That(status.preferredWidth,
                    Is.LessThanOrEqualTo(status.rectTransform.rect.width),
                    "The longest current card status must fit on one line.");
                Assert.That(status.preferredHeight,
                    Is.LessThanOrEqualTo(status.rectTransform.rect.height),
                    "The longest current card status must fit vertically.");

                Rect cardBounds = GetWorldRect(card);
                Rect statusBounds = GetWorldRect(status.rectTransform);
                Assert.That(statusBounds.xMin, Is.GreaterThanOrEqualTo(cardBounds.xMin));
                Assert.That(statusBounds.xMax, Is.LessThanOrEqualTo(cardBounds.xMax));
                Assert.That(statusBounds.yMin, Is.GreaterThanOrEqualTo(cardBounds.yMin));
                Assert.That(statusBounds.yMax, Is.LessThanOrEqualTo(cardBounds.yMax));
                Assert.That(statusBounds.Overlaps(GetWorldRect(points)), Is.False,
                    "Card status must not enter the deployment-point cell.");
                Assert.That(statusBounds.Overlaps(GetWorldRect(cost.rectTransform)), Is.False,
                    "Card status must not cover the deployment cost.");
            }
            finally
            {
                status.text = originalStatus;
            }
        }

        private static void AssertInactiveFullStretch(Transform transform, string name)
        {
            Assert.That(transform, Is.Not.Null, name);
            RectTransform rect = transform.GetComponent<RectTransform>();
            Assert.That(rect.anchorMin, Is.EqualTo(Vector2.zero), name);
            Assert.That(rect.anchorMax, Is.EqualTo(Vector2.one), name);
            Assert.That(rect.offsetMin, Is.EqualTo(Vector2.zero), name);
            Assert.That(rect.offsetMax, Is.EqualTo(Vector2.zero), name);
            Assert.That(transform.gameObject.activeSelf, Is.False, name);
        }

        private static (Text hitPoints, Image fill) AssertOperatorHitPointsContract(
            Transform hudRoot)
        {
            RectTransform detail = hudRoot.Find("OperatorDetail")?.GetComponent<RectTransform>();
            Assert.That(detail, Is.Not.Null, "OperatorDetail");
            Assert.That(detail.sizeDelta, Is.EqualTo(new Vector2(392f, 432f)), "OperatorDetail size");

            Text title = detail.Find("Header/Title")?.GetComponent<Text>();
            Text portrait = detail.Find("Body/Portrait")?.GetComponent<Text>();
            Text name = detail.Find("Body/Name")?.GetComponent<Text>();
            AssertReadableChineseTextHeight(title, "OperatorDetail/Header/Title");
            AssertReadableChineseTextHeight(portrait, "OperatorDetail/Body/Portrait");
            AssertReadableChineseTextHeight(name, "OperatorDetail/Body/Name");

            Transform body = detail.Find("Body");
            Assert.That(body, Is.Not.Null, "OperatorDetail/Body");
            Assert.That(body.Cast<Transform>().Count(child => child.name == "HitPoints"),
                Is.EqualTo(1), "OperatorDetail must contain one HitPoints label.");
            Assert.That(body.Cast<Transform>().Count(child => child.name == "HealthBar"),
                Is.EqualTo(1), "OperatorDetail must contain one HealthBar.");

            Text hitPoints = body.Find("HitPoints")?.GetComponent<Text>();
            Assert.That(hitPoints, Is.Not.Null, "OperatorDetail/Body/HitPoints Text");
            Assert.That(hitPoints.text, Is.EqualTo("生命  360 / 360"));
            Assert.That(hitPoints.fontSize, Is.EqualTo(17));
            AssertTopLeftRect(hitPoints.rectTransform, new Vector2(112f, -132f),
                new Vector2(260f, 30f));

            Transform healthBar = body.Find("HealthBar");
            Assert.That(healthBar, Is.Not.Null, "OperatorDetail/Body/HealthBar");
            Assert.That(healthBar.GetComponent<CanvasRenderer>(), Is.Not.Null);
            Image background = healthBar.GetComponent<Image>();
            Assert.That(background, Is.Not.Null);
            Assert.That(background.color, Is.EqualTo(new Color(0.12f, 0.14f, 0.16f, 1f)));
            AssertTopLeftRect(healthBar.GetComponent<RectTransform>(), new Vector2(112f, -166f),
                new Vector2(232f, 12f));
            Assert.That(healthBar.Cast<Transform>().Count(child => child.name == "Fill"),
                Is.EqualTo(1), "HealthBar must contain one Fill.");

            Image fill = healthBar.Find("Fill")?.GetComponent<Image>();
            Assert.That(fill, Is.Not.Null, "OperatorDetail/Body/HealthBar/Fill Image");
            Assert.That(fill.GetComponent<CanvasRenderer>(), Is.Not.Null);
            Assert.That(fill.rectTransform.anchorMin, Is.EqualTo(Vector2.zero));
            Assert.That(fill.rectTransform.anchorMax, Is.EqualTo(Vector2.one));
            Assert.That(fill.rectTransform.offsetMin, Is.EqualTo(Vector2.zero));
            Assert.That(fill.rectTransform.offsetMax, Is.EqualTo(Vector2.zero));
            Assert.That(fill.color, Is.EqualTo(new Color(0.32f, 0.84f, 0.88f, 1f)));
            Assert.That(fill.type, Is.EqualTo(Image.Type.Filled));
            Assert.That(fill.fillMethod, Is.EqualTo(Image.FillMethod.Horizontal));
            Assert.That(fill.fillOrigin, Is.EqualTo((int)Image.OriginHorizontal.Left));
            Assert.That(fill.fillAmount, Is.EqualTo(1f));

            Transform actions = detail.Find("Actions");
            Assert.That(actions, Is.Not.Null, "OperatorDetail/Actions");
            RectTransform retreat = actions.Find("Retreat")?.GetComponent<RectTransform>();
            Assert.That(retreat, Is.Not.Null, "OperatorDetail/Actions/Retreat");
            AssertTopLeftRect(retreat, new Vector2(208f, 0f),
                new Vector2(160f, 38f));
            return (hitPoints, fill);
        }

        private static (Text name, Text status, Image fill, Button activate)
            AssertEmergencyRepairSkillStrip(Transform hudRoot)
        {
            Transform body = hudRoot.Find("OperatorDetail/Body");
            Transform strip = body?.Find("SkillStrip");
            Assert.That(strip, Is.Not.Null, "OperatorDetail/Body/SkillStrip");
            Image stripBackground = strip.GetComponent<Image>();
            Assert.That(stripBackground, Is.Not.Null);
            Assert.That(stripBackground.color, Is.EqualTo(new Color(0.12f, 0.14f, 0.16f, 1f)));
            AssertTopLeftRect(strip.GetComponent<RectTransform>(), new Vector2(0f, -198f),
                new Vector2(352f, 86f));

            Text icon = strip.Find("Icon")?.GetComponent<Text>();
            Assert.That(icon, Is.Not.Null);
            Assert.That(icon.text, Is.EqualTo("+"));
            AssertTopLeftRect(icon.rectTransform, new Vector2(12f, -12f), new Vector2(44f, 44f));

            Text name = strip.Find("Name")?.GetComponent<Text>();
            Assert.That(name, Is.Not.Null);
            Assert.That(name.text, Is.EqualTo("应急修复"));
            AssertTopLeftRect(name.rectTransform, new Vector2(68f, -10f), new Vector2(164f, 24f));

            Text status = strip.Find("Status")?.GetComponent<Text>();
            Assert.That(status, Is.Not.Null);
            Assert.That(status.text, Is.EqualTo("部署后充能"));
            AssertTopLeftRect(status.rectTransform, new Vector2(68f, -36f), new Vector2(164f, 22f));

            Transform progress = strip.Find("Progress");
            Assert.That(progress, Is.Not.Null);
            AssertTopLeftRect(progress.GetComponent<RectTransform>(), new Vector2(68f, -64f),
                new Vector2(164f, 8f));
            Image fill = progress.Find("Fill")?.GetComponent<Image>();
            Assert.That(fill, Is.Not.Null);
            Assert.That(fill.color, Is.EqualTo(new Color(0.32f, 0.84f, 0.88f, 1f)));
            Assert.That(fill.type, Is.EqualTo(Image.Type.Filled));
            Assert.That(fill.fillMethod, Is.EqualTo(Image.FillMethod.Horizontal));
            Assert.That(fill.fillOrigin, Is.EqualTo((int)Image.OriginHorizontal.Left));

            Button activate = strip.Find("Activate")?.GetComponent<Button>();
            Assert.That(activate, Is.Not.Null);
            Assert.That(activate.GetComponent<Image>().color, Is.EqualTo(new Color(1f, 0.55f, 0.2f, 1f)));
            Assert.That(activate.transform.Find("Label")?.GetComponent<Text>().text, Is.EqualTo("启动"));
            AssertTopLeftRect(activate.GetComponent<RectTransform>(), new Vector2(244f, -22f),
                new Vector2(96f, 42f));

            Assert.That(-198f - 86f, Is.LessThanOrEqualTo(-178f),
                "SkillStrip must stay below the HealthBar.");
            Assert.That(-198f - 86f, Is.GreaterThan(-298f),
                "SkillStrip must stay above the Body bottom and detail Actions area.");
            return (name, status, fill, activate);
        }

        private static void AssertReadableChineseTextHeight(Text text, string path)
        {
            Assert.That(text, Is.Not.Null, path);
            Assert.That(text.rectTransform.sizeDelta.y,
                Is.GreaterThanOrEqualTo(text.preferredHeight),
                path + " needs enough height for the project Chinese font.");
        }

        private static void AssertSerializedReferences(SerializedObject serializedObject, params string[] properties)
        {
            foreach (string propertyName in properties)
            {
                SerializedProperty property = serializedObject.FindProperty(propertyName);
                Assert.That(property, Is.Not.Null, propertyName);
                Assert.That(property.objectReferenceValue, Is.Not.Null, propertyName);
            }
        }

        private static Rect GetWorldRect(RectTransform rect)
        {
            var corners = new Vector3[4];
            rect.GetWorldCorners(corners);
            return Rect.MinMaxRect(corners[0].x, corners[0].y, corners[2].x, corners[2].y);
        }

        private static void AssertCornerAndModalBounds(
            RectTransform canvas,
            RectTransform controls,
            RectTransform status,
            RectTransform dock,
            RectTransform outcome)
        {
            Vector2 originalSize = canvas.sizeDelta;
            foreach (Vector2 size in new[] { new Vector2(1920f, 1080f), new Vector2(1280f, 720f) })
            {
                canvas.sizeDelta = size;
                Rect controlsBounds = GetCanvasLocalRect(controls, canvas);
                Rect statusBounds = GetCanvasLocalRect(status, canvas);
                Rect dockBounds = GetCanvasLocalRect(dock, canvas);
                Rect outcomeBounds = GetCanvasLocalRect(outcome, canvas);
                foreach (Rect bounds in new[] { controlsBounds, statusBounds, dockBounds, outcomeBounds })
                    Assert.That(bounds.xMin, Is.GreaterThanOrEqualTo(-size.x * 0.5f - 0.01f));
                foreach (Rect bounds in new[] { controlsBounds, statusBounds, dockBounds, outcomeBounds })
                    Assert.That(bounds.xMax, Is.LessThanOrEqualTo(size.x * 0.5f + 0.01f));
                foreach (Rect bounds in new[] { controlsBounds, statusBounds, dockBounds, outcomeBounds })
                    Assert.That(bounds.yMin, Is.GreaterThanOrEqualTo(-size.y * 0.5f - 0.01f));
                foreach (Rect bounds in new[] { controlsBounds, statusBounds, dockBounds, outcomeBounds })
                    Assert.That(bounds.yMax, Is.LessThanOrEqualTo(size.y * 0.5f + 0.01f));
                Assert.That(controlsBounds.Overlaps(statusBounds), Is.False);
                Assert.That(controlsBounds.Overlaps(dockBounds), Is.False);
                Assert.That(statusBounds.Overlaps(dockBounds), Is.False);
            }
            canvas.sizeDelta = originalSize;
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

        [Test]
        public void RestoreScene_PreservesBackupBytesExactly()
        {
            string folder = CreateTransactionTestFolder();
            string destinationPath = $"{folder}/Destination.unity";
            string backupPath = $"{folder}/Backup.unity";

            try
            {
                CreateSceneAsset(backupPath, "Original");
                File.AppendAllText(backupPath, "\n# byte-preservation-marker\n");
                AssetDatabase.ImportAsset(backupPath, ImportAssetOptions.ForceUpdate);
                string expected = ReadFile(backupPath);
                CreateSceneAsset(destinationPath, "Modified");

                InvokeBuilderMethod("RestoreScene", backupPath, destinationPath);

                Assert.That(ReadFile(destinationPath), Is.EqualTo(expected),
                    "Rollback must restore the exact scene bytes rather than reserialize the backup.");
            }
            finally
            {
                EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                AssetDatabase.DeleteAsset(folder);
                DeleteEmptyTransactionTestFolders();
            }
        }

        [Test]
        public void RebuildLevel_RejectsEmptyWaveAssetBeforeAnySceneOrSettingsChange()
        {
            EnsureFolder("Assets/Bastion/Tests/Fixtures/Levels/TempRoundTrip");
            LevelDefinitionAsset asset = LevelDefinitionAssetFactory.CreateNew(
                "empty-waves-draft", "空波次草稿", 8, 6,
                "Assets/Bastion/Tests/Fixtures/Levels/TempRoundTrip");
            var so = new SerializedObject(asset);
            so.FindProperty("waves").arraySize = 0;
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(asset);
            AssetDatabase.SaveAssets();
            string assetPath = AssetDatabase.GetAssetPath(asset);
            EditorBuildSettingsScene[] originalSettings = EditorBuildSettings.scenes;
            string sceneBefore = ReadFile(BattlePrototypeScenePath);
            string bootstrapBefore = ReadFile(BootstrapScenePath);
            try
            {
                object result = InvokeBuilderMethod("RebuildLevel", asset);
                bool success = (bool)result.GetType().GetProperty("Success").GetValue(result);

                Assert.That(success, Is.False);
                Assert.That(ReadFile(BattlePrototypeScenePath), Is.EqualTo(sceneBefore));
                Assert.That(ReadFile(BootstrapScenePath), Is.EqualTo(bootstrapBefore));
                AssertBuildSettingsEqual(EditorBuildSettings.scenes, originalSettings);
            }
            finally
            {
                AssetDatabase.DeleteAsset(assetPath);
                AssetDatabase.Refresh();
            }
        }

        [Test]
        public void RebuildLevel_RejectsInvalidAssetBeforeAnySceneOrSettingsChange()
        {
            EnsureFolder("Assets/Bastion/Tests/Fixtures/Levels/TempRoundTrip");
            LevelDefinitionAsset invalid = LevelDefinitionAssetFactory.CreateNew(
                "invalid-draft", "无效草稿", 8, 6,
                "Assets/Bastion/Tests/Fixtures/Levels/TempRoundTrip");
            string invalidPath = AssetDatabase.GetAssetPath(invalid);
            EditorBuildSettingsScene[] originalSettings = EditorBuildSettings.scenes;
            string sceneBefore = ReadFile(BattlePrototypeScenePath);
            string bootstrapBefore = ReadFile(BootstrapScenePath);
            try
            {
                object result = InvokeBuilderMethod("RebuildLevel", invalid);
                bool success = (bool)result.GetType().GetProperty("Success").GetValue(result);

                Assert.That(success, Is.False);
                Assert.That(ReadFile(BattlePrototypeScenePath), Is.EqualTo(sceneBefore));
                Assert.That(ReadFile(BootstrapScenePath), Is.EqualTo(bootstrapBefore));
                AssertBuildSettingsEqual(EditorBuildSettings.scenes, originalSettings);
            }
            finally
            {
                AssetDatabase.DeleteAsset(invalidPath);
                AssetDatabase.Refresh();
            }
        }

        [Test]
        public void RebuildLevel_ForcedPostStartFailure_RollsBackSceneBootstrapAndBuildSettings()
        {
            LevelDefinitionAsset asset = LoadCanonicalAsset();
            EditorBuildSettingsScene[] originalSettings = EditorBuildSettings.scenes;
            string bootstrapBefore = ReadFile(BootstrapScenePath);
            SceneSetup[] originalSetup = EditorSceneManager.GetSceneManagerSetup();
            string previousReference = ReadSceneLevelReferenceLine();
            FieldInfo hook = BattlePrototypeBuilderForTests.GetField(
                "ForcedFailureAfterTransactionStart",
                BindingFlags.Static | BindingFlags.NonPublic);
            hook.SetValue(null, new InvalidOperationException("Forced post-start failure."));
            try
            {
                object result = InvokeBuilderMethod("RebuildLevel", asset);
                bool success = (bool)result.GetType().GetProperty("Success").GetValue(result);

                Assert.That(success, Is.False);
                Assert.That(ReadFile(BootstrapScenePath), Is.EqualTo(bootstrapBefore));
                AssertBuildSettingsEqual(EditorBuildSettings.scenes, originalSettings);

                Assert.That(ReadSceneLevelReferenceLine(), Is.EqualTo(previousReference),
                    "Rollback must restore the previous scene level reference.");
            }
            finally
            {
                hook.SetValue(null, null);
                EditorSceneManager.RestoreSceneManagerSetup(originalSetup);
            }
        }

        private static string ReadSceneLevelReferenceLine()
        {
            string text = File.ReadAllText(BattlePrototypeScenePath);
            int index = text.IndexOf("levelDefinition:", StringComparison.Ordinal);
            if (index < 0)
                return string.Empty;
            int end = text.IndexOf('\n', index);
            return end < 0
                ? text.Substring(index).Trim()
                : text.Substring(index, end - index).Trim();
        }

        [TestCase("Assets/Bastion/Tests/Fixtures/Levels/Level_Phase2K_Small.asset", 4, 4)]
        [TestCase("Assets/Bastion/Levels/Level_BattlePrototype.asset", 8, 6)]
        [TestCase("Assets/Bastion/Tests/Fixtures/Levels/Level_Phase2K_Large.asset", 16, 12)]
        public void PopulateBattlePrototype_BuildsVariableSizeMapAndFramesCamera(
            string assetPath, int width, int height)
        {
            SceneSetup[] originalSetup = EditorSceneManager.GetSceneManagerSetup();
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
                Camera camera = cameraObject.AddComponent<Camera>();
                camera.fieldOfView = 38f;
                cameraObject.transform.SetPositionAndRotation(
                    new Vector3(0f, 9.5f, -11f), Quaternion.Euler(35f, 0f, 0f));
                camera.aspect = 16f / 9f;

                GameObject drifterPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(
                    "Assets/Bastion/Art/Prefabs/Prototype/PFB_Enemy_Drifter.prefab");
                GameObject pathfinderPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(
                    "Assets/Bastion/Art/Prefabs/Prototype/PFB_Agent_Pathfinder.prefab");
                LevelDefinitionAsset asset =
                    AssetDatabase.LoadAssetAtPath<LevelDefinitionAsset>(assetPath);
                Assert.That(asset, Is.Not.Null);
                BattleMapDefinition map = CompileAsset(asset);

                Quaternion rotationBefore = cameraObject.transform.rotation;
                InvokeBuilderMethod(
                    "PopulateBattlePrototype", temporaryScene, drifterPrefab, pathfinderPrefab, map, asset);

                int tileCount = environment.transform.Cast<Transform>()
                    .Count(child => child.name.StartsWith("Tile_", StringComparison.Ordinal));
                Assert.That(tileCount, Is.EqualTo(width * height), assetPath);

                GameObject battle = temporaryScene.GetRootGameObjects()
                    .Single(root => root.name == "[Battle]");
                BattlePrototypeInstaller installer = battle.GetComponent<BattlePrototypeInstaller>();
                Assert.That(installer, Is.Not.Null);
                var installerObject = new SerializedObject(installer);
                Assert.That(installerObject.FindProperty("levelDefinition").objectReferenceValue,
                    Is.SameAs(asset), "Installer must reference the selected asset.");

                GameObject deployment = temporaryScene.GetRootGameObjects()
                    .Single(root => root.name == "[Deployment]");
                int legalCount = 0;
                for (int z = 0; z < map.Height; z++)
                    for (int x = 0; x < map.Width; x++)
                        if (map.IsPathfinderLegal(new GridCoord(x, z))) legalCount++;
                Assert.That(deployment.transform.Find("LegalHints").childCount,
                    Is.EqualTo(legalCount), "Legal hints must match the compiled map.");
                Assert.That(deployment.transform.Find("Selection"), Is.Not.Null);

                RouteTelegraphView telegraph = battle.GetComponentInChildren<RouteTelegraphView>();
                Assert.That(telegraph, Is.Not.Null);
                Assert.That(temporaryScene.GetRootGameObjects()
                    .SelectMany(root => root.GetComponentsInChildren<BattlefieldInputSurface>(true))
                    .ToArray(),
                    Has.Length.EqualTo(1));

                Assert.That(Quaternion.Angle(cameraObject.transform.rotation, rotationBefore),
                    Is.LessThan(0.01f), "Camera rotation must be preserved.");
                Assert.That(camera.fieldOfView, Is.EqualTo(38f));

                camera.aspect = 16f / 9f;
                const float minX = 0.225f, maxX = 0.775f, minY = 0.155f, maxY = 0.89f;
                float pad = BattleGridGeometry.CellSize * 0.5f;
                float halfW = map.Width * BattleGridGeometry.CellSize * 0.5f + pad;
                float halfH = map.Height * BattleGridGeometry.CellSize * 0.5f + pad;
                Vector3[] corners =
                {
                    new Vector3(-halfW, 0f, -halfH),
                    new Vector3(halfW, 0f, -halfH),
                    new Vector3(halfW, 0f, halfH),
                    new Vector3(-halfW, 0f, halfH)
                };
                foreach (Vector3 corner in corners)
                {
                    Vector3 local = Quaternion.Inverse(cameraObject.transform.rotation) *
                        (corner - cameraObject.transform.position);
                    float halfHeightTan = Mathf.Tan(camera.fieldOfView * 0.5f * Mathf.Deg2Rad);
                    float halfWidthTan = halfHeightTan * camera.aspect;
                    float viewportX = (local.x / local.z) / (2f * halfWidthTan) + 0.5f;
                    float viewportY = (local.y / local.z) / (2f * halfHeightTan) + 0.5f;
                    Assert.That(local.z, Is.GreaterThan(0f), assetPath + " corner z");
                    Assert.That(viewportX, Is.InRange(minX, maxX), assetPath + " corner x");
                    Assert.That(viewportY, Is.InRange(minY, maxY), assetPath + " corner y");
                }

                foreach (GridCoord cell in new[] { new GridCoord(0, 0), new GridCoord(width - 1, height - 1) })
                {
                    Vector3 center = WorldCenter(map, cell);
                    Vector3 origin = cameraObject.transform.position;
                    Vector3 direction = (center - origin).normalized;
                    var plane = new Plane(Vector3.up, Vector3.zero);
                    Assert.That(plane.Raycast(new Ray(origin, direction), out float distance), Is.True,
                        assetPath + " edge cell in front of camera");
                    Vector3 hit = origin + direction * distance;
                    Assert.That(hit.x, Is.EqualTo(center.x).Within(0.001f), assetPath + " edge x");
                    Assert.That(hit.z, Is.EqualTo(center.z).Within(0.001f), assetPath + " edge z");
                }
            }
            finally
            {
                if (temporaryScene.IsValid() && temporaryScene.isLoaded)
                    EditorSceneManager.ClosePreviewScene(temporaryScene);
                EditorSceneManager.RestoreSceneManagerSetup(originalSetup);
            }
        }

        private static Vector3 WorldCenter(BattleMapDefinition map, GridCoord cell)
        {
            Bastion.Core.Math.Float2 center = map.Grid.GetWorldCenter(cell);
            return new Vector3(center.X, 0f, center.Y);
        }

        private static LevelDefinitionAsset LoadCanonicalAsset()
        {
            LevelDefinitionAsset asset = AssetDatabase.LoadAssetAtPath<LevelDefinitionAsset>(
                "Assets/Bastion/Levels/Level_BattlePrototype.asset");
            Assert.That(asset, Is.Not.Null);
            return asset;
        }

        private static BattleMapDefinition CompileAsset(LevelDefinitionAsset asset)
        {
            LevelDefinitionData data = asset.ToData();
            LevelValidationResult validation = LevelDefinitionValidator.Validate(
                data, Array.Empty<string>());
            Assert.That(validation.HasErrors, Is.False,
                () => string.Join("; ", validation.Errors));
            return LevelDefinitionCompiler.Compile(data, validation);
        }

        private static string ReadFile(string path)
        {
            return File.ReadAllText(path);
        }

        private const string BattlePrototypeScenePath = "Assets/Bastion/Scenes/BattlePrototype.unity";
        private const string BootstrapScenePath = "Assets/Bastion/Scenes/Bootstrap.unity";

        private static Type BattlePrototypeBuilderForTests => Type.GetType(
            "Bastion.Editor.Battle.BattlePrototypeBuilder, Bastion.Editor");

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

        private static LineRenderer CreateRepairLine(string name, Transform parent)
        {
            GameObject lineObject = new GameObject(name);
            lineObject.transform.SetParent(parent, false);
            return lineObject.AddComponent<LineRenderer>();
        }

        private static void SetPrivateField<T>(object target, string name, T value)
        {
            FieldInfo field = target.GetType().GetField(
                name, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.That(field, Is.Not.Null, $"Expected private field {name}.");
            field.SetValue(target, value);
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
