using System;

namespace Bastion.Gameplay.Battle
{
    public enum SkillChargeMode
    {
        Automatic
    }

    public enum SkillTriggerMode
    {
        Manual
    }

    public enum SkillEffectType
    {
        SelfHealing
    }

    public sealed class SkillDefinition
    {
        internal SkillDefinition(string id, string displayName,
            SkillChargeMode chargeMode, SkillTriggerMode triggerMode,
            SkillEffectType effectType, int chargeRequirementTicks,
            int activeDurationTicks, int totalHealing)
        {
            if (string.IsNullOrWhiteSpace(id))
            {
                throw new ArgumentException("Skill ID is required.", nameof(id));
            }

            if (string.IsNullOrWhiteSpace(displayName))
            {
                throw new ArgumentException("Skill display name is required.", nameof(displayName));
            }

            if (!Enum.IsDefined(typeof(SkillChargeMode), chargeMode))
            {
                throw new ArgumentOutOfRangeException(nameof(chargeMode));
            }

            if (!Enum.IsDefined(typeof(SkillTriggerMode), triggerMode))
            {
                throw new ArgumentOutOfRangeException(nameof(triggerMode));
            }

            if (!Enum.IsDefined(typeof(SkillEffectType), effectType))
            {
                throw new ArgumentOutOfRangeException(nameof(effectType));
            }

            if (chargeRequirementTicks <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(chargeRequirementTicks));
            }

            if (activeDurationTicks <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(activeDurationTicks));
            }

            if (totalHealing <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(totalHealing));
            }

            Id = id;
            DisplayName = displayName;
            ChargeMode = chargeMode;
            TriggerMode = triggerMode;
            EffectType = effectType;
            ChargeRequirementTicks = chargeRequirementTicks;
            ActiveDurationTicks = activeDurationTicks;
            TotalHealing = totalHealing;
        }

        public string Id { get; }
        public string DisplayName { get; }
        public SkillChargeMode ChargeMode { get; }
        public SkillTriggerMode TriggerMode { get; }
        public SkillEffectType EffectType { get; }
        public int ChargeRequirementTicks { get; }
        public int ActiveDurationTicks { get; }
        public int TotalHealing { get; }

        public static SkillDefinition CreateEmergencyRepair()
        {
            return new SkillDefinition(
                "emergency-repair", "应急修复", SkillChargeMode.Automatic,
                SkillTriggerMode.Manual, SkillEffectType.SelfHealing, 150, 90, 150);
        }
    }
}
