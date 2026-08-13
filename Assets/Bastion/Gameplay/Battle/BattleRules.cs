using System;
using Bastion.Core.Grid;
using Bastion.Gameplay.Grid;
using Bastion.Gameplay.Pathing;

namespace Bastion.Gameplay.Battle
{
    public sealed class BattleRules
    {
        private BattleRules(BattlePath path)
        {
            Path = path;
            InitialLife = 3;
            EnemyCount = 5;
            SpawnIntervalTicks = 45;
            DeploymentNodeIndex = 3;
            DeploymentCell = new GridCoord(3, 2);
            EnemyHitPoints = 180;
            EnemyMoveSpeed = 1.5f;
            AttackDamage = 30;
            AttackIntervalTicks = 18;
            BlockCount = 2;
            InitialCommandPoints = 10;
            MaxCommandPoints = 99;
            CommandPointRecoveryIntervalTicks = 30;
            PathfinderBaseDeploymentCost = 8;
            PathfinderMaxHitPoints = 360;
            PathfinderSkill = SkillDefinition.CreateEmergencyRepair();
            EnemyAttackDamage = 20;
            EnemyAttackIntervalTicks = 30;
            AttackRange = new AttackRange(new[]
            {
                new GridCoord(0, 0),
                new GridCoord(0, 1)
            });

            if (PathfinderMaxHitPoints <= 0 || EnemyAttackDamage <= 0 || EnemyAttackIntervalTicks <= 0)
            {
                throw new InvalidOperationException(
                    "Pathfinder HP, enemy damage, and enemy attack interval must be positive.");
            }
        }

        public BattlePath Path { get; }
        public int InitialLife { get; }
        public int EnemyCount { get; }
        public int SpawnIntervalTicks { get; }
        public int DeploymentNodeIndex { get; }
        public GridCoord DeploymentCell { get; }
        public int EnemyHitPoints { get; }
        public float EnemyMoveSpeed { get; }
        public int AttackDamage { get; }
        public int AttackIntervalTicks { get; }
        public int BlockCount { get; }
        public int InitialCommandPoints { get; }
        public int MaxCommandPoints { get; }
        public int CommandPointRecoveryIntervalTicks { get; }
        public int PathfinderBaseDeploymentCost { get; }
        public int PathfinderMaxHitPoints { get; }
        public SkillDefinition PathfinderSkill { get; }
        public int EnemyAttackDamage { get; }
        public int EnemyAttackIntervalTicks { get; }
        public AttackRange AttackRange { get; }

        public int GetPathfinderDeploymentCost(int completedDeployments)
        {
            if (completedDeployments < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(completedDeployments));
            }

            if (completedDeployments == 0)
            {
                return PathfinderBaseDeploymentCost;
            }

            return completedDeployments == 1
                ? PathfinderBaseDeploymentCost * 3 / 2
                : PathfinderBaseDeploymentCost * 2;
        }

        public static BattleRules CreatePrototype(BattlePath path)
        {
            if (path == null)
            {
                throw new ArgumentNullException(nameof(path));
            }

            var rules = new BattleRules(path);
            PathNode deploymentNode = path[rules.DeploymentNodeIndex];
            if (deploymentNode.Kind != PathNodeKind.Move ||
                !deploymentNode.Position.Equals(BattleGrid.GetWorldCenter(rules.DeploymentCell)))
            {
                throw new ArgumentException("Deployment node does not match the prototype deployment tile.", nameof(path));
            }

            return rules;
        }
    }
}
