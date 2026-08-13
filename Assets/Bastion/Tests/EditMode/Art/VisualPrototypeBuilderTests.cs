using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Bastion.Runtime.Enemies;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Bastion.Tests.EditMode.Art
{
    public sealed class VisualPrototypeBuilderTests
    {
        private const BindingFlags StaticPrivate = BindingFlags.Static | BindingFlags.NonPublic;
        private static readonly Type BuilderType = Type.GetType(
            "Bastion.Editor.Art.VisualPrototypeBuilder, Bastion.Editor",
            throwOnError: true);

        [Test]
        public void EnsureSceneSavedThrowsWhenSaveFails()
        {
            MethodInfo method = RequireMethod("EnsureSceneSaved");

            TargetInvocationException exception = Assert.Throws<TargetInvocationException>(
                () => method.Invoke(null, new object[] { false }));

            Assert.That(exception.InnerException, Is.TypeOf<InvalidOperationException>());
        }

        [Test]
        public void BuildArtReviewSceneChecksSaveResult()
        {
            MethodInfo buildScene = RequireMethod("BuildArtReviewScene");
            MethodInfo ensureSaved = RequireMethod("EnsureSceneSaved");

            Assert.That(Calls(buildScene, ensureSaved), Is.True);
        }

        [Test]
        public void RequireCreatedObjectRejectsNullPrefabResults()
        {
            MethodInfo method = RequireMethod("RequireCreatedObject");

            TargetInvocationException exception = Assert.Throws<TargetInvocationException>(
                () => method.Invoke(null, new object[] { null, "failed" }));

            Assert.That(exception.InnerException, Is.TypeOf<InvalidOperationException>());
        }

        [Test]
        public void CreateVisualPrefabAlwaysCleansUpTemporaryRoot()
        {
            MethodInfo method = RequireMethod("CreateVisualPrefab");

            bool hasFinally = method.GetMethodBody().ExceptionHandlingClauses
                .Any(clause => clause.Flags == ExceptionHandlingClauseOptions.Finally);

            Assert.That(hasFinally, Is.True);
        }

        [Test]
        public void BuildVisualPrototypeValidatesInputsBeforeCreatingAssets()
        {
            MethodInfo build = RequireMethod("BuildVisualPrototype");
            MethodInfo validate = RequireMethod("ValidateInputs");
            MethodInfo execute = RequireMethod("ExecuteWithReadableMaterialSlots");

            int validateOffset = CallOffset(build, validate);
            int mutationOffset = CallOffset(build, execute);

            Assert.That(validateOffset, Is.GreaterThanOrEqualTo(0));
            Assert.That(mutationOffset, Is.GreaterThan(validateOffset));
        }

        [Test]
        public void RunRebuildStopsBeforeBuildWhenSceneSaveIsCancelled()
        {
            bool buildCalled = false;

            RequireMethod("RunRebuild").Invoke(null, new object[]
            {
                (Func<bool>)(() => false),
                (Action)(() => buildCalled = true),
            });

            Assert.That(buildCalled, Is.False);
        }

        [Test]
        public void RebuildUsesUnitySceneSaveConfirmation()
        {
            MethodInfo rebuild = RequireMethod("Rebuild");
            MethodInfo confirmation = typeof(EditorSceneManager).GetMethod(
                "SaveCurrentModifiedScenesIfUserWantsTo",
                BindingFlags.Public | BindingFlags.Static,
                binder: null,
                types: Type.EmptyTypes,
                modifiers: null);

            Assert.That(confirmation, Is.Not.Null);
            Assert.That(ReferencesMethod(rebuild, confirmation), Is.True);
        }

        [Test]
        public void PathfinderPrefabContainsPersistentRepairEffectContract()
        {
            const string PrefabPath =
                "Assets/Bastion/Art/Prefabs/Prototype/PFB_Agent_Pathfinder.prefab";
            const string MaterialPath =
                "Assets/Bastion/Art/Materials/Prototype/MAT_RepairCyan.mat";
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            Material material = AssetDatabase.LoadAssetAtPath<Material>(MaterialPath);

            Assert.That(prefab, Is.Not.Null);
            Assert.That(material, Is.Not.Null);
            Transform effectRoot = prefab.transform.Cast<Transform>()
                .SingleOrDefault(child => child.name == "RepairEffectRoot");
            Assert.That(effectRoot, Is.Not.Null,
                "Pathfinder requires one direct RepairEffectRoot sibling.");
            Assert.That(prefab.transform.Find("VisualRoot"), Is.Not.Null);
            Assert.That(effectRoot.parent, Is.SameAs(prefab.transform));
            Assert.That(prefab.GetComponent<PathfinderView>(), Is.Not.Null);
            PathfinderRepairEffectView effect =
                prefab.GetComponent<PathfinderRepairEffectView>();
            Assert.That(effect, Is.Not.Null);
            Assert.That(effect.IsConfigured, Is.True);

            LineRenderer[] renderers =
                effectRoot.GetComponentsInChildren<LineRenderer>(true);
            Assert.That(renderers, Has.Length.EqualTo(8));
            Assert.That(renderers.Count(renderer => renderer.loop), Is.EqualTo(2));
            Assert.That(renderers.Count(renderer => !renderer.loop), Is.EqualTo(6));
            Assert.That(renderers.All(renderer =>
                renderer.sharedMaterial == material), Is.True);
            Assert.That(material.shader.name,
                Is.EqualTo("Universal Render Pipeline/Particles/Unlit"));
            Assert.That(material.renderQueue,
                Is.EqualTo((int)UnityEngine.Rendering.RenderQueue.Transparent));

            Transform[] markers = effectRoot.Cast<Transform>()
                .Where(child => child.name.StartsWith(
                    "RepairPlus", StringComparison.Ordinal))
                .ToArray();
            Assert.That(markers, Has.Length.EqualTo(3));
            Assert.That(markers.All(marker =>
                marker.GetComponentsInChildren<LineRenderer>(true).Length == 2), Is.True);
        }

        [Test]
        public void CreateVisualPrefabCallsPersistentRepairEffectAuthoring()
        {
            MethodInfo createPrefab = RequireMethod("CreateVisualPrefab");
            MethodInfo createEffect = RequireMethod("CreatePathfinderRepairEffect");

            Assert.That(Calls(createPrefab, createEffect), Is.True);
        }

        [Test]
        public void ConfigureMaterialRemovesStaleMaterialState()
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            Assert.That(shader, Is.Not.Null);

            var texture = new Texture2D(1, 1);
            var material = new Material(shader);
            try
            {
                material.SetTexture("_BaseMap", texture);
                material.SetFloat("_Metallic", 0.93f);
                material.SetFloat("_Surface", 1f);
                material.SetFloat("_Smoothness", 0.87f);
                material.EnableKeyword("_EMISSION");
                material.renderQueue = 3100;

                Color color = new Color(0.2f, 0.4f, 0.6f);
                RequireMethod("ConfigureMaterial").Invoke(null, new object[] { material, shader, color, false });

                Assert.That(material.shader, Is.SameAs(shader));
                Color actualColor = material.GetColor("_BaseColor");
                Assert.That(actualColor.r, Is.EqualTo(color.r).Within(0.0001f));
                Assert.That(actualColor.g, Is.EqualTo(color.g).Within(0.0001f));
                Assert.That(actualColor.b, Is.EqualTo(color.b).Within(0.0001f));
                Assert.That(actualColor.a, Is.EqualTo(color.a).Within(0.0001f));
                Assert.That(material.GetFloat("_Smoothness"), Is.EqualTo(0.12f).Within(0.0001f));
                Assert.That(material.GetTexture("_BaseMap"), Is.Null);
                Assert.That(material.GetFloat("_Metallic"), Is.Zero.Within(0.0001f));
                Assert.That(material.GetFloat("_Surface"), Is.Zero.Within(0.0001f));
                Assert.That(material.IsKeywordEnabled("_EMISSION"), Is.False);
                Assert.That(material.renderQueue, Is.Not.EqualTo(3100));
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(material);
                UnityEngine.Object.DestroyImmediate(texture);
            }
        }

        [Test]
        public void ConfigureEmissionMaterialPersistsThroughSaveRefreshAndReload()
        {
            const string MaterialPath = "Assets/Bastion/Tests/EditMode/Art/TempEmissionMaterial.mat";
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            Assert.That(shader, Is.Not.Null);

            var material = new Material(shader) { name = "TempEmissionMaterial" };
            Color color = new Color(0.02f, 0.65f, 0.88f);
            try
            {
                AssetDatabase.CreateAsset(material, MaterialPath);
                RequireMethod("ConfigureMaterial").Invoke(null, new object[] { material, shader, color, true });
                Assert.That(material.IsKeywordEnabled("_EMISSION"), Is.True, "ConfigureMaterial must enable emission before saving.");

                EditorUtility.SetDirty(material);
                AssetDatabase.SaveAssets();
                AssetDatabase.Refresh(ImportAssetOptions.ForceUpdate);
                Resources.UnloadAsset(material);
                material = AssetDatabase.LoadAssetAtPath<Material>(MaterialPath);

                Assert.That(material, Is.Not.Null);
                Assert.That(material.IsKeywordEnabled("_EMISSION"), Is.True);
                Assert.That(
                    material.globalIlluminationFlags & MaterialGlobalIlluminationFlags.EmissiveIsBlack,
                    Is.EqualTo(MaterialGlobalIlluminationFlags.None));
                Assert.That(material.GetColor("_EmissionColor").maxColorComponent, Is.GreaterThan(1f));
                Assert.That(material.GetFloat("_Surface"), Is.Zero);
                Assert.That(material.renderQueue, Is.EqualTo((int)UnityEngine.Rendering.RenderQueue.Geometry));
                Assert.That(material.GetTag("RenderType", false), Is.EqualTo("Opaque"));
                Assert.That(material.GetColor("_Color"), Is.EqualTo(material.GetColor("_BaseColor")));
            }
            finally
            {
                AssetDatabase.DeleteAsset(MaterialPath);
            }
        }

        [Test]
        public void AssignMaterialPreservesEmissionCyanSlotSemantic()
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            Assert.That(shader, Is.Not.Null);

            var root = new GameObject("Root");
            var renderer = root.AddComponent<MeshRenderer>();
            var importedBase = new Material(shader) { name = "MAT_ImportedBase" };
            var importedEmission = new Material(shader) { name = "MAT_EmissionCyan" };
            var baseMaterial = new Material(shader) { name = "MAT_Base" };
            var emissionMaterial = new Material(shader) { name = "MAT_EmissionCyan" };
            try
            {
                renderer.sharedMaterials = new[] { importedBase, importedEmission };
                MethodInfo method = RequireMethod("AssignMaterial");
                object[] arguments = method.GetParameters().Length == 3
                    ? new object[] { root, baseMaterial, emissionMaterial }
                    : new object[] { root, baseMaterial };

                method.Invoke(null, arguments);

                Assert.That(renderer.sharedMaterials[0], Is.SameAs(baseMaterial));
                Assert.That(renderer.sharedMaterials[1], Is.SameAs(emissionMaterial));
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(root);
                UnityEngine.Object.DestroyImmediate(importedBase);
                UnityEngine.Object.DestroyImmediate(importedEmission);
                UnityEngine.Object.DestroyImmediate(baseMaterial);
                UnityEngine.Object.DestroyImmediate(emissionMaterial);
            }
        }

        [Test]
        public void ReadableMaterialSlotsRestoreChangedImportersWhenEnableFails()
        {
            var modes = new Dictionary<string, ModelImporterMaterialImportMode>
            {
                ["A"] = ModelImporterMaterialImportMode.None,
                ["B"] = ModelImporterMaterialImportMode.None,
                ["C"] = ModelImporterMaterialImportMode.None,
            };
            var restored = new List<string>();
            bool buildCalled = false;
            Action<string, ModelImporterMaterialImportMode> reimport = (path, mode) =>
            {
                modes[path] = mode;
                if (mode == ModelImporterMaterialImportMode.ImportStandard && path == "B")
                {
                    throw new InvalidOperationException("enable failed");
                }

                if (mode == ModelImporterMaterialImportMode.None)
                {
                    restored.Add(path);
                }
            };

            TargetInvocationException exception = Assert.Throws<TargetInvocationException>(() =>
                RequireMethod("ExecuteWithReadableMaterialSlots").Invoke(null, new object[]
                {
                    (Action)(() => buildCalled = true),
                    new[] { "A", "B", "C" },
                    (Func<string, ModelImporterMaterialImportMode>)(path => modes[path]),
                    reimport,
                    (Action<Exception>)(_ => { }),
                }));

            Assert.That(exception.InnerException.Message, Is.EqualTo("enable failed"));
            Assert.That(buildCalled, Is.False);
            Assert.That(restored, Is.EqualTo(new[] { "B", "A" }));
            Assert.That(modes["A"], Is.EqualTo(ModelImporterMaterialImportMode.None));
            Assert.That(modes["B"], Is.EqualTo(ModelImporterMaterialImportMode.None));
            Assert.That(modes["C"], Is.EqualTo(ModelImporterMaterialImportMode.None));
        }

        [Test]
        public void ReadableMaterialSlotsContinueRestoringAndPreserveBuildException()
        {
            var modes = new Dictionary<string, ModelImporterMaterialImportMode>
            {
                ["A"] = ModelImporterMaterialImportMode.None,
                ["B"] = ModelImporterMaterialImportMode.None,
                ["C"] = ModelImporterMaterialImportMode.None,
            };
            var restoreAttempts = new List<string>();
            var restoreErrors = new List<Exception>();
            var buildException = new InvalidOperationException("build failed");
            Action<string, ModelImporterMaterialImportMode> reimport = (path, mode) =>
            {
                modes[path] = mode;
                if (mode != ModelImporterMaterialImportMode.None)
                {
                    return;
                }

                restoreAttempts.Add(path);
                if (path == "B")
                {
                    throw new InvalidOperationException("restore failed");
                }
            };

            TargetInvocationException exception = Assert.Throws<TargetInvocationException>(() =>
                RequireMethod("ExecuteWithReadableMaterialSlots").Invoke(null, new object[]
                {
                    (Action)(() => throw buildException),
                    new[] { "A", "B", "C" },
                    (Func<string, ModelImporterMaterialImportMode>)(path => modes[path]),
                    reimport,
                    (Action<Exception>)(error => restoreErrors.Add(error)),
                }));

            Assert.That(exception.InnerException, Is.SameAs(buildException));
            Assert.That(restoreAttempts, Is.EqualTo(new[] { "C", "B", "A" }));
            Assert.That(restoreErrors, Has.Count.EqualTo(1));
            Assert.That(restoreErrors[0].Message, Is.EqualTo("restore failed"));
        }

        [Test]
        public void ReadableMaterialSlotsThrowAfterSuccessfulBuildWhenRestoreFails()
        {
            var modes = new Dictionary<string, ModelImporterMaterialImportMode>
            {
                ["A"] = ModelImporterMaterialImportMode.None,
                ["B"] = ModelImporterMaterialImportMode.None,
                ["C"] = ModelImporterMaterialImportMode.None,
            };
            var restoreAttempts = new List<string>();
            var reportedErrors = new List<Exception>();
            bool buildCalled = false;
            Action<string, ModelImporterMaterialImportMode> reimport = (path, mode) =>
            {
                modes[path] = mode;
                if (mode != ModelImporterMaterialImportMode.None)
                {
                    return;
                }

                restoreAttempts.Add(path);
                if (path == "B")
                {
                    throw new InvalidOperationException("restore failed");
                }
            };

            TargetInvocationException invocationException = Assert.Throws<TargetInvocationException>(() =>
                RequireMethod("ExecuteWithReadableMaterialSlots").Invoke(null, new object[]
                {
                    (Action)(() => buildCalled = true),
                    new[] { "A", "B", "C" },
                    (Func<string, ModelImporterMaterialImportMode>)(path => modes[path]),
                    reimport,
                    (Action<Exception>)(error => reportedErrors.Add(error)),
                }));

            Assert.That(buildCalled, Is.True);
            Assert.That(restoreAttempts, Is.EqualTo(new[] { "C", "B", "A" }));
            Assert.That(reportedErrors, Has.Count.EqualTo(1));
            Assert.That(reportedErrors[0].Message, Is.EqualTo("restore failed"));
            var aggregateException = invocationException.InnerException as AggregateException;
            Assert.That(aggregateException, Is.Not.Null);
            Assert.That(aggregateException.InnerExceptions, Has.Count.EqualTo(1));
            Assert.That(aggregateException.InnerExceptions[0], Is.SameAs(reportedErrors[0]));
        }

        private static MethodInfo RequireMethod(string name)
        {
            MethodInfo method = BuilderType.GetMethod(name, StaticPrivate);
            Assert.That(method, Is.Not.Null, $"Expected private method {name}.");
            return method;
        }

        private static bool Calls(MethodInfo caller, MethodInfo callee)
        {
            return CallOffset(caller, callee) >= 0;
        }

        private static bool ReferencesMethod(MethodInfo caller, MethodInfo referenced)
        {
            byte[] il = caller.GetMethodBody().GetILAsByteArray();
            for (int i = 0; i <= il.Length - sizeof(int); i++)
            {
                try
                {
                    MethodBase resolved = caller.Module.ResolveMethod(BitConverter.ToInt32(il, i));
                    if (resolved.DeclaringType == referenced.DeclaringType
                        && resolved.Name == referenced.Name
                        && resolved.GetParameters().Select(parameter => parameter.ParameterType)
                            .SequenceEqual(referenced.GetParameters().Select(parameter => parameter.ParameterType)))
                    {
                        return true;
                    }
                }
                catch (ArgumentException)
                {
                }
            }

            return false;
        }

        private static int CallOffset(MethodInfo caller, MethodInfo callee)
        {
            byte[] il = caller.GetMethodBody().GetILAsByteArray();
            byte[] token = BitConverter.GetBytes(callee.MetadataToken);
            for (int i = 1; i <= il.Length - token.Length; i++)
            {
                if ((il[i - 1] == 0x28 || il[i - 1] == 0x6f)
                    && il.Skip(i).Take(token.Length).SequenceEqual(token))
                {
                    return i - 1;
                }
            }

            return -1;
        }
    }
}
