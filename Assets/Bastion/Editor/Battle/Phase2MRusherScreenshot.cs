using System;
using System.IO;
using System.Reflection;
using Bastion.Core.Math;
using Bastion.Gameplay.Battle;
using Bastion.Gameplay.Enemies;
using Bastion.Gameplay.Pathing;
using Bastion.Runtime.Enemies;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace Bastion.Editor.Battle
{
    internal static class Phase2MRusherScreenshot
    {
        private const string RusherPrefabPath =
            "Assets/Bastion/Art/Prefabs/Prototype/PFB_Enemy_Rusher.prefab";
        private const string PathfinderPrefabPath =
            "Assets/Bastion/Art/Prefabs/Prototype/PFB_Agent_Pathfinder.prefab";
        private const string TrailMaterialPath =
            "Assets/Bastion/Art/Materials/Prototype/MAT_RusherTrail.mat";
        private const string ImpactMaterialPath =
            "Assets/Bastion/Art/Materials/Prototype/MAT_RusherImpact.mat";
        private const string ChargeScreenshotPath =
            "Assets/Screenshots/phase-2m-rusher-charge.png";
        private const string ImpactScreenshotPath =
            "Assets/Screenshots/phase-2m-rusher-impact.png";

        [MenuItem("Bastion/Capture Phase 2M Rusher Visual Review")]
        private static void CaptureVisualReview()
        {
            Capture(ChargeScreenshotPath, false);
            Capture(ImpactScreenshotPath, true);
            AssetDatabase.Refresh();
            Debug.Log("Phase 2M Rusher visual-review screenshots captured.");
        }

        private static void Capture(string path, bool impact)
        {
            Scene previewScene = EditorSceneManager.NewPreviewScene();
            Camera camera = null;
            RenderTexture target = null;
            Texture2D image = null;
            Material groundMaterial = null;
            try
            {
                GameObject rusherPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(RusherPrefabPath);
                GameObject pathfinderPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PathfinderPrefabPath);
                Material trailMaterial = AssetDatabase.LoadAssetAtPath<Material>(TrailMaterialPath);
                Material impactMaterial = AssetDatabase.LoadAssetAtPath<Material>(ImpactMaterialPath);
                if (rusherPrefab == null || pathfinderPrefab == null ||
                    trailMaterial == null || impactMaterial == null)
                {
                    throw new InvalidOperationException("Phase 2M visual-review assets are incomplete.");
                }

                GameObject rusher = (GameObject)PrefabUtility.InstantiatePrefab(
                    rusherPrefab, previewScene);
                rusher.transform.position = impact ? new Vector3(-0.35f, 0.2f, 0f) : Vector3.zero;
                EnemyView enemyView = rusher.GetComponent<EnemyView>();
                RusherEffectView effectView = rusher.GetComponent<RusherEffectView>();
                BattleEnemy enemy = CreateRusher(impact ? 0 : 80);
                enemyView.Bind(enemy, 0.2f, null, trailMaterial, impactMaterial);
                effectView.RefreshState();

                if (impact)
                {
                    GameObject pathfinder = (GameObject)PrefabUtility.InstantiatePrefab(
                        pathfinderPrefab, previewScene);
                    pathfinder.transform.position = new Vector3(0.7f, 0.2f, 0f);
                    enemyView.PresentRusherImpact(40);
                    effectView.RefreshState();
                }

                groundMaterial = CreateGround(previewScene);
                camera = CreateCamera(previewScene, impact);
                camera.overrideSceneCullingMask =
                    EditorSceneManager.GetSceneCullingMask(previewScene);
                CreateLight(previewScene, "Key", new Vector3(42f, -38f, 0f), 1.15f);
                CreateLight(previewScene, "Rim", new Vector3(18f, 145f, 0f), 0.55f);

                target = new RenderTexture(1920, 1080, 24, RenderTextureFormat.ARGB32);
                camera.targetTexture = target;
                camera.Render();
                RenderTexture previous = RenderTexture.active;
                RenderTexture.active = target;
                image = new Texture2D(1920, 1080, TextureFormat.RGBA32, false);
                image.ReadPixels(new Rect(0f, 0f, 1920f, 1080f), 0, 0);
                image.Apply();
                RenderTexture.active = previous;

                string fullPath = Path.GetFullPath(path);
                Directory.CreateDirectory(Path.GetDirectoryName(fullPath));
                File.WriteAllBytes(fullPath, image.EncodeToPNG());
            }
            finally
            {
                if (camera != null)
                    camera.targetTexture = null;
                if (target != null)
                    target.Release();
                if (image != null)
                    Object.DestroyImmediate(image);
                if (target != null)
                    Object.DestroyImmediate(target);
                if (groundMaterial != null)
                    Object.DestroyImmediate(groundMaterial);
                EditorSceneManager.ClosePreviewScene(previewScene);
            }
        }

        private static BattleEnemy CreateRusher(int chargeTicks)
        {
            var path = new BattlePath("phase2m-visual-review", new[]
            {
                PathNode.Move(new Float2(0f, 0f)),
                PathNode.Move(new Float2(1f, 0f))
            });
            var runtime = new EnemyRuntimeState(path, 1.5f);
            ConstructorInfo constructor = typeof(BattleEnemy).GetConstructor(
                BindingFlags.Instance | BindingFlags.NonPublic,
                null,
                new[]
                {
                    typeof(int), typeof(int), typeof(EnemyRuntimeState), typeof(int),
                    typeof(EnemyKind)
                },
                null);
            if (constructor == null)
                throw new MissingMethodException(typeof(BattleEnemy).FullName, ".ctor");

            var enemy = (BattleEnemy)constructor.Invoke(
                new object[] { 0, 0, runtime, 120, EnemyKind.Rusher });
            SetInternalProperty(enemy, "ChargeTicks", chargeTicks);
            SetInternalProperty(enemy, "DomainMoveSpeed", chargeTicks == 0 ? 1.5f : 2.83f);
            return enemy;
        }

        private static void SetInternalProperty<T>(object target, string name, T value)
        {
            PropertyInfo property = target.GetType().GetProperty(
                name, BindingFlags.Instance | BindingFlags.Public);
            MethodInfo setter = property?.GetSetMethod(true);
            if (setter == null)
                throw new MissingMemberException(target.GetType().FullName, name);
            setter.Invoke(target, new object[] { value });
        }

        private static Material CreateGround(Scene scene)
        {
            GameObject ground = GameObject.CreatePrimitive(PrimitiveType.Cube);
            SceneManager.MoveGameObjectToScene(ground, scene);
            ground.name = "ReviewGround";
            ground.transform.position = new Vector3(0.1f, -0.05f, 0f);
            ground.transform.localScale = new Vector3(4.2f, 0.1f, 2.4f);
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            var material = new Material(shader);
            material.color = new Color(0.13f, 0.16f, 0.19f);
            ground.GetComponent<MeshRenderer>().sharedMaterial = material;
            return material;
        }

        private static Camera CreateCamera(Scene scene, bool impact)
        {
            var cameraObject = new GameObject("ReviewCamera", typeof(Camera));
            SceneManager.MoveGameObjectToScene(cameraObject, scene);
            Camera camera = cameraObject.GetComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.045f, 0.055f, 0.065f);
            camera.fieldOfView = impact ? 34f : 24f;
            camera.nearClipPlane = 0.05f;
            camera.farClipPlane = 50f;
            camera.transform.position = impact
                ? new Vector3(4.5f, 2.9f, -5.4f)
                : new Vector3(3.2f, 2.15f, -4f);
            camera.transform.LookAt(impact
                ? new Vector3(0.15f, 0.85f, 0f)
                : new Vector3(0f, 0.7f, 0f));
            return camera;
        }

        private static void CreateLight(
            Scene scene, string name, Vector3 rotation, float intensity)
        {
            var lightObject = new GameObject(name, typeof(Light));
            SceneManager.MoveGameObjectToScene(lightObject, scene);
            Light light = lightObject.GetComponent<Light>();
            light.type = LightType.Directional;
            light.intensity = intensity;
            light.color = name == "Rim"
                ? new Color(0.45f, 0.72f, 1f)
                : new Color(1f, 0.88f, 0.72f);
            lightObject.transform.rotation = Quaternion.Euler(rotation);
        }
    }
}
