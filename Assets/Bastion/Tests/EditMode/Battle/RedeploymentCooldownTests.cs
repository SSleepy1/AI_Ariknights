using Bastion.Core.Grid;
using Bastion.Core.Math;
using Bastion.Gameplay.Battle;
using Bastion.Gameplay.Pathing;
using NUnit.Framework;

namespace Bastion.Tests.EditMode.Battle
{
    public sealed class RedeploymentCooldownTests
    {
        [Test]
        public void PrototypeRulesAndNewSession_ExposeApprovedReadyState()
        {
            BattleSession session = CreateSession();

            Assert.That(session.Rules.RedeployCooldownTicks, Is.EqualTo(360));
            Assert.That(session.State.Pathfinder.RemainingRedeployTicks, Is.Zero);
        }

        [Test]
        public void Retreat_StartsAtThreeHundredSixtyAndDecrementsOnFollowingTick()
        {
            BattleSession session = Deploy();
            Assert.That(session.TryQueueRetreat(), Is.True);

            session.Tick();

            Assert.That(session.State.Pathfinder.IsDeployed, Is.False);
            Assert.That(session.State.Pathfinder.RemainingRedeployTicks, Is.EqualTo(360));

            session.Tick();

            Assert.That(session.State.Pathfinder.RemainingRedeployTicks, Is.EqualTo(359));
        }

        [Test]
        public void Defeat_StartsAtThreeHundredSixtyWithoutRefundingCommandPoints()
        {
            BattleSession session = Deploy();
            int commandPointsBeforeDefeat = session.State.CommandPoints;
            session.State.Pathfinder.TakeDamage(session.State.Pathfinder.HitPoints);

            session.Tick();

            Assert.That(session.State.Pathfinder.IsDefeated, Is.True);
            Assert.That(session.State.Pathfinder.IsDeployed, Is.False);
            Assert.That(session.State.Pathfinder.RemainingRedeployTicks, Is.EqualTo(360));
            Assert.That(session.State.CommandPoints, Is.EqualTo(commandPointsBeforeDefeat));
        }

        [Test]
        public void Cooldown_AfterThreeHundredFiftyNineFollowingTicksIsOneThenReachesZero()
        {
            BattleSession session = Retreat();

            for (int tick = 0; tick < 359; tick++) session.Tick();

            Assert.That(session.State.Pathfinder.RemainingRedeployTicks, Is.EqualTo(1));

            session.Tick();

            Assert.That(session.State.Pathfinder.RemainingRedeployTicks, Is.Zero);
        }

        [Test]
        public void Cooldown_RejectsDeployWithoutMutationThenAllowsEscalatedRedeployAtZero()
        {
            BattleSession session = Retreat();
            session.State.CommandPoints = 99;
            int commandPoints = session.State.CommandPoints;
            int deployments = session.State.Pathfinder.DeploymentCount;
            GridCoord cell = session.State.Pathfinder.Cell;
            GridDirection facing = session.State.Pathfinder.Facing;

            Assert.That(session.TryQueueDeploy(
                session.Rules.DeploymentCell, GridDirection.North), Is.False);
            Assert.That(session.State.CommandPoints, Is.EqualTo(commandPoints));
            Assert.That(session.State.Pathfinder.DeploymentCount, Is.EqualTo(deployments));
            Assert.That(session.State.Pathfinder.Cell, Is.EqualTo(cell));
            Assert.That(session.State.Pathfinder.Facing, Is.EqualTo(facing));

            AdvanceUntilReady(session);
            Assert.That(session.TryQueueDeploy(
                session.Rules.DeploymentCell, GridDirection.North), Is.True);
            session.Tick();

            Assert.That(session.State.Pathfinder.IsDeployed, Is.True);
            Assert.That(session.State.Pathfinder.IsDefeated, Is.False);
            Assert.That(session.State.Pathfinder.HitPoints,
                Is.EqualTo(session.State.Pathfinder.MaxHitPoints));
            Assert.That(session.State.Pathfinder.DeploymentCount, Is.EqualTo(2));
            Assert.That(session.State.CommandPoints, Is.EqualTo(87));
            Assert.That(session.State.Pathfinder.NextDeploymentCost, Is.EqualTo(16));
        }

        [Test]
        public void ApplyDeployment_DoesNotRetroactivelyDeployWhenCooldownChangesOneToZero()
        {
            BattleSession session = CreateSession();
            Assert.That(session.TryQueueDeploy(
                session.Rules.DeploymentCell, GridDirection.West), Is.True);
            session.State.Pathfinder.Retreat(1);
            int commandPoints = session.State.CommandPoints;

            session.Tick();

            Assert.That(session.State.Pathfinder.RemainingRedeployTicks, Is.Zero);
            Assert.That(session.State.Pathfinder.IsDeployed, Is.False);
            Assert.That(session.State.CommandPoints, Is.EqualTo(commandPoints));
            Assert.That(session.State.Pathfinder.DeploymentCount, Is.Zero);
            Assert.That(session.TryQueueDeploy(
                session.Rules.DeploymentCell, GridDirection.West), Is.True);
            session.Tick();
            Assert.That(session.State.Pathfinder.IsDeployed, Is.True);
        }

        [Test]
        public void TerminalBattle_DoesNotAdvanceExistingCooldownAfterTerminalTick()
        {
            BattleSession session = Retreat();
            session.State.Life = 0;
            session.Tick();
            Assert.That(session.State.Outcome, Is.EqualTo(BattleOutcome.Defeat));
            int terminalCooldown = session.State.Pathfinder.RemainingRedeployTicks;
            long terminalTick = session.State.CurrentTick;

            session.Tick();

            Assert.That(session.State.CurrentTick, Is.EqualTo(terminalTick));
            Assert.That(session.State.Pathfinder.RemainingRedeployTicks,
                Is.EqualTo(terminalCooldown));
        }

        private static BattleSession Deploy()
        {
            BattleSession session = CreateSession();
            Assert.That(session.TryQueueDeploy(
                session.Rules.DeploymentCell, GridDirection.West), Is.True);
            session.Tick();
            return session;
        }

        private static BattleSession Retreat()
        {
            BattleSession session = Deploy();
            Assert.That(session.TryQueueRetreat(), Is.True);
            session.Tick();
            return session;
        }

        private static void AdvanceUntilReady(BattleSession session)
        {
            int guard = session.Rules.RedeployCooldownTicks;
            while (session.State.Pathfinder.RemainingRedeployTicks > 0 && guard-- > 0)
                session.Tick();
            Assert.That(session.State.Pathfinder.RemainingRedeployTicks, Is.Zero,
                $"Cooldown did not finish at Tick {session.State.CurrentTick}.");
        }

        private static BattleSession CreateSession() =>
            BattleSession.CreateWithoutAutomaticWavesForTests(
                BattleRules.CreatePrototype(new BattlePath("redeployment-cooldown", new[]
                {
                    PathNode.Move(new Float2(-6f, -0.75f)),
                    PathNode.Move(new Float2(-1.5f, -0.75f)),
                    PathNode.Stop(new Float2(-1.5f, -0.75f), 1f),
                    PathNode.Move(new Float2(-0.75f, -0.75f)),
                    PathNode.Move(new Float2(-0.75f, 0.75f)),
                    PathNode.Move(new Float2(6f, 0.75f))
                })));
    }
}
