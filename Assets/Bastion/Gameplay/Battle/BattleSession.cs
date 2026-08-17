using System;
using System.Collections.Generic;
using Bastion.Core.Grid;
using Bastion.Core.Math;
using Bastion.Gameplay.Enemies;

namespace Bastion.Gameplay.Battle
{
    public sealed class BattleSession
    {
        private const double TickDuration = 1.0 / 30.0;

        private readonly EnemyMovementSystem _movementSystem = new EnemyMovementSystem();
        private readonly List<BattlePresentationResult> _tickResults =
            new List<BattlePresentationResult>();
        private readonly bool _automaticWaveScheduling;
        private PendingDeployment? _pendingDeployment;
        private bool _pendingRetreat;
        private bool _pendingSkillActivation;
        private int _nextBlockOrder;

        public BattleSession(BattleRules rules) : this(rules, true) { }

        private BattleSession(BattleRules rules, bool automaticWaveScheduling)
        {
            Rules = rules ?? throw new ArgumentNullException(nameof(rules));
            _automaticWaveScheduling = automaticWaveScheduling;
            State = new BattleState(rules, automaticWaveScheduling);
        }

        internal static BattleSession CreateWithoutAutomaticWavesForTests(BattleRules rules) =>
            new BattleSession(rules, false);

        public BattleRules Rules { get; }
        public BattleState State { get; }
        public bool HasPendingDeployment => _pendingDeployment.HasValue;
        public bool HasPendingSkillActivation => _pendingSkillActivation;

        public bool TryQueueDeploy(GridCoord cell, GridDirection direction)
        {
            int deploymentCost = State.Pathfinder.NextDeploymentCost;
            if (State.Outcome != BattleOutcome.Running ||
                State.Pathfinder.IsDeployed ||
                State.Pathfinder.RemainingRedeployTicks > 0 ||
                _pendingDeployment.HasValue ||
                _pendingRetreat ||
                _pendingSkillActivation ||
                State.CommandPoints < deploymentCost ||
                !Rules.Map.IsPathfinderLegal(cell) ||
                !Enum.IsDefined(typeof(GridDirection), direction))
            {
                return false;
            }

            _pendingDeployment = new PendingDeployment(cell, direction, deploymentCost);
            return true;
        }

        public bool TryQueueRetreat()
        {
            if (State.Outcome != BattleOutcome.Running ||
                !State.Pathfinder.IsDeployed ||
                _pendingRetreat ||
                _pendingDeployment.HasValue ||
                _pendingSkillActivation)
            {
                return false;
            }

            _pendingRetreat = true;
            return true;
        }

        public bool TryQueueSkillActivation()
        {
            if (State.Outcome != BattleOutcome.Running ||
                !State.Pathfinder.IsDeployed || State.Pathfinder.IsDefeated ||
                State.Pathfinder.HitPoints >= State.Pathfinder.MaxHitPoints ||
                State.Pathfinder.Skill.Lifecycle != SkillLifecycleState.Ready ||
                _pendingDeployment.HasValue || _pendingRetreat || _pendingSkillActivation)
            {
                return false;
            }

            _pendingSkillActivation = true;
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
            bool redeployCooldownWasActive = State.Pathfinder.RemainingRedeployTicks > 0;
            State.Pathfinder.AdvanceRedeployCooldown();
            AdvanceWaveScheduleAtTickStart();
            RecoverCommandPoints();
            ApplyRetreat();
            ApplyDeployment(redeployCooldownWasActive);
            ApplySkillActivation();
            AdvancePathfinderSkill();
            ClearInvalidRelationships();
            EstablishBlocksForEnemiesAtDeploymentNode();
            ResolveDueRusherImpacts();
            ResolvePathfinderDefeat();
            ResolvePathfinderAttack();
            ResolveDeaths();
            ResolveEnemyAttacks();
            ResolvePathfinderDefeat();
            AdvanceAliveUnblockedEnemies();
            ResolveLeaks();
            ResolveOutcomeAndWaveTransition();
            return _tickResults.Count == 0
                ? Array.Empty<BattlePresentationResult>()
                : Array.AsReadOnly(_tickResults.ToArray());
        }

