using System;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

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
                             "[Battle]"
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

        private static object InvokeBuilderMethod(string name, params object[] arguments)
        {
            Type builderType = Type.GetType(
                "Bastion.Editor.Battle.BattlePrototypeBuilder, Bastion.Editor");
            Assert.That(builderType, Is.Not.Null);
            MethodInfo method = builderType.GetMethod(name, PrivateStatic);
            Assert.That(method, Is.Not.Null, $"Expected private static {name} method.");
            return method.Invoke(null, arguments);
        }
    }
}
