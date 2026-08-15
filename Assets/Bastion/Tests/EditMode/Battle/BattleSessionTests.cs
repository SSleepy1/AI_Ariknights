using System;
using System.Collections.Generic;
using System.Linq;
using Bastion.Core.Grid;
using Bastion.Core.Math;
using Bastion.Gameplay.Battle;
using Bastion.Tests.EditMode.Levels;
using NUnit.Framework;

namespace Bastion.Tests.EditMode.Battle
{
    public sealed class BattleSessionTests
    {
        [Test]
        public void SessionMap_ConvertsBetweenCellsAndWorldPositions()
        {
            BattleSession session = CreateSession();
            Bastion.Gameplay.Levels.BattleGridGeometry grid = session.Rules.Map.Grid;
            var deploymentCell = new GridCoord(3, 2);

            Assert.That(grid.GetWorldCenter(deploymentCell), Is.EqualTo(new Float2(-0.75f, -0.75f)));
            Assert.That(grid.GetCell(new Float2(-0.75f, -0.75f)), Is.EqualTo(deploymentCell));
            Assert.That(grid.GetCell(new Float2(0f, 0f)), Is.EqualTo(new GridCoord(4, 3)));
        }

        [Test]
        public void SessionsWithDifferentMaps_ProjectTheSameWorldPositionIndependently()
        {
            BattleSession prototype = CreateSession();
            BattleSession large = CreateLargeSession();
            BattleSession small = CreateSmallSession();
            var world = new Float2(-0.75f, -0.75f);

            Assert.That(prototype.Rules.Map.Grid.GetCell(world), Is.EqualTo(new GridCoord(3, 2)));
            Assert.That(large.Rules.Map.Grid.GetCell(world), Is.EqualTo(new GridCoord(7, 5)));
            Assert.That(small.Rules.Map.Grid.GetCell(world), Is.EqualTo(new GridCoord(1, 1)));

            Assert.That(small.TryQueueDeploy(new GridCoord(0, 0), GridDirection.North), Is.True);
            Assert.That(large.TryQueueDeploy(new GridCoord(15, 0), GridDirection.North), Is.True);
            Assert.That(small.Rules.Map.Grid.TryGetCell(new Float2(-3.01f, 0f), out _), Is.False);
            Assert.That(small.Rules.Map.Grid.TryGetCell(new Float2(3f, 0f), out _), Is.False);
            Assert.That(prototype.Rules.Map.Grid.TryGetCell(new Float2(6f, 0f), out _), Is.False);
        }

        [Test]
        public void TryQueueDeploy_AppliesOneValidPendingDeploymentOnNextTick()
        {
            BattleSession session = CreateSession();

            Assert.That(session.TryQueueDeploy(new GridCoord(8, 2), GridDirection.West), Is.False);
            Assert.That(session.TryQueueDeploy(new GridCoord(0, 2), GridDirection.West), Is.False);
            Assert.That(session.TryQueueDeploy(new GridCoord(3, 2), GridDirection.West), Is.True);
            Assert.That(session.TryQueueDeploy(new GridCoord(3, 2), GridDirection.North), Is.False);

            session.Tick();

            Assert.That(session.State.Pathfinder.IsDeployed, Is.True);
            Assert.That(session.State.Pathfinder.Cell, Is.EqualTo(new GridCoord(3, 2)));
            Assert.That(session.State.Pathfinder.Facing, Is.EqualTo(GridDirection.West));
            Assert.That(session.State.CurrentTick, Is.EqualTo(1));
        }

        [Test]
        public void Tick_RecoversOneCommandPointEveryThirtyTicksAndStopsAtCap()
        {
            BattleSession session = CreateSession();

            Assert.That(session.State.CommandPoints, Is.EqualTo(10));

            for (int tick = 0; tick < 29; tick++)
            {
                session.Tick();
            }

            Assert.That(session.State.CommandPoints, Is.EqualTo(10));

            session.Tick();

            Assert.That(session.State.CommandPoints, Is.EqualTo(11));

            session.State.CommandPoints = 99;
            for (int tick = 0; tick < 30; tick++)
            {
                session.Tick();
            }

            Assert.That(session.State.CommandPoints, Is.EqualTo(99));
        }

