using System;

namespace Bastion.Gameplay.Battle
{
    internal static class EmergencyRepairEffect
    {
        internal static int CalculateTickHealing(
            SkillDefinition definition, int currentRemainder, out int nextRemainder)
        {
            if (definition == null)
            {
                throw new ArgumentNullException(nameof(definition));
            }

            if (definition.EffectType != SkillEffectType.SelfHealing)
            {
                throw new InvalidOperationException("Emergency repair requires self healing.");
            }

            if (currentRemainder < 0 || currentRemainder >= definition.ActiveDurationTicks)
            {
                throw new ArgumentOutOfRangeException(nameof(currentRemainder));
            }

            int accumulated = checked(currentRemainder + definition.TotalHealing);
            nextRemainder = accumulated % definition.ActiveDurationTicks;
            return accumulated / definition.ActiveDurationTicks;
        }
    }
}
