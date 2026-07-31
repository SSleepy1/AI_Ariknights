using System;
using System.Collections.Generic;
using Bastion.Core.Grid;
using Bastion.Gameplay.Enemies;

namespace Bastion.Gameplay.Battle
{
    public sealed class BattleSession
    {
        private const double TickDuration = 1.0 / 30.0;

        private readonly EnemyMovementSystem _movementSystem = new EnemyMovementSystem();
        private readonly List<BattlePresentationResult> _tickResults =
            new List<BattlePresentationResult>();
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
            _tickResults.Clear();
            ApplyDeployment();
            SpawnScheduledEnemy();
            AdvanceAliveEnemies();
            ResolveLeaks();
            ResolveOutcome();
            return _tickResults.Count == 0
                ? Array.Empty<BattlePresentationResult>()
                : Array.AsReadOnly(_tickResults.ToArray());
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

        private void SpawnScheduledEnemy()
        {
            while (State.SpawnedEnemyCount < Rules.EnemyCount &&
                State.CurrentTick >= 1L + State.SpawnedEnemyCount * Rules.SpawnIntervalTicks)
            {
                int sequence = State.SpawnedEnemyCount;
                var runtimeState = new EnemyRuntimeState(Rules.Path, Rules.EnemyMoveSpeed);
                State.AddEnemy(new BattleEnemy(sequence, runtimeState, Rules.EnemyHitPoints));
                State.SpawnedEnemyCount++;
            }
        }

        private void AdvanceAliveEnemies()
        {
            for (int index = 0; index < State.Enemies.Count; index++)
            {
                BattleEnemy enemy = State.Enemies[index];
                if (enemy.SettlementState == EnemySettlementState.Alive && !enemy.IsBlocked)
                {
                    _movementSystem.Advance(enemy.RuntimeState, TickDuration);
                }
            }
        }

        private void ResolveLeaks()
        {
            for (int index = 0; index < State.Enemies.Count; index++)
            {
                BattleEnemy enemy = State.Enemies[index];
                if (enemy.SettlementState != EnemySettlementState.Alive ||
                    enemy.RuntimeState.State != EnemyMovementState.Reached)
                {
                    continue;
                }

                enemy.SettlementState = EnemySettlementState.Leaked;
                State.Life--;
                State.SettledEnemyCount++;
                _tickResults.Add(BattlePresentationResult.EnemyLeaked(enemy.Sequence, 1));
            }
        }

        private void ResolveOutcome()
        {
            if (State.Life <= 0)
            {
                State.Life = 0;
                State.Outcome = BattleOutcome.Defeat;
            }
            else if (State.SpawnedEnemyCount == Rules.EnemyCount &&
                State.SettledEnemyCount == Rules.EnemyCount)
            {
                State.Outcome = BattleOutcome.Victory;
            }

            if (State.Outcome != BattleOutcome.Running)
            {
                _tickResults.Add(BattlePresentationResult.BattleEnded(State.Outcome));
            }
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