        [Test]
        public void Tick_AfterBattleEnds_DoesNotRecoverCommandPoints()
        {
            BattleSession session = CreateSession();
            session.State.CommandPoints = 10;
            session.State.CurrentTick = 29;
            session.State.Outcome = BattleOutcome.Victory;

            session.Tick();

            Assert.That(session.State.CommandPoints, Is.EqualTo(10));
        }

        [Test]
        public void TryQueueDeploy_DeductsEightOnNextTickAndExposesSecondCost()
        {
            BattleSession session = CreateSession();

            Assert.That(session.State.Pathfinder.NextDeploymentCost, Is.EqualTo(8));
            Assert.That(session.TryQueueDeploy(new GridCoord(3, 2), GridDirection.West), Is.True);
            Assert.That(session.State.CommandPoints, Is.EqualTo(10));

            session.Tick();

            Assert.That(session.State.CommandPoints, Is.EqualTo(2));
            Assert.That(session.State.Pathfinder.IsDeployed, Is.True);
            Assert.That(session.State.Pathfinder.DeploymentCount, Is.EqualTo(1));
            Assert.That(session.State.Pathfinder.LastDeploymentCost, Is.EqualTo(8));
            Assert.That(session.State.Pathfinder.NextDeploymentCost, Is.EqualTo(12));
        }

        [Test]
        public void Retreat_AppliesAtomicallyRefundsFourReleasesBlocksAndAllowsSecondDeployment()
        {
            BattleSession session = CreateSession();
            Assert.That(session.TryQueueDeploy(new GridCoord(3, 2), GridDirection.West), Is.True);
            session.Tick();

            BattleEnemy first = session.SpawnEnemyForTests();
            BattleEnemy second = session.SpawnEnemyForTests();
            session.SetProgressForTests(first.Sequence, 5, 0.25);
            session.SetProgressForTests(second.Sequence, 5, 0.75);
            session.BlockForTests(first.Sequence);
            session.BlockForTests(second.Sequence);
            int firstMoveNodeIndex = first.RuntimeState.CurrentMoveNodeIndex;
            int secondMoveNodeIndex = second.RuntimeState.CurrentMoveNodeIndex;
            int firstNextNodeIndex = first.RuntimeState.NextNodeIndex;
            int secondNextNodeIndex = second.RuntimeState.NextNodeIndex;
            double firstSegmentProgress = first.RuntimeState.SegmentProgress;
            double secondSegmentProgress = second.RuntimeState.SegmentProgress;
            Float2 firstBlockedPosition = first.Position;
            Float2 secondBlockedPosition = second.Position;
            double movementBudget = session.Rules.EnemyMoveSpeed / 30.0;

            Assert.That(session.TryQueueRetreat(), Is.True);
            Assert.That(session.TryQueueRetreat(), Is.False);
            Assert.That(session.TryQueueDeploy(new GridCoord(3, 2), GridDirection.North), Is.False);
            Assert.That(session.State.Pathfinder.IsDeployed, Is.True);
            Assert.That(session.State.CommandPoints, Is.EqualTo(2));
            Assert.That(first.IsBlocked, Is.True);
            Assert.That(second.IsBlocked, Is.True);

            session.Tick();

            Assert.That(session.State.Pathfinder.IsDeployed, Is.False);
            Assert.That(session.State.CommandPoints, Is.EqualTo(6));
            Assert.That(first.IsBlocked, Is.False);
            Assert.That(second.IsBlocked, Is.False);
            Assert.That(first.RuntimeState.CurrentMoveNodeIndex, Is.EqualTo(firstMoveNodeIndex));
            Assert.That(second.RuntimeState.CurrentMoveNodeIndex, Is.EqualTo(secondMoveNodeIndex));
            Assert.That(first.RuntimeState.NextNodeIndex, Is.EqualTo(firstNextNodeIndex));
            Assert.That(second.RuntimeState.NextNodeIndex, Is.EqualTo(secondNextNodeIndex));
            Assert.That(first.RuntimeState.SegmentProgress,
                Is.EqualTo(firstSegmentProgress + movementBudget).Within(1e-12));
            Assert.That(second.RuntimeState.SegmentProgress,
                Is.EqualTo(secondSegmentProgress + movementBudget).Within(1e-12));
            Assert.That(first.Position.X, Is.EqualTo(firstBlockedPosition.X).Within(1e-6f));
            Assert.That(second.Position.X, Is.EqualTo(secondBlockedPosition.X).Within(1e-6f));
            Assert.That(first.Position.Y,
                Is.EqualTo(firstBlockedPosition.Y + (float)movementBudget).Within(1e-6f));
            Assert.That(second.Position.Y,
                Is.EqualTo(secondBlockedPosition.Y + (float)movementBudget).Within(1e-6f));
            Assert.That(session.State.Pathfinder.NextDeploymentCost, Is.EqualTo(12));

            AdvanceUntilRedeployReady(session);
            session.State.CommandPoints = 12;
            Assert.That(session.TryQueueDeploy(new GridCoord(3, 2), GridDirection.North), Is.True);
            Assert.That(session.State.CommandPoints, Is.EqualTo(12));

            session.Tick();

            Assert.That(session.State.Pathfinder.IsDeployed, Is.True);
            Assert.That(session.State.Pathfinder.Facing, Is.EqualTo(GridDirection.North));
            Assert.That(session.State.CommandPoints, Is.EqualTo(0));
            Assert.That(session.State.Pathfinder.DeploymentCount, Is.EqualTo(2));
            Assert.That(session.State.Pathfinder.LastDeploymentCost, Is.EqualTo(12));
            Assert.That(session.State.Pathfinder.NextDeploymentCost, Is.EqualTo(16));
        }

