using System.Collections;
using System.Reflection;
using Bastion.Core.Math;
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

                BattleEnemy enemy = CreateRusherEnemy();
                enemy.ChargeTicks = 90;
                enemy.DomainMoveSpeed = 3f;
                Material material = new Material(Shader.Find("Sprites/Default"));
                RusherEffectView view = root.AddComponent<RusherEffectView>();
                view.Bind(enemy, 0f, null, material, material);
                view.RefreshState();

                Assert.That(visual.transform.localRotation, Is.Not.EqualTo(authoredRotation));
                TrailRenderer trail = effectRoot.GetComponentInChildren<TrailRenderer>(true);
                Assert.That(trail, Is.Not.Null);
                Assert.That(trail.emitting, Is.True);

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
                Material material = new Material(Shader.Find("Sprites/Default"));
                RusherEffectView view = root.AddComponent<RusherEffectView>();
                view.Bind(CreateRusherEnemy(), 0f, null, material, material);

                view.PresentImpact(40);

                Transform flash = effectRoot.transform.Find("RushImpactFlash");
                Assert.That(flash, Is.Not.Null);
                Assert.That(flash.gameObject.activeSelf, Is.True);

                view.RestoreVisualState();
                Assert.That(flash.gameObject.activeSelf, Is.False);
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
            Transform visual = prefab.transform.Find("VisualRoot");
            Assert.That(visual, Is.Not.Null);
            Assert.That(visual.Find("RushEffectRoot"), Is.Not.Null);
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
