using System;

namespace Bastion.Gameplay.Battle
{
    public enum SkillLifecycleState
    {
        Unavailable,
        Charging,
        Ready,
        Active
    }

    public sealed class SkillRuntimeState
    {
        public SkillLifecycleState Lifecycle { get; private set; }
        public int Energy { get; private set; }
        public int RemainingActiveTicks { get; private set; }
        public int HealingRemainder { get; private set; }

        internal void ResetUnavailable()
        {
            Lifecycle = SkillLifecycleState.Unavailable;
            Energy = 0;
            RemainingActiveTicks = 0;
            HealingRemainder = 0;
        }

        internal void BeginCharging()
        {
            Lifecycle = SkillLifecycleState.Charging;
            Energy = 0;
            RemainingActiveTicks = 0;
            HealingRemainder = 0;
        }

        internal void AdvanceCharging(SkillDefinition definition)
        {
            if (definition == null)
            {
                throw new ArgumentNullException(nameof(definition));
            }

            if (Lifecycle != SkillLifecycleState.Charging)
            {
                return;
            }

            Energy = Math.Min(definition.ChargeRequirementTicks, Energy + 1);
            if (Energy == definition.ChargeRequirementTicks)
            {
                Lifecycle = SkillLifecycleState.Ready;
            }
        }

        internal void Activate(SkillDefinition definition)
        {
            if (definition == null)
            {
                throw new ArgumentNullException(nameof(definition));
            }

            if (Lifecycle != SkillLifecycleState.Ready ||
                Energy != definition.ChargeRequirementTicks)
            {
                throw new InvalidOperationException("Only a fully charged skill can activate.");
            }

            Lifecycle = SkillLifecycleState.Active;
            Energy = 0;
            RemainingActiveTicks = definition.ActiveDurationTicks;
            HealingRemainder = 0;
        }

        internal void CompleteActiveTick(SkillDefinition definition, int nextRemainder)
        {
            if (definition == null)
            {
                throw new ArgumentNullException(nameof(definition));
            }

            if (Lifecycle != SkillLifecycleState.Active || RemainingActiveTicks <= 0)
            {
                throw new InvalidOperationException("No active skill Tick is available.");
            }

            if (nextRemainder < 0 || nextRemainder >= definition.ActiveDurationTicks)
            {
                throw new ArgumentOutOfRangeException(nameof(nextRemainder));
            }

            HealingRemainder = nextRemainder;
            RemainingActiveTicks--;
            if (RemainingActiveTicks == 0)
            {
                BeginCharging();
            }
        }
    }
}