        [Test]
        public void Tick_RecoversBeforeApplyingDeploymentAtCommandPointCap()
        {
            BattleSession session = CreateSession();
            session.State.CommandPoints = 99;
            session.State.CurrentTick = 29;
            Assert.That(session.TryQueueDeploy(new GridCoord(3, 2), GridDirection.West), Is.True);

            session.Tick();

            Assert.That(session.State.CommandPoints, Is.EqualTo(91));
        }

        [Test]
        public void TryQueueDeploy_RejectsWhenCommandPointsAreBelowCostWithoutChangingState()
        {
            BattleSession session = CreateSession();
            session.State.CommandPoints = 7;

            Assert.That(session.TryQueueDeploy(new GridCoord(3, 2), GridDirection.West), Is.False);
            Assert.That(session.State.CommandPoints, Is.EqualTo(7));
            Assert.That(session.State.Pathfinder.IsDeployed, Is.False);
            Assert.That(session.State.Pathfinder.NextDeploymentCost, Is.EqualTo(8));

            session.State.CommandPoints = 8;
            Assert.That(session.TryQueueDeploy(new GridCoord(3, 2), GridDirection.West), Is.True);

            session.Tick();

            Assert.That(session.State.CommandPoints, Is.EqualTo(0));
            Assert.That(session.State.Pathfinder.IsDeployed, Is.True);
            Assert.That(session.State.Pathfinder.DeploymentCount, Is.EqualTo(1));
        }

        [TestCase(0, 8)]
        [TestCase(1, 12)]
        [TestCase(2, 16)]
        [TestCase(3, 16)]
        public void GetPathfinderDeploymentCost_ReturnsCostForCompletedDeployments(
            int completedDeployments, int expectedCost)
        {
            BattleRules rules = CreateSession().Rules;

            Assert.That(rules.GetPathfinderDeploymentCost(completedDeployments), Is.EqualTo(expectedCost));
        }