        private void RecoverCommandPoints()
        {
            if (State.CurrentTick % Rules.CommandPointRecoveryIntervalTicks == 0 &&
                State.CommandPoints < Rules.MaxCommandPoints)
            {
                State.CommandPoints++;
            }
        }

        private void ApplyDeployment(bool redeployCooldownWasActive)
        {
            if (!_pendingDeployment.HasValue)
            {
                return;
            }

            PendingDeployment deployment = _pendingDeployment.Value;
            _pendingDeployment = null;
            if (redeployCooldownWasActive ||
                State.Outcome != BattleOutcome.Running ||
                State.Pathfinder.IsDeployed ||
                State.Pathfinder.RemainingRedeployTicks > 0 ||
                State.CommandPoints < deployment.Cost ||
                deployment.Cost != State.Pathfinder.NextDeploymentCost ||
                !Rules.Map.IsPathfinderLegal(deployment.Cell) ||
                !Enum.IsDefined(typeof(GridDirection), deployment.Direction))
            {
                return;
            }

            State.CommandPoints -= deployment.Cost;
            int nextDeploymentCost = Rules.GetPathfinderDeploymentCost(
                State.Pathfinder.DeploymentCount + 1);
            State.Pathfinder.Deploy(deployment.Cell, deployment.Direction, State.CurrentTick,
                deployment.Cost, nextDeploymentCost);
        }

        private void ApplySkillActivation()
        {
            if (!_pendingSkillActivation)
            {
                return;
            }

            _pendingSkillActivation = false;
            if (State.Outcome != BattleOutcome.Running ||
                !State.Pathfinder.IsDeployed || State.Pathfinder.IsDefeated ||
                State.Pathfinder.HitPoints >= State.Pathfinder.MaxHitPoints ||
                State.Pathfinder.Skill.Lifecycle != SkillLifecycleState.Ready)
            {
                return;
            }

            State.Pathfinder.Skill.Activate(Rules.PathfinderSkill);
            _tickResults.Add(BattlePresentationResult.PathfinderSkillActivated());
        }

        private void AdvancePathfinderSkill()
        {
            SkillRuntimeState skill = State.Pathfinder.Skill;
            if (skill.Lifecycle == SkillLifecycleState.Charging)
            {
                skill.AdvanceCharging(Rules.PathfinderSkill);
                return;
            }

            if (skill.Lifecycle != SkillLifecycleState.Active)
            {
                return;
            }

            int healing = EmergencyRepairEffect.CalculateTickHealing(
                Rules.PathfinderSkill, skill.HealingRemainder, out int nextRemainder);
            State.Pathfinder.Heal(healing);
            skill.CompleteActiveTick(Rules.PathfinderSkill, nextRemainder);
        }

        private void ApplyRetreat()
        {
            if (!_pendingRetreat)
            {
                return;
            }

            int refund = Math.Min(
                State.Pathfinder.LastDeploymentCost / 2,
                Rules.PathfinderBaseDeploymentCost);
            State.CommandPoints = Math.Min(Rules.MaxCommandPoints, State.CommandPoints + refund);
            State.Pathfinder.Retreat(Rules.RedeployCooldownTicks);
            ReleaseAllBlocks();

            _pendingRetreat = false;
        }

