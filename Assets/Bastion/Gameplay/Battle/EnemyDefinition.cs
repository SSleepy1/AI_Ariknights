using System;
using Bastion.Gameplay.Enemies;

namespace Bastion.Gameplay.Battle
{
    public sealed class EnemyDefinition
    {
        public EnemyDefinition(
            EnemyKind enemyKind,
            int maxHitPoints,
            float baseMoveSpeed,
            float maxMoveSpeed,
            int maxChargeTicks,
            int attackDamage,
            int attackIntervalTicks)
        {
            if (!Enum.IsDefined(typeof(EnemyKind), enemyKind))
                throw new ArgumentOutOfRangeException(nameof(enemyKind));
            if (maxHitPoints <= 0)
                throw new ArgumentOutOfRangeException(nameof(maxHitPoints));
            if (baseMoveSpeed <= 0f || float.IsNaN(baseMoveSpeed) || float.IsInfinity(baseMoveSpeed))
                throw new ArgumentOutOfRangeException(nameof(baseMoveSpeed));
            if (maxMoveSpeed < baseMoveSpeed ||
                float.IsNaN(maxMoveSpeed) || float.IsInfinity(maxMoveSpeed))
                throw new ArgumentOutOfRangeException(nameof(maxMoveSpeed));
            if (maxChargeTicks < 0)
                throw new ArgumentOutOfRangeException(nameof(maxChargeTicks));
            if (attackDamage <= 0)
                throw new ArgumentOutOfRangeException(nameof(attackDamage));
            if (attackIntervalTicks <= 0)
                throw new ArgumentOutOfRangeException(nameof(attackIntervalTicks));

            EnemyKind = enemyKind;
            MaxHitPoints = maxHitPoints;
            BaseMoveSpeed = baseMoveSpeed;
            MaxMoveSpeed = maxMoveSpeed;
            MaxChargeTicks = maxChargeTicks;
            AttackDamage = attackDamage;
            AttackIntervalTicks = attackIntervalTicks;
        }

        public EnemyKind EnemyKind { get; }
        public int MaxHitPoints { get; }
        public float BaseMoveSpeed { get; }
        public float MaxMoveSpeed { get; }
        public int MaxChargeTicks { get; }
        public int AttackDamage { get; }
        public int AttackIntervalTicks { get; }

        public bool HasImpact => MaxChargeTicks > 0;

        public float GetMoveSpeedForCharge(int chargeTicks)
        {
            if (MaxChargeTicks == 0)
                return BaseMoveSpeed;

            int clamped = Math.Max(0, Math.Min(MaxChargeTicks, chargeTicks));
            float ratio = (float)clamped / MaxChargeTicks;
            float speed = BaseMoveSpeed + (MaxMoveSpeed - BaseMoveSpeed) * ratio;
            return Math.Min(MaxMoveSpeed, Math.Max(BaseMoveSpeed, speed));
        }

        public int CalculateImpactDamage(int chargeTicks)
        {
            if (!HasImpact)
                throw new InvalidOperationException("This enemy kind has no Rusher impact.");

            int clamped = Math.Max(0, Math.Min(MaxChargeTicks, chargeTicks));
            return 20 + 20 * clamped / MaxChargeTicks;
        }
    }
}
