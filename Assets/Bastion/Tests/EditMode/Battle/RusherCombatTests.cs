using System;
using System.Collections.Generic;
using System.Linq;
using Bastion.Core.Grid;
using Bastion.Core.Math;
using Bastion.Gameplay.Battle;
using Bastion.Gameplay.Enemies;
using Bastion.Tests.EditMode.Levels;
using NUnit.Framework;

namespace Bastion.Tests.EditMode.Battle
{
    public sealed class RusherCombatTests
    {
        private static readonly GridCoord BlockingDeployCell = new GridCoord(3, 2);

        [Test]
        public void Rules_ExposeApprovedDrifterDefinition()
        {
            EnemyDefinition drifter = CreateRules().GetEnemyDefinition(EnemyKind.Drifter);

            Assert.That(drifter.EnemyKind, Is.EqualTo(EnemyKind.Drifter));
            Assert.That(drifter.MaxHitPoints, Is.EqualTo(180));
            Assert.That(drifter.BaseMoveSpeed, Is.EqualTo(1.5f));
            Assert.That(drifter.MaxMoveSpeed, Is.EqualTo(1.5f));
            Assert.That(drifter.MaxChargeTicks, Is.Zero);
            Assert.That(drifter.AttackDamage, Is.EqualTo(20));
            Assert.That(drifter.AttackIntervalTicks, Is.EqualTo(30));
            Assert.That(drifter.HasImpact, Is.False);
        }

        [Test]
        public void Rules_ExposeApprovedRusherDefinition()
        {
            EnemyDefinition rusher = CreateRules().GetEnemyDefinition(EnemyKind.Rusher);

            Assert.That(rusher.EnemyKind, Is.EqualTo(EnemyKind.Rusher));
            Assert.That(rusher.MaxHitPoints, Is.EqualTo(120));
            Assert.That(rusher.BaseMoveSpeed, Is.EqualTo(1.5f));
            Assert.That(rusher.MaxMoveSpeed, Is.EqualTo(3.0f));
            Assert.That(rusher.MaxChargeTicks, Is.EqualTo(90));
            Assert.That(rusher.AttackDamage, Is.EqualTo(20));
            Assert.That(rusher.AttackIntervalTicks, Is.EqualTo(30));
            Assert.That(rusher.HasImpact, Is.True);
        }

        [TestCase(0, 1.5f)]
        [TestCase(1, 1.5f + 1.5f / 90f)]
        [TestCase(89, 1.5f + 1.5f * 89f / 90f)]
        [TestCase(90, 3.0f)]
        [TestCase(900, 3.0f)]
        public void RusherMoveSpeed_IsLinearFromChargeAndCappedAtThree(
            int chargeTicks, float expectedSpeed)
        {
            EnemyDefinition rusher = CreateRules().GetEnemyDefinition(EnemyKind.Rusher);

            Assert.That(rusher.GetMoveSpeedForCharge(chargeTicks),
                Is.EqualTo(expectedSpeed).Within(0.000001f));
        }

        [TestCase(0, 20)]
        [TestCase(1, 20)]
        [TestCase(89, 39)]
        [TestCase(90, 40)]
        public void RusherImpactDamage_UsesApprovedIntegerFormula(int chargeTicks, int expectedDamage)
        {
            EnemyDefinition rusher = CreateRules().GetEnemyDefinition(EnemyKind.Rusher);

            Assert.That(rusher.CalculateImpactDamage(chargeTicks), Is.EqualTo(expectedDamage));
        }

        [Test]
        public void SpawnedRusher_StartsAtBaseSpeedChargeAndRusherHp()
        {
            BattleSession session = CreateIsolatedSession();
            BattleEnemy enemy = session.SpawnEnemyForTests(EnemyKind.Rusher);

            Assert.That(enemy.EnemyKind, Is.EqualTo(EnemyKind.Rusher));
            Assert.That(enemy.HP, Is.EqualTo(120));
            Assert.That(enemy.ChargeTicks, Is.Zero);
            Assert.That(enemy.DomainMoveSpeed, Is.EqualTo(1.5f));
            Assert.That(enemy.HasPendingImpact, Is.False);
        }