        private void AdvanceWaveScheduleAtTickStart()
        {
            if (!_automaticWaveScheduling) return;

            if (State.WavePhase == WavePhase.Preparing || State.WavePhase == WavePhase.Resting)
            {
                if (State.RemainingPhaseTicks > 0)
                {
                    State.RemainingPhaseTicks--;
                    if (State.RemainingPhaseTicks == 0)
                    {
                        State.WavePhase = WavePhase.Active;
                        SpawnCurrentWaveEnemy();
                    }
                    return;
                }

                State.WavePhase = WavePhase.Active;
                SpawnCurrentWaveEnemy();
                return;
            }

            if (State.WavePhase != WavePhase.Active)
            {
                return;
            }

            if (State.IsGroupDelayActive)
            {
                if (State.RemainingGroupDelayTicks > 0)
                {
                    State.RemainingGroupDelayTicks--;
                    if (State.RemainingGroupDelayTicks == 0)
                    {
                        State.IsGroupDelayActive = false;
                        SpawnCurrentWaveEnemy();
                    }
                    return;
                }

                State.IsGroupDelayActive = false;
                SpawnCurrentWaveEnemy();
                return;
            }

            if (State.NextWaveSpawnTick.HasValue &&
                State.CurrentTick >= State.NextWaveSpawnTick.Value)
            {
                SpawnCurrentWaveEnemy();
            }
        }

        private void SpawnCurrentWaveEnemy()
        {
            WaveDefinition wave = Rules.Waves[State.CurrentWaveIndex];
            SpawnGroupDefinition group = wave.SpawnGroups[State.CurrentSpawnGroupIndex];
            EnemyDefinition definition = Rules.GetEnemyDefinition(group.EnemyKind);
            int sequence = State.SpawnedEnemyCount;
            var runtime = new EnemyRuntimeState(Rules.Path, definition.BaseMoveSpeed);
            var enemy = new BattleEnemy(
                sequence, State.CurrentWaveIndex, runtime, definition.MaxHitPoints, group.EnemyKind);
            enemy.DomainMoveSpeed = definition.BaseMoveSpeed;
            State.AddEnemy(enemy);
            State.SpawnedEnemyCount++;
            State.CurrentWaveSpawnedCount++;
            State.CurrentSpawnGroupSpawnedCount++;
            State.WaveRecords[State.CurrentWaveIndex].SpawnedCount++;

            if (State.CurrentSpawnGroupSpawnedCount < group.EnemyCount)
            {
                State.NextWaveSpawnTick = State.CurrentTick + group.SpawnIntervalTicks;
                return;
            }

            State.NextWaveSpawnTick = null;
            int nextGroupIndex = State.CurrentSpawnGroupIndex + 1;
            if (nextGroupIndex < wave.SpawnGroups.Count)
            {
                State.CurrentSpawnGroupIndex = nextGroupIndex;
                State.CurrentSpawnGroupSpawnedCount = 0;
                State.RemainingGroupDelayTicks =
                    wave.SpawnGroups[nextGroupIndex].DelayAfterPreviousGroupTicks;
                State.IsGroupDelayActive = true;
                return;
            }

            TransitionAfterCurrentWaveFinishedSpawning();
        }

        private void TransitionAfterCurrentWaveFinishedSpawning()
        {
            if (State.CurrentWaveIndex == Rules.Waves.Count - 1)
            {
                State.WavePhase = WavePhase.Completed;
                State.RemainingPhaseTicks = 0;
                return;
            }

            State.CurrentWaveIndex++;
            State.WavePhase = WavePhase.Resting;
            State.RemainingPhaseTicks = Rules.Waves[State.CurrentWaveIndex].StartDelayTicks;
            State.CurrentWaveSpawnedCount = 0;
            State.CurrentWaveSettledCount = 0;
            State.CurrentSpawnGroupIndex = 0;
            State.CurrentSpawnGroupSpawnedCount = 0;
            State.RemainingGroupDelayTicks = 0;
            State.IsGroupDelayActive = false;
        }

        private void ClearInvalidRelationships()
        {
            for (int index = 0; index < State.Enemies.Count; index++)
            {
                BattleEnemy enemy = State.Enemies[index];
                if (!enemy.IsAlive || enemy.RuntimeState.State == EnemyMovementState.Reached)
                {
                    ReleaseBlock(enemy);
                }
            }
        }

