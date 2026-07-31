using System;
using System.Collections;
using System.Reflection;
using Bastion.Core.Grid;
using Bastion.Core.Math;
using Bastion.Gameplay.Battle;
using Bastion.Gameplay.Pathing;
using Bastion.Runtime.Battle;
using Bastion.Runtime.Enemies;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace Bastion.Tests.PlayMode
{
    public sealed class MinimalCombatPlayModeTests
    {
        [Test]
        public void PathfinderView_RefreshesGridCenterAndCardinalRotation()
        {
            var state = new PathfinderRuntimeState();
            var gameObject = new GameObject("PathfinderViewTest");
            var view = gameObject.AddComponent<PathfinderView>();

            try
            {
                foreach (GridDirection direction in Enum.GetValues(typeof(GridDirection)))
                {
                    state.Deploy(new GridCoord(3, 2), direction, 0);
                    view.Bind(state, 0.4f);
                    view.Refresh();

                    Float2 center = BattleGrid.GetWorldCenter(state.Cell);
                    Assert.That(gameObject.transform.position,
                        Is.EqualTo(new Vector3(center.X, 0.4f, center.Y)));
                    Assert.That(gameObject.transform.eulerAngles.y,
                        Is.EqualTo((int)direction * 90f).Within(0.01f));
                }
            }
            finally
            {
                Object.DestroyImmediate(gameObject);
            }
        }

        [UnityTest]
        public IEnumerator Installer_DisablesItselfWhenCombatReferencesAreMissing()
        {
            LogAssert.Expect(LogType.Error,
                "BattlePrototypeInstaller requires enemy root, agent root, Drifter prefab, and Pathfinder prefab.");
            var gameObject = new GameObject("InstallerTest");
            gameObject.AddComponent<BattlePrototypeInstaller>();

            yield return null;

            Assert.That(gameObject.GetComponent<BattlePrototypeInstaller>().enabled, Is.False);
            Object.Destroy(gameObject);
        }

        [UnityTest]
        public IEnumerator Installer_DoesNotCreateViewForSettledEnemy()
        {
            GameObject runnerObject = new GameObject("Runner");
            BattleRunner runner = runnerObject.AddComponent<BattleRunner>();
            runner.Initialize();
            GameObject enemyRoot = new GameObject("EnemyRoot");
            GameObject agentRoot = new GameObject("AgentRoot");
            GameObject drifterPrefab = new GameObject("DrifterPrefab");
            GameObject pathfinderPrefab = new GameObject("PathfinderPrefab");
            GameObject installerObject = new GameObject("Installer");
            installerObject.SetActive(false);
            BattlePrototypeInstaller installer = installerObject.AddComponent<BattlePrototypeInstaller>();
            SetField(installer, "enemyRoot", enemyRoot.transform);
            SetField(installer, "agentRoot", agentRoot.transform);
            SetField(installer, "drifterPrefab", drifterPrefab);
            SetField(installer, "pathfinderPrefab", pathfinderPrefab);

            try
            {
                installerObject.SetActive(true);
                Assert.That(installer.enabled, Is.True);
                BattleSession session = GetField<BattleSession>(installer, "_session");
                session.SpawnEnemyForTests();
                session.ApplyDamageForTests(0, 999);
                Invoke(installer, "SyncEnemyViews");

                Assert.That(enemyRoot.transform.childCount, Is.EqualTo(0));
            }
            finally
            {
                Object.Destroy(installerObject);
                Object.Destroy(runnerObject);
                Object.Destroy(enemyRoot);
                Object.Destroy(agentRoot);
                Object.Destroy(drifterPrefab);
                Object.Destroy(pathfinderPrefab);
            }

            yield return null;
        }

        [UnityTest]
        public IEnumerator Installer_DoesNotCreatePathfinderViewBeforeDeployment()
        {
            GameObject runnerObject = new GameObject("Runner");
            BattleRunner runner = runnerObject.AddComponent<BattleRunner>();
            runner.Initialize();
            GameObject enemyRoot = new GameObject("EnemyRoot");
            GameObject agentRoot = new GameObject("AgentRoot");
            GameObject drifterPrefab = new GameObject("DrifterPrefab");
            GameObject pathfinderPrefab = new GameObject("PathfinderPrefab");
            GameObject installerObject = new GameObject("Installer");
            installerObject.SetActive(false);
            BattlePrototypeInstaller installer = installerObject.AddComponent<BattlePrototypeInstaller>();
            SetField(installer, "enemyRoot", enemyRoot.transform);
            SetField(installer, "agentRoot", agentRoot.transform);
            SetField(installer, "drifterPrefab", drifterPrefab);
            SetField(installer, "pathfinderPrefab", pathfinderPrefab);

            try
            {
                installerObject.SetActive(true);
                Assert.That(installer.enabled, Is.True);

                Assert.That(agentRoot.transform.childCount, Is.EqualTo(0));
            }
            finally
            {
                Object.Destroy(installerObject);
                Object.Destroy(runnerObject);
                Object.Destroy(enemyRoot);
                Object.Destroy(agentRoot);
                Object.Destroy(drifterPrefab);
                Object.Destroy(pathfinderPrefab);
            }

            yield return null;
        }

        private static void SetField<T>(BattlePrototypeInstaller installer, string name, T value)
        {
            typeof(BattlePrototypeInstaller).GetField(name,
                BindingFlags.Instance | BindingFlags.NonPublic).SetValue(installer, value);
        }

        private static T GetField<T>(BattlePrototypeInstaller installer, string name)
        {
            return (T)typeof(BattlePrototypeInstaller).GetField(name,
                BindingFlags.Instance | BindingFlags.NonPublic).GetValue(installer);
        }

        private static void Invoke(BattlePrototypeInstaller installer, string name)
        {
            typeof(BattlePrototypeInstaller).GetMethod(name,
                BindingFlags.Instance | BindingFlags.NonPublic).Invoke(installer, null);
        }
    }
}
