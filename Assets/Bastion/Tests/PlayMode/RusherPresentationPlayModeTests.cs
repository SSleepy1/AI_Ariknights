using System.Collections;
using System.Reflection;
using Bastion.Core.Math;
using Bastion.Core.Time;
using Bastion.Gameplay.Battle;
using Bastion.Gameplay.Enemies;
using Bastion.Gameplay.Levels;
using Bastion.Gameplay.Pathing;
using Bastion.Runtime.Battle;
using Bastion.Runtime.Levels;
using Bastion.Runtime.Enemies;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace Bastion.Tests.PlayMode
{
    public sealed class RusherPresentationPlayModeTests
    {
        [UnityTest]
        public IEnumerator RusherEffectView_TiltAndTrailFollowDomainCharge()
        {
            var root = new GameObject("RusherEffectViewTest");
            try
            {
                var visual = new GameObject("VisualRoot");
                visual.transform.SetParent(root.transform, false);
                Quaternion authoredRotation = visual.transform.localRotation;
                var effectRoot = new GameObject("RushEffectRoot");
                effectRoot.transform.SetParent(visual.transform, false);
                LineRenderer trail = effectRoot.AddComponent<LineRenderer>();
                var flashObject = new GameObject("RushImpactFlash");
                flashObject.transform.SetParent(effectRoot.transform, false);
                LineRenderer flash = flashObject.AddComponent<LineRenderer>();

                BattleEnemy enemy = CreateRusherEnemy();
                enemy.ChargeTicks = 90;
                enemy.DomainMoveSpeed = 3f;
                Material material = new Material(Shader.Find("Sprites/Default"));
                RusherEffectView view = root.AddComponent<RusherEffectView>();
                SetField(view, "trailRenderer", trail);
                SetField(view, "flashRenderer", flash);
                SetField(view, "trailMaterial", material);
                SetField(view, "impactMaterial", material);
                view.Bind(enemy, 0f, null, material, material);
                view.RefreshState();

                Quaternion expectedLean = authoredRotation * Quaternion.Euler(14f, 0f, 0f);
                Assert.That(
                    Quaternion.Angle(visual.transform.localRotation, expectedLean),
                    Is.LessThan(0.1f),
                    "The charged Rusher should lean into its authored forward direction.");
                Assert.That(trail.enabled, Is.True);
                Assert.That(trail.positionCount, Is.EqualTo(2));
                Assert.That(trail.GetPosition(0).y, Is.GreaterThan(0.5f));
                Assert.That(
                    trail.GetPosition(1).z - trail.GetPosition(0).z,
                    Is.GreaterThan(0.7f),
                    "The charge trail should read as a long body-height speed streak.");
                Assert.That(trail.startWidth, Is.LessThan(trail.endWidth));
                Assert.That(trail.startColor.a, Is.GreaterThan(0.2f));
                Assert.That(trail.startColor.g, Is.GreaterThan(0.5f));
                Assert.That(trail.startColor.a, Is.LessThan(trail.endColor.a));

                view.RestoreVisualState();
                Assert.That(visual.transform.localRotation, Is.EqualTo(authoredRotation));
            }
            finally
            {
                Object.DestroyImmediate(root);
            }

            yield return null;
        }

        [UnityTest]
        public IEnumerator RusherEffectView_ImpactFlashActivatesAndRestoreCleans()
        {
            var root = new GameObject("RusherImpactViewTest");
            try
            {
                var visual = new GameObject("VisualRoot");
                visual.transform.SetParent(root.transform, false);
                var effectRoot = new GameObject("RushEffectRoot");
                effectRoot.transform.SetParent(visual.transform, false);
                LineRenderer trail = effectRoot.AddComponent<LineRenderer>();
                var flashObject = new GameObject("RushImpactFlash");
                flashObject.transform.SetParent(effectRoot.transform, false);
                LineRenderer flash = flashObject.AddComponent<LineRenderer>();
                Material material = new Material(Shader.Find("Sprites/Default"));
                RusherEffectView view = root.AddComponent<RusherEffectView>();
                SetField(view, "trailRenderer", trail);
                SetField(view, "flashRenderer", flash);
                SetField(view, "trailMaterial", material);
                SetField(view, "impactMaterial", material);
                view.Bind(CreateRusherEnemy(), 0f, null, material, material);

                view.PresentImpact(40);

                Assert.That(flash.enabled, Is.True);
                Assert.That(flash.positionCount, Is.EqualTo(9));
                Assert.That(flash.transform.localPosition.y, Is.GreaterThan(0.5f));
                Assert.That(flash.startWidth, Is.GreaterThanOrEqualTo(0.1f));
                Assert.That(
                    flash.GetPosition(0),
                    Is.EqualTo(flash.GetPosition(flash.positionCount - 1)),
                    "The impact should use a closed burst silhouette instead of a hidden short line.");

                view.RestoreVisualState();
                Assert.That(flash.enabled, Is.False);
            }
            finally
            {
                Object.DestroyImmediate(root);
            }

            yield return null;
        }

        [Test]
        public void Hud_GroupDelayShowsOnlyNextBatchWithoutTypeText()
        {
            GameObject root = new GameObject("GroupDelayHudFixture");
            try
            {
                BattleHudPresenter hud = root.AddComponent<BattleHudPresenter>();
                ConfigureHud(hud, root.transform);
                BattleRules rules = CreateGroupDelayRules();
                BattleSession session = new BattleSession(rules);
                var input = root.AddComponent<DeploymentInputController>();
                hud.Bind(session, input);

                session.State.IsGroupDelayActive = true;
                session.State.RemainingGroupDelayTicks = 45;
                InvokeRefresh(hud);

                Text detail = GetField<Text>(hud, "waveDetailLabel");
                Assert.That(detail.text, Is.EqualTo("下一批 1.5s"));
                Assert.That(detail.text, Does.Not.Contain("漂游者"));
                Assert.That(detail.text, Does.Not.Contain("突进者"));
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        [Test]
        public void RusherPrefab_ContainsEnemyViewVisualRootAndRushEffectRoot()
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(
                "Assets/Bastion/Art/Prefabs/Prototype/PFB_Enemy_Rusher.prefab");
            Assert.That(prefab, Is.Not.Null);
            Assert.That(prefab.GetComponent<EnemyView>(), Is.Not.Null);
            RusherEffectView effect = prefab.GetComponent<RusherEffectView>();
            Assert.That(effect, Is.Not.Null);
            Assert.That(effect.TrailRenderer, Is.Not.Null);
            Assert.That(effect.FlashRenderer, Is.Not.Null);
            Assert.That(effect.TrailMaterial, Is.Not.Null);
            Assert.That(effect.ImpactMaterial, Is.Not.Null);
            Transform visual = prefab.transform.Find("VisualRoot");
            Assert.That(visual, Is.Not.Null);
            Transform effectRoot = visual.Find("RushEffectRoot");
            Assert.That(effectRoot, Is.Not.Null);
            Assert.That(effect.TrailRenderer.transform.IsChildOf(effectRoot), Is.True);
            Assert.That(effect.FlashRenderer.transform.IsChildOf(effectRoot), Is.True);
            Renderer bodyRenderer = visual.GetComponentInChildren<Renderer>(true);
            Assert.That(bodyRenderer, Is.Not.Null);
            Assert.That(bodyRenderer.sharedMaterials.Length, Is.GreaterThanOrEqualTo(3));
            Assert.That(bodyRenderer.sharedMaterials[1], Is.Not.Null);
            Assert.That(
                bodyRenderer.sharedMaterials[1].name,
                Is.EqualTo("MAT_RusherArmor"),
                "The Rusher needs an authored warm armor accent that remains readable without its effects.");
            Material armor = bodyRenderer.sharedMaterials[1];
            Color armorColor = armor.GetColor("_BaseColor");
            Color armorEmission = armor.GetColor("_EmissionColor");
            Assert.That(armorColor.r, Is.InRange(0.35f, 0.65f));
            Assert.That(armorColor.g, Is.LessThanOrEqualTo(0.12f));
            Assert.That(armorColor.b, Is.LessThanOrEqualTo(0.08f));
            Assert.That(
                armorEmission.maxColorComponent,
                Is.LessThanOrEqualTo(0.15f),
                "The enemy armor must stay darker than Pathfinder instead of glowing orange across the whole body.");
        }

        [Test]
        public void Installer_RejectsIncompleteRusherPrefabContract()
        {
            var prefab = new GameObject("IncompleteRusherPrefab");
            try
            {
                prefab.AddComponent<EnemyView>();
                Assert.That(BattlePrototypeInstaller.HasValidRusherPrefabContract(prefab), Is.False);
            }
            finally
            {
                Object.DestroyImmediate(prefab);
            }
        }

        [Test]
        public void EnemyView_DoesNotAddRusherEffectViewAtRuntime()
        {
            var root = new GameObject("EnemyViewNoAddTest");
            try
            {
                EnemyView view = root.AddComponent<EnemyView>();
                view.Bind(CreateRusherEnemy(), 0f);
                Assert.That(root.GetComponent<RusherEffectView>(), Is.Null);
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        [Test]
        public void RusherEffectView_PresentationScaleMultiplier_MapsFastToDoubleAndTacticalToHalf()
        {
            var runnerObject = new GameObject("ScaleRunner");
            try
            {
                BattleRunner runner = runnerObject.AddComponent<BattleRunner>();
                runner.Initialize(30);
                MethodInfo method = typeof(RusherEffectView).GetMethod(
                    "PresentationScaleMultiplier",
                    BindingFlags.Static | BindingFlags.NonPublic);
                Assert.That(method, Is.Not.Null);

                runner.SetScale(BattleTimeScale.Normal);
                Assert.That((float)method.Invoke(null, new object[] { runner }), Is.EqualTo(1f));
                runner.SetScale(BattleTimeScale.Fast);
                Assert.That((float)method.Invoke(null, new object[] { runner }), Is.EqualTo(2f));
                runner.SetScale(BattleTimeScale.Tactical);
                Assert.That((float)method.Invoke(null, new object[] { runner }), Is.EqualTo(0.5f));
            }
            finally
            {
                Object.DestroyImmediate(runnerObject);
            }
        }

        [Test]
        public void RusherEffectView_PauseFreezesFlashState()
        {
            var root = new GameObject("RusherPauseFreezeTest");
            try
            {
                var visual = new GameObject("VisualRoot");
                visual.transform.SetParent(root.transform, false);
                var effectRoot = new GameObject("RushEffectRoot");
                effectRoot.transform.SetParent(visual.transform, false);
                LineRenderer trail = effectRoot.AddComponent<LineRenderer>();
                var flashObject = new GameObject("RushImpactFlash");
                flashObject.transform.SetParent(effectRoot.transform, false);
                LineRenderer flash = flashObject.AddComponent<LineRenderer>();
                Material material = new Material(Shader.Find("Sprites/Default"));
                RusherEffectView view = root.AddComponent<RusherEffectView>();
                SetField(view, "trailRenderer", trail);
                SetField(view, "flashRenderer", flash);
                SetField(view, "trailMaterial", material);
                SetField(view, "impactMaterial", material);

                var runnerObject = new GameObject("PauseRunner");
                BattleRunner runner = runnerObject.AddComponent<BattleRunner>();
                runner.Initialize(30);
                runner.SetPaused(true);
                view.Bind(CreateRusherEnemy(), 0f, runner, material, material);
                view.PresentImpact(40);
                view.RefreshState();

                FieldInfo elapsedField = typeof(RusherEffectView).GetField(
                    "_flashElapsed", BindingFlags.Instance | BindingFlags.NonPublic);
                Assert.That(elapsedField, Is.Not.Null);
                Assert.That((float)elapsedField.GetValue(view), Is.EqualTo(0f));
                Assert.That(flash.enabled, Is.True);

                Object.DestroyImmediate(runnerObject);
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        [Test]
        public void RusherEffectView_MaterialPropertyBlockRestoresAuthoredState()
        {
            var root = new GameObject("RusherBlockRestoreTest");
            try
            {
                var visual = new GameObject("VisualRoot");
                visual.transform.SetParent(root.transform, false);
                var effectRoot = new GameObject("RushEffectRoot");
                effectRoot.transform.SetParent(visual.transform, false);
                LineRenderer trail = effectRoot.AddComponent<LineRenderer>();
                var flashObject = new GameObject("RushImpactFlash");
                flashObject.transform.SetParent(effectRoot.transform, false);
                LineRenderer flash = flashObject.AddComponent<LineRenderer>();
                Material material = new Material(Shader.Find("Sprites/Default"));
                int colorId = Shader.PropertyToID("_Color");
                var authoredBlock = new MaterialPropertyBlock();
                authoredBlock.SetColor(colorId, new Color(1f, 0f, 0f, 1f));
                flash.sharedMaterial = material;
                flash.SetPropertyBlock(authoredBlock, 0);

                RusherEffectView view = root.AddComponent<RusherEffectView>();
                SetField(view, "trailRenderer", trail);
                SetField(view, "flashRenderer", flash);
                SetField(view, "trailMaterial", material);
                SetField(view, "impactMaterial", material);
                view.Bind(CreateRusherEnemy(), 0f, null, material, material);
                view.PresentImpact(40);
                view.RefreshState();

                var active = new MaterialPropertyBlock();
                flash.GetPropertyBlock(active, 0);
                Assert.That(
                    active.GetColor(colorId),
                    Is.Not.EqualTo(new Color(1f, 0f, 0f, 1f)),
                    "Impact feedback must override the indexed material slot while it is active.");

                view.RestoreVisualState();

                var restored = new MaterialPropertyBlock();
                flash.GetPropertyBlock(restored, 0);
                Assert.That(restored.GetColor(colorId), Is.EqualTo(new Color(1f, 0f, 0f, 1f)));
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        private static BattleEnemy CreateRusherEnemy()
        {
            var path = new BattlePath("rusher-view", new[]
            {
                PathNode.Move(new Float2(0f, 0f)),
                PathNode.Move(new Float2(1f, 0f))
            });
            var runtime = new EnemyRuntimeState(path, 1.5f);
            return new BattleEnemy(0, 0, runtime, 120, EnemyKind.Rusher);
        }

        private static BattleRules CreateGroupDelayRules()
        {
            LevelDefinitionAsset asset = AssetDatabase.LoadAssetAtPath<LevelDefinitionAsset>(
                "Assets/Bastion/Tests/Fixtures/Levels/Level_Phase2K_Small.asset");
            Assert.That(asset, Is.Not.Null);
            LevelDefinitionData data = asset.ToData();
            LevelValidationResult validation = LevelDefinitionValidator.Validate(
                data, System.Array.Empty<string>());
            BattleMapDefinition map = LevelDefinitionCompiler.Compile(data, validation);
            return new BattleRules(
                map,
                new[]
                {
                    new WaveDefinition(new[]
                    {
                        new SpawnGroupDefinition(EnemyKind.Drifter, 1, 30, 0),
                        new SpawnGroupDefinition(EnemyKind.Rusher, 1, 30, 45)
                    }, 0)
                },
                0,
                0);
        }

        private static void ConfigureHud(BattleHudPresenter hud, Transform parent)
        {
            SetField(hud, "lifeLabel", CreateText("Life", parent));
            SetField(hud, "progressLabel", CreateText("Progress", parent));
            SetField(hud, "commandPointsLabel", CreateText("CP", parent));
            SetField(hud, "deploymentCostLabel", CreateText("Cost", parent));
            SetField(hud, "cardStatusLabel", CreateText("CardStatus", parent));
            SetField(hud, "cardButton", CreateButton("Card", parent));
            SetField(hud, "retreatButton", CreateButton("Retreat", parent));
            SetField(hud, "closeDetailButton", CreateButton("CloseDetail", parent));
            SetField(hud, "dismissDetailButton", CreateButton("DismissDetail", parent));
            SetField(hud, "operatorDetail", new GameObject("OperatorDetail"));
            SetField(hud, "cardSelection", new GameObject("CardSelection"));
            SetField(hud, "detailNameLabel", CreateText("DetailName", parent));
            SetField(hud, "detailStatusLabel", CreateText("DetailStatus", parent));
            SetField(hud, "detailCostLabel", CreateText("DetailCost", parent));
            SetField(hud, "detailHitPointsLabel", CreateText("DetailHP", parent));
            SetField(hud, "detailHitPointsFill", CreateImage("DetailHPFill", parent));
            SetField(hud, "detailSkillNameLabel", CreateText("SkillName", parent));
            SetField(hud, "detailSkillStatusLabel", CreateText("SkillStatus", parent));
            SetField(hud, "detailSkillProgressFill", CreateImage("SkillFill", parent));
            SetField(hud, "detailSkillButton", CreateButton("Skill", parent));

            Transform hudRoot = new GameObject("HUD").transform;
            hudRoot.SetParent(parent, false);
            Transform waveRoot = new GameObject("WaveStatus").transform;
            waveRoot.SetParent(hudRoot, false);
            SetField(hud, "waveTitleLabel", CreateText("WaveTitle", waveRoot));
            SetField(hud, "waveDetailLabel", CreateText("WaveDetail", waveRoot));
            SetField(hud, "waveSegments", new[]
            {
                CreateImage("WaveSegment_1", waveRoot),
                CreateImage("WaveSegment_2", waveRoot),
                CreateImage("WaveSegment_3", waveRoot)
            });
        }

        private static Text CreateText(string name, Transform parent)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            return go.AddComponent<Text>();
        }

        private static Button CreateButton(string name, Transform parent)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            return go.AddComponent<Button>();
        }

        private static Image CreateImage(string name, Transform parent)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            return go.AddComponent<Image>();
        }

        private static void InvokeRefresh(BattleHudPresenter hud)
        {
            MethodInfo method = typeof(BattleHudPresenter).GetMethod(
                "Refresh", BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.That(method, Is.Not.Null);
            method.Invoke(hud, null);
        }

        private static void SetField(object target, string name, object value)
        {
            FieldInfo field = target.GetType().GetField(
                name, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.That(field, Is.Not.Null, "Missing field " + name);
            field.SetValue(target, value);
        }

        private static T GetField<T>(object target, string name)
        {
            FieldInfo field = target.GetType().GetField(
                name, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.That(field, Is.Not.Null, "Missing field " + name);
            return (T)field.GetValue(target);
        }
    }
}