        private void EstablishBlocksForEnemiesAtDeploymentNode()
        {
            if (!TryGetActiveBlockingMoveNode(out int nodeIndex)) return;

            Float2 center = Rules.Map.Grid.GetWorldCenter(State.Pathfinder.Cell);
            for (int index = 0; index < State.Enemies.Count; index++)
            {
                BattleEnemy enemy = State.Enemies[index];
                if (enemy.IsAlive && !enemy.IsBlocked &&
                    enemy.RuntimeState.CurrentMoveNodeIndex == nodeIndex &&
                    enemy.RuntimeState.NextNodeIndex == nodeIndex + 1 &&
                    enemy.Position.Equals(center) &&
                    CountBlocks() < Rules.BlockCount)
                {
                    Block(enemy);
                }
            }
        }

        private void ResolveDueRusherImpacts()
        {
            for (int index = 0; index < State.Enemies.Count; index++)
            {
                BattleEnemy enemy = State.Enemies[index];
                if (!enemy.HasPendingImpact)
                {
                    continue;
                }

                if (!enemy.IsAlive || !enemy.IsBlocked ||
                    State.CurrentTick < enemy.PendingImpactResolveTick)
                {
                    continue;
                }

                if (State.CurrentTick > enemy.PendingImpactResolveTick ||
                    enemy.EnemyKind != EnemyKind.Rusher)
                {
                    ClearPendingImpact(enemy);
                    continue;
                }

                int damage = enemy.PendingImpactDamage;
                ClearPendingImpact(enemy);
                State.Pathfinder.TakeDamage(damage);
                _tickResults.Add(BattlePresentationResult.RusherImpactResolved(
                    enemy.Sequence, damage));

                if (State.Pathfinder.HitPoints <= 0)
                {
                    ResolvePathfinderDefeat();
                    break;
                }
            }
        }

        private static void ClearPendingImpact(BattleEnemy enemy)
        {
            enemy.PendingImpactDamage = 0;
            enemy.PendingImpactResolveTick = long.MaxValue;
        }

        private bool TryGetActiveBlockingMoveNode(out int nodeIndex)
        {
            if (!State.Pathfinder.IsDeployed)
            {
                nodeIndex = -1;
                return false;
            }

            return Rules.Map.TryGetBlockingMoveNodeIndex(State.Pathfinder.Cell, out nodeIndex);
        }

        private void ResolvePathfinderAttack()
        {
            if (!State.Pathfinder.IsDeployed || State.CurrentTick < State.Pathfinder.NextAttackTick)
            {
                return;
            }

            BattleEnemy target = SelectTarget();
            if (target == null)
            {
                return;
            }

            ApplyDamage(target, Rules.AttackDamage);
            State.Pathfinder.SetNextAttackTick(State.CurrentTick + Rules.AttackIntervalTicks);
        }

        private void ResolveDeaths()
        {
            for (int index = 0; index < State.Enemies.Count; index++)
            {
                BattleEnemy enemy = State.Enemies[index];
                if (!enemy.IsAlive || enemy.HP > 0)
                {
                    continue;
                }

                enemy.Settlement = EnemySettlementState.Dead;
                ReleaseBlock(enemy);
                State.SettledEnemyCount++;
                RecordWaveSettlement(enemy);
                _tickResults.Add(BattlePresentationResult.EnemyDied(enemy.Sequence));
            }
        }

        private void ResolveEnemyAttacks()
        {
            if (!State.Pathfinder.IsDeployed)
            {
                return;
            }

            for (int index = 0; index < State.Enemies.Count; index++)
            {
                if (State.Pathfinder.HitPoints <= 0)
                {
                    return;
                }

                BattleEnemy enemy = State.Enemies[index];
                if (!enemy.IsAlive || !enemy.IsBlocked ||
                    State.CurrentTick < enemy.NextAttackTick)
                {
                    continue;
                }

                EnemyDefinition definition = Rules.GetEnemyDefinition(enemy.EnemyKind);
                State.Pathfinder.TakeDamage(definition.AttackDamage);
                enemy.NextAttackTick = State.CurrentTick + definition.AttackIntervalTicks;
                _tickResults.Add(BattlePresentationResult.EnemyDamageResolved(
                    enemy.Sequence, definition.AttackDamage));
            }
        }