        [Test]
        public void GetPathfinderDeploymentCost_RejectsNegativeCompletedDeployments()
        {
            BattleRules rules = CreateSession().Rules;

            Assert.Throws<ArgumentOutOfRangeException>(() => rules.GetPathfinderDeploymentCost(-1));
        }

        [Test]
        public void Enemies_DoesNotExposeMutableCollection()
        {
            BattleSession session = CreateSession();
            var enemies = session.State.Enemies as IList<BattleEnemy>;

            Assert.That(enemies, Is.Not.Null);
            Assert.Throws<NotSupportedException>(() => enemies.Add(null));
        }

        [Test]
        public void Tick_WithoutDeployment_LeaksThreeEnemiesAndEndsInDefeatOnce()
        {
            BattleSession session = CreateScheduledSession();
            var battleEndedResults = new List<BattlePresentationResult>();

            while (session.State.Outcome == BattleOutcome.Running &&
                   session.State.CurrentTick < 1200)
            {
                IReadOnlyList<BattlePresentationResult> results = session.Tick();
                for (int index = 0; index < results.Count; index++)
                {
                    if (results[index].Kind == BattlePresentationResultKind.BattleEnded)
                    {
                        battleEndedResults.Add(results[index]);
                    }
                }
            }

            Assert.That(session.State.Outcome, Is.EqualTo(BattleOutcome.Defeat),
                DescribeWaveState(session));
            Assert.That(session.State.Life, Is.EqualTo(0));
            Assert.That(session.State.SettledEnemyCount, Is.EqualTo(3));
            Assert.That(battleEndedResults, Has.Count.EqualTo(1));
            Assert.That(battleEndedResults[0].Outcome, Is.EqualTo(BattleOutcome.Defeat));

            long terminalTick = session.State.CurrentTick;
            int terminalSpawnedCount = session.State.SpawnedEnemyCount;
            IReadOnlyList<BattlePresentationResult> terminalResults = session.Tick();

            Assert.That(terminalResults, Is.Empty);
            Assert.That(session.State.CurrentTick, Is.EqualTo(terminalTick));
            Assert.That(session.State.SpawnedEnemyCount, Is.EqualTo(terminalSpawnedCount));
            Assert.That(session.State.SettledEnemyCount, Is.EqualTo(3));
            Assert.That(session.State.Life, Is.EqualTo(0));
            Assert.That(session.State.Outcome, Is.EqualTo(BattleOutcome.Defeat));
        }

        [Test]
        public void Tick_ResultSnapshotIsReadOnlyAndSurvivesTheNextTick()
        {
            BattleSession session = CreateScheduledSession();
            IReadOnlyList<BattlePresentationResult> first = null;

            while (session.State.Outcome == BattleOutcome.Running &&
                   session.State.CurrentTick < 1200)
            {
                IReadOnlyList<BattlePresentationResult> results = session.Tick();
                if (results.Count > 0 &&
                    results[0].Kind == BattlePresentationResultKind.EnemyLeaked)
                {
                    first = results;
                    break;
                }
            }

            Assert.That(first, Is.Not.Null, DescribeWaveState(session));
            int firstCount = first.Count;
            BattlePresentationResultKind firstKind = first[0].Kind;
            var mutableResults = first as IList<BattlePresentationResult>;

            Assert.That(mutableResults, Is.Not.Null);
            Assert.Throws<NotSupportedException>(() => mutableResults.Add(default));

            session.Tick();

            Assert.That(first, Has.Count.EqualTo(firstCount));
            Assert.That(first[0].Kind, Is.EqualTo(firstKind));
        }

