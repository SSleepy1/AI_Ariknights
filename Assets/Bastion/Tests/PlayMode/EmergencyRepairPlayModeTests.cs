using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using Bastion.Core.Grid;
using Bastion.Core.Math;
using Bastion.Core.Time;
using Bastion.Gameplay.Battle;
using Bastion.Gameplay.Pathing;
using Bastion.Runtime.Battle;
using Bastion.Runtime.Bootstrap;
using Bastion.Runtime.Enemies;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace Bastion.Tests.PlayMode
{
    public sealed class EmergencyRepairPlayModeTests
    {
        private const float AuthoredBattleTimeoutSeconds = 45f;
        private const string ScreenshotPath = "Assets/Screenshots/phase-2g-emergency-repair.png";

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
                session.State.Pathfinder.Defeat(session.Rules.RedeployCooldownTicks);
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

                controls.Bind(runner, session, fixture.Hud.SetInteractionEnabled, () => false);
                GetField<Button>(controls, "pauseButton").onClick.Invoke();
                Refresh(fixture.Hud);
                Assert.That(runner.IsPaused, Is.True);
                Assert.That(fixture.OperatorDetail.activeSelf, Is.False);
                Assert.That(fixture.SkillButton.interactable, Is.False);
                fixture.SkillButton.onClick.Invoke();
                Assert.That(session.HasPendingSkillActivation, Is.False);

                GetField<Button>(controls, "resumeButton").onClick.Invoke();
                Assert.That(runner.IsPaused, Is.False);
                fixture.Hud.ToggleOperatorDetail();
                Refresh(fixture.Hud);
                fixture.SkillButton.onClick.Invoke();
                Assert.That(session.HasPendingSkillActivation, Is.True);

                GetField<Button>(controls, "pauseButton").onClick.Invoke();
                Assert.That(runner.IsPaused, Is.True);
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
        public IEnumerator PersistentRepairEffect_FollowsActiveStateWithoutMovingGameplayRoots()
        {
            BattleSession session = CreateSession();
            DeployAndCharge(session);
            session.State.Pathfinder.TakeDamage(30);
            using var fixture = CreateRepairEffectFixture(session.State.Pathfinder);
            Vector3 logicalPosition = fixture.Root.transform.position;
            Quaternion logicalRotation = fixture.Root.transform.rotation;
            Vector3 visualLocalPosition = fixture.VisualRoot.localPosition;

            yield return null;
            Assert.That(fixture.Effect.IsVisible, Is.False);
            Assert.That(session.TryQueueSkillActivation(), Is.True);
            session.Tick();
            Assert.That(session.State.Pathfinder.Skill.Lifecycle,
                Is.EqualTo(SkillLifecycleState.Active));
            fixture.View.Refresh();
            Assert.That(fixture.Effect.IsVisible, Is.True,
                "The battle presentation refresh must show Active in the same cycle.");

            yield return null;
            Assert.That(fixture.Effect.IsVisible, Is.True);
            Assert.That(fixture.EffectRoot.gameObject.activeSelf, Is.True);
            Assert.That(fixture.Root.transform.position, Is.EqualTo(logicalPosition));
            Assert.That(fixture.Root.transform.rotation, Is.EqualTo(logicalRotation));
            Assert.That(fixture.VisualRoot.localPosition, Is.EqualTo(visualLocalPosition));

            while (session.State.Pathfinder.Skill.Lifecycle == SkillLifecycleState.Active)
                session.Tick();
            fixture.View.Refresh();
            Assert.That(fixture.Effect.IsVisible, Is.False,
                "The battle presentation refresh must hide an ended skill in the same cycle.");
            yield return null;

            Assert.That(fixture.Effect.IsVisible, Is.False);
            Assert.That(fixture.EffectRoot.gameObject.activeSelf, Is.False);
            Assert.That(fixture.Root.transform.position, Is.EqualTo(logicalPosition));
            Assert.That(fixture.Root.transform.rotation, Is.EqualTo(logicalRotation));
            Assert.That(fixture.VisualRoot.localPosition, Is.EqualTo(visualLocalPosition));
        }

        [UnityTest]
        public IEnumerator PersistentRepairEffect_SurvivesDamageAndClearsForLifecycleChanges()
        {
            BattleSession session = CreateSession();
            DeployAndCharge(session);
            session.State.Pathfinder.TakeDamage(30);
            Assert.That(session.TryQueueSkillActivation(), Is.True);
            session.Tick();
            using var fixture = CreateRepairEffectFixture(session.State.Pathfinder);
            yield return null;
            Assert.That(fixture.Effect.IsVisible, Is.True);

            fixture.View.PresentDamage(Vector3.right);
            yield return null;
            Assert.That(fixture.Effect.IsVisible, Is.True,
                "A model hit flash must not cancel the separate persistent repair effect.");

            BattleSession replacement = CreateSession();
            fixture.View.Bind(replacement.State.Pathfinder, 0.2f, fixture.Runner);
            Assert.That(fixture.Effect.IsVisible, Is.False);
            yield return null;
            Assert.That(fixture.Effect.IsVisible, Is.False);

            fixture.View.Bind(session.State.Pathfinder, 0.2f, fixture.Runner);
            yield return null;
            Assert.That(fixture.Effect.IsVisible, Is.True);
            fixture.View.enabled = false;
            Assert.That(fixture.Effect.IsVisible, Is.False);
            yield return null;
            Assert.That(fixture.Effect.IsVisible, Is.False);

            fixture.View.enabled = true;
            fixture.View.Bind(session.State.Pathfinder, 0.2f, fixture.Runner);
            yield return null;
            Assert.That(fixture.Effect.IsVisible, Is.True);
            fixture.View.PlayDefeat(null);
            Assert.That(fixture.Effect.IsVisible, Is.False);
            yield return null;
            Assert.That(fixture.Effect.IsVisible, Is.False);
        }

        [TestCase(BattleTimeScale.Tactical, 0.05f)]
        [TestCase(BattleTimeScale.Normal, 0.1f)]
        [TestCase(BattleTimeScale.Fast, 0.2f)]
        public void PersistentRepairEffect_UsesBattleScaleForAnimationDelta(
            BattleTimeScale scale, float expectedDelta)
        {
            Assert.That(
                PathfinderRepairEffectView.GetAnimationDelta(0.1f, false, scale),
                Is.EqualTo(expectedDelta).Within(0.0001f));
            Assert.That(
                PathfinderRepairEffectView.GetAnimationDelta(0.1f, true, scale),
                Is.Zero);
        }

        [UnityTest]
        public IEnumerator PersistentRepairEffect_PauseFreezesAndResumeContinues()
        {
            BattleSession session = CreateSession();
            DeployAndCharge(session);
            session.State.Pathfinder.TakeDamage(30);
            Assert.That(session.TryQueueSkillActivation(), Is.True);
            session.Tick();
            using var fixture = CreateRepairEffectFixture(session.State.Pathfinder);
            yield return null;
            Assert.That(fixture.Effect.IsVisible, Is.True);

            fixture.Runner.SetPaused(true);
            float pausedAnimationTime = fixture.Effect.AnimationTime;
            Vector3 pausedMarkerPosition = fixture.MarkerRoots[0].localPosition;
            for (int frame = 0; frame < 3; frame++)
                yield return null;
            Assert.That(fixture.Effect.AnimationTime, Is.EqualTo(pausedAnimationTime));
            Assert.That(fixture.MarkerRoots[0].localPosition,
                Is.EqualTo(pausedMarkerPosition));

            fixture.Runner.SetPaused(false);
            float resumeDeadline = Time.realtimeSinceStartup + 1f;
            while (fixture.Effect.AnimationTime == pausedAnimationTime &&
                   Time.realtimeSinceStartup < resumeDeadline)
                yield return null;
            Assert.That(fixture.Effect.AnimationTime, Is.Not.EqualTo(pausedAnimationTime),
                $"Animation did not resume; paused={fixture.Runner.IsPaused}, " +
                $"scale={fixture.Runner.CurrentScale}, visible={fixture.Effect.IsVisible}.");
        }

        [UnityTest]
        public IEnumerator Installer_BindsPersistentRepairEffectToBattleRunner()
        {
            BattleSession session = CreateSession();
            DeployAndCharge(session);
            session.State.Pathfinder.TakeDamage(30);
            Assert.That(session.TryQueueSkillActivation(), Is.True);
            session.Tick();
            using var prefabFixture = CreateRepairEffectFixture(session.State.Pathfinder);
            GameObject installerObject = new GameObject("RepairEffectInstaller");
            installerObject.SetActive(false);
            BattlePrototypeInstaller installer =
                installerObject.AddComponent<BattlePrototypeInstaller>();
            Transform agentRoot = new GameObject("AgentRoot").transform;
            GameObject hudObject = new GameObject("RepairEffectHud");
            BattleHudPresenter hud = hudObject.AddComponent<BattleHudPresenter>();
            GameObject runnerObject = new GameObject("RepairEffectInstallerRunner");
            BattleRunner runner = runnerObject.AddComponent<BattleRunner>();
            runner.Initialize();
            runner.SetPaused(true);

            try
            {
                SetField(installer, "_session", session);
                SetField(installer, "_runner", runner);
                SetField(installer, "pathfinderPrefab", prefabFixture.Root);
                SetField(installer, "agentRoot", agentRoot);
                SetField(installer, "hud", hud);
                Invoke(installer, "SyncPathfinderView");
                PathfinderRepairEffectView effect =
                    agentRoot.GetComponentInChildren<PathfinderRepairEffectView>(true);
                Assert.That(effect, Is.Not.Null);
                yield return null;
                Assert.That(effect.IsVisible, Is.True);
                float pausedTime = effect.AnimationTime;
                for (int frame = 0; frame < 3; frame++)
                    yield return null;

                Assert.That(effect.AnimationTime, Is.EqualTo(pausedTime),
                    "Installer-created repair feedback must use the paused BattleRunner.");
            }
            finally
            {
                Object.DestroyImmediate(installerObject);
                Object.DestroyImmediate(agentRoot.gameObject);
                Object.DestroyImmediate(hudObject);
                Object.DestroyImmediate(runnerObject);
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

        [UnityTest]
        public IEnumerator AuthoredBootstrap_EmergencyRepairHealsAndCapturesActiveInjuredEvidence()
        {
            yield return LoadAuthoredBattle();
            BattlePrototypeInstaller installer = Object.FindObjectOfType<BattlePrototypeInstaller>();
            BattleRunner runner = Object.FindObjectOfType<BattleRunner>();
            BattleSession session = GetSession(installer);
            Assert.That(installer, Is.Not.Null);
            Assert.That(runner, Is.Not.Null);
            Assert.That(session, Is.Not.Null);
            Screen.SetResolution(1920, 1080, false);
            runner.SetScale(BattleTimeScale.Fast);
            Assert.That(installer.TryDeployForTests(GridDirection.West), Is.True);

            float readinessDeadline = Time.realtimeSinceStartup + AuthoredBattleTimeoutSeconds;
            while ((!session.State.Pathfinder.IsDeployed ||
                    session.State.Pathfinder.Skill.Lifecycle != SkillLifecycleState.Ready ||
                    session.State.Pathfinder.HitPoints >= session.State.Pathfinder.MaxHitPoints) &&
                   session.State.Outcome == BattleOutcome.Running)
            {
                if (Time.realtimeSinceStartup >= readinessDeadline)
                    Assert.Fail("Emergency repair readiness deadline expired; " +
                        DescribeBattle(runner, session));
                yield return null;
            }

            Assert.That(session.State.Pathfinder.IsDeployed, Is.True);
            Assert.That(session.State.Pathfinder.Skill.Lifecycle,
                Is.EqualTo(SkillLifecycleState.Ready));
            Assert.That(session.State.Pathfinder.HitPoints,
                Is.LessThan(session.State.Pathfinder.MaxHitPoints));

            BattleHudPresenter hud = Object.FindObjectOfType<BattleHudPresenter>();
            Transform hudRoot = Object.FindObjectOfType<Canvas>()?.transform.Find("HUD");
            Button detailCard = hudRoot?.Find("CommandDock/Card")?.GetComponent<Button>();
            Assert.That(hud, Is.Not.Null);
            Assert.That(detailCard, Is.Not.Null);
            detailCard.onClick.Invoke();
            Assert.That(hudRoot.Find("OperatorDetail").gameObject.activeSelf, Is.True);

            int hitPointsBeforeQueue = session.State.Pathfinder.HitPoints;
            Assert.That(session.TryQueueSkillActivation(), Is.True);
            Assert.That(session.State.Pathfinder.HitPoints, Is.EqualTo(hitPointsBeforeQueue));

            bool observedActive = false;
            bool observedHealing = false;
            bool observedPersistentEffect = false;
            bool screenshotRequested = false;
            DateTime screenshotRequestUtc = DateTime.MinValue;
            float activeDeadline = Time.realtimeSinceStartup + AuthoredBattleTimeoutSeconds;
            while ((!observedActive || !observedHealing ||
                    !observedPersistentEffect || !screenshotRequested) &&
                   session.State.Outcome == BattleOutcome.Running)
            {
                if (Time.realtimeSinceStartup >= activeDeadline)
                    Assert.Fail("Emergency repair activation deadline expired; " +
                        DescribeBattle(runner, session) +
                        $", active={observedActive}, healed={observedHealing}, " +
                        $"effect={observedPersistentEffect}, " +
                        $"screenshotRequested={screenshotRequested}.");

                PathfinderRuntimeState pathfinder = session.State.Pathfinder;
                bool active = pathfinder.Skill.Lifecycle == SkillLifecycleState.Active;
                PathfinderRepairEffectView effect =
                    Object.FindObjectOfType<PathfinderRepairEffectView>();
                observedActive |= active;
                observedHealing |= pathfinder.HitPoints > hitPointsBeforeQueue;
                observedPersistentEffect |= effect != null && effect.IsVisible;
                if (active &&
                    pathfinder.HitPoints < pathfinder.MaxHitPoints &&
                    effect != null &&
                    effect.IsVisible &&
                    !screenshotRequested)
                {
                    screenshotRequestUtc = DateTime.UtcNow;
                    ScreenCapture.CaptureScreenshot(ScreenshotPath);
                    screenshotRequested = true;
                }
                yield return null;
            }

            Assert.That(observedActive, Is.True);
            Assert.That(observedHealing, Is.True);
            Assert.That(observedPersistentEffect, Is.True);
            Assert.That(screenshotRequested, Is.True);
            float screenshotDeadline = Time.realtimeSinceStartup + 2f;
            while ((!File.Exists(ScreenshotPath) ||
                    File.GetLastWriteTimeUtc(ScreenshotPath) < screenshotRequestUtc) &&
                   Time.realtimeSinceStartup < screenshotDeadline)
                yield return null;
            Assert.That(File.Exists(ScreenshotPath), Is.True,
                $"Screenshot write deadline expired; requested={screenshotRequestUtc:O}.");
            Assert.That(File.GetLastWriteTimeUtc(ScreenshotPath),
                Is.GreaterThanOrEqualTo(screenshotRequestUtc));

            float outcomeDeadline = Time.realtimeSinceStartup + AuthoredBattleTimeoutSeconds;
            while (session.State.Outcome == BattleOutcome.Running &&
                   Time.realtimeSinceStartup < outcomeDeadline)
                yield return null;
            Assert.That(session.State.Outcome, Is.EqualTo(BattleOutcome.Victory),
                "Emergency repair smoke did not reach the existing victory outcome; " +
                DescribeBattle(runner, session));
            yield return CleanupAuthoredBattle(installer);
        }

        [UnityTest]
        public IEnumerator AuthoredRetry_ClearsPendingEmergencyRepairLifecycle()
        {
            yield return LoadAuthoredBattle();
            BattlePrototypeInstaller oldInstaller = Object.FindObjectOfType<BattlePrototypeInstaller>();
            BattleRunner runner = Object.FindObjectOfType<BattleRunner>();
            BattleSession oldSession = GetSession(oldInstaller);
            runner.SetScale(BattleTimeScale.Fast);
            Assert.That(oldInstaller.TryDeployForTests(GridDirection.West), Is.True);

            float readinessDeadline = Time.realtimeSinceStartup + AuthoredBattleTimeoutSeconds;
            while ((!oldSession.State.Pathfinder.IsDeployed ||
                    oldSession.State.Pathfinder.Skill.Lifecycle != SkillLifecycleState.Ready ||
                    oldSession.State.Pathfinder.HitPoints >= oldSession.State.Pathfinder.MaxHitPoints) &&
                   oldSession.State.Outcome == BattleOutcome.Running)
            {
                if (Time.realtimeSinceStartup >= readinessDeadline)
                    Assert.Fail("Retry precondition deadline expired; " +
                        DescribeBattle(runner, oldSession));
                yield return null;
            }

            Assert.That(oldSession.TryQueueSkillActivation(), Is.True);
            Assert.That(oldSession.HasPendingSkillActivation, Is.True);
            PathfinderView oldView = Object.FindObjectOfType<PathfinderView>();
            PathfinderRepairEffectView oldEffect =
                Object.FindObjectOfType<PathfinderRepairEffectView>();
            BattleHudPresenter oldHud = Object.FindObjectOfType<BattleHudPresenter>();
            Transform canvas = Object.FindObjectOfType<Canvas>().transform;
            Button pause = canvas.Find("HUD/BattleControls/Pause")?.GetComponent<Button>();
            Button openRetry = canvas.Find("HUD/PauseOverlay/PauseMenu/Retry")?.GetComponent<Button>();
            Button confirmRetry = canvas.Find("HUD/PauseOverlay/RetryConfirmation/Confirm")?.GetComponent<Button>();
            Assert.That(pause, Is.Not.Null);
            Assert.That(openRetry, Is.Not.Null);
            Assert.That(confirmRetry, Is.Not.Null);
            pause.onClick.Invoke();
            Assert.That(runner.IsPaused, Is.True);
            Assert.That(oldSession.HasPendingSkillActivation, Is.True);
            openRetry.onClick.Invoke();
            confirmRetry.onClick.Invoke();

            float retryDeadline = Time.realtimeSinceStartup + 5f;
            while ((Object.FindObjectOfType<BattlePrototypeInstaller>() == null ||
                    Object.FindObjectOfType<BattlePrototypeInstaller>() == oldInstaller) &&
                   Time.realtimeSinceStartup < retryDeadline)
                yield return null;

            BattlePrototypeInstaller newInstaller = Object.FindObjectOfType<BattlePrototypeInstaller>();
            BattleSession newSession = GetSession(newInstaller);
            Assert.That(newInstaller, Is.Not.Null);
            Assert.That(newInstaller, Is.Not.SameAs(oldInstaller));
            Assert.That(newSession, Is.Not.SameAs(oldSession));
            Assert.That(runner.IsPaused, Is.False);
            Assert.That(runner.CurrentScale, Is.EqualTo(BattleTimeScale.Normal));
            Assert.That(newSession.State.Pathfinder.IsDeployed, Is.False);
            Assert.That(newSession.State.Pathfinder.Skill.Lifecycle,
                Is.EqualTo(SkillLifecycleState.Unavailable));
            Assert.That(newSession.HasPendingSkillActivation, Is.False);
            Assert.That(newSession.State.Pathfinder.Skill.Energy, Is.Zero);
            Assert.That(newSession.State.Pathfinder.Skill.RemainingActiveTicks, Is.Zero);
            Assert.That(newSession.State.Pathfinder.Skill.HealingRemainder, Is.Zero);
            Assert.That(oldView == null, Is.True, "Old Pathfinder View must not survive retry.");
            Assert.That(oldEffect == null, Is.True,
                "Old persistent repair effect must not survive retry.");
            Assert.That(oldHud == null, Is.True, "Old HUD and its listeners must not survive retry.");
            yield return CleanupAuthoredBattle(newInstaller);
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

            Transform hudRoot = new GameObject("HUD").transform;
            hudRoot.SetParent(hud.transform, false);
            Transform waveRoot = new GameObject("WaveStatus").transform;
            waveRoot.SetParent(hudRoot, false);
            Text waveTitle = CreateText("WaveTitle");
            waveTitle.transform.SetParent(waveRoot, false);
            Text waveDetail = CreateText("WaveDetail");
            waveDetail.transform.SetParent(waveRoot, false);
            Image[] waveSegments = new[]
            {
                CreateImage("WaveSegment_1"),
                CreateImage("WaveSegment_2"),
                CreateImage("WaveSegment_3")
            };
            foreach (Image segment in waveSegments)
                segment.transform.SetParent(waveRoot, false);
            SetField(hud, "waveTitleLabel", waveTitle);
            SetField(hud, "waveDetailLabel", waveDetail);
            SetField(hud, "waveSegments", waveSegments);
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
            return BattleSession.CreateWithoutAutomaticWavesForTests(
                BattleRules.CreatePrototype(new BattlePath("emergency-repair-ui", new[]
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

        private static void Invoke(object target, string methodName)
        {
            target.GetType().GetMethod(methodName,
                BindingFlags.Instance | BindingFlags.NonPublic).Invoke(target, null);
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

        private static RepairEffectFixture CreateRepairEffectFixture(PathfinderRuntimeState state)
        {
            var root = new GameObject("PersistentRepairPathfinder");
            root.SetActive(false);
            Transform visualRoot = new GameObject("VisualRoot").transform;
            visualRoot.SetParent(root.transform, false);
            visualRoot.localPosition = new Vector3(0.07f, 0.11f, -0.05f);
            Transform effectRoot = new GameObject("RepairEffectRoot").transform;
            effectRoot.SetParent(root.transform, false);
            LineRenderer outerRing = CreateEffectLine("RepairRingOuter", effectRoot);
            LineRenderer innerRing = CreateEffectLine("RepairRingInner", effectRoot);
            var markerRoots = new Transform[3];
            var markerStrokes = new LineRenderer[6];
            for (int index = 0; index < markerRoots.Length; index++)
            {
                markerRoots[index] = new GameObject("RepairPlus" + index).transform;
                markerRoots[index].SetParent(effectRoot, false);
                markerStrokes[index * 2] =
                    CreateEffectLine("Horizontal", markerRoots[index]);
                markerStrokes[index * 2 + 1] =
                    CreateEffectLine("Vertical", markerRoots[index]);
            }

            PathfinderRepairEffectView effect =
                root.AddComponent<PathfinderRepairEffectView>();
            SetField(effect, "repairEffectRoot", effectRoot);
            SetField(effect, "outerRing", outerRing);
            SetField(effect, "innerRing", innerRing);
            SetField(effect, "markerRoots", markerRoots);
            SetField(effect, "markerStrokes", markerStrokes);
            PathfinderView view = root.AddComponent<PathfinderView>();
            var runnerObject = new GameObject("PersistentRepairRunner");
            BattleRunner runner = runnerObject.AddComponent<BattleRunner>();
            runner.Initialize();
            root.SetActive(true);
            view.Bind(state, 0.2f, runner);
            return new RepairEffectFixture(
                root, visualRoot, effectRoot, markerRoots,
                view, effect, runnerObject, runner);
        }

        private static LineRenderer CreateEffectLine(string name, Transform parent)
        {
            GameObject lineObject = new GameObject(name);
            lineObject.transform.SetParent(parent, false);
            LineRenderer line = lineObject.AddComponent<LineRenderer>();
            line.useWorldSpace = false;
            line.positionCount = 2;
            line.SetPosition(0, Vector3.zero);
            line.SetPosition(1, Vector3.right * 0.1f);
            return line;
        }

        private static IEnumerator LoadAuthoredBattle()
        {
            foreach (BattlePrototypeInstaller installer in Object.FindObjectsOfType<BattlePrototypeInstaller>())
                Object.Destroy(installer.gameObject);
            foreach (GameBootstrap bootstrap in Object.FindObjectsOfType<GameBootstrap>())
                Object.Destroy(bootstrap.gameObject);
            yield return null;

            SceneManager.LoadScene("Bootstrap", LoadSceneMode.Single);
            float deadline = Time.realtimeSinceStartup + 5f;
            while ((SceneManager.GetActiveScene().name != "BattlePrototype" ||
                    Object.FindObjectOfType<BattlePrototypeInstaller>() == null) &&
                   Time.realtimeSinceStartup < deadline)
                yield return null;

            Assert.That(SceneManager.GetActiveScene().name, Is.EqualTo("BattlePrototype"));
            Assert.That(Object.FindObjectOfType<BattlePrototypeInstaller>(), Is.Not.Null);
            yield return null;
        }

        private static IEnumerator CleanupAuthoredBattle(BattlePrototypeInstaller installer)
        {
            if (installer != null)
                Object.Destroy(installer.gameObject);
            GameBootstrap bootstrap = Object.FindObjectOfType<GameBootstrap>();
            if (bootstrap != null)
                Object.Destroy(bootstrap.gameObject);
            yield return null;
        }

        private static BattleSession GetSession(BattlePrototypeInstaller installer)
        {
            return (BattleSession)typeof(BattlePrototypeInstaller).GetField("_session",
                BindingFlags.Instance | BindingFlags.NonPublic).GetValue(installer);
        }

        private static string DescribeBattle(BattleRunner runner, BattleSession session)
        {
            PathfinderRuntimeState pathfinder = session.State.Pathfinder;
            return $"runnerTick={runner?.CurrentTick}, sessionTick={session.State.CurrentTick}, " +
                $"hp={pathfinder.HitPoints}/{pathfinder.MaxHitPoints}, " +
                $"skill={pathfinder.Skill.Lifecycle}, energy={pathfinder.Skill.Energy}, " +
                $"remainingTicks={pathfinder.Skill.RemainingActiveTicks}, " +
                $"phase={session.State.WavePhase}, wave={session.State.CurrentWaveIndex}, " +
                $"remaining={session.State.RemainingPhaseTicks}, " +
                $"waveSpawned={session.State.CurrentWaveSpawnedCount}, " +
                $"waveSettled={session.State.CurrentWaveSettledCount}, " +
                $"nextSpawn={session.State.NextWaveSpawnTick?.ToString() ?? "none"}, " +
                $"spawned={session.State.SpawnedEnemyCount}, settled={session.State.SettledEnemyCount}, " +
                $"outcome={session.State.Outcome}";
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

        private sealed class RepairEffectFixture : IDisposable
        {
            public RepairEffectFixture(GameObject root, Transform visualRoot,
                Transform effectRoot, Transform[] markerRoots, PathfinderView view,
                PathfinderRepairEffectView effect, GameObject runnerObject,
                BattleRunner runner)
            {
                Root = root;
                VisualRoot = visualRoot;
                EffectRoot = effectRoot;
                MarkerRoots = markerRoots;
                View = view;
                Effect = effect;
                RunnerObject = runnerObject;
                Runner = runner;
            }

            public GameObject Root { get; }
            public Transform VisualRoot { get; }
            public Transform EffectRoot { get; }
            public Transform[] MarkerRoots { get; }
            public PathfinderView View { get; }
            public PathfinderRepairEffectView Effect { get; }
            public GameObject RunnerObject { get; }
            public BattleRunner Runner { get; }

            public void Dispose()
            {
                Object.DestroyImmediate(Root);
                Object.DestroyImmediate(RunnerObject);
            }
        }
    }
}
