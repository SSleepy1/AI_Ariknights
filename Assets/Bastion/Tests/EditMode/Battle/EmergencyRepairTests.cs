using System;
using System.Linq;
using Bastion.Core.Grid;
using Bastion.Core.Math;
using Bastion.Gameplay.Battle;
using Bastion.Gameplay.Pathing;
using NUnit.Framework;

namespace Bastion.Tests.EditMode.Battle
{
    public sealed class EmergencyRepairTests
    {
        [Test]
        public void Definition_ExposesApprovedEmergencyRepairValues()
        {
            SkillDefinition skill = CreateSession().Rules.PathfinderSkill;

            Assert.That(skill.Id, Is.EqualTo("emergency-repair"));
            Assert.That(skill.DisplayName, Is.EqualTo("\u5e94\u6025\u4fee\u590d"));
            Assert.That(skill.ChargeMode, Is.EqualTo(SkillChargeMode.Automatic));
            Assert.That(skill.TriggerMode, Is.EqualTo(SkillTriggerMode.Manual));
            Assert.That(skill.EffectType, Is.EqualTo(SkillEffectType.SelfHealing));
            Assert.That(skill.ChargeRequirementTicks, Is.EqualTo(150));
            Assert.That(skill.ActiveDurationTicks, Is.EqualTo(90));
            Assert.That(skill.TotalHealing, Is.EqualTo(150));
        }

        [Test]
        public void Runtime_ChargesExactlyAndActiveHealingAttemptsExactlyOneHundredFifty()
        {
            SkillDefinition definition = SkillDefinition.CreateEmergencyRepair();
            var state = new SkillRuntimeState();
            state.BeginCharging();
            for (int tick = 0; tick < 149; tick++)
            {
                state.AdvanceCharging(definition);
            }

            Assert.That(state.Lifecycle, Is.EqualTo(SkillLifecycleState.Charging));
            state.AdvanceCharging(definition);
            Assert.That(state.Lifecycle, Is.EqualTo(SkillLifecycleState.Ready));

            state.Activate(definition);
            int attempted = 0;
            for (int tick = 0; tick < 90; tick++)
            {
                int healing = EmergencyRepairEffect.CalculateTickHealing(
                    definition, state.HealingRemainder, out int nextRemainder);
                attempted += healing;
                state.CompleteActiveTick(definition, nextRemainder);
            }

            Assert.That(attempted, Is.EqualTo(150));
            Assert.That(state.Lifecycle, Is.EqualTo(SkillLifecycleState.Charging));
            Assert.That(state.Energy, Is.Zero);
            Assert.That(state.RemainingActiveTicks, Is.Zero);
            Assert.That(state.HealingRemainder, Is.Zero);
        }

        [Test]
        public void Definition_RejectsInvalidValues()
        {
            Assert.Throws<ArgumentException>(() => CreateDefinition(id: " "));
            Assert.Throws<ArgumentException>(() => CreateDefinition(displayName: " "));
            Assert.Throws<ArgumentOutOfRangeException>(() => CreateDefinition(
                chargeMode: (SkillChargeMode)99));
            Assert.Throws<ArgumentOutOfRangeException>(() => CreateDefinition(
                triggerMode: (SkillTriggerMode)99));
            Assert.Throws<ArgumentOutOfRangeException>(() => CreateDefinition(
                effectType: (SkillEffectType)99));
            Assert.Throws<ArgumentOutOfRangeException>(() => CreateDefinition(chargeTicks: 0));
            Assert.Throws<ArgumentOutOfRangeException>(() => CreateDefinition(activeTicks: 0));
            Assert.Throws<ArgumentOutOfRangeException>(() => CreateDefinition(totalHealing: 0));
        }

        [Test]
        public void Runtime_RejectsActivationBeforeReady()
        {
            var state = new SkillRuntimeState();

            Assert.Throws<InvalidOperationException>(() =>
                state.Activate(SkillDefinition.CreateEmergencyRepair()));
        }

