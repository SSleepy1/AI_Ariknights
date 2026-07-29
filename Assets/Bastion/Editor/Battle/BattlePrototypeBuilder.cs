using System;
using System.Collections.Generic;
using Bastion.Runtime.Bootstrap;
using Bastion.Runtime.Enemies;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Bastion.Editor.Battle
{
    internal static class BattlePrototypeBuilder
    {
        private const string ArtReviewPath = "Assets/Bastion/Scenes/ArtReview.unity";
        private const string BattlePrototypePath = "Assets/Bastion/Scenes/BattlePrototype.unity";
        private const string BootstrapPath = "Assets/Bastion/Scenes/Bootstrap.unity";
        private const string DrifterPrefabPath =
            "Assets/Bastion/Art/Prefabs/Prototype/PFB_Enemy_Drifter.prefab";

        [MenuItem("Bastion/Battle/Rebuild Movement Prototype")]
        private static void Rebuild()
        {
            SceneAsset artReview = RequireAsset<SceneAsset>(ArtReviewPath);
            RequireAsset<SceneAsset>(BootstrapPath);
            GameObject drifterPrefab = RequireAsset<GameObject>(DrifterPrefabPath);

            Scene battleScene = EditorSceneManager.OpenScene(
                AssetDatabase.GetAssetPath(artReview),
                OpenSceneMode.Single);
            DestroyRoot(battleScene, "[Agents]");
            DestroyRoot(battleScene, "[Enemies]");

            var enemyRoot = new GameObject("[Enemies]");
            var battleRoot = new GameObject("[Battle]");
            battleRoot.transform.SetSiblingIndex(1);
            enemyRoot.transform.SetSiblingIndex(2);
            BattlePrototypeInstaller installer = battleRoot.AddComponent<BattlePrototypeInstaller>();
            var installerObject = new SerializedObject(installer);
            SetObjectReference(installerObject, "drifterPrefab", drifterPrefab);
            SetObjectReference(installerObject, "enemyRoot", enemyRoot.transform);
            SetFloat(installerObject, "moveSpeed", 1.5f);
            SetFloat(installerObject, "worldY", 0.2f);
            installerObject.ApplyModifiedPropertiesWithoutUndo();

            RequireSceneObject(battleScene, "[Environment]/Entry").transform.position =
                new Vector3(-6f, 0f, -0.75f);
            RequireSceneObject(battleScene, "[Environment]/Goal").transform.position =
                new Vector3(6f, 0f, 0.75f);
            EditorSceneManager.MarkSceneDirty(battleScene);
            SaveScene(battleScene, BattlePrototypePath);

            Scene bootstrapScene = EditorSceneManager.OpenScene(BootstrapPath, OpenSceneMode.Single);
            GameObject appRoot = RequireRoot(bootstrapScene, "[AppRoot]");
            GameBootstrap bootstrap = appRoot.GetComponent<GameBootstrap>();
            if (bootstrap == null)
                throw new InvalidOperationException("Bootstrap [AppRoot] requires GameBootstrap.");

            var bootstrapObject = new SerializedObject(bootstrap);
            SerializedProperty startupSceneName = RequireProperty(bootstrapObject, "startupSceneName");
            startupSceneName.stringValue = "BattlePrototype";
            bootstrapObject.ApplyModifiedPropertiesWithoutUndo();
            EditorSceneManager.MarkSceneDirty(bootstrapScene);
            SaveScene(bootstrapScene, BootstrapPath);

            ConfigureBuildSettings();
            battleScene = EditorSceneManager.OpenScene(BattlePrototypePath, OpenSceneMode.Single);
            SaveScene(battleScene, BattlePrototypePath);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("Battle movement prototype rebuilt successfully.");
        }

        private static T RequireAsset<T>(string path) where T : UnityEngine.Object
        {
            T asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset == null)
                throw new InvalidOperationException($"Missing required asset: {path}");

            return asset;
        }

        private static void DestroyRoot(Scene scene, string name)
        {
            GameObject root = FindRoot(scene, name);
            if (root != null)
                UnityEngine.Object.DestroyImmediate(root);
        }

        private static GameObject RequireRoot(Scene scene, string name)
        {
            GameObject root = FindRoot(scene, name);
            if (root == null)
                throw new InvalidOperationException($"Scene {scene.name} requires root {name}.");

            return root;
        }

        private static GameObject FindRoot(Scene scene, string name)
        {
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                if (root.name == name)
                    return root;
            }

            return null;
        }

        private static GameObject RequireSceneObject(Scene scene, string path)
        {
            string[] segments = path.Split('/');
            Transform current = RequireRoot(scene, segments[0]).transform;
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

        private static SerializedProperty RequireProperty(
            SerializedObject serializedObject,
            string propertyName)
        {
            SerializedProperty property = serializedObject.FindProperty(propertyName);
            if (property == null)
                throw new InvalidOperationException($"Missing serialized property: {propertyName}");

            return property;
        }

        private static void SaveScene(Scene scene, string path)
        {
            if (!EditorSceneManager.SaveScene(scene, path))
                throw new InvalidOperationException($"Failed to save scene: {path}");
        }

        private static void ConfigureBuildSettings()
        {
            var scenes = new List<EditorBuildSettingsScene>
            {
                new EditorBuildSettingsScene(BootstrapPath, true)
            };

            foreach (EditorBuildSettingsScene scene in EditorBuildSettings.scenes)
            {
                if (scene.path == BootstrapPath || scene.path == BattlePrototypePath)
                    continue;

                scenes.Add(new EditorBuildSettingsScene(scene.path, scene.enabled));
            }

            scenes.Add(new EditorBuildSettingsScene(BattlePrototypePath, true));
            EditorBuildSettings.scenes = scenes.ToArray();
        }
    }
}