        [Test]
        public void Tick_TimelyWestDeployment_BlocksAndWinsThreeWaveBattle()
        {
            BattleSession session = CreateScheduledSession();
            Assert.That(session.TryQueueDeploy(new GridCoord(3, 2), GridDirection.West), Is.True);
            bool observedBlockedEnemy = false;
            bool queuedSkill = false;

            while (session.State.Outcome == BattleOutcome.Running &&
                   session.State.CurrentTick < 1200)
            {
                session.Tick();
                for (int index = 0; index < session.State.Enemies.Count; index++)
                {
                    observedBlockedEnemy |= session.State.Enemies[index].IsBlocked;
                }

                if (!queuedSkill &&
                    session.State.Pathfinder.IsDeployed &&
                    session.State.Pathfinder.Skill.Lifecycle == SkillLifecycleState.Ready &&
                    session.State.Pathfinder.HitPoints < session.State.Pathfinder.MaxHitPoints)
                {
                    queuedSkill = session.TryQueueSkillActivation();
                }
            }

            Assert.That(observedBlockedEnemy, Is.True);
            Assert.That(session.State.Outcome, Is.EqualTo(BattleOutcome.Victory),
                DescribeWaveState(session));
            Assert.That(session.State.SettledEnemyCount, Is.EqualTo(7));
            Assert.That(session.State.Life, Is.GreaterThan(0));
            Assert.That(session.State.Pathfinder.HitPoints, Is.GreaterThan(0));
            Assert.That(session.State.Pathfinder.HitPoints,
                Is.LessThan(session.State.Pathfinder.MaxHitPoints));
        }

        [Test]
        public void Tick_BlockedEnemyWaitsFullIntervalAndRepeatsOnSchedule()
        {
            BattleSession session = CreateSession();
            Assert.That(session.TryQueueDeploy(new GridCoord(3, 2), GridDirection.West), Is.True);
            session.Tick();
            BattleEnemy enemy = session.SpawnEnemyForTests();
            session.SetProgressForTests(enemy.Sequence, GetBlockingNode(session.Rules, new GridCoord(3, 2)), 0.0);
            session.BlockForTests(enemy.Sequence);
            long firstAttackTick = session.State.CurrentTick + session.Rules.EnemyAttackIntervalTicks;

            Assert.That(enemy.NextAttackTick, Is.EqualTo(firstAttackTick));

            while (session.State.CurrentTick < firstAttackTick - 1)
            {
                session.Tick();
                Assert.That(session.State.Pathfinder.HitPoints,
                    Is.EqualTo(session.State.Pathfinder.MaxHitPoints));
            }

            IReadOnlyList<BattlePresentationResult> firstResults = session.Tick();

            Assert.That(session.State.Pathfinder.HitPoints, Is.EqualTo(340));
            Assert.That(firstResults.Count(result =>
                result.Kind == BattlePresentationResultKind.EnemyDamageResolved), Is.EqualTo(1));

            long secondAttackTick = firstAttackTick + session.Rules.EnemyAttackIntervalTicks;
            while (session.State.CurrentTick < secondAttackTick - 1)
            {
                session.Tick();
                Assert.That(session.State.Pathfinder.HitPoints, Is.EqualTo(340));
            }

            IReadOnlyList<BattlePresentationResult> secondResults = session.Tick();

            Assert.That(session.State.Pathfinder.HitPoints, Is.EqualTo(320));
            Assert.That(secondResults.Count(result =>
                result.Kind == BattlePresentationResultKind.EnemyDamageResolved), Is.EqualTo(1));
        }

        [Test]
        public void Tick_LethalPathfinderAttackPreventsDueEnemyCounterattack()
        {
            BattleSession session = CreateSession();
            Assert.That(session.TryQueueDeploy(new GridCoord(3, 2), GridDirection.West), Is.True);
            session.Tick();
            BattleEnemy enemy = session.SpawnEnemyForTests();
            enemy.HP = session.Rules.AttackDamage;
            session.SetProgressForTests(enemy.Sequence, GetBlockingNode(session.Rules, new GridCoord(3, 2)), 0.0);
            session.BlockForTests(enemy.Sequence);
            enemy.NextAttackTick = session.State.CurrentTick + 1;
            session.State.Pathfinder.SetNextAttackTick(session.State.CurrentTick + 1);

            IReadOnlyList<BattlePresentationResult> results = session.Tick();

            Assert.That(enemy.Settlement, Is.EqualTo(EnemySettlementState.Dead));
            Assert.That(session.State.Pathfinder.HitPoints,
                Is.EqualTo(session.State.Pathfinder.MaxHitPoints));
            Assert.That(results.Any(result =>
                result.Kind == BattlePresentationResultKind.EnemyDamageResolved), Is.False);
        }

