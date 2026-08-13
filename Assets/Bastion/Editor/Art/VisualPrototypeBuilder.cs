using System;
using System.Collections.Generic;
using Bastion.Runtime.Art;
using Bastion.Runtime.Enemies;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace Bastion.Editor.Art
{
    internal static class VisualPrototypeBuilder
    {
        private const string PathfinderPrefabName = "PFB_Agent_Pathfinder";
        private const int RepairRingSegmentCount = 48;
        private static readonly Color RepairEffectColor =
            new Color(0.2f, 1f, 0.72f, 0.86f);
        private static readonly Dictionary<string, Color> Colors = new()
        {
            ["Pathfinder"] = new Color(0.95f, 0.42f, 0.12f),
            ["Reclaimer"] = new Color(0.78f, 0.58f, 0.18f),
            ["Bulwark"] = new Color(0.20f, 0.34f, 0.48f),
            ["Skywatch"] = new Color(0.68f, 0.82f, 0.92f),
            ["Arcweaver"] = new Color(0.08f, 0.72f, 0.88f),
            ["Lifeline"] = new Color(0.12f, 0.72f, 0.52f),
            ["EnemyLight"] = new Color(0.48f, 0.10f, 0.12f),
            ["EnemyHeavy"] = new Color(0.24f, 0.07f, 0.09f),
            ["Ground"] = new Color(0.18f, 0.21f, 0.24f),
            ["Road"] = new Color(0.25f, 0.27f, 0.29f),
            ["HighGround"] = new Color(0.13f, 0.17f, 0.21f),
            ["EmissionCyan"] = new Color(0.02f, 0.65f, 0.88f),
        };

        [MenuItem("Bastion/Art/Rebuild Visual Prototype")]
        private static void Rebuild()
        {
            RunRebuild(EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo, BuildVisualPrototype);
        }

        private static void RunRebuild(Func<bool> confirmSave, Action build)
        {
            if (!confirmSave())
            {
                return;
            }

            build();
        }

        private static void BuildVisualPrototype()
        {
            Shader shader = ValidateInputs();
            ExecuteWithReadableMaterialSlots(
                () =>
                {
                    EnsureFolder(VisualPrototypeCatalog.MaterialRoot);
                    EnsureFolder(VisualPrototypeCatalog.PrefabRoot);
                    Dictionary<string, Material> materials = CreateMaterials(shader);
                    CreatePrefabs(materials);
                    BuildArtReviewScene(materials);
                    AssetDatabase.SaveAssets();
                },
                GetModelPaths(),
                GetModelMaterialImportMode,
                ReimportModelMaterials,
                Debug.LogException);

            AssetDatabase.Refresh();
            Debug.Log("Visual prototype rebuilt successfully.");
        }

        private static void ExecuteWithReadableMaterialSlots(
            Action build,
            IEnumerable<string> modelPaths,
            Func<string, ModelImporterMaterialImportMode> getImportMode,
            Action<string, ModelImporterMaterialImportMode> reimport,
            Action<Exception> reportRestoreError)
        {
            var importModes = new Dictionary<string, ModelImporterMaterialImportMode>();
            foreach (string path in modelPaths)
            {
                importModes[path] = getImportMode(path);
            }

            var changedPaths = new List<string>();
            var restoreErrors = new List<Exception>();
            try
            {
                foreach (KeyValuePair<string, ModelImporterMaterialImportMode> pair in importModes)
                {
                    if (pair.Value != ModelImporterMaterialImportMode.None)
                    {
                        continue;
                    }

                    changedPaths.Add(pair.Key);
                    reimport(pair.Key, ModelImporterMaterialImportMode.ImportStandard);
                }

                build();
            }
            finally
            {
                for (int i = changedPaths.Count - 1; i >= 0; i--)
                {
                    string path = changedPaths[i];
                    try
                    {
                        reimport(path, importModes[path]);
                    }
                    catch (Exception exception)
                    {
                        restoreErrors.Add(exception);
                    }
                }

                foreach (Exception exception in restoreErrors)
                {
                    try
                    {
                        reportRestoreError(exception);
                    }
                    catch (Exception)
                    {
                        // Preserve the original enable/build exception.
                    }
                }
            }

            if (restoreErrors.Count > 0)
            {
                throw new AggregateException("Failed to restore model material import settings.", restoreErrors);
            }
        }

        private static void EnsureFolder(string path)
        {
            string[] segments = path.Split('/');
            string current = segments[0];
            for (int i = 1; i < segments.Length; i++)
            {
                string next = current + "/" + segments[i];
                if (!AssetDatabase.IsValidFolder(next))
                {
                    AssetDatabase.CreateFolder(current, segments[i]);
                }

                current = next;
            }
        }

        private static Shader ValidateInputs()
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null)
            {
                throw new InvalidOperationException("URP/Lit shader is unavailable.");
            }
            if (Shader.Find("Universal Render Pipeline/Particles/Unlit") == null)
            {
                throw new InvalidOperationException(
                    "URP Particles/Unlit shader is unavailable.");
            }

            foreach (string agent in VisualPrototypeCatalog.Agents)
            {
                LoadModel($"{VisualPrototypeCatalog.CharacterRoot}/CHR_{agent}.fbx");
            }

            foreach (string enemy in VisualPrototypeCatalog.Enemies)
            {
                LoadModel($"{VisualPrototypeCatalog.EnemyRoot}/ENM_{enemy}.fbx");
            }

            LoadModel($"{VisualPrototypeCatalog.EnvironmentRoot}/ENV_Tile_Ground.fbx");
            LoadModel($"{VisualPrototypeCatalog.EnvironmentRoot}/ENV_Tile_Road.fbx");
            LoadModel($"{VisualPrototypeCatalog.EnvironmentRoot}/ENV_Tile_HighGround.fbx");
            LoadModel($"{VisualPrototypeCatalog.EnvironmentRoot}/ENV_Entry.fbx");
            LoadModel($"{VisualPrototypeCatalog.EnvironmentRoot}/ENV_Goal.fbx");
            LoadModel($"{VisualPrototypeCatalog.EnvironmentRoot}/ENV_Wall.fbx");
            return shader;
        }

        private static ModelImporterMaterialImportMode GetModelMaterialImportMode(string path)
        {
            var importer = AssetImporter.GetAtPath(path) as ModelImporter;
            if (importer == null)
            {
                throw new InvalidOperationException($"Missing model importer: {path}");
            }

            return importer.materialImportMode;
        }

        private static void ReimportModelMaterials(string path, ModelImporterMaterialImportMode importMode)
        {
            var importer = AssetImporter.GetAtPath(path) as ModelImporter;
            if (importer == null)
            {
                throw new InvalidOperationException($"Missing model importer: {path}");
            }

            importer.materialImportMode = importMode;
            importer.SaveAndReimport();
        }

        private static IEnumerable<string> GetModelPaths()
        {
            foreach (string agent in VisualPrototypeCatalog.Agents)
            {
                yield return $"{VisualPrototypeCatalog.CharacterRoot}/CHR_{agent}.fbx";
            }

            foreach (string enemy in VisualPrototypeCatalog.Enemies)
            {
                yield return $"{VisualPrototypeCatalog.EnemyRoot}/ENM_{enemy}.fbx";
            }

            yield return $"{VisualPrototypeCatalog.EnvironmentRoot}/ENV_Tile_Ground.fbx";
            yield return $"{VisualPrototypeCatalog.EnvironmentRoot}/ENV_Tile_Road.fbx";
            yield return $"{VisualPrototypeCatalog.EnvironmentRoot}/ENV_Tile_HighGround.fbx";
            yield return $"{VisualPrototypeCatalog.EnvironmentRoot}/ENV_Entry.fbx";
            yield return $"{VisualPrototypeCatalog.EnvironmentRoot}/ENV_Goal.fbx";
            yield return $"{VisualPrototypeCatalog.EnvironmentRoot}/ENV_Wall.fbx";
        }

        private static Dictionary<string, Material> CreateMaterials(Shader shader)
        {
            var result = new Dictionary<string, Material>();
            foreach (KeyValuePair<string, Color> pair in Colors)
            {
                string id = pair.Key;
                Color color = pair.Value;
                string path = $"{VisualPrototypeCatalog.MaterialRoot}/MAT_{id}.mat";
                Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (material == null)
                {
                    material = new Material(shader) { name = $"MAT_{id}" };
                    AssetDatabase.CreateAsset(material, path);
                }

                ConfigureMaterial(material, shader, color, id == "EmissionCyan");
                EditorUtility.SetDirty(material);
                result[id] = material;
            }

            result["RepairCyan"] = CreateRepairEffectMaterial();
            return result;
        }

        private static Material CreateRepairEffectMaterial()
        {
            const string Path =
                "Assets/Bastion/Art/Materials/Prototype/MAT_RepairCyan.mat";
            Shader shader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            if (shader == null)
            {
                throw new InvalidOperationException(
                    "URP Particles/Unlit shader is unavailable.");
            }

            Material material = AssetDatabase.LoadAssetAtPath<Material>(Path);
            if (material == null)
            {
                material = new Material(shader) { name = "MAT_RepairCyan" };
                AssetDatabase.CreateAsset(material, Path);
            }

            var canonical = new Material(shader);
            try
            {
                canonical.SetColor("_BaseColor", RepairEffectColor);
                canonical.SetColor("_Color", RepairEffectColor);
                canonical.SetFloat("_Surface", 1f);
                canonical.SetFloat("_Blend", 0f);
                canonical.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
                canonical.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
                canonical.SetFloat("_ZWrite", 0f);
                canonical.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                canonical.SetOverrideTag("RenderType", "Transparent");
                canonical.renderQueue = (int)RenderQueue.Transparent;
                material.shader = shader;
                material.CopyPropertiesFromMaterial(canonical);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(canonical);
            }

            EditorUtility.SetDirty(material);
            return material;
        }

        private static void ConfigureMaterial(Material material, Shader shader, Color color, bool emission)
        {
            var canonical = new Material(shader);
            try
            {
                canonical.SetColor("_BaseColor", color);
                canonical.SetColor("_Color", color);
                canonical.SetFloat("_Smoothness", 0.12f);
                canonical.SetFloat("_Surface", 0f);
                canonical.SetOverrideTag("RenderType", "Opaque");
                canonical.renderQueue = (int)RenderQueue.Geometry;
                if (emission)
                {
                    canonical.SetColor("_EmissionColor", color * 2.0f);
                    canonical.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
                }

                MaterialEditor.FixupEmissiveFlag(canonical);
                if (emission)
                {
                    canonical.EnableKeyword("_EMISSION");
                }

                material.shader = shader;
                material.CopyPropertiesFromMaterial(canonical);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(canonical);
            }
        }

        private static void CreatePrefabs(IReadOnlyDictionary<string, Material> materials)
        {
            foreach (string agent in VisualPrototypeCatalog.Agents)
            {
                string modelPath = $"{VisualPrototypeCatalog.CharacterRoot}/CHR_{agent}.fbx";
                CreateVisualPrefab($"PFB_Agent_{agent}", modelPath, materials[agent],
                    materials["EmissionCyan"], materials["RepairCyan"], addHover: false);
            }

            foreach (string enemy in VisualPrototypeCatalog.Enemies)
            {
                string modelPath = $"{VisualPrototypeCatalog.EnemyRoot}/ENM_{enemy}.fbx";
                bool isHeavy = enemy == "Ironhide" || enemy == "Siegebreaker";
                Material material = materials[isHeavy ? "EnemyHeavy" : "EnemyLight"];
                CreateVisualPrefab($"PFB_Enemy_{enemy}", modelPath, material,
                    materials["EmissionCyan"], materials["RepairCyan"],
                    addHover: enemy == "Wasp");
            }
        }

        private static void CreateVisualPrefab(
            string prefabName,
            string modelPath,
            Material material,
            Material emissionMaterial,
            Material repairEffectMaterial,
            bool addHover)
        {
            GameObject model = AssetDatabase.LoadAssetAtPath<GameObject>(modelPath);
            if (model == null)
            {
                throw new InvalidOperationException($"Missing model: {modelPath}");
            }

            GameObject root = null;
            try
            {
                root = new GameObject(prefabName);
                var gameplayRoot = new GameObject("GameplayRoot");
                var selectionRoot = new GameObject("SelectionRoot");
                var visualRoot = new GameObject("VisualRoot");
                var sockets = new GameObject("EffectSockets");
                gameplayRoot.transform.SetParent(root.transform, false);
                selectionRoot.transform.SetParent(root.transform, false);
                visualRoot.transform.SetParent(root.transform, false);
                sockets.transform.SetParent(root.transform, false);
                if (prefabName.StartsWith("PFB_Enemy_", StringComparison.Ordinal))
                    visualRoot.transform.localRotation = Quaternion.Euler(0f, 90f, 0f);

                GameObject visual = RequireCreatedObject(
                    PrefabUtility.InstantiatePrefab(model) as GameObject,
                    $"Failed to instantiate model: {modelPath}");
                visual.name = model.name;
                visual.transform.SetParent(visualRoot.transform, false);
                AssignMaterial(visual, material, emissionMaterial);
                if (prefabName == PathfinderPrefabName)
                {
                    root.AddComponent<PathfinderView>();
                    CreatePathfinderRepairEffect(root, repairEffectMaterial);
                }
                if (addHover)
                {
                    visualRoot.AddComponent<PrototypeHover>();
                }

                foreach (string socketName in new[] { "Socket_Muzzle", "Socket_Skill", "Socket_Head", "Socket_Foot" })
                {
                    var socket = new GameObject(socketName);
                    socket.transform.SetParent(sockets.transform, false);
                }

                string path = $"{VisualPrototypeCatalog.PrefabRoot}/{prefabName}.prefab";
                RequireCreatedObject(
                    PrefabUtility.SaveAsPrefabAsset(root, path),
                    $"Failed to save prefab: {path}");
            }
            finally
            {
                if (root != null)
                {
                    UnityEngine.Object.DestroyImmediate(root);
                }
            }
        }

        private static void CreatePathfinderRepairEffect(
            GameObject root, Material material)
        {
            var effectRootObject = new GameObject("RepairEffectRoot");
            Transform effectRoot = effectRootObject.transform;
            effectRoot.SetParent(root.transform, false);
            LineRenderer outerRing = CreateRepairRing(
                "RepairRingOuter", effectRoot, material, 0.56f, 0.055f);
            LineRenderer innerRing = CreateRepairRing(
                "RepairRingInner", effectRoot, material, 0.42f, 0.035f);

            var markerRoots = new Transform[3];
            var markerStrokes = new LineRenderer[6];
            for (int markerIndex = 0; markerIndex < markerRoots.Length; markerIndex++)
            {
                Transform marker = new GameObject("RepairPlus" + markerIndex).transform;
                marker.SetParent(effectRoot, false);
                float angle = markerIndex * Mathf.PI * 2f / markerRoots.Length;
                marker.localPosition = new Vector3(
                    Mathf.Cos(angle) * 0.48f, 0.15f, Mathf.Sin(angle) * 0.48f);
                markerRoots[markerIndex] = marker;
                markerStrokes[markerIndex * 2] = CreateRepairStroke(
                    "Horizontal", marker, material,
                    new Vector3(-0.09f, 0f, 0f),
                    new Vector3(0.09f, 0f, 0f));
                markerStrokes[markerIndex * 2 + 1] = CreateRepairStroke(
                    "Vertical", marker, material,
                    new Vector3(0f, -0.09f, 0f),
                    new Vector3(0f, 0.09f, 0f));
            }

            PathfinderRepairEffectView effect =
                root.GetComponent<PathfinderRepairEffectView>() ??
                root.AddComponent<PathfinderRepairEffectView>();
            var serializedEffect = new SerializedObject(effect);
            serializedEffect.FindProperty("repairEffectRoot").objectReferenceValue =
                effectRoot;
            serializedEffect.FindProperty("outerRing").objectReferenceValue = outerRing;
            serializedEffect.FindProperty("innerRing").objectReferenceValue = innerRing;
            AssignObjectArray(
                serializedEffect.FindProperty("markerRoots"), markerRoots);
            AssignObjectArray(
                serializedEffect.FindProperty("markerStrokes"), markerStrokes);
            serializedEffect.ApplyModifiedPropertiesWithoutUndo();
            effectRootObject.SetActive(false);
        }

        private static LineRenderer CreateRepairRing(string name, Transform parent,
            Material material, float radius, float width)
        {
            LineRenderer line = CreateRepairLine(name, parent, material, width);
            line.loop = true;
            line.positionCount = RepairRingSegmentCount;
            var positions = new Vector3[RepairRingSegmentCount];
            for (int index = 0; index < positions.Length; index++)
            {
                float angle = index * Mathf.PI * 2f / positions.Length;
                positions[index] = new Vector3(
                    Mathf.Cos(angle) * radius, 0.035f, Mathf.Sin(angle) * radius);
            }
            line.SetPositions(positions);
            return line;
        }

        private static LineRenderer CreateRepairStroke(string name, Transform parent,
            Material material, Vector3 start, Vector3 end)
        {
            LineRenderer line = CreateRepairLine(name, parent, material, 0.045f);
            line.positionCount = 2;
            line.SetPosition(0, start);
            line.SetPosition(1, end);
            return line;
        }

        private static LineRenderer CreateRepairLine(
            string name, Transform parent, Material material, float width)
        {
            var lineObject = new GameObject(name);
            lineObject.transform.SetParent(parent, false);
            LineRenderer line = lineObject.AddComponent<LineRenderer>();
            line.useWorldSpace = false;
            line.alignment = LineAlignment.View;
            line.widthMultiplier = width;
            line.numCapVertices = 4;
            line.numCornerVertices = 2;
            line.shadowCastingMode = ShadowCastingMode.Off;
            line.receiveShadows = false;
            line.sharedMaterial = material;
            line.startColor = RepairEffectColor;
            line.endColor = RepairEffectColor;
            return line;
        }

        private static void AssignObjectArray<T>(
            SerializedProperty property, IReadOnlyList<T> values)
            where T : UnityEngine.Object
        {
            property.arraySize = values.Count;
            for (int index = 0; index < values.Count; index++)
            {
                property.GetArrayElementAtIndex(index).objectReferenceValue =
                    values[index];
            }
        }

        private static GameObject RequireCreatedObject(GameObject value, string message)
        {
            if (value == null)
            {
                throw new InvalidOperationException(message);
            }

            return value;
        }

        private static void AssignMaterial(GameObject root, Material material, Material emissionMaterial)
        {
            foreach (Renderer renderer in root.GetComponentsInChildren<Renderer>(true))
            {
                Material[] importedMaterials = renderer.sharedMaterials;
                var replacements = new Material[importedMaterials.Length];
                for (int i = 0; i < replacements.Length; i++)
                {
                    Material importedMaterial = importedMaterials[i];
                    replacements[i] = importedMaterial != null
                        && importedMaterial.name.IndexOf("EmissionCyan", StringComparison.Ordinal) >= 0
                            ? emissionMaterial
                            : material;
                }

                renderer.sharedMaterials = replacements;
            }
        }

        private static void BuildArtReviewScene(IReadOnlyDictionary<string, Material> materials)
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            GameObject environment = new GameObject("[Environment]");
            GameObject agents = new GameObject("[Agents]");
            GameObject enemies = new GameObject("[Enemies]");
            GameObject lighting = new GameObject("[Lighting]");
            GameObject cameraRoot = new GameObject("[Camera]");

            BuildGrid(environment.transform, materials);
            BuildAgentDisplay(agents.transform);
            BuildEnemyDisplay(enemies.transform);
            BuildLighting(lighting.transform);
            BuildCamera(cameraRoot.transform);

            EditorSceneManager.MarkSceneDirty(scene);
            EnsureSceneSaved(EditorSceneManager.SaveScene(scene, VisualPrototypeCatalog.ScenePath));
        }

        private static void EnsureSceneSaved(bool saved)
        {
            if (!saved)
            {
                throw new InvalidOperationException($"Failed to save scene: {VisualPrototypeCatalog.ScenePath}");
            }
        }

        private static void BuildGrid(Transform parent, IReadOnlyDictionary<string, Material> materials)
        {
            GameObject groundModel = LoadModel($"{VisualPrototypeCatalog.EnvironmentRoot}/ENV_Tile_Ground.fbx");
            GameObject roadModel = LoadModel($"{VisualPrototypeCatalog.EnvironmentRoot}/ENV_Tile_Road.fbx");
            GameObject highModel = LoadModel($"{VisualPrototypeCatalog.EnvironmentRoot}/ENV_Tile_HighGround.fbx");

            for (int z = 0; z < 6; z++)
            {
                for (int x = 0; x < 8; x++)
                {
                    bool road = z == 2 || z == 3;
                    bool high = !road && (x == 2 || x == 5) && (z == 1 || z == 4);
                    GameObject source = high ? highModel : road ? roadModel : groundModel;
                    Material material = high ? materials["HighGround"] : road ? materials["Road"] : materials["Ground"];
                    GameObject tile = InstantiateModel(source, $"Tile_{x}_{z}", parent);
                    tile.transform.position = new Vector3((x - 3.5f) * 1.5f, 0f, (z - 2.5f) * 1.5f);
                    AssignMaterial(tile, material, materials["EmissionCyan"]);
                }
            }

            GameObject entry = InstantiateModel(LoadModel($"{VisualPrototypeCatalog.EnvironmentRoot}/ENV_Entry.fbx"), "Entry", parent);
            entry.transform.position = new Vector3(-6.0f, 0f, 0f);
            AssignMaterial(entry, materials["Ground"], materials["EmissionCyan"]);
            GameObject goal = InstantiateModel(LoadModel($"{VisualPrototypeCatalog.EnvironmentRoot}/ENV_Goal.fbx"), "Goal", parent);
            goal.transform.position = new Vector3(6.0f, 0f, 0f);
            AssignMaterial(goal, materials["Ground"], materials["EmissionCyan"]);
        }

        private static void BuildAgentDisplay(Transform parent)
        {
            for (int i = 0; i < VisualPrototypeCatalog.Agents.Length; i++)
            {
                string id = VisualPrototypeCatalog.Agents[i];
                GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{VisualPrototypeCatalog.PrefabRoot}/PFB_Agent_{id}.prefab");
                GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
                instance.name = id;
                instance.transform.SetParent(parent, false);
                int row = i / 3;
                int column = i % 3;
                instance.transform.position = new Vector3(-3.0f + column * 3.0f, row == 0 ? 0.2f : 0.95f, row == 0 ? -0.75f : 2.25f);
                instance.transform.rotation = Quaternion.Euler(0f, 180f, 0f);
            }
        }

        private static void BuildEnemyDisplay(Transform parent)
        {
            for (int i = 0; i < VisualPrototypeCatalog.Enemies.Length; i++)
            {
                string id = VisualPrototypeCatalog.Enemies[i];
                GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{VisualPrototypeCatalog.PrefabRoot}/PFB_Enemy_{id}.prefab");
                GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
                instance.name = id;
                instance.transform.SetParent(parent, false);
                instance.transform.position = new Vector3(-4.5f + i * 1.8f, id == "Wasp" ? 1.8f : 0.2f, 0.75f);
            }
        }

        private static void BuildLighting(Transform parent)
        {
            var lightObject = new GameObject("KeyLight");
            lightObject.transform.SetParent(parent, false);
            lightObject.transform.rotation = Quaternion.Euler(48f, -32f, 0f);
            Light light = lightObject.AddComponent<Light>();
            light.type = LightType.Directional;
            light.intensity = 1.35f;
            light.color = new Color(1.0f, 0.88f, 0.74f);
            light.shadows = LightShadows.Soft;

            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.18f, 0.22f, 0.30f);
        }

        private static void BuildCamera(Transform parent)
        {
            var cameraObject = new GameObject("Main Camera");
            cameraObject.tag = "MainCamera";
            cameraObject.transform.SetParent(parent, false);
            cameraObject.transform.position = new Vector3(10.5f, 12.5f, -13.5f);
            cameraObject.transform.LookAt(Vector3.zero);
            Camera camera = cameraObject.AddComponent<Camera>();
            camera.fieldOfView = 38f;
            camera.nearClipPlane = 0.1f;
            camera.farClipPlane = 100f;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.025f, 0.032f, 0.045f);
            cameraObject.AddComponent<AudioListener>();
        }

        private static GameObject LoadModel(string path)
        {
            GameObject model = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (model == null)
            {
                throw new InvalidOperationException($"Missing model: {path}");
            }

            return model;
        }

        private static GameObject InstantiateModel(GameObject source, string name, Transform parent)
        {
            GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(source);
            instance.name = name;
            instance.transform.SetParent(parent, false);
            return instance;
        }
    }
}
