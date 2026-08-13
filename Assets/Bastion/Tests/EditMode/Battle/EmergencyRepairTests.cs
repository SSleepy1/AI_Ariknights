using System;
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

        private static BattleSession CreateSession()
        {
            return new BattleSession(BattleRules.CreatePrototype(new BattlePath("emergency-repair", new[]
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