        [Test]
        public void Tick_FirstLethalCounterattackStopsLaterAttackersReleasesAndMovesThem()
        {
            BattleSession session = CreateSession();
            Assert.That(session.TryQueueDeploy(new GridCoord(3, 2), GridDirection.West), Is.True);
            session.Tick();
            BattleEnemy first = session.SpawnEnemyForTests();
            BattleEnemy second = session.SpawnEnemyForTests();
            session.SetProgressForTests(first.Sequence, GetBlockingNode(session.Rules, new GridCoord(3, 2)), 0.0);
            session.SetProgressForTests(second.Sequence, GetBlockingNode(session.Rules, new GridCoord(3, 2)), 0.0);
            session.BlockForTests(first.Sequence);
            session.BlockForTests(second.Sequence);
            first.NextAttackTick = session.State.CurrentTick + 1;
            second.NextAttackTick = session.State.CurrentTick + 1;
            session.State.Pathfinder.TakeDamage(340);
            Float2 firstBlockedPosition = first.Position;
            Float2 secondBlockedPosition = second.Position;
            int commandPointsBeforeDefeat = session.State.CommandPoints;

            IReadOnlyList<BattlePresentationResult> results = session.Tick();

            Assert.That(session.State.Pathfinder.HitPoints, Is.Zero);
            Assert.That(session.State.Pathfinder.IsDeployed, Is.False);
            Assert.That(session.State.Pathfinder.IsDefeated, Is.True);
            Assert.That(session.State.CommandPoints, Is.EqualTo(commandPointsBeforeDefeat));
            Assert.That(first.IsBlocked, Is.False);
            Assert.That(second.IsBlocked, Is.False);
            Assert.That(first.Position, Is.Not.EqualTo(firstBlockedPosition));
            Assert.That(second.Position, Is.Not.EqualTo(secondBlockedPosition));
            Assert.That(results.Count(result =>
                result.Kind == BattlePresentationResultKind.EnemyDamageResolved), Is.EqualTo(1));
            Assert.That(results.Count(result =>
                result.Kind == BattlePresentationResultKind.PathfinderDefeated), Is.EqualTo(1));

            AdvanceUntilRedeployReady(session);
            session.State.CommandPoints = session.State.Pathfinder.NextDeploymentCost;
            Assert.That(session.TryQueueDeploy(new GridCoord(3, 2), GridDirection.North), Is.True);

            session.Tick();

            Assert.That(session.State.Pathfinder.HitPoints,
                Is.EqualTo(session.State.Pathfinder.MaxHitPoints));
            Assert.That(session.State.Pathfinder.IsDefeated, Is.False);
            Assert.That(session.State.Pathfinder.IsDeployed, Is.True);
            Assert.That(session.State.Pathfinder.DeploymentCount, Is.EqualTo(2));
            Assert.That(session.State.Pathfinder.NextDeploymentCost, Is.EqualTo(16));
        }

        [Test]
        public void Settlement_DeadEnemyCannotLeakOrResolveTwice()
        {
            BattleSession session = CreateSession();
            BattleEnemy enemy = session.SpawnEnemyForTests();

            session.ApplyDamageForTests(enemy.Sequence, 999);
            session.LeakForTests(enemy.Sequence);

            Assert.That(enemy.Settlement, Is.EqualTo(EnemySettlementState.Dead));
            Assert.That(session.State.SettledEnemyCount, Is.EqualTo(1));
            Assert.That(session.State.Life, Is.EqualTo(3));
        }

