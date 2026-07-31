using System.Collections;
using System;
using System.Reflection;
using Bastion.Core.Math;
using Bastion.Gameplay.Enemies;
using Bastion.Gameplay.Pathing;
using Bastion.Runtime.Battle;
using Bastion.Runtime.Enemies;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace Bastion.Tests.PlayMode
{
    public sealed class EnemyMovementPlayModeTests
    {
        [Test]
        public void EnemyView_ShowsLatestLogicalPositionWithoutChangingState()
        {
            var path = new BattlePath("view", new[]
            {
                PathNode.Move(new Float2(1f, 2f)),
                PathNode.Move(new Float2(3f, 4f))
            });
            var state = new EnemyRuntimeState(path, 1f);
            var gameObject = new GameObject("EnemyViewTest");
            var view = gameObject.AddComponent<EnemyView>();

            try
            {
                view.Bind(state, 0.2f);
                new EnemyMovementSystem().Advance(state, 0.5);
                Float2 logicalPosition = state.Position;
                view.Refresh();

                Assert.That(gameObject.transform.position,
                    Is.EqualTo(new Vector3(logicalPosition.X, 0.2f, logicalPosition.Y)));
                Assert.That(state.Position, Is.EqualTo(logicalPosition));
            }
            finally
            {
                Object.DestroyImmediate(gameObject);
            }
        }

        [Test]
        public void EnemyView_BindBattleEnemyStillTracksMovementState()
        {
            var path = new BattlePath("view", new[]
            {
                PathNode.Move(new Float2(1f, 2f)),
                PathNode.Move(new Float2(3f, 4f))
            });
            var enemy = new Bastion.Gameplay.Battle.BattleEnemy(
                0, new EnemyRuntimeState(path, 1f), 10);
            var gameObject = new GameObject("EnemyViewTest");
            var view = gameObject.AddComponent<EnemyView>();

            try
            {
                view.Bind(enemy, 0.2f);
                Assert.That(gameObject.transform.position.y, Is.EqualTo(0.2f));
            }
            finally
            {
                Object.DestroyImmediate(gameObject);
            }
        }

        [Test]
        public void EnemyView_MissingStateReferencesAreSafe()
        {
            var gameObject = new GameObject("EnemyViewTest");
            var view = gameObject.AddComponent<EnemyView>();
            Assert.DoesNotThrow(view.Refresh);
            Object.DestroyImmediate(gameObject);
        }

        [UnityTest]
        public IEnumerator Installer_DisableDuringTickDoesNotFaultRunner()
        {
            var runnerObject = new GameObject("Runner");
            var runner = runnerObject.AddComponent<BattleRunner>();
            runner.Initialize();
            var installerObject = new GameObject("Installer");
            installerObject.SetActive(false);
            var installer = installerObject.AddComponent<BattlePrototypeInstaller>();

            SetField(installer, "enemyRoot", new GameObject("EnemyRoot").transform);
            SetField(installer, "agentRoot", new GameObject("AgentRoot").transform);
            SetField(installer, "drifterPrefab", new GameObject("DrifterPrefab"));
            SetField(installer, "pathfinderPrefab", new GameObject("PathfinderPrefab"));
            installerObject.SetActive(true);
            yield return null;
            installer.enabled = false;
            yield return null;

            Assert.That(runner.IsFaulted, Is.False);
            Object.Destroy(runnerObject);
        }

        private static void SetField<T>(BattlePrototypeInstaller installer, string name, T value)
        {
            typeof(BattlePrototypeInstaller).GetField(name,
                BindingFlags.Instance | BindingFlags.NonPublic).SetValue(installer, value);
        }
    }
}