        private void ResolvePathfinderDefeat()
        {
            if (!State.Pathfinder.IsDeployed || State.Pathfinder.HitPoints > 0)
            {
                return;
            }

            State.Pathfinder.Defeat(Rules.RedeployCooldownTicks);
            ReleaseAllBlocks();
            _tickResults.Add(BattlePresentationResult.PathfinderDefeated());
        }

        private void AdvanceAliveUnblockedEnemies()
        {
            bool hasActiveBlockingNode = TryGetActiveBlockingMoveNode(out int nodeIndex);
            for (int index = 0; index < State.Enemies.Count; index++)
            {
                BattleEnemy enemy = State.Enemies[index];
                if (!enemy.IsAlive || enemy.IsBlocked)
                {
                    continue;
                }

                EnemyDefinition definition = Rules.GetEnemyDefinition(enemy.EnemyKind);
                bool shouldStopAtBlockingNode = hasActiveBlockingNode &&
                    enemy.RuntimeState.CurrentMoveNodeIndex < nodeIndex &&
                    CountBlocks() < Rules.BlockCount;

                if (definition.MaxChargeTicks == 0)
                {
                    if (shouldStopAtBlockingNode)
                    {
                        if (_movementSystem.AdvanceUntilMoveNode(
                            enemy.RuntimeState, TickDuration, nodeIndex))
                        {
                            Block(enemy);
                        }
                    }
                    else
                    {
                        _movementSystem.Advance(enemy.RuntimeState, TickDuration);
                    }

                    continue;
                }

                double beforeX = enemy.RuntimeState.PreciseX;
                double beforeY = enemy.RuntimeState.PreciseY;
                int candidateCharge = Math.Min(
                    definition.MaxChargeTicks, enemy.ChargeTicks + 1);
                float candidateSpeed = definition.GetMoveSpeedForCharge(candidateCharge);

                bool blockedNow = false;
                if (shouldStopAtBlockingNode)
                {
                    blockedNow = _movementSystem.AdvanceUntilMoveNode(
                        enemy.RuntimeState, TickDuration, nodeIndex, candidateSpeed);
                }
                else
                {
                    _movementSystem.Advance(
                        enemy.RuntimeState, TickDuration, candidateSpeed);
                }

                if (blockedNow)
                {
                    if (enemy.RuntimeState.PreciseX != beforeX ||
                        enemy.RuntimeState.PreciseY != beforeY)
                    {
                        enemy.ChargeTicks = candidateCharge;
                        enemy.DomainMoveSpeed = candidateSpeed;
                    }

                    Block(enemy);
                    continue;
                }

                if (enemy.RuntimeState.State == EnemyMovementState.Waiting)
                {
                    ResetRusherCharge(enemy, definition);
                }
                else if (enemy.RuntimeState.State == EnemyMovementState.Moving &&
                         (enemy.RuntimeState.PreciseX != beforeX ||
                          enemy.RuntimeState.PreciseY != beforeY))
                {
                    enemy.ChargeTicks = candidateCharge;
                    enemy.DomainMoveSpeed = candidateSpeed;
                }
            }
        }

        private static void ResetRusherCharge(
            BattleEnemy enemy, EnemyDefinition definition)
        {
            enemy.ChargeTicks = 0;
            enemy.DomainMoveSpeed = definition.BaseMoveSpeed;
        }