        [Test]
        public void SpawnedDrifter_KeepsApprovedHpAndDoesNotUseRusherState()
        {
            BattleSession session = CreateIsolatedSession();
            BattleEnemy enemy = session.SpawnEnemyForTests();

            Assert.That(enemy.EnemyKind, Is.EqualTo(EnemyKind.Drifter));
            Assert.That(enemy.HP, Is.EqualTo(180));
            Assert.That(enemy.ChargeTicks, Is.Zero);
            Assert.That(enemy.DomainMoveSpeed, Is.EqualTo(1.5f));
            Assert.That(enemy.HasPendingImpact, Is.False);
        }

        [Test]
        public void Rusher_ReachesMaxChargeAfterNinetyActualMovementTicks()
        {
            BattleSession session = CreateLargeIsolatedSession();
            BattleEnemy enemy = session.SpawnEnemyForTests(EnemyKind.Rusher);
            Float2 firstPosition = enemy.Position;

            for (int i = 0; i < 90; i++)
            {
                session.Tick();
            }

            Assert.That(enemy.ChargeTicks, Is.EqualTo(90));
            Assert.That(enemy.DomainMoveSpeed, Is.EqualTo(3.0f).Within(0.000001f));
            Assert.That(enemy.Position, Is.Not.EqualTo(firstPosition));
        }

        [Test]
        public void Rusher_ChargesAtMostOncePerMovementTick()
        {
            BattleSession session = CreateLargeIsolatedSession();
            BattleEnemy enemy = session.SpawnEnemyForTests(EnemyKind.Rusher);

            session.Tick();

            Assert.That(enemy.ChargeTicks, Is.EqualTo(1));
            Assert.That(enemy.DomainMoveSpeed,
                Is.EqualTo(1.5f + 1.5f / 90f).Within(0.000001f));
        }

        [Test]
        public void BlockedRusher_DoesNotChargeAndIsNotResetByPauseEquivalentTicks()
        {
            BattleSession session = CreateDeployedSession();
            BattleEnemy enemy = session.SpawnEnemyForTests(EnemyKind.Rusher);
            PositionAtBlockingNode(session, enemy);
            enemy.ChargeTicks = 5;
            enemy.DomainMoveSpeed = session.Rules.GetEnemyDefinition(EnemyKind.Rusher)
                .GetMoveSpeedForCharge(5);
            session.Tick();
            Assert.That(enemy.IsBlocked, Is.True);
            int chargeAtBlock = enemy.ChargeTicks;
            Assert.That(chargeAtBlock, Is.Zero, "New block establishes impact and resets charge.");

            enemy.ChargeTicks = 5;
            enemy.DomainMoveSpeed = 2.0f;
            session.Tick();
            Assert.That(enemy.ChargeTicks, Is.EqualTo(5));
            Assert.That(enemy.DomainMoveSpeed, Is.EqualTo(2.0f));
        }

        [Test]
        public void Rusher_EnteringAuthoredWaitResetsChargeAndSpeedToBase()
        {
            BattleSession session = CreateIsolatedSession();
            BattleEnemy enemy = session.SpawnEnemyForTests(EnemyKind.Rusher);
            enemy.ChargeTicks = 30;
            enemy.DomainMoveSpeed = session.Rules.GetEnemyDefinition(EnemyKind.Rusher)
                .GetMoveSpeedForCharge(30);
            session.SetProgressForTests(enemy.Sequence, 2, 0.74);

            session.Tick();

            Assert.That(enemy.RuntimeState.State, Is.EqualTo(EnemyMovementState.Waiting));
            Assert.That(enemy.ChargeTicks, Is.Zero);
            Assert.That(enemy.DomainMoveSpeed, Is.EqualTo(1.5f));
        }

        [Test]
        public void Rusher_StayingAtAuthoredWaitResetsChargeAndSpeedToBase()
        {
            BattleSession session = CreateIsolatedSession();
            BattleEnemy enemy = session.SpawnEnemyForTests(EnemyKind.Rusher);
            enemy.ChargeTicks = 20;
            enemy.DomainMoveSpeed = 2.0f;
            enemy.RuntimeState.State = EnemyMovementState.Waiting;
            enemy.RuntimeState.WaitDuration = 10.0;
            enemy.RuntimeState.WaitElapsed = 1.0;
            enemy.RuntimeState.WaitCompensation = 0.0;
            enemy.RuntimeState.WaitUsesTickCount = false;

            session.Tick();

            Assert.That(enemy.RuntimeState.State, Is.EqualTo(EnemyMovementState.Waiting));
            Assert.That(enemy.ChargeTicks, Is.Zero);
            Assert.That(enemy.DomainMoveSpeed, Is.EqualTo(1.5f));
        }

