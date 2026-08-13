using System.Collections.Generic;
using Bastion.Core.Grid;
using Bastion.Gameplay.Enemies;

namespace Bastion.Gameplay.Battle
{
    public enum BattleOutcome
    {
        Running,
        Victory,
        Defeat
    }

    public enum EnemySettlementState
    {
        Alive,
        Dead,
        Leaked
    }

    public sealed class BattleEnemy
    {
        internal BattleEnemy(int sequence, EnemyRuntimeState runtimeState, int currentHp)
        {
            Sequence = sequence;
            RuntimeState = runtimeState;
            HP = currentHp;
            Settlement = EnemySettlementState.Alive;
        }

        public int Sequence { get; }
        public EnemyRuntimeState RuntimeState { get; }
        public int HP { get; internal set; }
        public EnemySettlementState Settlement { get; internal set; }
        public bool IsAlive => Settlement == EnemySettlementState.Alive;
        public bool IsBlocked { get; internal set; }
        public int BlockOrder { get; internal set; }
        public long NextAttackTick { get; internal set; } = long.MaxValue;
        public Bastion.Core.Math.Float2 Position => RuntimeState.Position;
        public EnemyMovementState Movement => RuntimeState.State;
    }

    public sealed class PathfinderRuntimeState
    {
        internal PathfinderRuntimeState(int nextDeploymentCost, int maxHitPoints)
        {
            if (maxHitPoints <= 0)
            {
                throw new System.ArgumentOutOfRangeException(nameof(maxHitPoints));
            }

            NextDeploymentCost = nextDeploymentCost;
            MaxHitPoints = maxHitPoints;
            HitPoints = maxHitPoints;
            Skill = new SkillRuntimeState();
            Skill.ResetUnavailable();
        }

        public bool IsDeployed { get; private set; }
        public GridCoord Cell { get; private set; }
        public GridDirection Facing { get; private set; }
        public long NextAttackTick { get; private set; }
        public int DeploymentCount { get; private set; }
        public int LastDeploymentCost { get; private set; }
        public int NextDeploymentCost { get; private set; }
        public int MaxHitPoints { get; }
        public int HitPoints { get; private set; }
        public bool IsDefeated { get; private set; }
        public SkillRuntimeState Skill { get; }

        internal void Deploy(GridCoord cell, GridDirection facing, long nextAttackTick,
            int paidCost, int nextDeploymentCost)
        {
            HitPoints = MaxHitPoints;
            IsDefeated = false;
            Cell = cell;
            Facing = facing;
            NextAttackTick = nextAttackTick;
            LastDeploymentCost = paidCost;
            DeploymentCount++;
            NextDeploymentCost = nextDeploymentCost;
            IsDeployed = true;
            Skill.BeginCharging();
        }

        internal void SetNextAttackTick(long nextAttackTick)
        {
            NextAttackTick = nextAttackTick;
        }

        internal void Retreat()
        {
            IsDeployed = false;
            IsDefeated = false;
            HitPoints = MaxHitPoints;
            Skill.ResetUnavailable();
        }

        internal void TakeDamage(int damage)
        {
            if (!IsDeployed || damage <= 0)
            {
                return;
            }

            HitPoints = System.Math.Max(0, HitPoints - damage);
        }

        internal void Defeat()
        {
            HitPoints = 0;
            IsDeployed = false;
            IsDefeated = true;
            Skill.ResetUnavailable();
        }

        internal void Heal(int amount)
        {
            if (!IsDeployed || IsDefeated || amount <= 0)
            {
                return;
            }

            HitPoints = System.Math.Min(MaxHitPoints, HitPoints + amount);
        }
    }

    public sealed class BattleState
    {
        private readonly List<BattleEnemy> _enemies = new List<BattleEnemy>();
        private readonly IReadOnlyList<BattleEnemy> _readOnlyEnemies;

        internal BattleState(BattleRules rules)
        {
            Life = rules.InitialLife;
            CommandPoints = rules.InitialCommandPoints;
            Outcome = BattleOutcome.Running;
            Pathfinder = new PathfinderRuntimeState(
                rules.GetPathfinderDeploymentCost(0),
                rules.PathfinderMaxHitPoints);
            _readOnlyEnemies = _enemies.AsReadOnly();
        }

        public long CurrentTick { get; internal set; }
        public int Life { get; internal set; }
        public int CommandPoints { get; internal set; }
        public int SpawnedEnemyCount { get; internal set; }
        public int SettledEnemyCount { get; internal set; }
        public BattleOutcome Outcome { get; internal set; }
        public IReadOnlyList<BattleEnemy> Enemies => _readOnlyEnemies;
        public PathfinderRuntimeState Pathfinder { get; }

        internal void AddEnemy(BattleEnemy enemy)
        {
            _enemies.Add(enemy);
        }
    }
}
