using System;
using System.Collections.Generic;
using Bastion.Core.Grid;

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
        internal BattleEnemy(int sequence, int hitPoints)
        {
            Sequence = sequence;
            HitPoints = hitPoints;
            SettlementState = EnemySettlementState.Alive;
        }

        public int Sequence { get; }
        public int HitPoints { get; internal set; }
        public EnemySettlementState SettlementState { get; internal set; }
    }

    public sealed class PathfinderRuntimeState
    {
        public bool IsDeployed { get; private set; }
        public GridCoord Cell { get; private set; }
        public GridDirection Facing { get; private set; }
        public long NextAttackTick { get; private set; }

        internal void Deploy(GridCoord cell, GridDirection facing, long nextAttackTick)
        {
            Cell = cell;
            Facing = facing;
            NextAttackTick = nextAttackTick;
            IsDeployed = true;
        }
    }

    public sealed class BattleState
    {
        private readonly List<BattleEnemy> _enemies = new List<BattleEnemy>();
        private readonly IReadOnlyList<BattleEnemy> _readOnlyEnemies;

        internal BattleState(BattleRules rules)
        {
            Life = rules.InitialLife;
            Outcome = BattleOutcome.Running;
            Pathfinder = new PathfinderRuntimeState();
            _readOnlyEnemies = _enemies.AsReadOnly();
        }

        public long CurrentTick { get; internal set; }
        public int Life { get; internal set; }
        public int SpawnedEnemyCount { get; internal set; }
        public int SettledEnemyCount { get; internal set; }
        public BattleOutcome Outcome { get; internal set; }
        public IReadOnlyList<BattleEnemy> Enemies => _readOnlyEnemies;
        public PathfinderRuntimeState Pathfinder { get; }
    }

    public sealed class BattleSession
    {
        private PendingDeployment? _pendingDeployment;

        public BattleSession(BattleRules rules)
        {
            Rules = rules ?? throw new ArgumentNullException(nameof(rules));
            State = new BattleState(rules);
        }

        public BattleRules Rules { get; }
        public BattleState State { get; }

        public bool TryQueueDeploy(GridCoord cell, GridDirection direction)
        {
            if (State.Outcome != BattleOutcome.Running ||
                State.Pathfinder.IsDeployed ||
                _pendingDeployment.HasValue ||
                cell != Rules.DeploymentCell ||
                !Enum.IsDefined(typeof(GridDirection), direction))
            {
                return false;
            }

            _pendingDeployment = new PendingDeployment(cell, direction);
            return true;
        }

        public IReadOnlyList<BattlePresentationResult> Tick()
        {
            if (State.Outcome != BattleOutcome.Running)
            {
                return Array.Empty<BattlePresentationResult>();
            }

            State.CurrentTick++;
            ApplyDeployment();
            return Array.Empty<BattlePresentationResult>();
        }

        private void ApplyDeployment()
        {
            if (!_pendingDeployment.HasValue)
            {
                return;
            }

            PendingDeployment deployment = _pendingDeployment.Value;
            State.Pathfinder.Deploy(deployment.Cell, deployment.Direction, State.CurrentTick);
            _pendingDeployment = null;
        }

        private readonly struct PendingDeployment
        {
            public PendingDeployment(GridCoord cell, GridDirection direction)
            {
                Cell = cell;
                Direction = direction;
            }

            public GridCoord Cell { get; }
            public GridDirection Direction { get; }
        }
    }
}
