namespace Bastion.Gameplay.Battle
{
    public enum BattlePresentationResultKind
    {
        DamageResolved,
        EnemyDied,
        EnemyLeaked,
        BattleEnded
    }

    public readonly struct BattlePresentationResult
    {
        private BattlePresentationResult(
            BattlePresentationResultKind kind,
            int enemySequence,
            int damage,
            BattleOutcome outcome)
        {
            Kind = kind;
            EnemySequence = enemySequence;
            Damage = damage;
            Outcome = outcome;
        }

        public BattlePresentationResultKind Kind { get; }
        public int EnemySequence { get; }
        public int Damage { get; }
        public BattleOutcome Outcome { get; }

        public static BattlePresentationResult DamageResolved(int enemySequence, int damage)
        {
            return new BattlePresentationResult(
                BattlePresentationResultKind.DamageResolved,
                enemySequence,
                damage,
                BattleOutcome.Running);
        }

        public static BattlePresentationResult EnemyDied(int enemySequence)
        {
            return new BattlePresentationResult(
                BattlePresentationResultKind.EnemyDied,
                enemySequence,
                0,
                BattleOutcome.Running);
        }

        public static BattlePresentationResult EnemyLeaked(int enemySequence, int damage)
        {
            return new BattlePresentationResult(
                BattlePresentationResultKind.EnemyLeaked,
                enemySequence,
                damage,
                BattleOutcome.Running);
        }

        public static BattlePresentationResult BattleEnded(BattleOutcome outcome)
        {
            return new BattlePresentationResult(
                BattlePresentationResultKind.BattleEnded,
                0,
                0,
                outcome);
        }
    }
}
