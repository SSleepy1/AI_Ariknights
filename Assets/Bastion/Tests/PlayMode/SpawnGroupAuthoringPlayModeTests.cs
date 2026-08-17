using System;
using System.Collections;
using System.Linq;
using System.Reflection;
using Bastion.Core.Grid;
using Bastion.Core.Time;
using Bastion.Gameplay.Battle;
using Bastion.Gameplay.Enemies;
using Bastion.Gameplay.Levels;
using Bastion.Runtime.Battle;
using Bastion.Runtime.Enemies;
using Bastion.Runtime.Levels;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace Bastion.Tests.PlayMode
{
    public sealed class SpawnGroupAuthoringPlayModeTests
    {
        [Test]
        public void SavedPhase2MAsset_LoadsValidatesAndCompilesOrderedGroups()
        {
            const string path = "Assets/Bastion/Tests/Fixtures/Levels/Level_Phase2M_RusherGroups.asset";
            LevelDefinitionAsset asset = AssetDatabase.LoadAssetAtPath<LevelDefinitionAsset>(path);
            Assert.That(asset, Is.Not.Null);

            LevelDefinitionData data = asset.ToData();
            LevelValidationResult validation = LevelDefinitionValidator.Validate(
                data, System.Array.Empty<string>());
            Assert.That(validation.HasErrors, Is.False,
                () => string.Join("; ", validation.Errors));

            BattleRules rules = LevelDefinitionCompiler.CompileRules(data, validation);
            Assert.That(rules.Waves.Count, Is.EqualTo(2));
            Assert.That(rules.Waves[0].SpawnGroups.Count, Is.EqualTo(1));
            Assert.That(rules.Waves[0].SpawnGroups[0].EnemyKind, Is.EqualTo(EnemyKind.Drifter));
            Assert.That(rules.Waves[1].SpawnGroups.Count, Is.EqualTo(2));
            Assert.That(rules.Waves[1].SpawnGroups[0].EnemyKind, Is.EqualTo(EnemyKind.Drifter));
            Assert.That(rules.Waves[1].SpawnGroups[0].DelayAfterPreviousGroupTicks, Is.Zero);
            Assert.That(rules.Waves[1].SpawnGroups[1].EnemyKind, Is.EqualTo(EnemyKind.Rusher));
            Assert.That(rules.Waves[1].SpawnGroups[1].DelayAfterPreviousGroupTicks, Is.EqualTo(30));
        }

        [UnityTest]
        public IEnumerator SavedPhase2MAsset_RealInstallerRunsRusherImpactVerticalSlice()
        {
            const string path =
                "Assets/Bastion/Tests/Fixtures/Levels/Level_Phase2M_RusherGroups.asset";
            LevelDefinitionAsset asset = AssetDatabase.LoadAssetAtPath<LevelDefinitionAsset>(path);
            Assert.That(asset, Is.Not.Null);

            GameObject root = new GameObject("Phase2MRusherInstallerFixture");
            GameObject ui = new GameObject("Phase2MRusherInstallerUi");
            root.SetActive(false);
            ui.SetActive(false);
            BattleRunner runner = null;
            Action<long, double> observer = null;
            try
            {
                BattlePrototypeInstaller installer = root.AddComponent<BattlePrototypeInstaller>();
                ConfigureInstaller(installer, asset, root.transform, ui);

                ui.SetActive(true);
                root.SetActive(true);
                yield return null;

                Assert.That(installer.enabled, Is.True);
                BattleSession session = GetField<BattleSession>(installer, "_session");
                runner = GetField<BattleRunner>(installer, "_runner");
                Assert.That(session, Is.Not.Null);
                Assert.That(runner, Is.Not.Null);
                Assert.That(installer.TryDeployForTests(
                    new GridCoord(6, 1), GridDirection.East), Is.True,
                    "The saved Phase 2M map must provide a late-route blocking cell.");

                bool observedGroupDelay = false;
                bool observedHighCharge = false;
                bool observedBlock = false;
                bool observedImpact = false;
                bool observedNormalFollowUp = false;
                long blockTick = -1;
                long impactTick = -1;
                int hitPointsAtBlock = -1;
                int hitPointsAfterImpact = -1;
                int lowestPathfinderHitPoints = int.MaxValue;

                observer = (_, __) =>
                {
                    observedGroupDelay |= session.State.IsGroupDelayActive &&
                        session.State.CurrentWaveIndex == 1;
                    lowestPathfinderHitPoints = Math.Min(
                        lowestPathfinderHitPoints, session.State.Pathfinder.HitPoints);
                    BattleEnemy rusher = session.State.Enemies.FirstOrDefault(
                        enemy => enemy.EnemyKind == EnemyKind.Rusher);
                    if (rusher == null)
                        return;

                    observedHighCharge |= rusher.ChargeTicks >= 75;
                    if (!observedBlock && observedHighCharge && rusher.IsBlocked)
                    {
                        observedBlock = true;
                        blockTick = session.State.CurrentTick;
                        hitPointsAtBlock = session.State.Pathfinder.HitPoints;
                    }
                    else if (observedBlock && !observedImpact &&
                             session.State.Pathfinder.HitPoints < hitPointsAtBlock)
                    {
                        observedImpact = true;
                        impactTick = session.State.CurrentTick;
                        hitPointsAfterImpact = session.State.Pathfinder.HitPoints;
                    }

                    if (observedImpact &&
                        session.State.Pathfinder.HitPoints <= hitPointsAfterImpact - 20)
                    {
                        observedNormalFollowUp = true;
                    }
                };
                runner.Tick += observer;
                runner.SetScale(BattleTimeScale.Fast);

                float deadline = Time.realtimeSinceStartup + 25f;
                while (session.State.Outcome == BattleOutcome.Running &&
                       Time.realtimeSinceStartup < deadline)
                {
                    yield return null;
                }

                Assert.That(session.State.Outcome, Is.EqualTo(BattleOutcome.Victory),
                    Describe(session));
                CollectionAssert.AreEqual(
                    new[] { EnemyKind.Drifter, EnemyKind.Drifter, EnemyKind.Rusher },
                    session.State.Enemies.OrderBy(enemy => enemy.Sequence)
                        .Select(enemy => enemy.EnemyKind).ToArray());
                Assert.That(observedGroupDelay, Is.True, Describe(session));
                Assert.That(observedHighCharge, Is.True, Describe(session));
                Assert.That(observedBlock, Is.True, Describe(session));
                Assert.That(observedImpact, Is.True, Describe(session));
                Assert.That(impactTick, Is.EqualTo(blockTick + 1));
                Assert.That(hitPointsAtBlock - hitPointsAfterImpact, Is.EqualTo(40));
                Assert.That(observedNormalFollowUp, Is.True,
                    $"impactHp={hitPointsAfterImpact}, lowestHp={lowestPathfinderHitPoints}");
            }
            finally
            {
                if (runner != null && observer != null)
                    runner.Tick -= observer;
                root.SetActive(false);
                ui.SetActive(false);
                Object.DestroyImmediate(root);
                Object.DestroyImmediate(ui);
            }
        }

        private static void ConfigureInstaller(
            BattlePrototypeInstaller installer,
            LevelDefinitionAsset asset,
            Transform root,
            GameObject ui)
        {
            SetField(installer, "levelDefinition", asset);
            SetField(installer, "enemyRoot", CreateChild("EnemyRoot", root).transform);
            SetField(installer, "agentRoot", CreateChild("AgentRoot", root).transform);
            SetField(installer, "drifterPrefab", AssetDatabase.LoadAssetAtPath<GameObject>(
                "Assets/Bastion/Art/Prefabs/Prototype/PFB_Enemy_Drifter.prefab"));
            SetField(installer, "rusherPrefab", AssetDatabase.LoadAssetAtPath<GameObject>(
                "Assets/Bastion/Art/Prefabs/Prototype/PFB_Enemy_Rusher.prefab"));
            SetField(installer, "rusherTrailMaterial", AssetDatabase.LoadAssetAtPath<Material>(
                "Assets/Bastion/Art/Materials/Prototype/MAT_RusherTrail.mat"));
            SetField(installer, "rusherImpactMaterial", AssetDatabase.LoadAssetAtPath<Material>(
                "Assets/Bastion/Art/Materials/Prototype/MAT_RusherImpact.mat"));
            SetField(installer, "pathfinderPrefab", CreateChild("PathfinderPrefab", root));
            SetField(installer, "worldY", 0.2f);

            DeploymentInputController input = ui.AddComponent<DeploymentInputController>();
            BattleHudPresenter hud = ui.AddComponent<BattleHudPresenter>();
            ConfigureHud(hud, ui.transform);
            ConfigureInput(input, ui.transform);
            Camera camera = new GameObject("Phase2MCamera").AddComponent<Camera>();
            camera.transform.SetParent(ui.transform, false);
            SetField(installer, "hud", hud);
            SetField(installer, "deploymentInput", input);
            SetField(installer, "battleCamera", camera);
            SetField(installer, "controls", CreateConfiguredControls(ui));
            SetField(installer, "routeTelegraph", CreateConfiguredRouteTelegraph(root));
        }

        private static void ConfigureInput(DeploymentInputController input, Transform parent)
        {
            Camera camera = new GameObject("InputCamera").AddComponent<Camera>();
            camera.transform.SetParent(parent, false);
            SetField(input, "battleCamera", camera);
            SetField(input, "tileButton", CreateButton("Tile", parent));
            SetField(input, "directionButtons", new[]
            {
                CreateButton("North", parent), CreateButton("East", parent),
                CreateButton("South", parent), CreateButton("West", parent)
            });
            SetField(input, "deploymentTile", CreateChild("DeploymentTile", parent).transform);
            SetField(input, "highlight", CreateChild("Highlight", parent));
            SetField(input, "rangePreviews", new[]
                { CreateChild("Range0", parent), CreateChild("Range1", parent) });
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
            SetField(hud, "operatorDetail", CreateChild("OperatorDetail", parent));
            SetField(hud, "cardSelection", CreateChild("CardSelection", parent));
            SetField(hud, "detailNameLabel", CreateText("DetailName", parent));
            SetField(hud, "detailStatusLabel", CreateText("DetailStatus", parent));
            SetField(hud, "detailCostLabel", CreateText("DetailCost", parent));
            SetField(hud, "detailHitPointsLabel", CreateText("DetailHP", parent));
            SetField(hud, "detailHitPointsFill", CreateImage("DetailHPFill", parent));
            SetField(hud, "detailSkillNameLabel", CreateText("SkillName", parent));
            SetField(hud, "detailSkillStatusLabel", CreateText("SkillStatus", parent));
            SetField(hud, "detailSkillProgressFill", CreateImage("SkillFill", parent));
            SetField(hud, "detailSkillButton", CreateButton("Skill", parent));

            Transform hudRoot = CreateChild("HUD", parent).transform;
            Transform waveRoot = CreateChild("WaveStatus", hudRoot).transform;
            SetField(hud, "waveTitleLabel", CreateText("WaveTitle", waveRoot));
            SetField(hud, "waveDetailLabel", CreateText("WaveDetail", waveRoot));
            SetField(hud, "waveSegments", new[]
            {
                CreateImage("WaveSegment_1", waveRoot),
                CreateImage("WaveSegment_2", waveRoot),
                CreateImage("WaveSegment_3", waveRoot)
            });
        }

        private static BattleControlPresenter CreateConfiguredControls(GameObject host)
        {
            BattleControlPresenter controls = host.AddComponent<BattleControlPresenter>();
            Transform parent = host.transform;
            SetField(controls, "pauseButton", CreateButton("Pause", parent));
            SetField(controls, "normalButton", CreateButton("Normal", parent));
            SetField(controls, "fastButton", CreateButton("Fast", parent));
            SetField(controls, "normalSelection", CreateChild("NormalSelection", parent));
            SetField(controls, "fastSelection", CreateChild("FastSelection", parent));
            SetField(controls, "pauseOverlay", CreateChild("PauseOverlay", parent));
            SetField(controls, "pauseMenu", CreateChild("PauseMenu", parent));
            SetField(controls, "retryConfirmation", CreateChild("RetryConfirmation", parent));
            SetField(controls, "resumeButton", CreateButton("Resume", parent));
            SetField(controls, "openRetryButton", CreateButton("OpenRetry", parent));
            SetField(controls, "backButton", CreateButton("Back", parent));
            SetField(controls, "confirmRetryButton", CreateButton("ConfirmRetry", parent));
            SetField(controls, "outcomeShade", CreateChild("OutcomeShade", parent));
            SetField(controls, "outcomePanel", CreateChild("OutcomePanel", parent));
            SetField(controls, "outcomeTitleLabel", CreateText("OutcomeTitle", parent));
            SetField(controls, "outcomeLifeLabel", CreateText("OutcomeLife", parent));
            SetField(controls, "outcomeProgressLabel", CreateText("OutcomeProgress", parent));
            SetField(controls, "againButton", CreateButton("Again", parent));
            return controls;
        }

        private static RouteTelegraphView CreateConfiguredRouteTelegraph(Transform parent)
        {
            GameObject routeObject = new GameObject("RouteTelegraph");
            routeObject.transform.SetParent(parent, false);
            RouteTelegraphView view = routeObject.AddComponent<RouteTelegraphView>();
            SetField(view, "baseLineRenderer", CreateLine("Base", routeObject.transform));
            SetField(view, "pulseLineRenderer", CreateLine("Pulse", routeObject.transform));
            return view;
        }

        private static LineRenderer CreateLine(string name, Transform parent)
        {
            GameObject lineObject = new GameObject(name);
            lineObject.transform.SetParent(parent, false);
            LineRenderer line = lineObject.AddComponent<LineRenderer>();
            line.useWorldSpace = true;
            return line;
        }

        private static Button CreateButton(string name, Transform parent)
        {
            Button button = new GameObject(name, typeof(RectTransform),
                typeof(CanvasRenderer), typeof(Image), typeof(Button)).GetComponent<Button>();
            button.transform.SetParent(parent, false);
            return button;
        }

        private static Text CreateText(string name, Transform parent)
        {
            Text text = new GameObject(name, typeof(RectTransform),
                typeof(CanvasRenderer), typeof(Text)).GetComponent<Text>();
            text.transform.SetParent(parent, false);
            return text;
        }

        private static Image CreateImage(string name, Transform parent)
        {
            Image image = new GameObject(name, typeof(RectTransform),
                typeof(CanvasRenderer), typeof(Image)).GetComponent<Image>();
            image.transform.SetParent(parent, false);
            return image;
        }

        private static GameObject CreateChild(string name, Transform parent)
        {
            var child = new GameObject(name);
            child.transform.SetParent(parent, false);
            return child;
        }

        private static void SetField<T>(object target, string name, T value)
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

        private static string Describe(BattleSession session) =>
            $"tick={session.State.CurrentTick}, outcome={session.State.Outcome}, " +
            $"phase={session.State.WavePhase}, wave={session.State.CurrentWaveIndex}, " +
            $"spawned={session.State.SpawnedEnemyCount}, settled={session.State.SettledEnemyCount}, " +
            $"life={session.State.Life}, pathfinderHp={session.State.Pathfinder.HitPoints}";
    }
}