        [Test]
        public void DeploymentTickStartsChargingAndOneHundredFiftyTicksReachReady()
        {
            BattleSession session = DeployAndCharge(1);

            Assert.That(session.State.Pathfinder.Skill.Lifecycle,
                Is.EqualTo(SkillLifecycleState.Charging));
            Assert.That(session.State.Pathfinder.Skill.Energy, Is.EqualTo(1));

            for (int tick = 0; tick < 149; tick++)
            {
                session.Tick();
            }

            Assert.That(session.State.Pathfinder.Skill.Lifecycle,
                Is.EqualTo(SkillLifecycleState.Ready));
            Assert.That(session.State.Pathfinder.Skill.Energy, Is.EqualTo(150));
        }

        [Test]
        public void FullLifeReadyRejectsActivationUntilDamage()
        {
            BattleSession session = DeployAndCharge(150);

            Assert.That(session.TryQueueSkillActivation(), Is.False);
            Assert.That(session.State.Pathfinder.Skill.Energy, Is.EqualTo(150));

            session.State.Pathfinder.TakeDamage(1);

            Assert.That(session.TryQueueSkillActivation(), Is.True);
        }

        [Test]
        public void AcceptedActivationWaitsForNextTickAndEmitsOnePresentationResult()
        {
            BattleSession session = DeployAndCharge(150);
            session.State.Pathfinder.TakeDamage(40);
            int hpBefore = session.State.Pathfinder.HitPoints;

            Assert.That(session.TryQueueSkillActivation(), Is.True);
            Assert.That(session.HasPendingSkillActivation, Is.True);
            Assert.That(session.TryQueueSkillActivation(), Is.False);
            Assert.That(session.TryQueueRetreat(), Is.False);
            Assert.That(session.TryQueueDeploy(session.Rules.DeploymentCell, GridDirection.West), Is.False);
            Assert.That(session.State.Pathfinder.HitPoints, Is.EqualTo(hpBefore));

            var results = session.Tick();

            Assert.That(session.HasPendingSkillActivation, Is.False);
            Assert.That(session.State.Pathfinder.Skill.Lifecycle,
                Is.EqualTo(SkillLifecycleState.Active));
            Assert.That(session.State.Pathfinder.HitPoints, Is.GreaterThan(hpBefore));
            Assert.That(results.Count(result =>
                result.Kind == BattlePresentationResultKind.PathfinderSkillActivated), Is.EqualTo(1));
        }

        [TestCase(20, true, 1)]
        [TestCase(19, false, 0)]
        public void SkillHealingHappensBeforeDueEnemyCounterattack(int startingHp, bool survives, int expectedHp)
        {
            BattleSession session = DeployAndCharge(150);
            session.State.Pathfinder.TakeDamage(session.State.Pathfinder.HitPoints - startingHp);
            BattleEnemy enemy = session.SpawnEnemyForTests();
            session.SetProgressForTests(enemy.Sequence, session.Rules.DeploymentNodeIndex, 0.0);
            session.BlockForTests(enemy.Sequence);
            enemy.NextAttackTick = session.State.CurrentTick + 1;

            Assert.That(session.TryQueueSkillActivation(), Is.True);
            session.Tick();

            Assert.That(session.State.Pathfinder.IsDeployed, Is.EqualTo(survives));
            Assert.That(session.State.Pathfinder.HitPoints, Is.EqualTo(expectedHp));
        }

        [Test]
        public void ActiveTicksDoNotChargeAndReturnToZeroEnergyCharging()
        {
            BattleSession session = DeployAndCharge(150);
            session.State.Pathfinder.TakeDamage(1);
            Assert.That(session.TryQueueSkillActivation(), Is.True);
            session.Tick();

            for (int tick = 0; tick < 89; tick++)
            {
                session.Tick();
                Assert.That(session.State.Pathfinder.Skill.Energy, Is.Zero);
            }

            Assert.That(session.State.Pathfinder.Skill.Lifecycle,
                Is.EqualTo(SkillLifecycleState.Charging));
            Assert.That(session.State.Pathfinder.Skill.Energy, Is.Zero);
            Assert.That(session.State.Pathfinder.Skill.RemainingActiveTicks, Is.Zero);
        }