        private BattleEnemy SelectTarget()
        {
            BattleEnemy selected = null;
            for (int index = 0; index < State.Enemies.Count; index++)
            {
                BattleEnemy enemy = State.Enemies[index];
                if (!enemy.IsAlive || !enemy.IsBlocked)
                {
                    continue;
                }

                if (selected == null || enemy.BlockOrder < selected.BlockOrder)
                {
                    selected = enemy;
                }
            }

            if (selected != null)
            {
                return selected;
            }

            GridCoord[] cells = Rules.AttackRange.GetCells(State.Pathfinder.Cell, State.Pathfinder.Facing);
            for (int index = 0; index < State.Enemies.Count; index++)
            {
                BattleEnemy enemy = State.Enemies[index];
                if (!enemy.IsAlive ||
                    !Rules.Map.Grid.TryGetCell(enemy.Position, out GridCoord enemyCell) ||
                    !Contains(cells, enemyCell))
                {
                    continue;
                }

                if (selected == null ||
                    enemy.RuntimeState.Path.GetRemainingDistance(enemy.RuntimeState.NextNodeIndex, enemy.Position) <
                        selected.RuntimeState.Path.GetRemainingDistance(selected.RuntimeState.NextNodeIndex, selected.Position) ||
                    (enemy.RuntimeState.Path.GetRemainingDistance(enemy.RuntimeState.NextNodeIndex, enemy.Position) ==
                        selected.RuntimeState.Path.GetRemainingDistance(selected.RuntimeState.NextNodeIndex, selected.Position) &&
                        enemy.Sequence < selected.Sequence))
                {
                    selected = enemy;
                }
            }

            return selected;
        }

        private void ApplyDamage(BattleEnemy enemy, int damage)
        {
            enemy.HP = Math.Max(0, enemy.HP - damage);
            _tickResults.Add(BattlePresentationResult.DamageResolved(enemy.Sequence, damage));
        }

        private void Block(BattleEnemy enemy)
        {
            bool wasBlocked = enemy.IsBlocked;
            enemy.IsBlocked = true;
            enemy.BlockOrder = ++_nextBlockOrder;
            enemy.NextAttackTick = State.CurrentTick + Rules.EnemyAttackIntervalTicks;

            if (!wasBlocked)
            {
                EnemyDefinition definition = Rules.GetEnemyDefinition(enemy.EnemyKind);
                if (definition.HasImpact)
                {
                    enemy.PendingImpactDamage = definition.CalculateImpactDamage(enemy.ChargeTicks);
                    enemy.PendingImpactResolveTick = State.CurrentTick + 1;
                    ResetRusherCharge(enemy, definition);
                }
            }
        }

        private void ReleaseBlock(BattleEnemy enemy)
        {
            enemy.IsBlocked = false;
            enemy.NextAttackTick = long.MaxValue;
            enemy.PendingImpactDamage = 0;
            enemy.PendingImpactResolveTick = long.MaxValue;
        }

        private void ReleaseAllBlocks()
        {
            for (int index = 0; index < State.Enemies.Count; index++)
            {
                ReleaseBlock(State.Enemies[index]);
            }
        }

        private int CountBlocks()
        {
            int count = 0;
            for (int index = 0; index < State.Enemies.Count; index++)
            {
                if (State.Enemies[index].IsAlive && State.Enemies[index].IsBlocked)
                {
                    count++;
                }
            }

            return count;
        }

        private static bool Contains(GridCoord[] cells, GridCoord cell)
        {
            for (int index = 0; index < cells.Length; index++)
            {
                if (cells[index] == cell)
                {
                    return true;
                }
            }

            return false;
        }

        private void ResolveLeaks()
        {
            for (int index = 0; index < State.Enemies.Count; index++)
            {
                BattleEnemy enemy = State.Enemies[index];
                if (!enemy.IsAlive ||
                    enemy.RuntimeState.State != EnemyMovementState.Reached)
                {
                    continue;
                }

                enemy.Settlement = EnemySettlementState.Leaked;
                ReleaseBlock(enemy);
                State.Life--;
                State.SettledEnemyCount++;
                RecordWaveSettlement(enemy);
                _tickResults.Add(BattlePresentationResult.EnemyLeaked(enemy.Sequence, 1));
            }
        }

        private void RecordWaveSettlement(BattleEnemy enemy)
        {
            if (enemy.WaveIndex >= 0 && enemy.WaveIndex < State.WaveRecords.Count)
            {
                State.WaveRecords[enemy.WaveIndex].SettledCount++;
            }

            if (_automaticWaveScheduling && enemy.WaveIndex == State.CurrentWaveIndex)
                State.CurrentWaveSettledCount++;
        }

