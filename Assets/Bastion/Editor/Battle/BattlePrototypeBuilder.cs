using System;
using System.Collections.Generic;
using System.Linq;
using Bastion.Runtime.Bootstrap;
using Bastion.Runtime.Battle;
using Bastion.Runtime.Enemies;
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
        private const string PathfinderPrefabPath =
            "Assets/Bastion/Art/Prefabs/Prototype/PFB_Agent_Pathfinder.prefab";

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

        [MenuItem("Bastion/Battle/Rebuild Movement Prototype")]
        private static void Rebuild()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                return;

            (GameObject drifterPrefab, GameObject pathfinderPrefab) = ValidateInputs();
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

                CopyAsset(ArtReviewPath, workingPath);
                BuildBattlePrototype(workingPath, drifterPrefab, pathfinderPrefab);
                ConfigureBootstrap();
                ConfigureBuildSettings();

                Scene battleScene = EditorSceneManager.OpenScene(
                    BattlePrototypePath,
                    OpenSceneMode.Single);
                SaveScene(battleScene, BattlePrototypePath);
                AssetDatabase.SaveAssets();
                AssetDatabase.Refresh();
                transactionSucceeded = true;
                Debug.Log("Battle movement prototype rebuilt successfully.");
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
                        throw new AggregateException(
                            $"Rebuild failed and rollback was incomplete. {recoveryMessage}",
                            errors);
                    }
                }
                else
                {
                    rollbackSucceeded = true;
                }

                throw;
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

        private static (GameObject drifterPrefab, GameObject pathfinderPrefab) ValidateInputs()
        {
            RequireAsset<SceneAsset>(ArtReviewPath);
            RequireAsset<SceneAsset>(BootstrapPath);
            GameObject drifterPrefab = RequireAsset<GameObject>(DrifterPrefabPath);
            GameObject pathfinderPrefab = RequireAsset<GameObject>(PathfinderPrefabPath);

            ValidateArtReview();
            ValidateBootstrap();
            ValidateInstallerProperties();
            return (drifterPrefab, pathfinderPrefab);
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
                             "pathfinderPrefab",
                             "enemyRoot",
                             "agentRoot",
                             "hud",
                             "deploymentInput",
                             "battleCamera",
                             "deploymentTile",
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
            GameObject pathfinderPrefab)
        {
            Scene scene = EditorSceneManager.OpenScene(workingPath, OpenSceneMode.Single);
            PopulateBattlePrototype(scene, drifterPrefab, pathfinderPrefab);
            EditorSceneManager.MarkSceneDirty(scene);
            SaveScene(scene, BattlePrototypePath);
        }

        private static void PopulateBattlePrototype(
            Scene scene,
            GameObject drifterPrefab,
            GameObject pathfinderPrefab)
        {
            RemoveManagedRoots(scene);

            var agentRoot = new GameObject("[Agents]");
            SceneManager.MoveGameObjectToScene(agentRoot, scene);
            var enemyRoot = new GameObject("[Enemies]");
            SceneManager.MoveGameObjectToScene(enemyRoot, scene);
            var deploymentRoot = new GameObject("[Deployment]");
            SceneManager.MoveGameObjectToScene(deploymentRoot, scene);
            Transform deploymentTile = CreateDeployment(deploymentRoot.transform);
            GameObject highlight = deploymentTile.Find("Highlight").gameObject;
            GameObject[] rangePreviews =
            {
                deploymentTile.Find("RangePreview0").gameObject,
                deploymentTile.Find("RangePreview1").gameObject
            };
            Camera[] battleCameras = scene.GetRootGameObjects()
                .SelectMany(root => root.GetComponentsInChildren<Camera>(true))
                .Where(camera => camera.CompareTag("MainCamera") && camera.isActiveAndEnabled)
                .ToArray();
            if (battleCameras.Length != 1)
                throw new InvalidOperationException("ArtReview requires exactly one MainCamera.");
            Camera battleCamera = battleCameras[0];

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

            (Text commandPoints, Text deploymentCost, Text cardStatus, Button card,
                Button retreat) = CreateCommandDock(hudRoot);

            RectTransform statusBar = CreateUiObject("StatusBar", hudRoot).GetComponent<RectTransform>();
            statusBar.anchorMin = Vector2.one;
            statusBar.anchorMax = Vector2.one;
            statusBar.pivot = Vector2.one;
            statusBar.anchoredPosition = new Vector2(-24f, -24f);
            statusBar.sizeDelta = new Vector2(308f, 64f);
            Text life = CreateStatusCell("Life", statusBar, 0f, 112f, "LIFE", "3",
                new Color(0.32f, 0.84f, 0.88f, 1f));
            Text progress = CreateStatusCell("Enemies", statusBar, 114f, 194f, "ENEMIES", "0 / 5",
                new Color(1f, 0.62f, 0.11f, 1f));
            Text outcome = CreateText("Outcome", hudRoot, string.Empty, Vector2.zero);
            outcome.alignment = TextAnchor.MiddleCenter;
            outcome.rectTransform.anchorMin = new Vector2(0.5f, 0.5f);
            outcome.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            outcome.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            outcome.rectTransform.sizeDelta = new Vector2(360f, 80f);

            Button tileButton = CreateButton("DeploymentTileButton", uiRoot.transform,
                new Vector2(80f, 80f), Vector2.zero, string.Empty);
            tileButton.GetComponent<Image>().color = new Color(1f, 1f, 1f, 0.01f);
            string[] directionNames = { "North", "East", "South", "West" };
            Button[] directionButtons = directionNames.Select(name =>
                CreateButton(name, uiRoot.transform, new Vector2(52f, 52f), Vector2.zero,
                    name.Substring(0, 1))).ToArray();
            tileButton.GetComponent<RectTransform>().pivot = new Vector2(0.5f, 0.5f);
            foreach (Button button in directionButtons)
                button.GetComponent<RectTransform>().pivot = new Vector2(0.5f, 0.5f);
            tileButton.gameObject.SetActive(false);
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
            battleRoot.transform.SetSiblingIndex(1);
            agentRoot.transform.SetSiblingIndex(2);
            enemyRoot.transform.SetSiblingIndex(3);
            BattlePrototypeInstaller installer = battleRoot.AddComponent<BattlePrototypeInstaller>();
            var installerObject = new SerializedObject(installer);
            SetObjectReference(installerObject, "drifterPrefab", drifterPrefab);
            SetObjectReference(installerObject, "pathfinderPrefab", pathfinderPrefab);
            SetObjectReference(installerObject, "enemyRoot", enemyRoot.transform);
            SetObjectReference(installerObject, "agentRoot", agentRoot.transform);
            SetObjectReference(installerObject, "hud", hud);
            SetObjectReference(installerObject, "deploymentInput", deploymentInput);
            SetObjectReference(installerObject, "battleCamera", battleCamera);
            SetObjectReference(installerObject, "deploymentTile", deploymentTile);
            SetFloat(installerObject, "worldY", 0.2f);
            installerObject.ApplyModifiedPropertiesWithoutUndo();

            var inputObject = new SerializedObject(deploymentInput);
            SetObjectReference(inputObject, "tileButton", tileButton);
            SetObjectReferenceArray(inputObject, "directionButtons", directionButtons);
            SetObjectReference(inputObject, "battleCamera", battleCamera);
            SetObjectReference(inputObject, "deploymentTile", deploymentTile);
            SetObjectReference(inputObject, "highlight", highlight);
            SetObjectReferenceArray(inputObject, "rangePreviews", rangePreviews);
            inputObject.ApplyModifiedPropertiesWithoutUndo();

            var hudObject = new SerializedObject(hud);
            SetObjectReference(hudObject, "lifeLabel", life);
            SetObjectReference(hudObject, "progressLabel", progress);
            SetObjectReference(hudObject, "outcomeLabel", outcome);
            SetObjectReference(hudObject, "cardButton", card);
            SetObjectReference(hudObject, "commandPointsLabel", commandPoints);
            SetObjectReference(hudObject, "deploymentCostLabel", deploymentCost);
            SetObjectReference(hudObject, "cardStatusLabel", cardStatus);
            SetObjectReference(hudObject, "retreatButton", retreat);
            hudObject.ApplyModifiedPropertiesWithoutUndo();

            Transform entry = RequireSceneObject(scene, "[Environment]/Entry").transform;
            entry.position = new Vector3(-6f, 0f, -0.75f);
            entry.rotation = RightFacingUprightMarkerRotation;
            Transform goal = RequireSceneObject(scene, "[Environment]/Goal").transform;
            goal.position = new Vector3(6f, 0f, 0.75f);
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
            text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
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
            cellRect.sizeDelta = new Vector2(width, 64f);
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

            Text label = CreateText("Label", cellRect, caption, new Vector2(12f, -7f));
            label.fontSize = 11;
            label.color = new Color(0.67f, 0.7f, 0.72f, 1f);
            label.rectTransform.sizeDelta = new Vector2(width - 20f, 16f);

            Text value = CreateText("Value", cellRect, initialValue, new Vector2(12f, -23f));
            value.fontSize = 28;
            value.rectTransform.sizeDelta = new Vector2(width - 20f, 36f);
            return value;
        }

        private static (Text commandPoints, Text deploymentCost, Text cardStatus, Button card,
            Button retreat) CreateCommandDock(Transform parent)
        {
            GameObject dock = new GameObject("CommandDock", typeof(RectTransform),
                typeof(CanvasRenderer), typeof(Image));
            dock.transform.SetParent(parent, false);
            RectTransform dockRect = dock.GetComponent<RectTransform>();
            dockRect.anchorMin = new Vector2(1f, 0f);
            dockRect.anchorMax = new Vector2(1f, 0f);
            dockRect.pivot = new Vector2(1f, 0f);
            dockRect.anchoredPosition = new Vector2(-24f, 24f);
            dockRect.sizeDelta = new Vector2(280f, 116f);
            dock.GetComponent<Image>().color = new Color(0.067f, 0.078f, 0.09f, 0.9f);

            GameObject commandPointsCell = new GameObject("CP", typeof(RectTransform),
                typeof(CanvasRenderer), typeof(Image));
            commandPointsCell.transform.SetParent(dockRect, false);
            RectTransform commandPointsRect = commandPointsCell.GetComponent<RectTransform>();
            commandPointsRect.anchorMin = Vector2.zero;
            commandPointsRect.anchorMax = Vector2.zero;
            commandPointsRect.pivot = Vector2.zero;
            commandPointsRect.anchoredPosition = Vector2.zero;
            commandPointsRect.sizeDelta = new Vector2(80f, 72f);
            commandPointsCell.GetComponent<Image>().color = new Color(0.32f, 0.84f, 0.88f, 1f);

            Color darkText = new Color(0.067f, 0.078f, 0.09f, 1f);
            Text commandPointsCaption = CreateText(
                "Label", commandPointsRect, "CP", new Vector2(8f, -6f));
            commandPointsCaption.fontSize = 11;
            commandPointsCaption.fontStyle = FontStyle.Bold;
            commandPointsCaption.color = darkText;
            commandPointsCaption.rectTransform.sizeDelta = new Vector2(64f, 16f);
            Text commandPoints = CreateText(
                "Value", commandPointsRect, "10", new Vector2(8f, -20f));
            commandPoints.fontSize = 32;
            commandPoints.fontStyle = FontStyle.Bold;
            commandPoints.color = darkText;
            commandPoints.rectTransform.sizeDelta = new Vector2(64f, 44f);

            Button card = CreateButton("Card", dockRect, new Vector2(192f, 72f),
                new Vector2(88f, 0f), "PATHFINDER");
            RectTransform cardRect = card.GetComponent<RectTransform>();
            cardRect.anchorMin = Vector2.zero;
            cardRect.anchorMax = Vector2.zero;
            cardRect.pivot = Vector2.zero;
            card.GetComponent<Image>().color = new Color(0.08f, 0.18f, 0.24f, 0.96f);
            Text cardStatus = cardRect.Find("Label").GetComponent<Text>();
            cardStatus.fontSize = 17;
            cardStatus.fontStyle = FontStyle.Bold;
            cardStatus.resizeTextForBestFit = true;
            cardStatus.resizeTextMinSize = 12;
            cardStatus.resizeTextMaxSize = 17;
            cardStatus.rectTransform.offsetMin = new Vector2(52f, 0f);
            cardStatus.rectTransform.offsetMax = new Vector2(-8f, 0f);

            GameObject cost = new GameObject("Cost", typeof(RectTransform),
                typeof(CanvasRenderer), typeof(Image));
            cost.transform.SetParent(cardRect, false);
            RectTransform costRect = cost.GetComponent<RectTransform>();
            costRect.anchorMin = Vector2.zero;
            costRect.anchorMax = Vector2.zero;
            costRect.pivot = Vector2.zero;
            costRect.anchoredPosition = Vector2.zero;
            costRect.sizeDelta = new Vector2(44f, 72f);
            cost.GetComponent<Image>().color = new Color(1f, 0.62f, 0.11f, 1f);
            Text deploymentCost = CreateText("Value", costRect, "8", Vector2.zero);
            deploymentCost.alignment = TextAnchor.MiddleCenter;
            deploymentCost.fontSize = 28;
            deploymentCost.fontStyle = FontStyle.Bold;
            deploymentCost.color = darkText;
            deploymentCost.rectTransform.anchorMin = Vector2.zero;
            deploymentCost.rectTransform.anchorMax = Vector2.one;
            deploymentCost.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            deploymentCost.rectTransform.offsetMin = Vector2.zero;
            deploymentCost.rectTransform.offsetMax = Vector2.zero;

            Button retreat = CreateButton("Retreat", dockRect, new Vector2(112f, 36f),
                new Vector2(168f, 80f), "RETREAT");
            RectTransform retreatRect = retreat.GetComponent<RectTransform>();
            retreatRect.anchorMin = Vector2.zero;
            retreatRect.anchorMax = Vector2.zero;
            retreatRect.pivot = Vector2.zero;
            retreat.GetComponent<Image>().color = new Color(1f, 0.62f, 0.11f, 1f);
            Text retreatLabel = retreatRect.Find("Label").GetComponent<Text>();
            retreatLabel.fontSize = 13;
            retreatLabel.fontStyle = FontStyle.Bold;
            retreatLabel.color = darkText;

            return (commandPoints, deploymentCost, cardStatus, card, retreat);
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
            Scene backup = EditorSceneManager.OpenScene(backupPath, OpenSceneMode.Single);
            SaveScene(backup, destinationPath);
        }

        private static void DeleteAssetIfPresent(string path)
        {
            if (!AssetDatabase.DeleteAsset(path) && AssetDatabase.LoadMainAssetAtPath(path) != null)
                Debug.LogError($"Failed to delete temporary asset: {path}");
        }
    }
}
