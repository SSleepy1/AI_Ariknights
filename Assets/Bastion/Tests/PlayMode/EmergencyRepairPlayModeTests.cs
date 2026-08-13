using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using Bastion.Core.Grid;
using Bastion.Core.Math;
using Bastion.Core.Time;
using Bastion.Gameplay.Battle;
using Bastion.Gameplay.Pathing;
using Bastion.Runtime.Battle;
using Bastion.Runtime.Enemies;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace Bastion.Tests.PlayMode
{
    public sealed class EmergencyRepairPlayModeTests
    {
        [UnityTest]
        public IEnumerator DetailSkillStrip_ShowsStateAndQueuesHealingForTheNextTick()
        {
            BattleSession session = CreateSession();
            HudFixture fixture = CreateHudFixture(session);

            try
            {
                yield return null;
                fixture.Hud.ToggleOperatorDetail();
                Refresh(fixture.Hud);
                Assert.That(fixture.SkillName.text, Is.EqualTo("应急修复"));
                Assert.That(fixture.SkillStatus.text, Is.EqualTo("部署后充能"));
                Assert.That(fixture.SkillButton.interactable, Is.False);

                Assert.That(session.TryQueueDeploy(session.Rules.DeploymentCell, GridDirection.West), Is.True);
                session.Tick();
                Refresh(fixture.Hud);
                Assert.That(fixture.SkillStatus.text, Is.EqualTo("充能中 1%"));
                Assert.That(fixture.SkillProgress.fillAmount, Is.EqualTo(1f / 150f).Within(1e-6f));

                for (int tick = 0; tick < 149; tick++) session.Tick();
                Refresh(fixture.Hud);
                Assert.That(fixture.SkillStatus.text, Is.EqualTo("已准备 / 生命已满"));
                Assert.That(fixture.SkillButton.interactable, Is.False);

                session.State.Pathfinder.TakeDamage(30);
                Refresh(fixture.Hud);
                Assert.That(fixture.SkillStatus.text, Is.EqualTo("已准备"));
                Assert.That(fixture.SkillButton.interactable, Is.True);
                int hitPointsBeforeQueue = session.State.Pathfinder.HitPoints;

                fixture.SkillButton.onClick.Invoke();
                Refresh(fixture.Hud);
                Assert.That(session.HasPendingSkillActivation, Is.True);
                Assert.That(session.State.Pathfinder.HitPoints, Is.EqualTo(hitPointsBeforeQueue));
                Assert.That(fixture.SkillStatus.text, Is.EqualTo("等待生效 / 已提交"));
                Assert.That(fixture.SkillButton.interactable, Is.False);

                session.Tick();
                Refresh(fixture.Hud);
                Assert.That(session.State.Pathfinder.HitPoints, Is.GreaterThan(hitPointsBeforeQueue));
                Assert.That(fixture.SkillStatus.text, Is.EqualTo("修复中 / 3.0s"));
                Assert.That(fixture.SkillProgress.fillAmount, Is.EqualTo(89f / 90f).Within(1e-6f));

                session.State.Pathfinder.TakeDamage(session.State.Pathfinder.HitPoints);
                session.State.Pathfinder.Defeat();
                Refresh(fixture.Hud);
                Assert.That(fixture.SkillStatus.text, Is.EqualTo("技能失效"));
                Assert.That(fixture.SkillButton.interactable, Is.False);
            }
            finally
            {
                fixture.Destroy();
            }
        }

        [UnityTest]
        public IEnumerator PauseClosesDetailBlocksSkillClickAndKeepsAcceptedCommandPending()
        {
            BattleSession session = CreateSession();
            HudFixture fixture = CreateHudFixture(session);
            GameObject runnerObject = new GameObject("EmergencyRepairRunner");
            BattleRunner runner = runnerObject.AddComponent<BattleRunner>();
            runner.Initialize();
            BattleControlPresenter controls = CreateControls(fixture.Root);

            try
            {
                yield return null;
                DeployAndCharge(session);
                session.State.Pathfinder.TakeDamage(10);
                fixture.Hud.ToggleOperatorDetail();
                Refresh(fixture.Hud);
                fixture.SkillButton.onClick.Invoke();
                Assert.That(session.HasPendingSkillActivation, Is.True);

                controls.Bind(runner, session, fixture.Hud.SetInteractionEnabled, () => false);
                GetField<Button>(controls, "pauseButton").onClick.Invoke();
                Refresh(fixture.Hud);
                Assert.That(runner.IsPaused, Is.True);
                Assert.That(fixture.OperatorDetail.activeSelf, Is.False);
                Assert.That(fixture.SkillButton.interactable, Is.False);
                int hpBeforeResume = session.State.Pathfinder.HitPoints;
                Assert.That(session.HasPendingSkillActivation, Is.True);
                Assert.That(session.State.Pathfinder.HitPoints, Is.EqualTo(hpBeforeResume));

                GetField<Button>(controls, "resumeButton").onClick.Invoke();
                Assert.That(runner.IsPaused, Is.False);
                session.Tick();
                Assert.That(session.HasPendingSkillActivation, Is.False);
                Assert.That(session.State.Pathfinder.Skill.Lifecycle,
                    Is.EqualTo(SkillLifecycleState.Active));
            }
            finally
            {
                Object.DestroyImmediate(controls.gameObject);
                Object.DestroyImmediate(runnerObject);
                fixture.Destroy();
            }
        }

        [Test]
        public void Unbind_RemovesSkillButtonListenerWithoutMutatingBattleState()
        {
            BattleSession session = CreateSession();
            HudFixture fixture = CreateHudFixture(session);

            try
            {
                DeployAndCharge(session);
                session.State.Pathfinder.TakeDamage(10);
                fixture.Hud.Unbind();
                fixture.SkillButton.onClick.Invoke();

                Assert.That(session.HasPendingSkillActivation, Is.False);
                Assert.That(session.State.Pathfinder.Skill.Lifecycle,
                    Is.EqualTo(SkillLifecycleState.Ready));
            }
            finally
            {
                fixture.Destroy();
            }
        }

        [UnityTest]
        public IEnumerator PathfinderView_RepairFeedbackUsesVisualRootAndRestoresIndexedBlocks()
        {
            GameObject root = null;
            Material firstMaterial = null;
            Material secondMaterial = null;

            try
            {
                var state = new PathfinderRuntimeState(8, 360);
                state.Deploy(new GridCoord(3, 2), GridDirection.West, 0, 8, 12);
                root = new GameObject("EmergencyRepairPathfinderView");
                Transform visualRoot = new GameObject("VisualRoot").transform;
                visualRoot.SetParent(root.transform, false);
                Vector3 authoredLocalPosition = new Vector3(0.07f, 0.11f, -0.05f);
                visualRoot.localPosition = authoredLocalPosition;
                GameObject mesh = GameObject.CreatePrimitive(PrimitiveType.Cube);
                mesh.transform.SetParent(visualRoot, false);
                Renderer renderer = mesh.GetComponent<Renderer>();
                Shader shader = Shader.Find("Universal Render Pipeline/Lit");
                Assert.That(shader, Is.Not.Null);
                firstMaterial = new Material(shader);
                secondMaterial = new Material(shader);
                renderer.sharedMaterials = new[] { firstMaterial, secondMaterial };

                int baseColorId = Shader.PropertyToID("_BaseColor");
                int smoothnessId = Shader.PropertyToID("_Smoothness");
                Color firstColor = new Color(0.18f, 0.42f, 0.67f, 0.9f);
                Color secondColor = new Color(0.72f, 0.26f, 0.16f, 0.8f);
                SetIndexedBlock(renderer, 0, baseColorId, firstColor, smoothnessId, 0.37f);
                SetIndexedBlock(renderer, 1, baseColorId, secondColor, smoothnessId, 0.61f);

                PathfinderView view = root.AddComponent<PathfinderView>();
                view.Bind(state, 0.2f);
                Vector3 logicalPosition = root.transform.position;
                Quaternion logicalRotation = root.transform.rotation;

                view.PresentRepair();
                Assert.That(view.IsRepairPlaying, Is.True);
                bool observedTeal = false;
                float repairDeadline = Time.realtimeSinceStartup + 0.75f;
                while (view.IsRepairPlaying && Time.realtimeSinceStartup < repairDeadline)
                {
                    yield return null;
                    Assert.That(root.transform.position, Is.EqualTo(logicalPosition));
                    Assert.That(root.transform.rotation, Is.EqualTo(logicalRotation));
                    Assert.That(visualRoot.localPosition, Is.EqualTo(authoredLocalPosition));
                    var displayed = new MaterialPropertyBlock();
                    renderer.GetPropertyBlock(displayed, 0);
                    Color color = displayed.GetColor(baseColorId);
                    observedTeal |= color.g > color.r + 0.2f && color.g > color.b + 0.1f;
                }

                Assert.That(view.IsRepairPlaying, Is.False,
                    $"Repair feedback exceeded its diagnostic deadline; repair={view.IsRepairPlaying}, " +
                    $"damage={view.IsDamagePlaying}, defeat={view.IsDefeatPlaying}.");
                Assert.That(observedTeal, Is.True);
                AssertIndexedBlock(renderer, 0, baseColorId, firstColor, smoothnessId, 0.37f);
                AssertIndexedBlock(renderer, 1, baseColorId, secondColor, smoothnessId, 0.61f);

                view.PresentRepair();
                view.PresentDamage(Vector3.right);
                Assert.That(view.IsRepairPlaying, Is.False);
                Assert.That(view.IsDamagePlaying, Is.True);
                bool observedWhite = false;
                float damageDeadline = Time.realtimeSinceStartup + 0.75f;
                while (view.IsDamagePlaying && Time.realtimeSinceStartup < damageDeadline)
                {
                    yield return null;
                    var displayed = new MaterialPropertyBlock();
                    renderer.GetPropertyBlock(displayed, 0);
                    observedWhite |= MaximumColorChannelDistance(
                        displayed.GetColor(baseColorId), Color.white) <= 0.02f;
                }
                Assert.That(view.IsDamagePlaying, Is.False,
                    $"Damage feedback exceeded its diagnostic deadline; repair={view.IsRepairPlaying}, " +
                    $"damage={view.IsDamagePlaying}, defeat={view.IsDefeatPlaying}.");
                Assert.That(observedWhite, Is.True);
                Assert.That(root.transform.position, Is.EqualTo(logicalPosition));
                Assert.That(root.transform.rotation, Is.EqualTo(logicalRotation));
                Assert.That(visualRoot.localPosition, Is.EqualTo(authoredLocalPosition));
                AssertIndexedBlock(renderer, 0, baseColorId, firstColor, smoothnessId, 0.37f);
                AssertIndexedBlock(renderer, 1, baseColorId, secondColor, smoothnessId, 0.61f);

                view.PresentRepair();
                view.PlayDefeat(null);
                view.PresentDamage(Vector3.right);
                Assert.That(view.IsRepairPlaying, Is.False);
                Assert.That(view.IsDamagePlaying, Is.False);
                Assert.That(view.IsDefeatPlaying, Is.True);
                float defeatDeadline = Time.realtimeSinceStartup + 1f;
                while (view.IsDefeatPlaying && Time.realtimeSinceStartup < defeatDeadline)
                    yield return null;
                Assert.That(view.IsDefeatPlaying, Is.False,
                    $"Defeat feedback exceeded its diagnostic deadline; repair={view.IsRepairPlaying}, " +
                    $"damage={view.IsDamagePlaying}, defeat={view.IsDefeatPlaying}.");
                Assert.That(root.transform.position, Is.EqualTo(logicalPosition));
                Assert.That(root.transform.rotation, Is.EqualTo(logicalRotation));
                Assert.That(visualRoot.localPosition, Is.EqualTo(authoredLocalPosition));
                AssertIndexedBlock(renderer, 0, baseColorId, firstColor, smoothnessId, 0.37f);
                AssertIndexedBlock(renderer, 1, baseColorId, secondColor, smoothnessId, 0.61f);

                view.PresentRepair();
                Assert.That(view.IsRepairPlaying, Is.True);
                view.enabled = false;
                Assert.That(view.IsRepairPlaying, Is.False);
                Assert.That(root.transform.position, Is.EqualTo(logicalPosition));
                Assert.That(root.transform.rotation, Is.EqualTo(logicalRotation));
                Assert.That(visualRoot.localPosition, Is.EqualTo(authoredLocalPosition));
                AssertIndexedBlock(renderer, 0, baseColorId, firstColor, smoothnessId, 0.37f);
                AssertIndexedBlock(renderer, 1, baseColorId, secondColor, smoothnessId, 0.61f);
            }
            finally
            {
                if (root != null)
                    Object.Destroy(root);
                if (firstMaterial != null)
                    Object.Destroy(firstMaterial);
                if (secondMaterial != null)
                    Object.Destroy(secondMaterial);
            }
        }

        [Test]
        public void Installer_RoutesSkillActivationToRepairWithoutMutatingDomainState()
        {
            BattleSession session = CreateSession();
            DeployAndCharge(session);
            session.State.Pathfinder.TakeDamage(10);
            Assert.That(session.TryQueueSkillActivation(), Is.True);
            IReadOnlyList<BattlePresentationResult> results = session.Tick();
            Assert.That(results, Has.Exactly(1).Matches<BattlePresentationResult>(
                result => result.Kind == BattlePresentationResultKind.PathfinderSkillActivated));

            GameObject installerObject = new GameObject("EmergencyRepairPresentationInstaller");
            installerObject.SetActive(false);
            BattlePrototypeInstaller installer = installerObject.AddComponent<BattlePrototypeInstaller>();
            GameObject pathfinderObject = new GameObject("EmergencyRepairPathfinderView");
            new GameObject("VisualRoot").transform.SetParent(pathfinderObject.transform, false);
            PathfinderView view = pathfinderObject.AddComponent<PathfinderView>();
            view.Bind(session.State.Pathfinder, 0.2f);

            try
            {
                SetField(installer, "_session", session);
                SetField(installer, "_pathfinderView", view);
                int hitPoints = session.State.Pathfinder.HitPoints;
                SkillLifecycleState lifecycle = session.State.Pathfinder.Skill.Lifecycle;
                int energy = session.State.Pathfinder.Skill.Energy;
                int remainingTicks = session.State.Pathfinder.Skill.RemainingActiveTicks;

                InvokePresentationResults(installer, results);

                Assert.That(view.IsRepairPlaying, Is.True);
                Assert.That(session.State.Pathfinder.HitPoints, Is.EqualTo(hitPoints));
                Assert.That(session.State.Pathfinder.Skill.Lifecycle, Is.EqualTo(lifecycle));
                Assert.That(session.State.Pathfinder.Skill.Energy, Is.EqualTo(energy));
                Assert.That(session.State.Pathfinder.Skill.RemainingActiveTicks, Is.EqualTo(remainingTicks));
            }
            finally
            {
                Object.DestroyImmediate(installerObject);
                Object.DestroyImmediate(pathfinderObject);
            }
        }

        private static HudFixture CreateHudFixture(BattleSession session)
        {
            var root = new GameObject("EmergencyRepairHud");
            root.SetActive(false);
            BattleHudPresenter hud = root.AddComponent<BattleHudPresenter>();
            DeploymentInputController input = root.AddComponent<DeploymentInputController>();
            input.enabled = false;
            GameObject detail = new GameObject("OperatorDetail");
            Button skillButton = CreateButton("SkillButton");
            Text skillName = CreateText("SkillName");
            Text skillStatus = CreateText("SkillStatus");
            Image skillProgress = CreateImage("SkillProgress");
            ConfigureHud(hud, detail, skillName, skillStatus, skillProgress, skillButton);
            root.SetActive(true);
            hud.Bind(session, input);
            return new HudFixture(root, hud, detail, skillName, skillStatus, skillProgress, skillButton);
        }

        private static void ConfigureHud(BattleHudPresenter hud, GameObject detail, Text skillName,
            Text skillStatus, Image skillProgress, Button skillButton)
        {
            SetField(hud, "cardButton", CreateButton("Card"));
            SetField(hud, "retreatButton", CreateButton("Retreat"));
            SetField(hud, "closeDetailButton", CreateButton("Close"));
            SetField(hud, "dismissDetailButton", CreateButton("Dismiss"));
            SetField(hud, "lifeLabel", CreateText("Life"));
            SetField(hud, "progressLabel", CreateText("Progress"));
            SetField(hud, "commandPointsLabel", CreateText("CommandPoints"));
            SetField(hud, "deploymentCostLabel", CreateText("DeploymentCost"));
            SetField(hud, "cardStatusLabel", CreateText("CardStatus"));
            SetField(hud, "operatorDetail", detail);
            SetField(hud, "cardSelection", new GameObject("CardSelection"));
            SetField(hud, "detailNameLabel", CreateText("DetailName"));
            SetField(hud, "detailStatusLabel", CreateText("DetailStatus"));
            SetField(hud, "detailCostLabel", CreateText("DetailCost"));
            SetField(hud, "detailHitPointsLabel", CreateText("DetailHitPoints"));
            SetField(hud, "detailHitPointsFill", CreateImage("DetailHitPointsFill"));
            SetField(hud, "detailSkillNameLabel", skillName);
            SetField(hud, "detailSkillStatusLabel", skillStatus);
            SetField(hud, "detailSkillProgressFill", skillProgress);
            SetField(hud, "detailSkillButton", skillButton);
        }

        private static BattleControlPresenter CreateControls(GameObject host)
        {
            BattleControlPresenter controls = host.AddComponent<BattleControlPresenter>();
            controls.enabled = false;
            SetField(controls, "pauseButton", CreateButton("Pause"));
            SetField(controls, "normalButton", CreateButton("Normal"));
            SetField(controls, "fastButton", CreateButton("Fast"));
            SetField(controls, "normalSelection", new GameObject("NormalSelection"));
            SetField(controls, "fastSelection", new GameObject("FastSelection"));
            SetField(controls, "pauseOverlay", new GameObject("PauseOverlay"));
            SetField(controls, "pauseMenu", new GameObject("PauseMenu"));
            SetField(controls, "retryConfirmation", new GameObject("RetryConfirmation"));
            SetField(controls, "resumeButton", CreateButton("Resume"));
            SetField(controls, "openRetryButton", CreateButton("OpenRetry"));
            SetField(controls, "backButton", CreateButton("Back"));
            SetField(controls, "confirmRetryButton", CreateButton("ConfirmRetry"));
            SetField(controls, "outcomeShade", new GameObject("OutcomeShade"));
            SetField(controls, "outcomePanel", new GameObject("OutcomePanel"));
            SetField(controls, "outcomeTitleLabel", CreateText("OutcomeTitle"));
            SetField(controls, "outcomeLifeLabel", CreateText("OutcomeLife"));
            SetField(controls, "outcomeProgressLabel", CreateText("OutcomeProgress"));
            SetField(controls, "againButton", CreateButton("Again"));
            controls.enabled = true;
            return controls;
        }

        private static void DeployAndCharge(BattleSession session)
        {
            Assert.That(session.TryQueueDeploy(session.Rules.DeploymentCell, GridDirection.West), Is.True);
            for (int tick = 0; tick < 150; tick++) session.Tick();
            Assert.That(session.State.Pathfinder.Skill.Lifecycle, Is.EqualTo(SkillLifecycleState.Ready));
        }

        private static BattleSession CreateSession()
        {
            return new BattleSession(BattleRules.CreatePrototype(new BattlePath("emergency-repair-ui", new[]
            {
                PathNode.Move(new Float2(-6f, -0.75f)),
                PathNode.Move(new Float2(-1.5f, -0.75f)),
                PathNode.Stop(new Float2(-1.5f, -0.75f), 1f),
                PathNode.Move(new Float2(-0.75f, -0.75f)),
                PathNode.Move(new Float2(-0.75f, 0.75f)),
                PathNode.Move(new Float2(6f, 0.75f))
            })));
        }

        private static void Refresh(BattleHudPresenter hud)
        {
            typeof(BattleHudPresenter).GetMethod("Refresh",
                BindingFlags.Instance | BindingFlags.NonPublic).Invoke(hud, null);
        }

        private static void InvokePresentationResults(
            BattlePrototypeInstaller installer,
            IReadOnlyList<BattlePresentationResult> results)
        {
            typeof(BattlePrototypeInstaller).GetMethod("PresentResults",
                BindingFlags.Instance | BindingFlags.NonPublic).Invoke(installer,
                new object[] { results });
        }

        private static void SetIndexedBlock(Renderer renderer, int materialIndex, int colorPropertyId,
            Color color, int smoothnessPropertyId, float smoothness)
        {
            var block = new MaterialPropertyBlock();
            block.SetColor(colorPropertyId, color);
            block.SetFloat(smoothnessPropertyId, smoothness);
            renderer.SetPropertyBlock(block, materialIndex);
        }

        private static void AssertIndexedBlock(Renderer renderer, int materialIndex,
            int colorPropertyId, Color color, int smoothnessPropertyId, float smoothness)
        {
            var block = new MaterialPropertyBlock();
            renderer.GetPropertyBlock(block, materialIndex);
            Assert.That(MaximumColorChannelDistance(block.GetColor(colorPropertyId), color),
                Is.LessThanOrEqualTo(0.01f), $"materialIndex={materialIndex}");
            Assert.That(block.GetFloat(smoothnessPropertyId), Is.EqualTo(smoothness).Within(0.001f),
                $"materialIndex={materialIndex}");
        }

        private static float MaximumColorChannelDistance(Color left, Color right)
        {
            return Mathf.Max(
                Mathf.Abs(left.r - right.r),
                Mathf.Abs(left.g - right.g),
                Mathf.Abs(left.b - right.b),
                Mathf.Abs(left.a - right.a));
        }

        private static Button CreateButton(string name)
        {
            return new GameObject(name, typeof(RectTransform), typeof(Button)).GetComponent<Button>();
        }

        private static Text CreateText(string name)
        {
            return new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Text))
                .GetComponent<Text>();
        }

        private static Image CreateImage(string name)
        {
            return new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image))
                .GetComponent<Image>();
        }

        private static void SetField<T>(object target, string name, T value)
        {
            target.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic)
                .SetValue(target, value);
        }

        private static T GetField<T>(BattleControlPresenter target, string name)
        {
            return (T)typeof(BattleControlPresenter).GetField(name,
                BindingFlags.Instance | BindingFlags.NonPublic).GetValue(target);
        }

        private sealed class HudFixture
        {
            public HudFixture(GameObject root, BattleHudPresenter hud, GameObject operatorDetail,
                Text skillName, Text skillStatus, Image skillProgress, Button skillButton)
            {
                Root = root;
                Hud = hud;
                OperatorDetail = operatorDetail;
                SkillName = skillName;
                SkillStatus = skillStatus;
                SkillProgress = skillProgress;
                SkillButton = skillButton;
            }

            public GameObject Root { get; }
            public BattleHudPresenter Hud { get; }
            public GameObject OperatorDetail { get; }
            public Text SkillName { get; }
            public Text SkillStatus { get; }
            public Image SkillProgress { get; }
            public Button SkillButton { get; }

            public void Destroy()
            {
                Object.DestroyImmediate(Root);
                Object.DestroyImmediate(OperatorDetail);
                Object.DestroyImmediate(SkillName.gameObject);
                Object.DestroyImmediate(SkillStatus.gameObject);
                Object.DestroyImmediate(SkillProgress.gameObject);
                Object.DestroyImmediate(SkillButton.gameObject);
            }
        }
    }
}