        [Test]
        public void TwoSessions_ProduceSameChargeAfterSameDomainTickCount()
        {
            BattleSession first = CreateLargeIsolatedSession();
            BattleSession second = CreateLargeIsolatedSession();
            first.SpawnEnemyForTests(EnemyKind.Rusher);
            second.SpawnEnemyForTests(EnemyKind.Rusher);

            for (int i = 0; i < 60; i++)
            {
                first.Tick();
                second.Tick();
            }

            Assert.That(first.State.Enemies[0].ChargeTicks, Is.EqualTo(60));
            Assert.That(second.State.Enemies[0].ChargeTicks, Is.EqualTo(60));
            Assert.That(first.State.Enemies[0].Position, Is.EqualTo(second.State.Enemies[0].Position));
        }

        [Test]
        public void BlockAtTickT_ResolvesOneImpactAtTickTPlusOne()
        {
            BattleSession session = CreateDeployedSession();
            BattleEnemy enemy = session.SpawnEnemyForTests(EnemyKind.Rusher);
            PositionAtBlockingNode(session, enemy);
            enemy.ChargeTicks = 90;
            enemy.DomainMoveSpeed = 3.0f;

            IReadOnlyList<BattlePresentationResult> blockResults = session.Tick();
            long blockTick = session.State.CurrentTick;

            Assert.That(enemy.IsBlocked, Is.True);
            Assert.That(enemy.HasPendingImpact, Is.True);
            Assert.That(enemy.PendingImpactResolveTick, Is.EqualTo(blockTick + 1));
            Assert.That(enemy.PendingImpactDamage, Is.EqualTo(40));
            Assert.That(enemy.ChargeTicks, Is.Zero);
            Assert.That(enemy.DomainMoveSpeed, Is.EqualTo(1.5f));
            Assert.That(session.State.Pathfinder.HitPoints, Is.EqualTo(360));
            Assert.That(blockResults.Any(r => r.Kind == BattlePresentationResultKind.RusherImpactResolved), Is.False);

            IReadOnlyList<BattlePresentationResult> impactResults = session.Tick();

            Assert.That(session.State.CurrentTick, Is.EqualTo(blockTick + 1));
            Assert.That(session.State.Pathfinder.HitPoints, Is.EqualTo(320));
            Assert.That(enemy.HasPendingImpact, Is.False);
            Assert.That(impactResults.Single(r => r.Kind == BattlePresentationResultKind.RusherImpactResolved).Damage,
                Is.EqualTo(40));
        }

        [Test]
        public void BlockEstablishedBySameTickMovement_UsesCandidateChargeForImpact()
        {
            BattleSession session = CreateDeployedSession();
            BattleEnemy enemy = session.SpawnEnemyForTests(EnemyKind.Rusher);
            Assert.That(session.Rules.Map.TryGetBlockingMoveNodeIndex(
                BlockingDeployCell, out int nodeIndex), Is.True);
            Assert.That(nodeIndex, Is.GreaterThan(0));
            session.SetProgressForTests(enemy.Sequence, nodeIndex - 1, 0.7);
            enemy.ChargeTicks = 89;
            enemy.DomainMoveSpeed = session.Rules.GetEnemyDefinition(EnemyKind.Rusher)
                .GetMoveSpeedForCharge(89);

            session.Tick();

            Assert.That(enemy.IsBlocked, Is.True);
            Assert.That(enemy.HasPendingImpact, Is.True);
            Assert.That(enemy.PendingImpactDamage, Is.EqualTo(40),
                "The same-Tick candidate charge 90 must be frozen into impact, not the previous 89.");
            Assert.That(enemy.ChargeTicks, Is.Zero);
            Assert.That(enemy.DomainMoveSpeed, Is.EqualTo(1.5f));
        }

        [Test]
        public void DrifterBlock_NeverCreatesAnImpact()
        {
            BattleSession session = CreateDeployedSession();
            BattleEnemy enemy = session.SpawnEnemyForTests();
            PositionAtBlockingNode(session, enemy);

            session.Tick();
            Assert.That(enemy.IsBlocked, Is.True);
            Assert.That(enemy.HasPendingImpact, Is.False);

            session.Tick();
            Assert.That(session.State.Pathfinder.HitPoints, Is.EqualTo(360));
        }

