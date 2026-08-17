using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Bastion.Core.Grid;
using Bastion.Core.Math;
using Bastion.Editor.Levels;
using Bastion.Gameplay.Battle;
using Bastion.Gameplay.Levels;
using Bastion.Runtime.Bootstrap;
using Bastion.Runtime.Battle;
using Bastion.Runtime.Enemies;
using Bastion.Runtime.Levels;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Bastion.Editor.Battle
{
    internal static class BattlePrototypeBuilder
    {
        private const string ArtReviewPath = "Assets/Bastion/Scenes/ArtReview.unity";
        private const string BattlePrototypePath = "Assets/Bastion/Scenes/BattlePrototype.unity";
        private const string BootstrapPath = "Assets/Bastion/Scenes/Bootstrap.unity";
        private const string DrifterPrefabPath =
            "Assets/Bastion/Art/Prefabs/Prototype/PFB_Enemy_Drifter.prefab";
        private const string RusherPrefabPath =
            "Assets/Bastion/Art/Prefabs/Prototype/PFB_Enemy_Rusher.prefab";
        private const string RusherTrailMaterialPath =
            "Assets/Bastion/Art/Materials/Prototype/MAT_RusherTrail.mat";
        private const string RusherImpactMaterialPath =
            "Assets/Bastion/Art/Materials/Prototype/MAT_RusherImpact.mat";
        private const string PathfinderPrefabPath =
            "Assets/Bastion/Art/Prefabs/Prototype/PFB_Agent_Pathfinder.prefab";
        private const string RepairEffectMaterialPath =
            "Assets/Bastion/Art/Materials/Prototype/MAT_RepairCyan.mat";
        private const string HudFontPath =
            "Assets/Bastion/UI/Fonts/SourceHanSansCN-Medium.otf";
        private const string GroundTilePath =
            "Assets/Bastion/Art/Models/Environment/Prototype/ENV_Tile_Ground.fbx";
        private const string RoadTilePath =
            "Assets/Bastion/Art/Models/Environment/Prototype/ENV_Tile_Road.fbx";
        private const string HighGroundTilePath =
            "Assets/Bastion/Art/Models/Environment/Prototype/ENV_Tile_HighGround.fbx";
        private const string GroundMaterialPath =
            "Assets/Bastion/Art/Materials/Prototype/MAT_Ground.mat";
        private const string RoadMaterialPath =
            "Assets/Bastion/Art/Materials/Prototype/MAT_Road.mat";
        private const string HighGroundMaterialPath =
            "Assets/Bastion/Art/Materials/Prototype/MAT_HighGround.mat";
        private const string DeploymentHintMaterialPath =
            "Assets/Bastion/Art/Materials/Prototype/MAT_DeploymentHint.mat";
        private const string DeploymentSelectionMaterialPath =
            "Assets/Bastion/Art/Materials/Prototype/MAT_DeploymentSelection.mat";
        private const string DeploymentRangeMaterialPath =
            "Assets/Bastion/Art/Materials/Prototype/MAT_DeploymentRange.mat";
        private const string DeploymentCornerMeshPath =
            "Assets/Bastion/Art/Models/Environment/Prototype/MSH_DeploymentCorner.asset";
        private const string RouteTelegraphMaterialPath =
            "Assets/Bastion/Art/Materials/Prototype/MAT_RouteTelegraph.mat";
        private const string RouteTelegraphBaseMaterialPath =
            "Assets/Bastion/Art/Materials/Prototype/MAT_RouteTelegraphBase.mat";
        private const string BlockedMaterialPath =
            "Assets/Bastion/Art/Materials/Prototype/MAT_Blocked.mat";

        private static readonly Quaternion RightFacingUprightMarkerRotation =
            Quaternion.Euler(0f, 90f, 0f) * Quaternion.Euler(-90f, 0f, 0f);

        private static readonly HashSet<string> ManagedRootNames = new HashSet<string>
        {
            "[Agents]",
            "[Enemies]",
            "[Battle]",
            "[Deployment]",
            "[UI]"
        };

        internal static Exception ForcedFailureAfterTransactionStart;

        [MenuItem("Bastion/Battle/Rebuild Movement Prototype")]
        private static void Rebuild()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                return;

            LevelDefinitionAsset asset = RequireAsset<LevelDefinitionAsset>(
                LevelDefinitionAssetFactory.CanonicalDefaultPath);
            BattleBuildResult result = RebuildLevel(asset);
            if (!result.Success)
                throw new InvalidOperationException(result.Message);

            Debug.Log("Battle movement prototype rebuilt successfully.");
        }

        internal static BattleBuildResult RebuildLevel(LevelDefinitionAsset asset)
        {
            try
            {
                (GameObject drifterPrefab, GameObject rusherPrefab, GameObject pathfinderPrefab) =
                    ValidateInputs();
                return RebuildLevel(asset, drifterPrefab, rusherPrefab, pathfinderPrefab);
            }
            catch (Exception exception)
            {
                return BattleBuildResult.Failed(exception.Message);
            }
        }

        internal static BattleBuildResult RebuildLevel(
            LevelDefinitionAsset asset,
            GameObject drifterPrefab,
            GameObject rusherPrefab,
            GameObject pathfinderPrefab)
        {
            if (asset == null)
                return BattleBuildResult.Failed("Selected level asset is null.");

            LevelDefinitionData data = asset.ToData();
            LevelValidationResult validation = LevelDefinitionValidator.Validate(
                data, CollectOtherLevelIds(asset));
            if (validation.HasErrors)
            {
                return BattleBuildResult.Failed(
                    "Level has validation errors: " +
                    string.Join("; ", validation.Errors.Select(error => error.Code + ": " + error.Message)),
                    validation.Warnings.Select(warning => warning.Code + ": " + warning.Message).ToArray());
            }

            BattleMapDefinition map = LevelDefinitionCompiler.Compile(data, validation);
            EditorBuildSettingsScene[] originalBuildSettings = EditorBuildSettings.scenes;
            bool targetExisted = AssetDatabase.LoadAssetAtPath<SceneAsset>(BattlePrototypePath) != null;
            string suffix = Guid.NewGuid().ToString("N");
            string workingPath = CreateTemporaryScenePath("build", suffix);
            string targetBackupPath = CreateTemporaryScenePath("backup", suffix);
            string bootstrapBackupPath =
                $"Assets/Bastion/Scenes/Bootstrap_backup_{suffix}.unity";
            bool transactionStarted = false;
            bool transactionSucceeded = false;
            bool rollbackSucceeded = false;

            try
            {
                if (targetExisted)
                    CopyAsset(BattlePrototypePath, targetBackupPath);
                CopyAsset(BootstrapPath, bootstrapBackupPath);
                transactionStarted = true;

                if (ForcedFailureAfterTransactionStart != null)
                {
                    Exception forced = ForcedFailureAfterTransactionStart;
                    ForcedFailureAfterTransactionStart = null;
                    throw forced;
                }

                CopyAsset(ArtReviewPath, workingPath);
                BuildBattlePrototype(
                    workingPath,
                    drifterPrefab,
                    rusherPrefab,
                    pathfinderPrefab,
                    map,
                    asset,
                    LoadRusherTrailMaterial(),
                    LoadRusherImpactMaterial());
                ConfigureBootstrap();
                ConfigureBuildSettings();

                Scene battleScene = EditorSceneManager.OpenScene(
                    BattlePrototypePath,
                    OpenSceneMode.Single);
                SaveScene(battleScene, BattlePrototypePath);
                AssetDatabase.SaveAssets();
                AssetDatabase.Refresh();
                transactionSucceeded = true;
                return BattleBuildResult.Ok(
                    BattlePrototypePath,
                    validation.Warnings.Select(warning => warning.Code + ": " + warning.Message).ToArray());
            }
            catch (Exception rebuildException)
            {
                if (transactionStarted)
                {
                    IReadOnlyList<Exception> restoreErrors = RestoreTransaction(
                        targetExisted,
                        BattlePrototypePath,
                        targetBackupPath,
                        BootstrapPath,
                        bootstrapBackupPath,
                        originalBuildSettings);
                    rollbackSucceeded = restoreErrors.Count == 0;
                    if (!rollbackSucceeded)
                    {
                        var errors = new List<Exception> { rebuildException };
                        errors.AddRange(restoreErrors);
                        string recoveryMessage = CreateRecoveryAssetMessage(
                            new[] { targetBackupPath, bootstrapBackupPath },
                            AssetExists);
                        return BattleBuildResult.Failed(
                            $"Rebuild failed and rollback was incomplete. {recoveryMessage}");
                    }
                }
                else
                {
                    rollbackSucceeded = true;
                }

                return BattleBuildResult.Failed(rebuildException.Message);
            }
            finally
            {
                DeleteAssetIfPresent(workingPath);
                if (ShouldCleanupBackups(transactionSucceeded, rollbackSucceeded))
                {
                    DeleteAssetIfPresent(targetBackupPath);
                    DeleteAssetIfPresent(bootstrapBackupPath);
                }

                AssetDatabase.Refresh();
            }
        }

        private static IReadOnlyCollection<string> CollectOtherLevelIds(LevelDefinitionAsset asset)
        {
            var ids = new List<string>();
            foreach (string guid in AssetDatabase.FindAssets("t:LevelDefinitionAsset"))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                LevelDefinitionAsset candidate =
                    AssetDatabase.LoadAssetAtPath<LevelDefinitionAsset>(path);
                if (candidate != null && candidate != asset)
                    ids.Add(candidate.LevelId);
            }

            return ids;
        }

        private static (GameObject drifterPrefab, GameObject rusherPrefab, GameObject pathfinderPrefab)
            ValidateInputs()
        {
            RequireAsset<SceneAsset>(ArtReviewPath);
            RequireAsset<SceneAsset>(BootstrapPath);
            GameObject drifterPrefab = RequireAsset<GameObject>(DrifterPrefabPath);
            GameObject rusherPrefab = RequireAsset<GameObject>(RusherPrefabPath);
            GameObject pathfinderPrefab = RequireAsset<GameObject>(PathfinderPrefabPath);
            ValidatePathfinderPrefab(pathfinderPrefab);
            ValidateRusherPrefab(rusherPrefab);
            RequireAsset<Material>(RusherTrailMaterialPath);
            RequireAsset<Material>(RusherImpactMaterialPath);

            ValidateArtReview();
            ValidateBootstrap();
            ValidateInstallerProperties();
            return (drifterPrefab, rusherPrefab, pathfinderPrefab);
        }

        private static void ValidateRusherPrefab(GameObject prefab)
        {
            if (prefab == null)
                throw new ArgumentNullException(nameof(prefab));

            EnemyView enemyView = prefab.GetComponent<EnemyView>();
            RusherEffectView rusherEffect = prefab.GetComponent<RusherEffectView>();
            Transform visualRoot = FindDirectChild(prefab.transform, "VisualRoot");
            Transform rushEffectRoot = visualRoot != null
                ? FindDirectChild(visualRoot, "RushEffectRoot")
                : null;
            if (enemyView == null || rusherEffect == null || visualRoot == null ||
                rushEffectRoot == null || rusherEffect.TrailRenderer == null ||
                rusherEffect.FlashRenderer == null || rusherEffect.TrailMaterial == null ||
                rusherEffect.ImpactMaterial == null ||
                rusherEffect.TrailRenderer.transform.IsChildOf(rushEffectRoot) == false ||
                rusherEffect.FlashRenderer.transform.IsChildOf(rushEffectRoot) == false)
            {
                throw new InvalidOperationException(
                    "Rusher prefab requires root EnemyView, RusherEffectView, direct VisualRoot, dedicated RushEffectRoot, and serialized trail/flash renderers and materials.");
            }
        }

        private static Material LoadRusherTrailMaterial() =>
            RequireAsset<Material>(RusherTrailMaterialPath);

        private static Material LoadRusherImpactMaterial() =>
            RequireAsset<Material>(RusherImpactMaterialPath);

        private static void ValidatePathfinderPrefab(GameObject prefab)
        {
            if (prefab == null)
                throw new ArgumentNullException(nameof(prefab));

            PathfinderView pathfinderView = prefab.GetComponent<PathfinderView>();
            PathfinderRepairEffectView repairEffect =
                prefab.GetComponent<PathfinderRepairEffectView>();
            Transform visualRoot = FindDirectChild(prefab.transform, "VisualRoot");
            Transform repairEffectRoot =
                FindDirectChild(prefab.transform, "RepairEffectRoot");
            Material repairEffectMaterial =
                AssetDatabase.LoadAssetAtPath<Material>(RepairEffectMaterialPath);
            LineRenderer[] repairRenderers = repairEffectRoot != null
                ? repairEffectRoot.GetComponentsInChildren<LineRenderer>(true)
                : Array.Empty<LineRenderer>();
            if (pathfinderView == null ||
                repairEffect == null ||
                visualRoot == null ||
                repairEffectRoot == null ||
                !repairEffect.IsConfigured ||
                repairEffectMaterial == null ||
                repairRenderers.Length != 8 ||
                repairRenderers.Any(renderer =>
                    renderer.sharedMaterial != repairEffectMaterial))
            {
                throw new InvalidOperationException(
                    "Pathfinder prefab requires a complete persistent repair effect contract.");
            }
        }

        private static Transform FindDirectChild(Transform parent, string name)
        {
            foreach (Transform child in parent)
            {
                if (child.name == name)
                    return child;
            }

            return null;
        }

        private static void ValidateArtReview()
        {
            Scene scene = SceneManager.GetSceneByPath(ArtReviewPath);
            bool openedForValidation = !scene.IsValid() || !scene.isLoaded;
            if (openedForValidation)
                scene = EditorSceneManager.OpenScene(ArtReviewPath, OpenSceneMode.Additive);
            try
            {
                string[] expectedRoots =
                {
                    "[Environment]",
                    "[Agents]",
                    "[Enemies]",
                    "[Lighting]",
                    "[Camera]"
                };
                string[] actualRoots = scene.GetRootGameObjects().Select(root => root.name).ToArray();
                if (actualRoots.Length != expectedRoots.Length ||
                    expectedRoots.Any(name => actualRoots.Count(candidate => candidate == name) != 1))
                {
                    throw new InvalidOperationException(
                        "ArtReview requires exactly [Environment], [Agents], [Enemies], [Lighting], and [Camera] roots.");
                }

                RequireSceneObject(scene, "[Environment]/Entry");
                RequireSceneObject(scene, "[Environment]/Goal");
            }
            finally
            {
                if (openedForValidation)
                    EditorSceneManager.CloseScene(scene, true);
            }
        }

        private static void ValidateBootstrap()
        {
            Scene scene = SceneManager.GetSceneByPath(BootstrapPath);
            bool openedForValidation = !scene.IsValid() || !scene.isLoaded;
            if (openedForValidation)
                scene = EditorSceneManager.OpenScene(BootstrapPath, OpenSceneMode.Additive);
            try
            {
                GameObject[] roots = scene.GetRootGameObjects();
                if (roots.Length != 1 || roots[0].name != "[AppRoot]")
                    throw new InvalidOperationException("Bootstrap requires exactly one [AppRoot] root.");

                GameBootstrap[] bootstraps = roots[0].GetComponents<GameBootstrap>();
                if (bootstraps.Length != 1)
                    throw new InvalidOperationException("Bootstrap [AppRoot] requires exactly one GameBootstrap.");

                var serializedObject = new SerializedObject(bootstraps[0]);
                RequireProperty(serializedObject, "startupSceneName");
            }
            finally
            {
                if (openedForValidation)
                    EditorSceneManager.CloseScene(scene, true);
            }
        }

        private static void ValidateInstallerProperties()
        {
            Scene scene = EditorSceneManager.NewPreviewScene();
            try
            {
                var host = new GameObject("InstallerValidation");
                SceneManager.MoveGameObjectToScene(host, scene);
                var serializedObject = new SerializedObject(
                    host.AddComponent<BattlePrototypeInstaller>());
                foreach (string propertyName in new[]
                         {
                             "drifterPrefab",
                             "rusherPrefab",
                             "rusherTrailMaterial",
                             "rusherImpactMaterial",
                             "pathfinderPrefab",
                             "enemyRoot",
                             "agentRoot",
                             "hud",
                             "deploymentInput",
                             "controls",
                             "battleCamera",
                             "routeTelegraph",
                             "levelDefinition",
                             "worldY"
                         })
                {
                    RequireProperty(serializedObject, propertyName);
                }
            }
            finally
            {
                EditorSceneManager.ClosePreviewScene(scene);
            }
        }

        private static void BuildBattlePrototype(
            string workingPath,
            GameObject drifterPrefab,
            GameObject rusherPrefab,
            GameObject pathfinderPrefab,
            BattleMapDefinition map,
            LevelDefinitionAsset asset,
            Material rusherTrailMaterial,
            Material rusherImpactMaterial)
        {
            Scene scene = EditorSceneManager.OpenScene(workingPath, OpenSceneMode.Single);
            PopulateBattlePrototype(
                scene,
                drifterPrefab,
                rusherPrefab,
                pathfinderPrefab,
                map,
                asset,
                rusherTrailMaterial,
                rusherImpactMaterial);
            EditorSceneManager.MarkSceneDirty(scene);
            SaveScene(scene, BattlePrototypePath);
        }

        private static void PopulateBattlePrototype(
            Scene scene,
            GameObject drifterPrefab,
            GameObject pathfinderPrefab,
            BattleMapDefinition map,
            LevelDefinitionAsset asset)
        {
            PopulateBattlePrototype(
                scene, drifterPrefab, null, pathfinderPrefab, map, asset, null, null);
        }

        private static void PopulateBattlePrototype(
            Scene scene,
            GameObject drifterPrefab,
            GameObject rusherPrefab,
            GameObject pathfinderPrefab,
            BattleMapDefinition map,
            LevelDefinitionAsset asset,
            Material rusherTrailMaterial,
            Material rusherImpactMaterial)
        {
            RemoveManagedRoots(scene);
            RebuildEnvironmentTiles(scene, map);

            var agentRoot = new GameObject("[Agents]");
            SceneManager.MoveGameObjectToScene(agentRoot, scene);
            var enemyRoot = new GameObject("[Enemies]");
            SceneManager.MoveGameObjectToScene(enemyRoot, scene);
            var deploymentRoot = new GameObject("[Deployment]");
            SceneManager.MoveGameObjectToScene(deploymentRoot, scene);
            DeploymentObjects deployment = CreateDeploymentHierarchy(deploymentRoot.transform, scene, map);
            GameObject highlight = deployment.Highlight;
            GameObject[] rangePreviews = deployment.RangePreviews;
            GameObject[] legalHints = deployment.LegalHints;
            Transform selectionRoot = deployment.SelectionRoot;
            Camera[] battleCameras = scene.GetRootGameObjects()
                .SelectMany(root => root.GetComponentsInChildren<Camera>(true))
                .Where(camera => camera.CompareTag("MainCamera") && camera.isActiveAndEnabled)
                .ToArray();
            if (battleCameras.Length != 1)
                throw new InvalidOperationException("ArtReview requires exactly one MainCamera.");
            Camera battleCamera = battleCameras[0];
            if (battleCamera.GetComponent<PhysicsRaycaster>() == null)
                battleCamera.gameObject.AddComponent<PhysicsRaycaster>();

            float originalAspect = battleCamera.aspect;
            battleCamera.aspect = BattleCameraFraming.FramingAspect;
            try
            {
                BattleCameraFraming.FramingResult framing = BattleCameraFraming.Fit(
                    battleCamera, map.Grid, 0f);
                if (!framing.Success)
                    throw new InvalidOperationException(framing.Diagnostic);
                battleCamera.transform.position = framing.CameraPosition;
            }
            finally
            {
                battleCamera.aspect = originalAspect;
            }

            var uiRoot = new GameObject("[UI]", typeof(RectTransform));
            SceneManager.MoveGameObjectToScene(uiRoot, scene);
            Canvas canvas = uiRoot.AddComponent<Canvas>();
            CanvasScaler canvasScaler = uiRoot.AddComponent<CanvasScaler>();
            uiRoot.AddComponent<GraphicRaycaster>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvasScaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            canvasScaler.referenceResolution = new Vector2(1920f, 1080f);
            canvasScaler.matchWidthOrHeight = 0.5f;

            RectTransform hudRoot = CreateUiObject("HUD", uiRoot.transform).GetComponent<RectTransform>();
            hudRoot.anchorMin = Vector2.zero;
            hudRoot.anchorMax = Vector2.one;
            hudRoot.offsetMin = Vector2.zero;
            hudRoot.offsetMax = Vector2.zero;

            RectTransform controlsRect = CreateUiObject("BattleControls", hudRoot)
                .GetComponent<RectTransform>();
            controlsRect.anchorMin = new Vector2(0f, 1f);
            controlsRect.anchorMax = new Vector2(0f, 1f);
            controlsRect.pivot = new Vector2(0f, 1f);
            controlsRect.anchoredPosition = new Vector2(24f, -24f);
            controlsRect.sizeDelta = new Vector2(140f, 42f);
            Button pause = CreateButton("Pause", controlsRect, new Vector2(44f, 42f),
                Vector2.zero, "Ⅱ");
            Button normal = CreateButton("Normal", controlsRect, new Vector2(48f, 42f),
                new Vector2(44f, 0f), "1倍");
            Button fast = CreateButton("Fast", controlsRect, new Vector2(48f, 42f),
                new Vector2(92f, 0f), "2倍");
            GameObject normalSelection = CreateBottomSelection(normal.transform);
            GameObject fastSelection = CreateBottomSelection(fast.transform);

            RectTransform statusBar = CreateUiObject("StatusBar", hudRoot).GetComponent<RectTransform>();
            statusBar.anchorMin = Vector2.one;
            statusBar.anchorMax = Vector2.one;
            statusBar.pivot = Vector2.one;
            statusBar.anchoredPosition = new Vector2(-24f, -24f);
            statusBar.sizeDelta = new Vector2(396f, 84f);
            Text life = CreateStatusCell("Life", statusBar, 0f, 136f, "生命", "3",
                new Color(0.32f, 0.84f, 0.88f, 1f));
            Text progress = CreateStatusCell("Enemies", statusBar, 138f, 258f, "敌人", "0 / 7",
                new Color(1f, 0.55f, 0.2f, 1f));

            GameObject waveStatusObject = new GameObject(
                "WaveStatus", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            waveStatusObject.transform.SetParent(hudRoot, false);
            RectTransform waveStatus = waveStatusObject.GetComponent<RectTransform>();
            waveStatus.anchorMin = new Vector2(0.5f, 1f);
            waveStatus.anchorMax = new Vector2(0.5f, 1f);
            waveStatus.pivot = new Vector2(0.5f, 1f);
            waveStatus.anchoredPosition = new Vector2(0f, -24f);
            waveStatus.sizeDelta = new Vector2(440f, 80f);
            waveStatusObject.GetComponent<Image>().color = new Color(0.067f, 0.078f, 0.09f, 0.94f);

            Text waveTitle = CreateText(
                "WaveTitle", waveStatus, "\u7b2c 1 / 3 \u6ce2", new Vector2(18f, -10f));
            waveTitle.fontSize = 20;
            waveTitle.rectTransform.sizeDelta = new Vector2(180f, 32f);

            Text waveDetail = CreateText(
                "WaveDetail", waveStatus, "\u51c6\u5907 3.0s", new Vector2(242f, -10f));
            waveDetail.fontSize = 17;
            waveDetail.alignment = TextAnchor.UpperRight;
            waveDetail.rectTransform.sizeDelta = new Vector2(180f, 28f);

            Image[] waveSegments = new Image[3];
            for (int index = 0; index < waveSegments.Length; index++)
            {
                GameObject segment = new GameObject("WaveSegment_" + (index + 1),
                    typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
                segment.transform.SetParent(waveStatus, false);
                RectTransform segmentRect = segment.GetComponent<RectTransform>();
                segmentRect.anchorMin = new Vector2(0f, 1f);
                segmentRect.anchorMax = new Vector2(0f, 1f);
                segmentRect.pivot = new Vector2(0f, 1f);
                segmentRect.anchoredPosition = new Vector2(18f + index * 136f, -56f);
                segmentRect.sizeDelta = new Vector2(132f, 8f);
                waveSegments[index] = segment.GetComponent<Image>();
                waveSegments[index].color = index == 0
                    ? new Color(1f, 0.55f, 0.2f, 1f)
                    : new Color(0.24f, 0.27f, 0.30f, 1f);
            }

            Button dismiss = CreateButton("DetailDismissLayer", hudRoot, Vector2.zero,
                Vector2.zero, string.Empty);
            RectTransform dismissRect = dismiss.GetComponent<RectTransform>();
            dismissRect.anchorMin = Vector2.zero;
            dismissRect.anchorMax = Vector2.one;
            dismissRect.offsetMin = Vector2.zero;
            dismissRect.offsetMax = Vector2.zero;
            dismiss.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0.001f);

            (GameObject detail, Button closeDetail, Button retreat, Text detailName,
                Text detailStatus, Text detailCost, Text detailHitPoints,
                Image detailHitPointsFill, Text detailSkillName, Text detailSkillStatus,
                Image detailSkillProgressFill, Button detailSkillButton) = CreateOperatorDetail(hudRoot);
            (Text commandPoints, Text deploymentCost, Text cardStatus, Button card,
                GameObject cardSelection) = CreateCommandDock(hudRoot);
            (GameObject pauseOverlay, GameObject pauseMenu, GameObject retryConfirmation,
                Button resume, Button openRetry, Button back, Button confirmRetry) =
                CreatePauseOverlay(hudRoot);
            (GameObject outcomeShade, GameObject outcomePanel, Text outcomeTitle,
                Text outcomeLife, Text outcomeProgress, Button again) = CreateOutcomePanel(hudRoot);

            BattlefieldInputSurface battlefieldInputSurface =
                CreateBattlefieldInputSurface(uiRoot.transform);
            string[] directionNames = { "North", "East", "South", "West" };
            string[] directionGlyphs = { "↑", "→", "↓", "←" };
            Button[] directionButtons = Enumerable.Range(0, 4)
                .Select(index => CreateButton(directionNames[index], uiRoot.transform,
                    new Vector2(52f, 52f), Vector2.zero, directionGlyphs[index]))
                .ToArray();
            foreach (Button button in directionButtons)
                button.GetComponent<RectTransform>().pivot = new Vector2(0.5f, 0.5f);
            foreach (Button button in directionButtons) button.gameObject.SetActive(false);

            var eventSystem = new GameObject("EventSystem");
            SceneManager.MoveGameObjectToScene(eventSystem, scene);
            eventSystem.AddComponent<EventSystem>();
            eventSystem.AddComponent<StandaloneInputModule>();
            eventSystem.transform.SetParent(uiRoot.transform, false);
            var battleRoot = new GameObject("[Battle]");
            SceneManager.MoveGameObjectToScene(battleRoot, scene);
            DeploymentInputController deploymentInput = battleRoot.AddComponent<DeploymentInputController>();
            BattleHudPresenter hud = battleRoot.AddComponent<BattleHudPresenter>();
            BattleControlPresenter controls = battleRoot.AddComponent<BattleControlPresenter>();
            RouteTelegraphView routeTelegraph = CreateRouteTelegraph(battleRoot.transform);
            battleRoot.transform.SetSiblingIndex(1);
            agentRoot.transform.SetSiblingIndex(2);
            enemyRoot.transform.SetSiblingIndex(3);
            BattlePrototypeInstaller installer = battleRoot.AddComponent<BattlePrototypeInstaller>();
            var installerObject = new SerializedObject(installer);
            SetObjectReference(installerObject, "drifterPrefab", drifterPrefab);
            SetObjectReference(installerObject, "rusherPrefab", rusherPrefab);
            SetObjectReference(installerObject, "rusherTrailMaterial", rusherTrailMaterial);
            SetObjectReference(installerObject, "rusherImpactMaterial", rusherImpactMaterial);
            SetObjectReference(installerObject, "pathfinderPrefab", pathfinderPrefab);
            SetObjectReference(installerObject, "enemyRoot", enemyRoot.transform);
            SetObjectReference(installerObject, "agentRoot", agentRoot.transform);
            SetObjectReference(installerObject, "hud", hud);
            SetObjectReference(installerObject, "deploymentInput", deploymentInput);
            SetObjectReference(installerObject, "controls", controls);
            SetObjectReference(installerObject, "battleCamera", battleCamera);
            SetObjectReference(installerObject, "routeTelegraph", routeTelegraph);
            SetObjectReference(installerObject, "levelDefinition", asset);
            SetFloat(installerObject, "worldY", 0.2f);
            installerObject.ApplyModifiedPropertiesWithoutUndo();

            var inputObject = new SerializedObject(deploymentInput);
            SetObjectReference(inputObject, "battlefieldInputSurface", battlefieldInputSurface);
            SetObjectReferenceArray(inputObject, "legalCellHints", legalHints);
            SetObjectReference(inputObject, "selectionRoot", selectionRoot);
            SetObjectReferenceArray(inputObject, "directionButtons", directionButtons);
            SetObjectReference(inputObject, "battleCamera", battleCamera);
            SetObjectReference(inputObject, "highlight", highlight);
            SetObjectReferenceArray(inputObject, "rangePreviews", rangePreviews);
            inputObject.ApplyModifiedPropertiesWithoutUndo();

            var hudObject = new SerializedObject(hud);
            SetObjectReference(hudObject, "lifeLabel", life);
            SetObjectReference(hudObject, "progressLabel", progress);
            SetObjectReference(hudObject, "cardButton", card);
            SetObjectReference(hudObject, "commandPointsLabel", commandPoints);
            SetObjectReference(hudObject, "deploymentCostLabel", deploymentCost);
            SetObjectReference(hudObject, "cardStatusLabel", cardStatus);
            SetObjectReference(hudObject, "retreatButton", retreat);
            SetObjectReference(hudObject, "closeDetailButton", closeDetail);
            SetObjectReference(hudObject, "dismissDetailButton", dismiss);
            SetObjectReference(hudObject, "operatorDetail", detail);
            SetObjectReference(hudObject, "cardSelection", cardSelection);
            SetObjectReference(hudObject, "detailNameLabel", detailName);
            SetObjectReference(hudObject, "detailStatusLabel", detailStatus);
            SetObjectReference(hudObject, "detailCostLabel", detailCost);
            SetObjectReference(hudObject, "detailHitPointsLabel", detailHitPoints);
            SetObjectReference(hudObject, "detailHitPointsFill", detailHitPointsFill);
            SetObjectReference(hudObject, "detailSkillNameLabel", detailSkillName);
            SetObjectReference(hudObject, "detailSkillStatusLabel", detailSkillStatus);
            SetObjectReference(hudObject, "detailSkillProgressFill", detailSkillProgressFill);
            SetObjectReference(hudObject, "detailSkillButton", detailSkillButton);
            SetObjectReference(hudObject, "waveTitleLabel", waveTitle);
            SetObjectReference(hudObject, "waveDetailLabel", waveDetail);
            SetObjectReferenceArray(hudObject, "waveSegments", waveSegments);
            hudObject.ApplyModifiedPropertiesWithoutUndo();

            var controlsObject = new SerializedObject(controls);
            SetObjectReference(controlsObject, "pauseButton", pause);
            SetObjectReference(controlsObject, "normalButton", normal);
            SetObjectReference(controlsObject, "fastButton", fast);
            SetObjectReference(controlsObject, "normalSelection", normalSelection);
            SetObjectReference(controlsObject, "fastSelection", fastSelection);
            SetObjectReference(controlsObject, "pauseOverlay", pauseOverlay);
            SetObjectReference(controlsObject, "pauseMenu", pauseMenu);
            SetObjectReference(controlsObject, "retryConfirmation", retryConfirmation);
            SetObjectReference(controlsObject, "resumeButton", resume);
            SetObjectReference(controlsObject, "openRetryButton", openRetry);
            SetObjectReference(controlsObject, "backButton", back);
            SetObjectReference(controlsObject, "confirmRetryButton", confirmRetry);
            SetObjectReference(controlsObject, "outcomeShade", outcomeShade);
            SetObjectReference(controlsObject, "outcomePanel", outcomePanel);
            SetObjectReference(controlsObject, "outcomeTitleLabel", outcomeTitle);
            SetObjectReference(controlsObject, "outcomeLifeLabel", outcomeLife);
            SetObjectReference(controlsObject, "outcomeProgressLabel", outcomeProgress);
            SetObjectReference(controlsObject, "againButton", again);
            controlsObject.ApplyModifiedPropertiesWithoutUndo();

            dismiss.gameObject.SetActive(false);
            detail.SetActive(false);
            cardSelection.SetActive(false);
            pauseOverlay.SetActive(false);
            retryConfirmation.SetActive(false);
            outcomeShade.SetActive(false);
            outcomePanel.SetActive(false);

            Float2 entryEndpoint = map.Path[0].Position;
            Float2 goalEndpoint = map.Path[map.Path.NodeCount - 1].Position;
            Transform entry = RequireSceneObject(scene, "[Environment]/Entry").transform;
            entry.position = new Vector3(entryEndpoint.X, 0f, entryEndpoint.Y);
            entry.rotation = RightFacingUprightMarkerRotation;
            Transform goal = RequireSceneObject(scene, "[Environment]/Goal").transform;
            goal.position = new Vector3(goalEndpoint.X, 0f, goalEndpoint.Y);
            goal.rotation = RightFacingUprightMarkerRotation;
        }

        private static Transform CreateDeployment(Transform parent)
        {
            var tile = new GameObject("Tile_3_2").transform;
            tile.SetParent(parent, false);
            tile.position = new Vector3(-0.75f, 0.2f, -0.75f);
            CreatePreviewCube("Marker", tile, new Color(1f, 0.55f, 0.1f, 0.9f), 0.45f, true);
            CreatePreviewCube("Highlight", tile, new Color(0.2f, 0.9f, 1f, 0.35f), 1.35f);
            CreatePreviewCube("RangePreview0", tile, new Color(0.1f, 0.75f, 1f, 0.25f), 1.15f);
            CreatePreviewCube("RangePreview1", tile, new Color(0.1f, 0.75f, 1f, 0.25f), 1.15f);
            return tile;
        }

        private static void CreatePreviewCube(
            string name, Transform parent, Color color, float scale, bool active = false)
        {
            GameObject preview = GameObject.CreatePrimitive(PrimitiveType.Cube);
            preview.name = name;
            preview.transform.SetParent(parent, false);
            preview.transform.localScale = new Vector3(scale, 0.04f, scale);
            Material material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            material.name = name + "Material";
            material.SetFloat("_Surface", 1f);
            material.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            material.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            material.SetFloat("_ZWrite", 0f);
            material.SetColor("_BaseColor", color);
            material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            material.SetOverrideTag("RenderType", "Transparent");
            material.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
            preview.GetComponent<Renderer>().sharedMaterial = material;
            preview.SetActive(active);
        }

        private static void RebuildEnvironmentTiles(Scene scene, BattleMapDefinition map)
        {
            Transform environment = RequireSceneObject(scene, "[Environment]").transform;
            var staleTiles = new List<Transform>();
            foreach (Transform child in environment)
                if (child.name.StartsWith("Tile_", StringComparison.Ordinal))
                    staleTiles.Add(child);
            foreach (Transform child in staleTiles)
                UnityEngine.Object.DestroyImmediate(child.gameObject);

            GameObject groundPrefab = RequireAsset<GameObject>(GroundTilePath);
            GameObject roadPrefab = RequireAsset<GameObject>(RoadTilePath);
            GameObject highGroundPrefab = RequireAsset<GameObject>(HighGroundTilePath);
            Material groundMaterial = RequireAsset<Material>(GroundMaterialPath);
            Material roadMaterial = RequireAsset<Material>(RoadMaterialPath);
            Material highGroundMaterial = RequireAsset<Material>(HighGroundMaterialPath);
            Material blockedMaterial = RequireAsset<Material>(BlockedMaterialPath);

            for (int z = 0; z < map.Height; z++)
            {
                for (int x = 0; x < map.Width; x++)
                {
                    var cell = new GridCoord(x, z);
                    LevelTerrain terrain = map.GetTerrain(cell);
                    bool onRoute = map.TryGetBlockingMoveNodeIndex(cell, out _);
                    GameObject prefab = terrain == LevelTerrain.HighGround
                        ? highGroundPrefab
                        : onRoute
                            ? roadPrefab
                            : groundPrefab;
                    Material material = terrain == LevelTerrain.HighGround
                        ? highGroundMaterial
                        : onRoute
                            ? roadMaterial
                            : terrain == LevelTerrain.Blocked
                                ? blockedMaterial
                                : groundMaterial;

                    GameObject tile = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
                    tile.name = "Tile_" + x + "_" + z;
                    tile.transform.SetParent(environment, false);
                    Float2 center = map.Grid.GetWorldCenter(cell);
                    tile.transform.position = new Vector3(center.X, 0f, center.Y);
                    Renderer renderer = tile.GetComponentInChildren<Renderer>(true);
                    if (renderer != null)
                        renderer.sharedMaterial = material;
                }
            }
        }

        private static DeploymentObjects CreateDeploymentHierarchy(
            Transform parent, Scene scene, BattleMapDefinition map)
        {
            var selection = new GameObject("Selection").transform;
            selection.SetParent(parent, false);
            selection.position = new Vector3(0f, 0.225f, 0f);

            Material hintMaterial = RequireAsset<Material>(DeploymentHintMaterialPath);
            Material selectionMaterial = RequireAsset<Material>(DeploymentSelectionMaterialPath);
            Material rangeMaterial = RequireAsset<Material>(DeploymentRangeMaterialPath);
            Mesh cornerMesh = RequireAsset<Mesh>(DeploymentCornerMeshPath);

            GameObject highlight = CreateSelectionHighlight(
                parent, selectionMaterial, hintMaterial);
            var rangePreviews = new[]
            {
                CreateTileFill("RangePreview0", parent, rangeMaterial),
                CreateTileFill("RangePreview1", parent, rangeMaterial)
            };

            var legalParent = new GameObject("LegalHints");
            legalParent.transform.SetParent(parent, false);
            var hints = new List<GameObject>(42);
            for (int z = 0; z < map.Height; z++)
            {
                for (int x = 0; x < map.Width; x++)
                {
                    var cell = new GridCoord(x, z);
                    if (!map.IsPathfinderLegal(cell))
                        continue;

                    var hint = new GameObject("Hint_" + x + "_" + z);
                    hint.transform.SetParent(legalParent.transform, false);
                    Float2 center = map.Grid.GetWorldCenter(cell);
                    hint.transform.position = new Vector3(center.X, 0.215f, center.Y);
                    MeshFilter filter = hint.AddComponent<MeshFilter>();
                    filter.sharedMesh = cornerMesh;
                    MeshRenderer renderer = hint.AddComponent<MeshRenderer>();
                    renderer.sharedMaterial = hintMaterial;
                    renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    renderer.receiveShadows = false;
                    hint.SetActive(false);
                    hints.Add(hint);
                }
            }

            return new DeploymentObjects(selection, highlight, rangePreviews, hints.ToArray());
        }

        private static BattlefieldInputSurface CreateBattlefieldInputSurface(Transform parent)
        {
            var surfaceObject = new GameObject("BattlefieldInputSurface",
                typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            surfaceObject.transform.SetParent(parent, false);
            RectTransform rect = surfaceObject.GetComponent<RectTransform>();
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            surfaceObject.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0.001f);
            var surface = surfaceObject.AddComponent<BattlefieldInputSurface>();
            surfaceObject.transform.SetSiblingIndex(0);
            surfaceObject.SetActive(false);
            return surface;
        }

        private static RouteTelegraphView CreateRouteTelegraph(Transform parent)
        {
            var routeObject = new GameObject("RouteTelegraph");
            routeObject.transform.SetParent(parent, false);
            LineRenderer baseLine = CreateRouteLine("RouteBase", routeObject.transform,
                0.38f, RequireAsset<Material>(RouteTelegraphBaseMaterialPath));
            LineRenderer pulseLine = CreateRouteLine("RoutePulse", routeObject.transform,
                0.11f, RequireAsset<Material>(RouteTelegraphMaterialPath));
            var view = routeObject.AddComponent<RouteTelegraphView>();
            var serializedObject = new SerializedObject(view);
            SetObjectReference(serializedObject, "baseLineRenderer", baseLine);
            SetObjectReference(serializedObject, "pulseLineRenderer", pulseLine);
            SetFloat(serializedObject, "baseYOffset", 0.20f);
            SetFloat(serializedObject, "pulseYOffset", 0.23f);
            SetFloat(serializedObject, "pulseLength", 1.35f);
            serializedObject.ApplyModifiedPropertiesWithoutUndo();
            return view;
        }

        private static GameObject CreateSelectionHighlight(
            Transform parent, Material fillMaterial, Material outlineMaterial)
        {
            var highlight = new GameObject("Highlight");
            highlight.transform.SetParent(parent, false);
            CreateTileFillChild(highlight.transform, fillMaterial);

            var outlineObject = new GameObject("Outline");
            outlineObject.transform.SetParent(highlight.transform, false);
            LineRenderer outline = outlineObject.AddComponent<LineRenderer>();
            ConfigureWorldPreviewLine(outline, outlineMaterial, 0.055f);
            outline.useWorldSpace = false;
            outline.loop = true;
            outline.positionCount = 4;
            float half = BattleGridGeometry.CellSize * 0.42f;
            outline.SetPosition(0, new Vector3(-half, 0.025f, -half));
            outline.SetPosition(1, new Vector3(half, 0.025f, -half));
            outline.SetPosition(2, new Vector3(half, 0.025f, half));
            outline.SetPosition(3, new Vector3(-half, 0.025f, half));
            highlight.SetActive(false);
            return highlight;
        }

        private static GameObject CreateTileFill(
            string name, Transform parent, Material material)
        {
            var root = new GameObject(name);
            root.transform.SetParent(parent, false);
            CreateTileFillChild(root.transform, material);
            root.SetActive(false);
            return root;
        }

        private static void CreateTileFillChild(Transform parent, Material material)
        {
            GameObject fill = GameObject.CreatePrimitive(PrimitiveType.Cube);
            fill.name = "Fill";
            fill.transform.SetParent(parent, false);
            fill.transform.localScale = new Vector3(
                BattleGridGeometry.CellSize * 0.84f, 0.025f, BattleGridGeometry.CellSize * 0.84f);
            Collider collider = fill.GetComponent<Collider>();
            if (collider != null)
                UnityEngine.Object.DestroyImmediate(collider);
            Renderer renderer = fill.GetComponent<Renderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
        }

        private static LineRenderer CreateRouteLine(
            string name, Transform parent, float width, Material material)
        {
            var lineObject = new GameObject(name);
            lineObject.transform.SetParent(parent, false);
            LineRenderer line = lineObject.AddComponent<LineRenderer>();
            ConfigureWorldPreviewLine(line, material, width);
            line.alignment = LineAlignment.TransformZ;
            line.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            line.useWorldSpace = true;
            line.positionCount = 0;
            line.enabled = false;
            return line;
        }

        private static void ConfigureWorldPreviewLine(
            LineRenderer line, Material material, float width)
        {
            line.alignment = LineAlignment.View;
            line.widthMultiplier = width;
            line.numCapVertices = 4;
            line.numCornerVertices = 3;
            line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            line.receiveShadows = false;
            line.sharedMaterial = material;
        }

        private sealed class DeploymentObjects
        {
            public DeploymentObjects(Transform selectionRoot, GameObject highlight,
                GameObject[] rangePreviews, GameObject[] legalHints)
            {
                SelectionRoot = selectionRoot;
                Highlight = highlight;
                RangePreviews = rangePreviews;
                LegalHints = legalHints;
            }

            public Transform SelectionRoot { get; }
            public GameObject Highlight { get; }
            public GameObject[] RangePreviews { get; }
            public GameObject[] LegalHints { get; }
        }

        private static GameObject CreateUiObject(string name, Transform parent)
        {
            var gameObject = new GameObject(name, typeof(RectTransform));
            gameObject.transform.SetParent(parent, false);
            return gameObject;
        }

        private static Text CreateText(string name, Transform parent, string value, Vector2 position)
        {
            GameObject gameObject = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Text));
            gameObject.transform.SetParent(parent, false);
            Text text = gameObject.GetComponent<Text>();
            text.font = RequireAsset<Font>(HudFontPath);
            text.fontSize = 20;
            text.color = Color.white;
            text.text = value;
            text.rectTransform.anchorMin = new Vector2(0f, 1f);
            text.rectTransform.anchorMax = new Vector2(0f, 1f);
            text.rectTransform.pivot = new Vector2(0f, 1f);
            text.rectTransform.anchoredPosition = position;
            text.rectTransform.sizeDelta = new Vector2(260f, 30f);
            return text;
        }

        private static Text CreateStatusCell(
            string name,
            Transform parent,
            float x,
            float width,
            string caption,
            string initialValue,
            Color accentColor)
        {
            GameObject cell = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer),
                typeof(Image));
            cell.transform.SetParent(parent, false);
            RectTransform cellRect = cell.GetComponent<RectTransform>();
            cellRect.anchorMin = new Vector2(0f, 1f);
            cellRect.anchorMax = new Vector2(0f, 1f);
            cellRect.pivot = new Vector2(0f, 1f);
            cellRect.anchoredPosition = new Vector2(x, 0f);
            cellRect.sizeDelta = new Vector2(width, 84f);
            cell.GetComponent<Image>().color = new Color(0.067f, 0.078f, 0.09f, 0.9f);

            GameObject accent = new GameObject("Accent", typeof(RectTransform), typeof(CanvasRenderer),
                typeof(Image));
            accent.transform.SetParent(cellRect, false);
            RectTransform accentRect = accent.GetComponent<RectTransform>();
            accentRect.anchorMin = new Vector2(0f, 0f);
            accentRect.anchorMax = new Vector2(0f, 1f);
            accentRect.pivot = new Vector2(0f, 1f);
            accentRect.offsetMin = Vector2.zero;
            accentRect.offsetMax = new Vector2(3f, 0f);
            accent.GetComponent<Image>().color = accentColor;

            Text label = CreateText("Label", cellRect, caption, new Vector2(12f, -12f));
            label.fontSize = 14;
            label.color = new Color(0.67f, 0.7f, 0.72f, 1f);
            label.rectTransform.sizeDelta = new Vector2(width - 20f, 20f);

            Text value = CreateText("Value", cellRect, initialValue, new Vector2(12f, -34f));
            value.fontSize = 28;
            value.rectTransform.sizeDelta = new Vector2(width - 20f, 42f);
            return value;
        }

        private static (Text commandPoints, Text deploymentCost, Text cardStatus, Button card,
            GameObject cardSelection) CreateCommandDock(Transform parent)
        {
            GameObject dock = new GameObject("CommandDock", typeof(RectTransform),
                typeof(CanvasRenderer), typeof(Image));
            dock.transform.SetParent(parent, false);
            RectTransform dockRect = dock.GetComponent<RectTransform>();
            dockRect.anchorMin = new Vector2(1f, 0f);
            dockRect.anchorMax = new Vector2(1f, 0f);
            dockRect.pivot = new Vector2(1f, 0f);
            dockRect.anchoredPosition = new Vector2(-24f, 24f);
            dockRect.sizeDelta = new Vector2(264f, 128f);
            dock.GetComponent<Image>().color = new Color(0.067f, 0.078f, 0.09f, 0.9f);

            Button card = CreateButton("Card", dockRect, new Vector2(158f, 128f),
                Vector2.zero, string.Empty);
            ConfigureBottomLeftRect(card.GetComponent<RectTransform>(), Vector2.zero,
                new Vector2(158f, 128f));
            card.GetComponent<Image>().color = new Color(0.08f, 0.18f, 0.24f, 0.96f);
            Text cardName = CreateText("Name", card.transform, "寻路者", new Vector2(60f, -30f));
            cardName.fontSize = 20;
            Text cardStatus = CreateText("Status", card.transform, "可部署",
                new Vector2(8f, -92f));
            cardStatus.rectTransform.sizeDelta = new Vector2(142f, 28f);
            cardStatus.alignment = TextAnchor.MiddleCenter;
            cardStatus.fontSize = 15;
            cardStatus.color = new Color(0.67f, 0.7f, 0.72f, 1f);
            Text deploymentCost = CreateText("Cost", card.transform, "8",
                new Vector2(118f, -58f));
            deploymentCost.rectTransform.sizeDelta = new Vector2(30f, 30f);
            deploymentCost.alignment = TextAnchor.MiddleRight;
            deploymentCost.fontSize = 20;
            deploymentCost.color = new Color(1f, 0.55f, 0.2f, 1f);
            GameObject cardSelection = CreateUiObject("Selection", card.transform);
            cardSelection.AddComponent<CanvasRenderer>();
            cardSelection.AddComponent<Image>().color = new Color(1f, 0.55f, 0.2f, 1f);
            RectTransform selectionRect = cardSelection.GetComponent<RectTransform>();
            selectionRect.anchorMin = new Vector2(0f, 0f);
            selectionRect.anchorMax = new Vector2(0f, 1f);
            selectionRect.pivot = new Vector2(0f, 0.5f);
            selectionRect.anchoredPosition = Vector2.zero;
            selectionRect.sizeDelta = new Vector2(3f, 0f);

            GameObject pointsObject = new GameObject("Points", typeof(RectTransform),
                typeof(CanvasRenderer), typeof(Image));
            pointsObject.transform.SetParent(dockRect, false);
            RectTransform points = pointsObject.GetComponent<RectTransform>();
            ConfigureBottomLeftRect(points, new Vector2(158f, 0f), new Vector2(106f, 128f));
            pointsObject.GetComponent<Image>().color = new Color(0.32f, 0.84f, 0.88f, 1f);

            Color darkText = new Color(0.067f, 0.078f, 0.09f, 1f);
            Text pointsLabel = CreateText("Label", points, "部署点", new Vector2(12f, -28f));
            pointsLabel.fontSize = 15;
            pointsLabel.color = darkText;
            Text commandPoints = CreateText("Value", points, "10", new Vector2(12f, -54f));
            commandPoints.rectTransform.sizeDelta = new Vector2(260f, 48f);
            commandPoints.fontSize = 32;
            commandPoints.fontStyle = FontStyle.Bold;
            commandPoints.color = darkText;
            return (commandPoints, deploymentCost, cardStatus, card, cardSelection);
        }

        private static (GameObject detail, Button close, Button retreat, Text name,
            Text status, Text cost, Text hitPoints, Image hitPointsFill, Text skillName,
            Text skillStatus, Image skillProgressFill, Button skillButton)
            CreateOperatorDetail(Transform parent)
        {
            GameObject detail = new GameObject("OperatorDetail", typeof(RectTransform),
                typeof(CanvasRenderer), typeof(Image));
            detail.transform.SetParent(parent, false);
            RectTransform detailRect = detail.GetComponent<RectTransform>();
            ConfigureBottomLeftRect(detailRect, new Vector2(24f, 24f), new Vector2(392f, 432f));
            detail.GetComponent<Image>().color = new Color(0.067f, 0.078f, 0.09f, 0.97f);

            RectTransform header = CreateUiObject("Header", detail.transform).GetComponent<RectTransform>();
            header.anchorMin = new Vector2(0f, 1f);
            header.anchorMax = new Vector2(1f, 1f);
            header.pivot = new Vector2(0.5f, 1f);
            header.anchoredPosition = Vector2.zero;
            header.sizeDelta = new Vector2(0f, 62f);
            Text title = CreateText("Title", header, "寻路者详情", new Vector2(20f, -16f));
            title.fontSize = 22;
            title.rectTransform.sizeDelta = new Vector2(260f, 34f);
            Button close = CreateButton("Close", header, new Vector2(44f, 44f),
                new Vector2(-56f, -8f), "×");
            RectTransform closeRect = close.GetComponent<RectTransform>();
            closeRect.anchorMin = new Vector2(1f, 1f);
            closeRect.anchorMax = new Vector2(1f, 1f);
            closeRect.pivot = new Vector2(0f, 1f);

            RectTransform body = CreateUiObject("Body", detail.transform).GetComponent<RectTransform>();
            body.anchorMin = Vector2.zero;
            body.anchorMax = Vector2.one;
            body.offsetMin = new Vector2(20f, 64f);
            body.offsetMax = new Vector2(-20f, -72f);
            Text portrait = CreateText("Portrait", body, "寻", new Vector2(20f, -26f));
            portrait.fontSize = 64;
            portrait.rectTransform.sizeDelta = new Vector2(260f, 92f);
            portrait.color = new Color(0.32f, 0.84f, 0.88f, 1f);
            Text name = CreateText("Name", body, "干员：寻路者", new Vector2(112f, -32f));
            name.fontSize = 24;
            name.rectTransform.sizeDelta = new Vector2(260f, 36f);
            Text status = CreateText("Status", body, "可部署", new Vector2(112f, -68f));
            status.fontSize = 17;
            status.color = new Color(0.67f, 0.7f, 0.72f, 1f);
            Text cost = CreateText("Cost", body, "下次费用  8", new Vector2(112f, -100f));
            cost.fontSize = 17;
            Text hitPoints = CreateText("HitPoints", body, "生命  360 / 360",
                new Vector2(112f, -132f));
            hitPoints.fontSize = 17;

            GameObject healthBar = new GameObject("HealthBar", typeof(RectTransform),
                typeof(CanvasRenderer), typeof(Image));
            healthBar.transform.SetParent(body, false);
            RectTransform healthBarRect = healthBar.GetComponent<RectTransform>();
            healthBarRect.anchorMin = new Vector2(0f, 1f);
            healthBarRect.anchorMax = new Vector2(0f, 1f);
            healthBarRect.pivot = new Vector2(0f, 1f);
            healthBarRect.anchoredPosition = new Vector2(112f, -166f);
            healthBarRect.sizeDelta = new Vector2(232f, 12f);
            healthBar.GetComponent<Image>().color = new Color(0.12f, 0.14f, 0.16f, 1f);

            GameObject fillObject = new GameObject("Fill", typeof(RectTransform),
                typeof(CanvasRenderer), typeof(Image));
            fillObject.transform.SetParent(healthBarRect, false);
            RectTransform fillRect = fillObject.GetComponent<RectTransform>();
            fillRect.anchorMin = Vector2.zero;
            fillRect.anchorMax = Vector2.one;
            fillRect.offsetMin = Vector2.zero;
            fillRect.offsetMax = Vector2.zero;
            Image hitPointsFill = fillObject.GetComponent<Image>();
            hitPointsFill.color = new Color(0.32f, 0.84f, 0.88f, 1f);
            hitPointsFill.type = Image.Type.Filled;
            hitPointsFill.fillMethod = Image.FillMethod.Horizontal;
            hitPointsFill.fillOrigin = (int)Image.OriginHorizontal.Left;
            hitPointsFill.fillAmount = 1f;

            GameObject skillStrip = new GameObject("SkillStrip", typeof(RectTransform),
                typeof(CanvasRenderer), typeof(Image));
            skillStrip.transform.SetParent(body, false);
            RectTransform skillStripRect = skillStrip.GetComponent<RectTransform>();
            skillStripRect.anchorMin = new Vector2(0f, 1f);
            skillStripRect.anchorMax = new Vector2(0f, 1f);
            skillStripRect.pivot = new Vector2(0f, 1f);
            skillStripRect.anchoredPosition = new Vector2(0f, -198f);
            skillStripRect.sizeDelta = new Vector2(352f, 86f);
            skillStrip.GetComponent<Image>().color = new Color(0.12f, 0.14f, 0.16f, 1f);

            Text skillIcon = CreateText("Icon", skillStrip.transform, "+", new Vector2(12f, -12f));
            skillIcon.fontSize = 28;
            skillIcon.alignment = TextAnchor.MiddleCenter;
            skillIcon.rectTransform.sizeDelta = new Vector2(44f, 44f);
            skillIcon.color = new Color(0.32f, 0.84f, 0.88f, 1f);
            Text skillName = CreateText("Name", skillStrip.transform, "应急修复", new Vector2(68f, -10f));
            skillName.fontSize = 18;
            skillName.rectTransform.sizeDelta = new Vector2(164f, 24f);
            Text skillStatus = CreateText("Status", skillStrip.transform, "部署后充能",
                new Vector2(68f, -36f));
            skillStatus.fontSize = 15;
            skillStatus.color = new Color(0.67f, 0.7f, 0.72f, 1f);
            skillStatus.rectTransform.sizeDelta = new Vector2(164f, 22f);

            GameObject skillProgress = new GameObject("Progress", typeof(RectTransform),
                typeof(CanvasRenderer), typeof(Image));
            skillProgress.transform.SetParent(skillStrip.transform, false);
            RectTransform skillProgressRect = skillProgress.GetComponent<RectTransform>();
            skillProgressRect.anchorMin = new Vector2(0f, 1f);
            skillProgressRect.anchorMax = new Vector2(0f, 1f);
            skillProgressRect.pivot = new Vector2(0f, 1f);
            skillProgressRect.anchoredPosition = new Vector2(68f, -64f);
            skillProgressRect.sizeDelta = new Vector2(164f, 8f);
            skillProgress.GetComponent<Image>().color = new Color(0.067f, 0.078f, 0.09f, 1f);
            GameObject skillFillObject = new GameObject("Fill", typeof(RectTransform),
                typeof(CanvasRenderer), typeof(Image));
            skillFillObject.transform.SetParent(skillProgress.transform, false);
            RectTransform skillFillRect = skillFillObject.GetComponent<RectTransform>();
            skillFillRect.anchorMin = Vector2.zero;
            skillFillRect.anchorMax = Vector2.one;
            skillFillRect.offsetMin = Vector2.zero;
            skillFillRect.offsetMax = Vector2.zero;
            Image skillProgressFill = skillFillObject.GetComponent<Image>();
            skillProgressFill.color = new Color(0.32f, 0.84f, 0.88f, 1f);
            skillProgressFill.type = Image.Type.Filled;
            skillProgressFill.fillMethod = Image.FillMethod.Horizontal;
            skillProgressFill.fillOrigin = (int)Image.OriginHorizontal.Left;
            skillProgressFill.fillAmount = 0f;

            Button skillButton = CreateButton("Activate", skillStrip.transform, new Vector2(96f, 42f),
                new Vector2(244f, -22f), "启动");
            skillButton.GetComponent<Image>().color = new Color(1f, 0.55f, 0.2f, 1f);

            RectTransform actions = CreateUiObject("Actions", detail.transform).GetComponent<RectTransform>();
            actions.anchorMin = new Vector2(0f, 0f);
            actions.anchorMax = new Vector2(1f, 0f);
            actions.pivot = new Vector2(0.5f, 0f);
            actions.anchoredPosition = Vector2.zero;
            actions.sizeDelta = new Vector2(0f, 58f);
            Button retreat = CreateButton("Retreat", actions, new Vector2(160f, 38f),
                new Vector2(208f, 0f), "撤退");
            retreat.GetComponent<Image>().color = new Color(1f, 0.55f, 0.2f, 1f);
            retreat.GetComponent<RectTransform>().pivot = new Vector2(0f, 1f);
            return (detail, close, retreat, name, status, cost, hitPoints, hitPointsFill,
                skillName, skillStatus, skillProgressFill, skillButton);
        }

        private static (GameObject overlay, GameObject pauseMenu, GameObject retryConfirmation,
            Button resume, Button retry, Button back, Button confirm) CreatePauseOverlay(Transform parent)
        {
            GameObject overlay = CreateFullStretchPanel("PauseOverlay", parent,
                new Color(0f, 0f, 0f, 0.68f));
            GameObject pauseMenu = CreateCenteredPanel("PauseMenu", overlay.transform,
                new Vector2(460f, 300f));
            Text pauseTitle = CreateText("Title", pauseMenu.transform, "战斗暂停", new Vector2(34f, -44f));
            pauseTitle.fontSize = 28;
            Button resume = CreateButton("Resume", pauseMenu.transform, new Vector2(180f, 48f),
                new Vector2(34f, -130f), "继续战斗");
            resume.GetComponent<Image>().color = new Color(1f, 0.55f, 0.2f, 1f);
            Button retry = CreateButton("Retry", pauseMenu.transform, new Vector2(180f, 48f),
                new Vector2(246f, -130f), "重新挑战");

            GameObject retryConfirmation = CreateCenteredPanel("RetryConfirmation", overlay.transform,
                new Vector2(480f, 260f));
            Text retryTitle = CreateText("Title", retryConfirmation.transform, "确认重新挑战？",
                new Vector2(34f, -42f));
            retryTitle.fontSize = 26;
            Text retryBody = CreateText("Description", retryConfirmation.transform,
                "本次战斗进度将不会保留", new Vector2(34f, -88f));
            retryBody.fontSize = 17;
            retryBody.color = new Color(0.67f, 0.7f, 0.72f, 1f);
            Button back = CreateButton("Back", retryConfirmation.transform, new Vector2(180f, 46f),
                new Vector2(34f, -174f), "返回");
            Button confirm = CreateButton("Confirm", retryConfirmation.transform,
                new Vector2(200f, 46f), new Vector2(246f, -174f), "确认重新挑战");
            confirm.GetComponent<Image>().color = new Color(0.92f, 0.3f, 0.15f, 1f);
            return (overlay, pauseMenu, retryConfirmation, resume, retry, back, confirm);
        }

        private static (GameObject shade, GameObject panel, Text title, Text life,
            Text progress, Button again) CreateOutcomePanel(Transform parent)
        {
            GameObject shade = CreateFullStretchPanel("OutcomeShade", parent,
                new Color(0f, 0f, 0f, 0.68f));
            GameObject panel = CreateCenteredPanel("OutcomePanel", parent, new Vector2(480f, 300f));
            Text title = CreateText("Title", panel.transform, "任务完成", new Vector2(34f, -44f));
            title.fontSize = 30;
            title.rectTransform.sizeDelta = new Vector2(360f, 42f);
            Text life = CreateText("Life", panel.transform, "生命  3", new Vector2(34f, -104f));
            life.fontSize = 20;
            Text progress = CreateText("Progress", panel.transform, "敌人  0 / 5", new Vector2(34f, -138f));
            progress.fontSize = 20;
            Button again = CreateButton("Again", panel.transform, new Vector2(200f, 48f),
                new Vector2(140f, -218f), "再次挑战");
            again.GetComponent<Image>().color = new Color(1f, 0.55f, 0.2f, 1f);
            return (shade, panel, title, life, progress, again);
        }

        private static GameObject CreateFullStretchPanel(string name, Transform parent, Color color)
        {
            GameObject panel = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            panel.transform.SetParent(parent, false);
            RectTransform rect = panel.GetComponent<RectTransform>();
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            panel.GetComponent<Image>().color = color;
            return panel;
        }

        private static GameObject CreateCenteredPanel(string name, Transform parent, Vector2 size)
        {
            GameObject panel = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            panel.transform.SetParent(parent, false);
            RectTransform rect = panel.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = Vector2.zero;
            rect.sizeDelta = size;
            panel.GetComponent<Image>().color = new Color(0.067f, 0.078f, 0.09f, 0.98f);
            return panel;
        }

        private static void ConfigureBottomLeftRect(
            RectTransform rect, Vector2 position, Vector2 size)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.zero;
            rect.pivot = Vector2.zero;
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
        }

        private static GameObject CreateBottomSelection(Transform parent)
        {
            GameObject selection = new GameObject("Selection", typeof(RectTransform),
                typeof(CanvasRenderer), typeof(Image));
            selection.transform.SetParent(parent, false);
            RectTransform rect = selection.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0f, 0f);
            rect.anchorMax = new Vector2(1f, 0f);
            rect.pivot = new Vector2(0.5f, 0f);
            rect.anchoredPosition = Vector2.zero;
            rect.sizeDelta = new Vector2(0f, 3f);
            selection.GetComponent<Image>().color = new Color(1f, 0.55f, 0.2f, 1f);
            return selection;
        }

        private static Button CreateButton(
            string name,
            Transform parent,
            Vector2 size,
            Vector2 position,
            string label)
        {
            GameObject gameObject = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer),
                typeof(Image), typeof(Button));
            gameObject.transform.SetParent(parent, false);
            RectTransform rect = gameObject.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = new Vector2(0f, 1f);
            rect.pivot = new Vector2(0f, 1f);
            rect.sizeDelta = size;
            rect.anchoredPosition = position;
            gameObject.GetComponent<Image>().color = new Color(0.08f, 0.18f, 0.24f, 0.92f);
            if (!string.IsNullOrEmpty(label))
            {
                Text text = CreateText("Label", rect, label, Vector2.zero);
                text.alignment = TextAnchor.MiddleCenter;
                text.rectTransform.anchorMin = Vector2.zero;
                text.rectTransform.anchorMax = Vector2.one;
                text.rectTransform.pivot = new Vector2(0.5f, 0.5f);
                text.rectTransform.offsetMin = Vector2.zero;
                text.rectTransform.offsetMax = Vector2.zero;
            }
            return gameObject.GetComponent<Button>();
        }

        private static void ConfigureBootstrap()
        {
            Scene scene = EditorSceneManager.OpenScene(BootstrapPath, OpenSceneMode.Single);
            GameObject appRoot = RequireUniqueRoot(scene, "[AppRoot]");
            GameBootstrap[] bootstraps = appRoot.GetComponents<GameBootstrap>();
            if (bootstraps.Length != 1)
                throw new InvalidOperationException("Bootstrap [AppRoot] requires exactly one GameBootstrap.");

            var serializedObject = new SerializedObject(bootstraps[0]);
            RequireProperty(serializedObject, "startupSceneName").stringValue = "BattlePrototype";
            serializedObject.ApplyModifiedPropertiesWithoutUndo();
            EditorSceneManager.MarkSceneDirty(scene);
            SaveScene(scene, BootstrapPath);
        }

        private static void RemoveManagedRoots(Scene scene)
        {
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                if (ManagedRootNames.Contains(root.name))
                    UnityEngine.Object.DestroyImmediate(root);
            }
        }

        private static T RequireAsset<T>(string path) where T : UnityEngine.Object
        {
            T asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset == null)
                throw new InvalidOperationException($"Missing required asset: {path}");

            return asset;
        }

        private static GameObject RequireUniqueRoot(Scene scene, string name)
        {
            GameObject[] matches = scene.GetRootGameObjects()
                .Where(root => root.name == name)
                .ToArray();
            if (matches.Length != 1)
                throw new InvalidOperationException($"Scene {scene.name} requires exactly one root {name}.");

            return matches[0];
        }

        private static GameObject RequireSceneObject(Scene scene, string path)
        {
            string[] segments = path.Split('/');
            Transform current = RequireUniqueRoot(scene, segments[0]).transform;
            for (int index = 1; index < segments.Length; index++)
            {
                current = current.Find(segments[index]);
                if (current == null)
                    throw new InvalidOperationException($"Scene {scene.name} requires object {path}.");
            }

            return current.gameObject;
        }

        private static void SetObjectReference(
            SerializedObject serializedObject,
            string propertyName,
            UnityEngine.Object value)
        {
            RequireProperty(serializedObject, propertyName).objectReferenceValue = value;
        }

        private static void SetFloat(
            SerializedObject serializedObject,
            string propertyName,
            float value)
        {
            RequireProperty(serializedObject, propertyName).floatValue = value;
        }

        private static void SetObjectReferenceArray<T>(
            SerializedObject serializedObject,
            string propertyName,
            T[] values) where T : UnityEngine.Object
        {
            SerializedProperty property = RequireProperty(serializedObject, propertyName);
            property.arraySize = values.Length;
            for (int index = 0; index < values.Length; index++)
                property.GetArrayElementAtIndex(index).objectReferenceValue = values[index];
        }

        private static SerializedProperty RequireProperty(
            SerializedObject serializedObject,
            string propertyName)
        {
            SerializedProperty property = serializedObject.FindProperty(propertyName);
            if (property == null)
                throw new InvalidOperationException($"Missing serialized property: {propertyName}");

            return property;
        }

        private static void CopyAsset(string source, string destination)
        {
            if (!AssetDatabase.CopyAsset(source, destination))
                throw new InvalidOperationException($"Failed to copy asset from {source} to {destination}.");
        }

        private static string CreateTemporaryScenePath(string purpose, string suffix)
        {
            return $"Assets/Bastion/Scenes/BattlePrototype_{purpose}_{suffix}.unity";
        }

        private static void SaveScene(Scene scene, string path)
        {
            if (!EditorSceneManager.SaveScene(scene, path))
                throw new InvalidOperationException($"Failed to save scene: {path}");
        }

        private static void ConfigureBuildSettings()
        {
            EditorBuildSettings.scenes = CreateBuildSettings(EditorBuildSettings.scenes);
        }

        private static EditorBuildSettingsScene[] CreateBuildSettings(
            EditorBuildSettingsScene[] currentScenes)
        {
            var scenes = new List<EditorBuildSettingsScene>
            {
                new EditorBuildSettingsScene(BootstrapPath, true)
            };

            foreach (EditorBuildSettingsScene scene in currentScenes)
            {
                if (scene.path != BootstrapPath && scene.path != BattlePrototypePath)
                    scenes.Add(scene);
            }

            scenes.Add(new EditorBuildSettingsScene(BattlePrototypePath, true));
            return scenes.ToArray();
        }

        private static IReadOnlyList<Exception> RestoreTransaction(
            bool targetExisted,
            string targetPath,
            string targetBackupPath,
            string bootstrapPath,
            string bootstrapBackupPath,
            EditorBuildSettingsScene[] originalBuildSettings)
        {
            var errors = new List<Exception>();
            TryRestore(() => EditorBuildSettings.scenes = originalBuildSettings, errors);
            TryRestore(
                () => EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single),
                errors);
            TryRestore(
                () =>
                {
                    if (targetExisted)
                        RestoreScene(targetBackupPath, targetPath);
                    else
                        TryDeleteCreatedTarget(
                            targetPath,
                            AssetDatabase.DeleteAsset,
                            AssetExists,
                            errors);
                },
                errors);
            TryRestore(() => RestoreScene(bootstrapBackupPath, bootstrapPath), errors);
            TryRestore(AssetDatabase.SaveAssets, errors);
            return errors;
        }

        private static bool ShouldCleanupBackups(
            bool transactionSucceeded,
            bool rollbackSucceeded)
        {
            return transactionSucceeded || rollbackSucceeded;
        }

        private static string CreateRecoveryAssetMessage(
            IEnumerable<string> backupPaths,
            Func<string, bool> assetExists)
        {
            string[] existingPaths = backupPaths.Where(assetExists).ToArray();
            return existingPaths.Length == 0
                ? "No recovery backup assets remain."
                : $"Preserved manual recovery assets: {string.Join(", ", existingPaths)}";
        }

        private static void TryDeleteCreatedTarget(
            string path,
            Func<string, bool> deleteAsset,
            Func<string, bool> assetExists,
            ICollection<Exception> errors)
        {
            bool deleted = deleteAsset(path);
            bool stillExists = assetExists(path);
            if (stillExists)
            {
                errors.Add(new InvalidOperationException(
                    $"Failed strict rollback deletion for newly created asset: {path} " +
                    $"(DeleteAsset returned {deleted})."));
            }
        }

        private static bool AssetExists(string path)
        {
            return AssetDatabase.LoadMainAssetAtPath(path) != null;
        }

        private static void TryRestore(Action restore, ICollection<Exception> errors)
        {
            try
            {
                restore();
            }
            catch (Exception exception)
            {
                errors.Add(exception);
            }
        }

        private static void RestoreScene(string backupPath, string destinationPath)
        {
            File.Copy(
                Path.GetFullPath(backupPath),
                Path.GetFullPath(destinationPath),
                true);
            AssetDatabase.ImportAsset(
                destinationPath,
                ImportAssetOptions.ForceSynchronousImport | ImportAssetOptions.ForceUpdate);
        }

        private static void DeleteAssetIfPresent(string path)
        {
            if (!AssetDatabase.DeleteAsset(path) && AssetDatabase.LoadMainAssetAtPath(path) != null)
                Debug.LogError($"Failed to delete temporary asset: {path}");
        }
    }

    internal sealed class BattleBuildResult
    {
        private BattleBuildResult()
        {
        }

        public bool Success { get; private set; }
        public string ScenePath { get; private set; }
        public string Message { get; private set; }
        public string[] Warnings { get; private set; }

        public static BattleBuildResult Ok(string scenePath, string[] warnings)
        {
            return new BattleBuildResult
            {
                Success = true,
                ScenePath = scenePath,
                Message = "Build succeeded.",
                Warnings = warnings ?? Array.Empty<string>()
            };
        }

        public static BattleBuildResult Failed(string message, string[] warnings = null)
        {
            return new BattleBuildResult
            {
                Success = false,
                ScenePath = null,
                Message = message,
                Warnings = warnings ?? Array.Empty<string>()
            };
        }
    }
}