        [Test]
        public void SelectTarget_PrefersBlockedThenRemainingDistanceThenSequence()
        {
            BattleSession session = CreateSession();
            Assert.That(session.TryQueueDeploy(new GridCoord(3, 2), GridDirection.West), Is.True);
            session.Tick();

            BattleEnemy blocked = session.SpawnEnemyForTests();
            BattleEnemy closer = session.SpawnEnemyForTests();
            BattleEnemy farther = session.SpawnEnemyForTests();
            session.SetProgressForTests(blocked.Sequence, 3, 0.0);
            session.SetProgressForTests(closer.Sequence, 3, 0.6);
            session.SetProgressForTests(farther.Sequence, 3, 0.3);
            session.BlockForTests(blocked.Sequence);

            Assert.That(session.SelectTargetForTests().Sequence, Is.EqualTo(blocked.Sequence));

            session.ApplyDamageForTests(blocked.Sequence, 999);
            Assert.That(session.SelectTargetForTests().Sequence, Is.EqualTo(closer.Sequence));

            session.SetProgressForTests(farther.Sequence, 3, 0.6);
            Assert.That(session.SelectTargetForTests().Sequence, Is.EqualTo(closer.Sequence));
        }

        [Test]
        public void Tick_DoesNotBlockEnemyThatPassedDeploymentWhileCapacityWasFull()
        {
            BattleSession session = CreateSession();
            Assert.That(session.TryQueueDeploy(new GridCoord(3, 2), GridDirection.West), Is.True);
            session.Tick();

            BattleEnemy first = session.SpawnEnemyForTests();
            BattleEnemy second = session.SpawnEnemyForTests();
            BattleEnemy passed = session.SpawnEnemyForTests();
            session.BlockForTests(first.Sequence);
            session.BlockForTests(second.Sequence);
            session.SetProgressForTests(passed.Sequence, 3, 1.0);
            Float2 positionBeforeReleasedSlot = passed.Position;

            session.ApplyDamageForTests(first.Sequence, 999);
            session.Tick();

            Assert.That(passed.IsBlocked, Is.False);
            Assert.That(passed.Position, Is.Not.EqualTo(positionBeforeReleasedSlot));
        }

        [Test]
        public void Tick_BlocksEnemyStoppedAtDeploymentNode()
        {
            BattleSession session = CreateSession();
            Assert.That(session.TryQueueDeploy(new GridCoord(3, 2), GridDirection.West), Is.True);
            session.Tick();
            BattleEnemy enemy = session.SpawnEnemyForTests();
            session.SetProgressForTests(enemy.Sequence, 5, 0.0);

            session.Tick();

            Assert.That(enemy.IsBlocked, Is.True);
            Assert.That(enemy.Position, Is.EqualTo(session.Rules.Map.Grid.GetWorldCenter(new GridCoord(3, 2))));
        }

        [Test]
        public void PathfinderLife_InitialRetreatAndRedeployUseApprovedState()
        {
            BattleSession session = CreateSession();
            PathfinderRuntimeState pathfinder = session.State.Pathfinder;

            Assert.That(session.Rules.PathfinderMaxHitPoints, Is.EqualTo(360));
            Assert.That(session.Rules.EnemyAttackDamage, Is.EqualTo(20));
            Assert.That(session.Rules.EnemyAttackIntervalTicks, Is.EqualTo(30));
            Assert.That(pathfinder.MaxHitPoints, Is.EqualTo(360));
            Assert.That(pathfinder.HitPoints, Is.EqualTo(360));
            Assert.That(pathfinder.IsDefeated, Is.False);

            Assert.That(session.TryQueueDeploy(new GridCoord(3, 2), GridDirection.West), Is.True);
            session.Tick();
            pathfinder.TakeDamage(40);
            Assert.That(pathfinder.HitPoints, Is.EqualTo(320));

            Assert.That(session.TryQueueRetreat(), Is.True);
            session.Tick();
            Assert.That(pathfinder.IsDeployed, Is.False);
            Assert.That(pathfinder.IsDefeated, Is.False);
            Assert.That(pathfinder.HitPoints, Is.EqualTo(360));

            AdvanceUntilRedeployReady(session);
            session.State.CommandPoints = 12;
            Assert.That(session.TryQueueDeploy(new GridCoord(3, 2), GridDirection.North), Is.True);
            session.Tick();
            Assert.That(pathfinder.IsDeployed, Is.True);
            Assert.That(pathfinder.IsDefeated, Is.False);
            Assert.That(pathfinder.HitPoints, Is.EqualTo(360));
            Assert.That(pathfinder.DeploymentCount, Is.EqualTo(2));
            Assert.That(pathfinder.NextDeploymentCost, Is.EqualTo(16));
        }