        [Test]
        public void OverhealingIsDiscardedAndLaterDamageReceivesOnlyTheNextTickAmount()
        {
            BattleSession session = DeployAndCharge(150);
            session.State.Pathfinder.TakeDamage(1);
            Assert.That(session.TryQueueSkillActivation(), Is.True);

            session.Tick();
            Assert.That(session.State.Pathfinder.HitPoints,
                Is.EqualTo(session.State.Pathfinder.MaxHitPoints));

            session.State.Pathfinder.TakeDamage(10);
            int hitPointsBeforeNextTick = session.State.Pathfinder.HitPoints;
            session.Tick();

            Assert.That(session.State.Pathfinder.HitPoints - hitPointsBeforeNextTick,
                Is.EqualTo(2));
            Assert.That(session.State.Pathfinder.Skill.RemainingActiveTicks, Is.EqualTo(88));
        }

        [Test]
        public void RetreatAndDefeatResetSkillStateAndTerminalTickDoesNotAdvanceIt()
        {
            BattleSession session = DeployAndCharge(150);
            session.State.Pathfinder.TakeDamage(1);
            Assert.That(session.TryQueueSkillActivation(), Is.True);
            Assert.That(session.TryQueueRetreat(), Is.False);
            session.Tick();

            Assert.That(session.TryQueueRetreat(), Is.True);
            session.Tick();
            Assert.That(session.State.Pathfinder.Skill.Lifecycle,
                Is.EqualTo(SkillLifecycleState.Unavailable));
            Assert.That(session.HasPendingSkillActivation, Is.False);

            AdvanceUntilRedeployReady(session);
            session.State.CommandPoints = session.State.Pathfinder.NextDeploymentCost;
            Assert.That(session.TryQueueDeploy(session.Rules.DeploymentCell, GridDirection.West), Is.True);
            session.Tick();
            session.State.Pathfinder.TakeDamage(session.State.Pathfinder.HitPoints);
            session.Tick();
            Assert.That(session.State.Pathfinder.IsDefeated, Is.True);
            session.State.Life = 0;
            session.Tick();

            long terminalTick = session.State.CurrentTick;
            SkillLifecycleState terminalLifecycle = session.State.Pathfinder.Skill.Lifecycle;
            session.Tick();

            Assert.That(session.State.CurrentTick, Is.EqualTo(terminalTick));
            Assert.That(session.State.Pathfinder.Skill.Lifecycle, Is.EqualTo(terminalLifecycle));
        }

