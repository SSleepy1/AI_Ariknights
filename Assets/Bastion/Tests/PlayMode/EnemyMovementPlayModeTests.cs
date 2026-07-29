using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using System.Text.RegularExpressions;
using Bastion.Core.Math;
using Bastion.Gameplay.Enemies;
using Bastion.Gameplay.Pathing;
using Bastion.Runtime.Battle;
using Bastion.Runtime.Enemies;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Bastion.Tests.PlayMode
{
    public sealed class EnemyMovementPlayModeTests
    {
        private readonly List<GameObject> _created = new List<GameObject>();

        [UnityTearDown]
        public IEnumerator Cleanup()
        {
            foreach (GameObject gameObject in _created)
            {
                if (gameObject != null)
                    Object.Destroy(gameObject);
            }

            _created.Clear();
            yield return null;
        }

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

                Assert.That(
                    gameObject.transform.position,
                    Is.EqualTo(new Vector3(logicalPosition.X, 0.2f, logicalPosition.Y)));
                Assert.That(state.Position, Is.EqualTo(logicalPosition));
            }
            finally
            {
                Object.DestroyImmediate(gameObject);
            }
        }

        [UnityTest]
        public IEnumerator Installer_DisablesItselfWhenRequiredReferencesAreMissing()
        {
            LogAssert.Expect(LogType.Error, "BattlePrototypeInstaller requires an enemy root and Drifter prefab.");
            GameObject gameObject = CreateGameObject("InstallerTest");
            var installer = gameObject.AddComponent<BattlePrototypeInstaller>();

            yield return null;

            Assert.That(installer.enabled, Is.False);
            Assert.That(installer.ActiveEnemyState, Is.Null);
            Assert.That(installer.ActiveViewPosition, Is.Null);
        }

        [UnityTest]
        public IEnumerator Installer_RejectsDisabledInitializedRunner()
        {
            BattleRunner runner = CreateRunner();
            runner.enabled = false;
            BattlePrototypeInstaller installer = CreateConfiguredInstaller();
            LogAssert.Expect(
                LogType.Error,
                "BattlePrototypeInstaller requires one active initialized non-faulted BattleRunner.");

            installer.gameObject.SetActive(true);
            yield return null;

            Assert.That(installer.enabled, Is.False);
            Assert.That(installer.ActiveEnemyState, Is.Null);
            Assert.That(installer.ActiveViewPosition, Is.Null);
        }

        [UnityTest]
        public IEnumerator Installer_RejectsFaultedRunner()
        {
            BattleRunner runner = CreateRunner();
            runner.Tick += (_, _) => throw new System.InvalidOperationException("runner fault");
            LogAssert.Expect(LogType.Exception, new Regex("InvalidOperationException: runner fault"));
            yield return WaitForCondition(() => runner.IsFaulted);
            BattlePrototypeInstaller installer = CreateConfiguredInstaller();
            LogAssert.Expect(
                LogType.Error,
                "BattlePrototypeInstaller requires one active initialized non-faulted BattleRunner.");

            installer.gameObject.SetActive(true);
            yield return null;

            Assert.That(installer.enabled, Is.False);
            Assert.That(installer.ActiveEnemyState, Is.Null);
        }

        [UnityTest]
        public IEnumerator Installer_InitializationExceptionDisablesAndCleansRuntime()
        {
            CreateRunner();
            BattlePrototypeInstaller installer = CreateConfiguredInstaller(float.NaN);
            Transform enemyRoot = GetField<Transform>(installer, "enemyRoot");
            MethodInfo onEnable = typeof(BattlePrototypeInstaller).GetMethod(
                "OnEnable",
                BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.That(onEnable, Is.Not.Null);

            TargetInvocationException exception = Assert.Throws<TargetInvocationException>(
                () => onEnable.Invoke(installer, null));
            yield return null;

            Assert.That(exception.InnerException, Is.TypeOf<System.ArgumentOutOfRangeException>());
            Assert.That(installer.enabled, Is.False);
            Assert.That(installer.ActiveEnemyState, Is.Null);
            Assert.That(installer.ActiveViewPosition, Is.Null);
            Assert.That(enemyRoot.childCount, Is.Zero);
        }

        [UnityTest]
        public IEnumerator DuplicateInstaller_DisablesOnlyDuplicate()
        {
            CreateRunner();
            BattlePrototypeInstaller first = CreateConfiguredInstaller();
            first.gameObject.SetActive(true);
            yield return null;
            BattlePrototypeInstaller duplicate = CreateConfiguredInstaller();
            LogAssert.Expect(LogType.Error, "BattlePrototype only supports one installer.");

            duplicate.gameObject.SetActive(true);
            yield return null;

            Assert.That(first.enabled, Is.True);
            Assert.That(first.HasActiveEnemy, Is.True);
            Assert.That(duplicate.enabled, Is.False);
            Assert.That(duplicate.ActiveEnemyState, Is.Null);
        }

        [UnityTest]
        public IEnumerator Installer_OnDisableStopsMovementAndRemovesView()
        {
            CreateRunner();
            BattlePrototypeInstaller installer = CreateConfiguredInstaller();
            installer.gameObject.SetActive(true);
            yield return null;
            EnemyRuntimeState state = GetField<EnemyRuntimeState>(installer, "_enemy");
            Transform enemyRoot = GetField<Transform>(installer, "enemyRoot");
            installer.enabled = false;
            Float2 disabledPosition = state.Position;

            yield return null;
            yield return null;

            Assert.That(state.Position, Is.EqualTo(disabledPosition));
            Assert.That(enemyRoot.childCount, Is.Zero);
            Assert.That(installer.ActiveEnemyState, Is.Null);
            Assert.That(installer.ActiveViewPosition, Is.Null);
        }

        [UnityTest]
        public IEnumerator Installer_DisabledByEarlierTickListenerDoesNotFaultRunner()
        {
            BattleRunner runner = CreateRunner();
            BattlePrototypeInstaller installer = null;
            bool earlierInvoked = false;
            runner.Tick += (_, _) =>
            {
                earlierInvoked = true;
                installer.enabled = false;
            };
            installer = CreateConfiguredInstaller();
            Transform enemyRoot = GetField<Transform>(installer, "enemyRoot");
            installer.gameObject.SetActive(true);

            yield return WaitForCondition(() => earlierInvoked);
            yield return null;

            Assert.That(earlierInvoked, Is.True);
            Assert.That(runner.IsFaulted, Is.False);
            Assert.That(installer.enabled, Is.False);
            Assert.That(installer.ActiveEnemyState, Is.Null);
            Assert.That(installer.ActiveViewPosition, Is.Null);
            Assert.That(enemyRoot.childCount, Is.Zero);
            LogAssert.NoUnexpectedReceived();
        }

        [UnityTest]
        public IEnumerator Installer_PreservesReachedStateAfterRemovingView()
        {
            CreateRunner();
            BattlePrototypeInstaller installer = CreateConfiguredInstaller(moveSpeed: 1000f);
            installer.gameObject.SetActive(true);

            yield return WaitForCondition(
                () => !installer.HasActiveEnemy,
                2.0);
            yield return null;

            Assert.That(installer.HasActiveEnemy, Is.False);
            Assert.That(installer.ActiveEnemyState, Is.EqualTo(EnemyMovementState.Reached));
            Assert.That(installer.ActiveViewPosition, Is.Null);
        }

        [UnityTest]
        public IEnumerator CompletedInstaller_StillRejectsDuplicate()
        {
            CreateRunner();
            BattlePrototypeInstaller first = CreateConfiguredInstaller(moveSpeed: 1000f);
            first.gameObject.SetActive(true);
            yield return WaitForCondition(() => !first.HasActiveEnemy, 2.0);
            BattlePrototypeInstaller duplicate = CreateConfiguredInstaller();
            LogAssert.Expect(LogType.Error, "BattlePrototype only supports one installer.");

            duplicate.gameObject.SetActive(true);
            yield return null;

            Assert.That(first.enabled, Is.True);
            Assert.That(first.ActiveEnemyState, Is.EqualTo(EnemyMovementState.Reached));
            Assert.That(duplicate.enabled, Is.False);
        }

        private BattleRunner CreateRunner()
        {
            var runner = CreateGameObject("BattleRunner").AddComponent<BattleRunner>();
            runner.Initialize();
            return runner;
        }

        private BattlePrototypeInstaller CreateConfiguredInstaller(
            float worldY = 0.2f,
            float moveSpeed = 1.5f)
        {
            GameObject host = CreateGameObject("Installer", false);
            var installer = host.AddComponent<BattlePrototypeInstaller>();
            SetField(installer, "drifterPrefab", CreateGameObject("DrifterPrefab"));
            SetField(installer, "enemyRoot", CreateGameObject("EnemyRoot").transform);
            SetField(installer, "worldY", worldY);
            SetField(installer, "moveSpeed", moveSpeed);
            return installer;
        }

        private GameObject CreateGameObject(string name, bool active = true)
        {
            var gameObject = new GameObject(name);
            gameObject.SetActive(active);
            _created.Add(gameObject);
            return gameObject;
        }

        private static void SetField<T>(BattlePrototypeInstaller installer, string fieldName, T value)
        {
            FieldInfo field = typeof(BattlePrototypeInstaller).GetField(
                fieldName,
                BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.That(field, Is.Not.Null);
            field.SetValue(installer, value);
        }

        private static T GetField<T>(BattlePrototypeInstaller installer, string fieldName)
        {
            FieldInfo field = typeof(BattlePrototypeInstaller).GetField(
                fieldName,
                BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.That(field, Is.Not.Null);
            return (T)field.GetValue(installer);
        }

        private static IEnumerator WaitForCondition(System.Func<bool> condition, double timeout = 1.0)
        {
            double timeoutAt = Time.realtimeSinceStartupAsDouble + timeout;
            while (!condition() && Time.realtimeSinceStartupAsDouble < timeoutAt)
                yield return null;
        }
    }
}
