using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using Bastion.Core.Grid;
using Bastion.Core.Time;
using Bastion.Gameplay.Battle;
using Bastion.Gameplay.Levels;
using Bastion.Runtime.Battle;
using Bastion.Runtime.Enemies;
using Bastion.Runtime.Levels;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace Bastion.Tests.PlayMode
{
    public sealed class WaveAuthoringPlayModeTests
    {
        private const string TwoWaveFixturePath =
            "Assets/Bastion/Tests/Fixtures/Levels/Level_Phase2L_TwoWave.asset";

        [Test]
        public void SavedTwoWaveAsset_LoadsWithExactOrderedTickValues()
        {
            LevelDefinitionAsset asset = LoadSavedAsset(TwoWaveFixturePath);
            Assert.That(asset, Is.Not.Null);
            IReadOnlyList<LevelWaveData> waves = asset.ToData().Waves;

            Assert.That(waves.Count, Is.EqualTo(2));
            Assert.That(waves[0].StartDelayTicks, Is.EqualTo(30));
            Assert.That(waves[0].EnemyCount, Is.EqualTo(1));
            Assert.That(waves[0].SpawnIntervalTicks, Is.EqualTo(15));
            Assert.That(waves[1].StartDelayTicks, Is.EqualTo(0));
            Assert.That(waves[1].EnemyCount, Is.EqualTo(1));
            Assert.That(waves[1].SpawnIntervalTicks, Is.EqualTo(15));
        }

        [UnityTest]
        public IEnumerator SavedTwoWaveAsset_RealInstallerChainSpawnsTwoEnemiesAndWins()
        {
            LevelDefinitionAsset savedAsset = LoadSavedAsset(TwoWaveFixturePath);
            Assert.That(savedAsset, Is.Not.Null);

            GameObject root = new GameObject("SavedTwoWaveInstallerFixture");
            root.SetActive(false);
            BattlePrototypeInstaller installer = root.AddComponent<BattlePrototypeInstaller>();
            SetField(installer, "levelDefinition", savedAsset);
            SetField(installer, "enemyRoot", new GameObject("EnemyRoot").transform);
            SetField(installer, "agentRoot", new GameObject("AgentRoot").transform);
            SetField(installer, "drifterPrefab", new GameObject("DrifterPrefab"));
            SetField(installer, "pathfinderPrefab", new GameObject("PathfinderPrefab"));
            SetField(installer, "worldY", 0.2f);

            GameObject ui = new GameObject("SavedTwoWaveInstallerUi");
            ui.SetActive(false);
            DeploymentInputController input = ui.AddComponent<DeploymentInputController>();
            BattleHudPresenter hud = ui.AddComponent<BattleHudPresenter>();
            ConfigureHud(hud, ui.transform);
            ConfigureInput(input, ui.transform);
            Camera camera = new GameObject("SavedTwoWaveCamera").AddComponent<Camera>();
            camera.transform.SetParent(ui.transform, false);
            SetField(installer, "hud", hud);
            SetField(installer, "deploymentInput", input);
            SetField(installer, "battleCamera", camera);
            SetField(installer, "controls", CreateConfiguredControls(ui));
            SetField(installer, "routeTelegraph", CreateConfiguredRouteTelegraph(root.transform));

            try
            {
                ui.SetActive(true);
                root.SetActive(true);
                yield return null;

                Assert.That(installer.enabled, Is.True);
                BattleSession session = GetField<BattleSession>(installer, "_session");
                Assert.That(session.Rules.Waves.Count, Is.EqualTo(2));
                Assert.That(session.Rules.EnemyCount, Is.EqualTo(2));
                Assert.That(session.Rules.Waves[0].StartDelayTicks, Is.EqualTo(30));
                Assert.That(session.Rules.Waves[1].StartDelayTicks, Is.EqualTo(0));
                Assert.That(session.Rules.Map.Id, Is.EqualTo(savedAsset.ToData().Id));

                BattleRunner runner = GetField<BattleRunner>(installer, "_runner");
                runner.SetScale(BattleTimeScale.Fast);
                float deadline = Time.realtimeSinceStartup + 20f;
                while (session.State.Outcome == BattleOutcome.Running &&
                       Time.realtimeSinceStartup < deadline)
                {
                    yield return null;
                }

                Assert.That(session.State.Outcome, Is.EqualTo(BattleOutcome.Victory), Describe(session));
                Assert.That(session.State.SpawnedEnemyCount, Is.EqualTo(2));
                Assert.That(session.State.SettledEnemyCount, Is.EqualTo(2));
                Assert.That(session.State.WavePhase, Is.EqualTo(WavePhase.Completed));
            }
            finally
            {
                root.SetActive(false);
                ui.SetActive(false);
                Object.DestroyImmediate(root);
                Object.DestroyImmediate(ui);
            }
        }

        private static LevelDefinitionAsset LoadSavedAsset(string path)
        {
            Type databaseType = Type.GetType("UnityEditor.AssetDatabase, UnityEditor") ??
                                Type.GetType("UnityEditor.AssetDatabase");
            Assert.That(databaseType, Is.Not.Null, "PlayMode reflection must find UnityEditor.AssetDatabase.");
            MethodInfo load = databaseType.GetMethod(
                "LoadAssetAtPath",
                BindingFlags.Public | BindingFlags.Static,
                null,
                new[] { typeof(string) },
                null);
            Assert.That(load, Is.Not.Null);
            MethodInfo generic = load.MakeGenericMethod(typeof(LevelDefinitionAsset));
            return (LevelDefinitionAsset)generic.Invoke(null, new object[] { path });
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
            SetField(input, "deploymentTile", new GameObject("DeploymentTile").transform);
            SetField(input, "highlight", new GameObject("Highlight"));
            SetField(input, "rangePreviews", new[]
                { new GameObject("Range0"), new GameObject("Range1") });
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

        private static BattleControlPresenter CreateConfiguredControls(GameObject host)
        {
            BattleControlPresenter controls = host.AddComponent<BattleControlPresenter>();
            Transform parent = host.transform;
            SetField(controls, "pauseButton", CreateButton("Pause", parent));
            SetField(controls, "normalButton", CreateButton("Normal", parent));
            SetField(controls, "fastButton", CreateButton("Fast", parent));
            SetField(controls, "normalSelection", new GameObject("NormalSelection"));
            SetField(controls, "fastSelection", new GameObject("FastSelection"));
            SetField(controls, "pauseOverlay", new GameObject("PauseOverlay"));
            SetField(controls, "pauseMenu", new GameObject("PauseMenu"));
            SetField(controls, "retryConfirmation", new GameObject("RetryConfirmation"));
            SetField(controls, "resumeButton", CreateButton("Resume", parent));
            SetField(controls, "openRetryButton", CreateButton("OpenRetry", parent));
            SetField(controls, "backButton", CreateButton("Back", parent));
            SetField(controls, "confirmRetryButton", CreateButton("ConfirmRetry", parent));
            SetField(controls, "outcomeShade", new GameObject("OutcomeShade"));
            SetField(controls, "outcomePanel", new GameObject("OutcomePanel"));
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

        private static void SetField<T>(object target, string name, T value)
        {
            target.GetType().GetField(name,
                BindingFlags.Instance | BindingFlags.NonPublic).SetValue(target, value);
        }

        private static T GetField<T>(object target, string name)
        {
            return (T)target.GetType().GetField(name,
                BindingFlags.Instance | BindingFlags.NonPublic).GetValue(target);
        }

        private static string Describe(BattleSession session) =>
            $"tick={session.State.CurrentTick}, phase={session.State.WavePhase}, " +
            $"wave={session.State.CurrentWaveIndex}, spawned={session.State.SpawnedEnemyCount}, " +
            $"settled={session.State.SettledEnemyCount}, life={session.State.Life}, " +
            $"outcome={session.State.Outcome}";
    }
}