        private void ResolveOutcomeAndWaveTransition()
        {
            if (State.Life <= 0)
            {
                State.Life = 0;
                CompleteBattle(BattleOutcome.Defeat);
                return;
            }

            if (State.SpawnedEnemyCount == Rules.EnemyCount &&
                State.SettledEnemyCount == Rules.EnemyCount)
            {
                CompleteBattle(BattleOutcome.Victory);
            }
        }

        private void CompleteBattle(BattleOutcome outcome)
        {
            if (State.Outcome != BattleOutcome.Running)
                return;

            State.Outcome = outcome;
            _tickResults.Add(BattlePresentationResult.BattleEnded(outcome));
        }

        internal BattleEnemy SpawnEnemyForTests()
        {
            return SpawnEnemyForTests(EnemyKind.Drifter);
        }

        internal BattleEnemy SpawnEnemyForTests(EnemyKind enemyKind)
        {
            if (_automaticWaveScheduling)
                throw new InvalidOperationException(
                    "Manual enemy injection requires the isolated test fixture.");

            EnemyDefinition definition = Rules.GetEnemyDefinition(enemyKind);
            BattleEnemy enemy = new BattleEnemy(
                State.SpawnedEnemyCount,
                State.CurrentWaveIndex,
                new EnemyRuntimeState(Rules.Path, definition.BaseMoveSpeed),
                definition.MaxHitPoints,
                enemyKind);
            enemy.DomainMoveSpeed = definition.BaseMoveSpeed;
            State.AddEnemy(enemy);
            State.SpawnedEnemyCount++;
            State.CurrentWaveSpawnedCount++;
            State.CurrentSpawnGroupSpawnedCount++;
            State.WaveRecords[State.CurrentWaveIndex].SpawnedCount++;
            return enemy;
        }

        internal void ApplyDamageForTests(int sequence, int damage)
        {
            BattleEnemy enemy = FindEnemy(sequence);
            ApplyDamage(enemy, damage);
            ResolveDeaths();
        }

        internal void LeakForTests(int sequence)
        {
            ResolveLeaksForEnemy(FindEnemy(sequence));
        }

        internal void SetProgressForTests(int sequence, int moveNodeIndex, double segmentProgress)
        {
            BattleEnemy enemy = FindEnemy(sequence);
            enemy.RuntimeState.CurrentMoveNodeIndex = moveNodeIndex;
            enemy.RuntimeState.NextNodeIndex = moveNodeIndex + 1;
            enemy.RuntimeState.SegmentProgress = segmentProgress;
            enemy.RuntimeState.MovementCompensation = 0.0;
            enemy.RuntimeState.State = EnemyMovementState.Moving;
        }

        internal void BlockForTests(int sequence)
        {
            Block(FindEnemy(sequence));
        }

        internal BattleEnemy SelectTargetForTests() => SelectTarget();

        private BattleEnemy FindEnemy(int sequence)
        {
            for (int index = 0; index < State.Enemies.Count; index++)
            {
                if (State.Enemies[index].Sequence == sequence)
                {
                    return State.Enemies[index];
                }
            }

            throw new ArgumentOutOfRangeException(nameof(sequence));
        }

        private void ResolveLeaksForEnemy(BattleEnemy enemy)
        {
            if (!enemy.IsAlive)
            {
                return;
            }

            enemy.Settlement = EnemySettlementState.Leaked;
            ReleaseBlock(enemy);
            State.Life--;
            State.SettledEnemyCount++;
        }

        private readonly struct PendingDeployment
        {
            public PendingDeployment(GridCoord cell, GridDirection direction, int cost)
            {
                Cell = cell;
                Direction = direction;
                Cost = cost;
            }

            public GridCoord Cell { get; }
            public GridDirection Direction { get; }
            public int Cost { get; }
        }
    }
}