        [Test]
        public void BattlePresentationResult_IdentifiesEnemyDamageSourceAndPathfinderDefeat()
        {
            BattlePresentationResult damage = BattlePresentationResult.EnemyDamageResolved(7, 20);
            BattlePresentationResult defeat = BattlePresentationResult.PathfinderDefeated();

            Assert.That(damage.Kind, Is.EqualTo(BattlePresentationResultKind.EnemyDamageResolved));
            Assert.That(damage.EnemySequence, Is.EqualTo(7));
            Assert.That(damage.Damage, Is.EqualTo(20));
            Assert.That(damage.Outcome, Is.EqualTo(BattleOutcome.Running));
            Assert.That(defeat.Kind, Is.EqualTo(BattlePresentationResultKind.PathfinderDefeated));
            Assert.That(defeat.EnemySequence, Is.Zero);
            Assert.That(defeat.Damage, Is.Zero);
            Assert.That(defeat.Outcome, Is.EqualTo(BattleOutcome.Running));
        }

        private static BattleSession CreateSession() =>
            BattleSession.CreateWithoutAutomaticWavesForTests(CreatePrototypeRules());

        private static BattleSession CreateScheduledSession() =>
            new BattleSession(CreatePrototypeRules());

        private static BattleSession CreateSmallSession() =>
            BattleSession.CreateWithoutAutomaticWavesForTests(
                BattleRules.CreatePrototype(LevelTestMaps.Small4x4()));

        private static BattleSession CreateLargeSession() =>
            BattleSession.CreateWithoutAutomaticWavesForTests(
                BattleRules.CreatePrototype(LevelTestMaps.Large16x12()));

        private static BattleRules CreatePrototypeRules()
        {
            return BattleRules.CreatePrototype(LevelTestMaps.CanonicalPrototype());
        }

        private static int GetBlockingNode(BattleRules rules, GridCoord cell)
        {
            Assert.That(rules.Map.TryGetBlockingMoveNodeIndex(cell, out int nodeIndex), Is.True);
            return nodeIndex;
        }

        private static void AdvanceUntilRedeployReady(BattleSession session)
        {
            int guard = session.Rules.RedeployCooldownTicks;
            while (session.State.Pathfinder.RemainingRedeployTicks > 0 && guard-- > 0)
                session.Tick();

            Assert.That(session.State.Pathfinder.RemainingRedeployTicks, Is.Zero,
                $"Cooldown did not finish at Tick {session.State.CurrentTick}.");
        }

        private static string DescribeWaveState(BattleSession session) =>
            $"tick={session.State.CurrentTick}, phase={session.State.WavePhase}, " +
            $"wave={session.State.CurrentWaveIndex}, remaining={session.State.RemainingPhaseTicks}, " +
            $"waveSpawned={session.State.CurrentWaveSpawnedCount}, " +
            $"waveSettled={session.State.CurrentWaveSettledCount}, " +
            $"spawned={session.State.SpawnedEnemyCount}, " +
            $"settled={session.State.SettledEnemyCount}, life={session.State.Life}, " +
            $"outcome={session.State.Outcome}";
    }
}