        [Test]
        public void FullCapacityPassThrough_DoesNotCreateAnImpact()
        {
            BattleSession session = CreateDeployedSession();
            BattleEnemy first = session.SpawnEnemyForTests();
            BattleEnemy second = session.SpawnEnemyForTests();
            PositionAtBlockingNode(session, first);
            PositionAtBlockingNode(session, second);
            session.BlockForTests(first.Sequence);
            session.BlockForTests(second.Sequence);

            BattleEnemy rusher = session.SpawnEnemyForTests(EnemyKind.Rusher);
            PositionAtBlockingNode(session, rusher);
            rusher.ChargeTicks = 90;
            rusher.DomainMoveSpeed = 3.0f;

            session.Tick();

            Assert.That(rusher.IsBlocked, Is.False);
            Assert.That(rusher.HasPendingImpact, Is.False);
            Assert.That(session.State.Pathfinder.HitPoints, Is.EqualTo(360));
        }

        [Test]
        public void LeakWithoutBlock_NeverCreatesAnImpact()
        {
            BattleSession session = CreateDeployedSession();
            BattleEnemy rusher = session.SpawnEnemyForTests(EnemyKind.Rusher);
            rusher.ChargeTicks = 90;
            rusher.DomainMoveSpeed = 3.0f;

            session.LeakForTests(rusher.Sequence);

            Assert.That(rusher.Settlement, Is.EqualTo(EnemySettlementState.Leaked));
            Assert.That(rusher.HasPendingImpact, Is.False);
            Assert.That(session.State.Pathfinder.HitPoints, Is.EqualTo(360));
        }

        [Test]
        public void QueuedRetreat_CancelsPendingImpactBeforeResolveTick()
        {
            BattleSession session = CreateDeployedSession();
            BattleEnemy enemy = session.SpawnEnemyForTests(EnemyKind.Rusher);
            PositionAtBlockingNode(session, enemy);
            enemy.ChargeTicks = 90;
            enemy.DomainMoveSpeed = 3.0f;

            session.Tick();
            Assert.That(enemy.HasPendingImpact, Is.True);
            Assert.That(session.TryQueueRetreat(), Is.True);

            IReadOnlyList<BattlePresentationResult> results = session.Tick();

            Assert.That(results.Any(r => r.Kind == BattlePresentationResultKind.RusherImpactResolved), Is.False);
            Assert.That(enemy.IsBlocked, Is.False);
            Assert.That(enemy.HasPendingImpact, Is.False);
            Assert.That(session.State.Pathfinder.HitPoints, Is.EqualTo(360));
        }

        [Test]
        public void RepairAppliesBeforeImpactOnResolveTick()
        {
            BattleSession session = CreateDeployedSession();
            while (session.State.Pathfinder.Skill.Lifecycle != SkillLifecycleState.Ready &&
                   session.State.CurrentTick < 200)
            {
                session.Tick();
            }
            Assert.That(session.State.Pathfinder.Skill.Lifecycle, Is.EqualTo(SkillLifecycleState.Ready));

            BattleEnemy enemy = session.SpawnEnemyForTests(EnemyKind.Rusher);
            PositionAtBlockingNode(session, enemy);
            enemy.ChargeTicks = 90;
            enemy.DomainMoveSpeed = 3.0f;
            session.State.Pathfinder.TakeDamage(320);
            Assert.That(session.State.Pathfinder.HitPoints, Is.EqualTo(40));

            session.Tick();
            Assert.That(enemy.HasPendingImpact, Is.True);
            Assert.That(session.TryQueueSkillActivation(), Is.True);

            IReadOnlyList<BattlePresentationResult> results = session.Tick();

            Assert.That(results.Any(r => r.Kind == BattlePresentationResultKind.PathfinderSkillActivated), Is.True);
            Assert.That(results.Any(r => r.Kind == BattlePresentationResultKind.RusherImpactResolved), Is.True);
            Assert.That(session.State.Pathfinder.HitPoints, Is.GreaterThanOrEqualTo(1));
            Assert.That(results.Any(r => r.Kind == BattlePresentationResultKind.PathfinderDefeated), Is.False);
        }

