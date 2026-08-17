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

    public enum WavePhase
    {
        Preparing,
        Active,
        Resting,
        Completed
    }

    public sealed class BattleEnemy
    {
        internal BattleEnemy(
            int sequence,
            int waveIndex,
            EnemyRuntimeState runtimeState,
            int currentHp,
            EnemyKind enemyKind)
        {
            if (waveIndex < 0)
                throw new System.ArgumentOutOfRangeException(nameof(waveIndex));
            Sequence = sequence;
            WaveIndex = waveIndex;
            RuntimeState = runtimeState ??
                throw new System.ArgumentNullException(nameof(runtimeState));
            HP = currentHp;
            EnemyKind = enemyKind;
            Settlement = EnemySettlementState.Alive;
        }

        internal BattleEnemy(
            int sequence,
            int waveIndex,
            EnemyRuntimeState runtimeState,
            int currentHp)
            : this(sequence, waveIndex, runtimeState, currentHp, EnemyKind.Drifter)
        {
        }

        public int Sequence { get; }
        public int WaveIndex { get; }
        public EnemyRuntimeState RuntimeState { get; }
        public int HP { get; internal set; }
        public EnemySettlementState Settlement { get; internal set; }
        public bool IsAlive => Settlement == EnemySettlementState.Alive;
        public bool IsBlocked { get; internal set; }
        public int BlockOrder { get; internal set; }
        public long NextAttackTick { get; internal set; } = long.MaxValue;
        public EnemyKind EnemyKind { get; }
        public int ChargeTicks { get; internal set; }
        public float DomainMoveSpeed { get; internal set; }
        public int PendingImpactDamage { get; internal set; }
        public long PendingImpactResolveTick { get; internal set; } = long.MaxValue;
        public bool HasPendingImpact => PendingImpactResolveTick != long.MaxValue;
        public Bastion.Core.Math.Float2 Position => RuntimeState.Position;
        public EnemyMovementState Movement => RuntimeState.State;
    }

    public sealed class BattleWaveRecord
    {
        internal BattleWaveRecord(int waveIndex)
        {
            WaveIndex = waveIndex;
        }

        public int WaveIndex { get; }
        public int SpawnedCount { get; internal set; }
        public int SettledCount { get; internal set; }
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
        public int RemainingRedeployTicks { get; private set; }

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
            RemainingRedeployTicks = 0;
            IsDeployed = true;
            Skill.BeginCharging();
        }

        internal void SetNextAttackTick(long nextAttackTick)
        {
            NextAttackTick = nextAttackTick;
        }

        internal void Retreat(int redeployCooldownTicks)
        {
            IsDeployed = false;
            IsDefeated = false;
            HitPoints = MaxHitPoints;
            Skill.ResetUnavailable();
            BeginRedeployCooldown(redeployCooldownTicks);
        }

        internal void TakeDamage(int damage)
        {
            if (!IsDeployed || damage <= 0)
            {
                return;
            }

            HitPoints = System.Math.Max(0, HitPoints - damage);
        }

        internal void Defeat(int redeployCooldownTicks)
        {
            HitPoints = 0;
            IsDeployed = false;
            IsDefeated = true;
            Skill.ResetUnavailable();
            BeginRedeployCooldown(redeployCooldownTicks);
        }

        internal void AdvanceRedeployCooldown()
        {
            if (RemainingRedeployTicks > 0)
                RemainingRedeployTicks--;
        }

        private void BeginRedeployCooldown(int durationTicks)
        {
            if (durationTicks <= 0)
                throw new System.ArgumentOutOfRangeException(nameof(durationTicks));
            RemainingRedeployTicks = durationTicks;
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
        private readonly List<BattleWaveRecord> _waveRecords = new List<BattleWaveRecord>();
        private readonly IReadOnlyList<BattleWaveRecord> _readOnlyWaveRecords;

        internal BattleState(BattleRules rules, bool automaticWaveScheduling)
        {
            Life = rules.InitialLife;
            CommandPoints = rules.InitialCommandPoints;
            Outcome = BattleOutcome.Running;
            Pathfinder = new PathfinderRuntimeState(
                rules.GetPathfinderDeploymentCost(0),
                rules.PathfinderMaxHitPoints);
            _readOnlyEnemies = _enemies.AsReadOnly();
            for (int i = 0; i < rules.Waves.Count; i++)
            {
                _waveRecords.Add(new BattleWaveRecord(i));
            }
            _readOnlyWaveRecords = _waveRecords.AsReadOnly();

            int firstDelay = rules.Waves[0].StartDelayTicks;
            WavePhase = automaticWaveScheduling
                ? (firstDelay > 0 ? WavePhase.Preparing : WavePhase.Active)
                : WavePhase.Active;
            CurrentWaveIndex = 0;
            RemainingPhaseTicks = automaticWaveScheduling ? firstDelay : 0;
            CurrentWaveSpawnedCount = 0;
            CurrentWaveSettledCount = 0;
            CurrentSpawnGroupIndex = 0;
            CurrentSpawnGroupSpawnedCount = 0;
            RemainingGroupDelayTicks = 0;
            IsGroupDelayActive = false;
            NextWaveSpawnTick = automaticWaveScheduling && firstDelay == 0
                ? 1L
                : (long?)null;
        }

        public long CurrentTick { get; internal set; }
        public int Life { get; internal set; }
        public int CommandPoints { get; internal set; }
        public int SpawnedEnemyCount { get; internal set; }
        public int SettledEnemyCount { get; internal set; }
        public BattleOutcome Outcome { get; internal set; }
        public WavePhase WavePhase { get; internal set; }
        public int CurrentWaveIndex { get; internal set; }
        public int RemainingPhaseTicks { get; internal set; }
        public int CurrentWaveSpawnedCount { get; internal set; }
        public int CurrentWaveSettledCount { get; internal set; }
        public int CurrentSpawnGroupIndex { get; internal set; }
        public int CurrentSpawnGroupSpawnedCount { get; internal set; }
        public int RemainingGroupDelayTicks { get; internal set; }
        public bool IsGroupDelayActive { get; internal set; }
        public long? NextWaveSpawnTick { get; internal set; }
        public IReadOnlyList<BattleEnemy> Enemies => _readOnlyEnemies;
        public IReadOnlyList<BattleWaveRecord> WaveRecords => _readOnlyWaveRecords;
        public PathfinderRuntimeState Pathfinder { get; }

        internal void AddEnemy(BattleEnemy enemy)
        {
            _enemies.Add(enemy);
        }
    }
}