        [Test]
        public void RetreatDefeatRedeployAndNewSessionClearAllSkillRuntimeState()
        {
            BattleSession retreatSession = DeployAndCharge(150);
            retreatSession.State.Pathfinder.TakeDamage(20);
            Assert.That(retreatSession.TryQueueSkillActivation(), Is.True);
            retreatSession.Tick();
            Assert.That(retreatSession.State.Pathfinder.Skill.RemainingActiveTicks,
                Is.GreaterThan(0));
            Assert.That(retreatSession.State.Pathfinder.Skill.HealingRemainder,
                Is.GreaterThan(0));

            Assert.That(retreatSession.TryQueueRetreat(), Is.True);
            retreatSession.Tick();
            AssertSkillUnavailableAndCleared(retreatSession);

            AdvanceUntilRedeployReady(retreatSession);
            retreatSession.State.CommandPoints = retreatSession.State.Pathfinder.NextDeploymentCost;
            Assert.That(retreatSession.TryQueueDeploy(
                retreatSession.Rules.DeploymentCell, GridDirection.West), Is.True);
            retreatSession.Tick();
            Assert.That(retreatSession.State.Pathfinder.Skill.Lifecycle,
                Is.EqualTo(SkillLifecycleState.Charging));
            Assert.That(retreatSession.State.Pathfinder.Skill.Energy, Is.EqualTo(1));
            Assert.That(retreatSession.State.Pathfinder.Skill.RemainingActiveTicks, Is.Zero);
            Assert.That(retreatSession.State.Pathfinder.Skill.HealingRemainder, Is.Zero);

            BattleSession defeatSession = DeployAndCharge(150);
            defeatSession.State.Pathfinder.TakeDamage(20);
            Assert.That(defeatSession.TryQueueSkillActivation(), Is.True);
            defeatSession.Tick();
            Assert.That(defeatSession.State.Pathfinder.Skill.RemainingActiveTicks,
                Is.GreaterThan(0));
            Assert.That(defeatSession.State.Pathfinder.Skill.HealingRemainder,
                Is.GreaterThan(0));
            BattleEnemy enemy = defeatSession.SpawnEnemyForTests();
            defeatSession.SetProgressForTests(
                enemy.Sequence, defeatSession.Rules.DeploymentNodeIndex, 0.0);
            defeatSession.BlockForTests(enemy.Sequence);
            enemy.NextAttackTick = defeatSession.State.CurrentTick + 1;
            defeatSession.State.Pathfinder.TakeDamage(
                defeatSession.State.Pathfinder.HitPoints - 1);
            defeatSession.Tick();
            Assert.That(defeatSession.State.Pathfinder.IsDefeated, Is.True);
            AssertSkillUnavailableAndCleared(defeatSession);

            BattleSession newSession = CreateSession();
            AssertSkillUnavailableAndCleared(newSession);
        }

        private static BattleSession DeployAndCharge(int ticks)
        {
            BattleSession session = CreateSession();
            Assert.That(session.TryQueueDeploy(session.Rules.DeploymentCell, GridDirection.West), Is.True);
            session.Tick();
            for (int tick = 1; tick < ticks; tick++)
            {
                session.Tick();
            }

            return session;
        }

        private static void AdvanceUntilRedeployReady(BattleSession session)
        {
            int guard = session.Rules.RedeployCooldownTicks;
            while (session.State.Pathfinder.RemainingRedeployTicks > 0 && guard-- > 0)
                session.Tick();

            Assert.That(session.State.Pathfinder.RemainingRedeployTicks, Is.Zero,
                $"Cooldown did not finish at Tick {session.State.CurrentTick}.");
        }

        private static SkillDefinition CreateDefinition(
            string id = "id",
            string displayName = "name",
            SkillChargeMode chargeMode = SkillChargeMode.Automatic,
            SkillTriggerMode triggerMode = SkillTriggerMode.Manual,
            SkillEffectType effectType = SkillEffectType.SelfHealing,
            int chargeTicks = 1,
            int activeTicks = 1,
            int totalHealing = 1)
        {
            return new SkillDefinition(id, displayName, chargeMode, triggerMode, effectType,
                chargeTicks, activeTicks, totalHealing);
        }

        private static void AssertSkillUnavailableAndCleared(BattleSession session)
        {
            Assert.That(session.HasPendingSkillActivation, Is.False);
            Assert.That(session.State.Pathfinder.Skill.Lifecycle,
                Is.EqualTo(SkillLifecycleState.Unavailable));
            Assert.That(session.State.Pathfinder.Skill.Energy, Is.Zero);
            Assert.That(session.State.Pathfinder.Skill.RemainingActiveTicks, Is.Zero);
            Assert.That(session.State.Pathfinder.Skill.HealingRemainder, Is.Zero);
        }

        private static BattleSession CreateSession()
        {
            return BattleSession.CreateWithoutAutomaticWavesForTests(
                BattleRules.CreatePrototype(new BattlePath("emergency-repair", new[]
            {
                PathNode.Move(new Float2(-6f, -0.75f)),
                PathNode.Move(new Float2(-1.5f, -0.75f)),
                PathNode.Stop(new Float2(-1.5f, -0.75f), 1f),
                PathNode.Move(new Float2(-0.75f, -0.75f)),
                PathNode.Move(new Float2(-0.75f, 0.75f)),
                PathNode.Move(new Float2(6f, 0.75f))
            })));
        }
    }
}