        [Test]
        public void ImpactDefeat_PreventsPathfinderAttackingOnResolveTick()
        {
            BattleSession session = CreateDeployedSession();
            BattleEnemy enemy = session.SpawnEnemyForTests(EnemyKind.Rusher);
            PositionAtBlockingNode(session, enemy);
            enemy.ChargeTicks = 90;
            enemy.DomainMoveSpeed = 3.0f;
            session.State.Pathfinder.TakeDamage(320);

            session.Tick();
            Assert.That(enemy.IsBlocked, Is.True);
            int hpAfterBlockTickAttack = enemy.HP;
            Assert.That(hpAfterBlockTickAttack, Is.EqualTo(90));
            session.State.Pathfinder.SetNextAttackTick(session.State.CurrentTick + 1);

            IReadOnlyList<BattlePresentationResult> results = session.Tick();

            Assert.That(session.State.Pathfinder.IsDefeated, Is.True);
            Assert.That(session.State.Pathfinder.HitPoints, Is.Zero);
            Assert.That(enemy.HP, Is.EqualTo(hpAfterBlockTickAttack),
                "Defeated Pathfinder must not attack after impact resolution.");
            Assert.That(results.Any(r => r.Kind == BattlePresentationResultKind.RusherImpactResolved), Is.True);
            Assert.That(results.Any(r => r.Kind == BattlePresentationResultKind.PathfinderDefeated), Is.True);
            Assert.That(results.Any(r => r.Kind == BattlePresentationResultKind.DamageResolved), Is.False);
        }

        [Test]
        public void NormalAttackLoopStillStartsAtBlockPlusThirtyAfterImpact()
        {
            BattleSession session = CreateDeployedSession();
            session.State.Pathfinder.SetNextAttackTick(long.MaxValue);
            BattleEnemy enemy = session.SpawnEnemyForTests(EnemyKind.Rusher);
            PositionAtBlockingNode(session, enemy);
            enemy.ChargeTicks = 90;
            enemy.DomainMoveSpeed = 3.0f;

            session.Tick();
            long blockTick = session.State.CurrentTick;
            Assert.That(enemy.NextAttackTick, Is.EqualTo(blockTick + 30));

            session.Tick();
            int hpAfterImpact = session.State.Pathfinder.HitPoints;
            Assert.That(hpAfterImpact, Is.EqualTo(320));

            while (session.State.CurrentTick < blockTick + 29)
            {
                session.Tick();
            }
            Assert.That(session.State.Pathfinder.HitPoints, Is.EqualTo(hpAfterImpact));

            IReadOnlyList<BattlePresentationResult> attackResults = session.Tick();

            Assert.That(session.State.CurrentTick, Is.EqualTo(blockTick + 30));
            Assert.That(session.State.Pathfinder.HitPoints, Is.EqualTo(hpAfterImpact - 20));
            Assert.That(attackResults.Single(r => r.Kind == BattlePresentationResultKind.EnemyDamageResolved).Damage,
                Is.EqualTo(20));
        }

        [Test]
        public void ReleaseThenReblock_CreatesOneNewImpactPerRelationship()
        {
            BattleSession session = CreateDeployedSession();
            BattleEnemy enemy = session.SpawnEnemyForTests(EnemyKind.Rusher);
            PositionAtBlockingNode(session, enemy);
            enemy.ChargeTicks = 90;
            enemy.DomainMoveSpeed = 3.0f;

            session.Tick();
            Assert.That(enemy.HasPendingImpact, Is.True);
            Assert.That(session.State.Pathfinder.HitPoints, Is.EqualTo(360));

            // Keep the Rusher at the authored node while the Pathfinder retreats
            // and later returns; the retreat must cancel the first pending impact.
            enemy.RuntimeState.State = EnemyMovementState.Waiting;
            enemy.RuntimeState.WaitDuration = 1000.0;
            enemy.RuntimeState.WaitElapsed = 0.0;
            enemy.RuntimeState.WaitCompensation = 0.0;
            enemy.RuntimeState.WaitUsesTickCount = false;
            Assert.That(session.TryQueueRetreat(), Is.True);

            session.Tick();
            Assert.That(enemy.IsBlocked, Is.False);
            Assert.That(enemy.HasPendingImpact, Is.False);
            Assert.That(session.State.Pathfinder.HitPoints, Is.EqualTo(360));

            int guard = session.Rules.RedeployCooldownTicks;
            while (session.State.Pathfinder.RemainingRedeployTicks > 0 && guard-- > 0)
            {
                session.Tick();
            }
            Assert.That(session.State.Pathfinder.RemainingRedeployTicks, Is.Zero);

            enemy.RuntimeState.State = EnemyMovementState.Moving;
            enemy.ChargeTicks = 90;
            enemy.DomainMoveSpeed = 3.0f;
            Assert.That(session.TryQueueDeploy(BlockingDeployCell, GridDirection.West), Is.True);
            session.Tick();

            Assert.That(enemy.IsBlocked, Is.True, "Redeployed Pathfinder must establish a fresh block.");
            Assert.That(enemy.HasPendingImpact, Is.True);
            Assert.That(enemy.PendingImpactDamage, Is.EqualTo(40));
            Assert.That(enemy.PendingImpactResolveTick, Is.EqualTo(session.State.CurrentTick + 1));
            Assert.That(session.State.Pathfinder.HitPoints, Is.EqualTo(360));

            IReadOnlyList<BattlePresentationResult> results = session.Tick();

            Assert.That(session.State.Pathfinder.HitPoints, Is.EqualTo(320));
            Assert.That(results.Count(r => r.Kind == BattlePresentationResultKind.RusherImpactResolved), Is.EqualTo(1));
            Assert.That(enemy.HasPendingImpact, Is.False);
        }

        [Test]
        public void SimultaneousDueImpacts_ResolveStableSequenceAndDefeatInvalidatesLaterTargets()
        {
            BattleSession session = CreateDeployedSession();
            session.State.Pathfinder.TakeDamage(320);
            BattleEnemy first = session.SpawnEnemyForTests(EnemyKind.Rusher);
            BattleEnemy second = session.SpawnEnemyForTests(EnemyKind.Rusher);
            PositionAtBlockingNode(session, first);
            PositionAtBlockingNode(session, second);
            first.ChargeTicks = 90;
            first.DomainMoveSpeed = 3.0f;
            second.ChargeTicks = 90;
            second.DomainMoveSpeed = 3.0f;

            session.Tick();
            Assert.That(first.IsBlocked, Is.True);
            Assert.That(second.IsBlocked, Is.True);
            session.State.Pathfinder.SetNextAttackTick(long.MaxValue);

            IReadOnlyList<BattlePresentationResult> results = session.Tick();

            BattlePresentationResult[] impacts = results
                .Where(r => r.Kind == BattlePresentationResultKind.RusherImpactResolved).ToArray();
            Assert.That(impacts.Length, Is.EqualTo(1));
            Assert.That(impacts[0].EnemySequence, Is.EqualTo(first.Sequence));
            Assert.That(impacts[0].Damage, Is.EqualTo(40));
            Assert.That(session.State.Pathfinder.IsDefeated, Is.True);
            Assert.That(first.IsBlocked, Is.False);
            Assert.That(second.IsBlocked, Is.False);
            Assert.That(first.HasPendingImpact, Is.False);
            Assert.That(second.HasPendingImpact, Is.False);
        }

        private static BattleRules CreateRules()
        {
            return BattleRules.CreatePrototype(LevelTestMaps.CanonicalPrototype());
        }

        private static BattleSession CreateIsolatedSession()
        {
            return BattleSession.CreateWithoutAutomaticWavesForTests(CreateRules());
        }

        private static BattleSession CreateLargeIsolatedSession()
        {
            return BattleSession.CreateWithoutAutomaticWavesForTests(
                BattleRules.CreatePrototype(LevelTestMaps.Large16x12()));
        }

        private static BattleSession CreateDeployedSession()
        {
            BattleSession session = CreateIsolatedSession();
            Assert.That(session.TryQueueDeploy(BlockingDeployCell, GridDirection.West), Is.True);
            session.Tick();
            Assert.That(session.State.Pathfinder.IsDeployed, Is.True);
            return session;
        }

        private static void PositionAtBlockingNode(BattleSession session, BattleEnemy enemy)
        {
            Assert.That(session.Rules.Map.TryGetBlockingMoveNodeIndex(
                BlockingDeployCell, out int nodeIndex), Is.True);
            session.SetProgressForTests(enemy.Sequence, nodeIndex, 0.0);
        }
    }
}
