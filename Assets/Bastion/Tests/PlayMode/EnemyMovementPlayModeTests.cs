using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using System.Text.RegularExpressions;
using Bastion.Core.Math;
using Bastion.Core.Time;
using Bastion.Gameplay.Enemies;
using Bastion.Gameplay.Pathing;
using Bastion.Runtime.Battle;
using Bastion.Runtime.Bootstrap;
using Bastion.Runtime.Enemies;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace Bastion.Tests.PlayMode
{
    public sealed class EnemyMovementPlayModeTests
    {
        private readonly List<GameObject> _created = new List<GameObject>();

        [UnityTearDown]
        public IEnumerator Cleanup()
        {
            Scene neutralScene = SceneManager.CreateScene($"EnemyMovementTestCleanup-{Guid.NewGuid():N}");
            Assert.That(SceneManager.SetActiveScene(neutralScene), Is.True, "Expected cleanup scene to become active.");

            foreach (BattlePrototypeInstaller installer in Resources.FindObjectsOfTypeAll<BattlePrototypeInstaller>())
            {
                if (IsRuntimeSceneObject(installer))
                    Object.Destroy(installer.gameObject);
            }

            foreach (GameBootstrap bootstrap in Resources.FindObjectsOfTypeAll<GameBootstrap>())
            {
                if (IsRuntimeSceneObject(bootstrap))
                    Object.Destroy(bootstrap.gameObject);
            }

            foreach (GameObject gameObject in _created)
            {
                if (gameObject != null)
                    Object.Destroy(gameObject);
            }

            _created.Clear();
            yield return null;

            var scenesToUnload = new List<Scene>();
            for (int index = 0; index < SceneManager.sceneCount; index++)
            {
                Scene scene = SceneManager.GetSceneAt(index);
                if (scene != neutralScene)
                    scenesToUnload.Add(scene);
            }

            foreach (Scene scene in scenesToUnload)
            {
                AsyncOperation unload = SceneManager.UnloadSceneAsync(scene);
                Assert.That(unload, Is.Not.Null, $"Expected scene {scene.name} to begin unloading.");
                yield return unload;
            }

            ClearStaticInstance(typeof(GameBootstrap));
            ClearStaticInstance(typeof(BattlePrototypeInstaller));
        }

        [UnityTest]
        public IEnumerator BattlePrototypeScene_RunsEnemyToCompletion()
        {
            SceneManager.LoadScene("Bootstrap", LoadSceneMode.Single);
            yield return WaitForCondition(
                () => SceneManager.GetActiveScene().name == "BattlePrototype",
                3.0,
                "Expected Bootstrap to route to the active BattlePrototype scene within 3 real seconds.");

            BattleRunner[] runners = Object.FindObjectsOfType<BattleRunner>();
            BattlePrototypeInstaller[] installers = Object.FindObjectsOfType<BattlePrototypeInstaller>();
            Assert.That(runners, Has.Length.EqualTo(1), "Expected exactly one active BattleRunner.");
            Assert.That(runners[0].IsInitialized, Is.True, "Expected the scene BattleRunner to be initialized.");
            Assert.That(installers, Has.Length.EqualTo(1), "Expected exactly one active BattlePrototypeInstaller.");
            BattlePrototypeInstaller installer = installers[0];
            Assert.That(installer.HasActiveEnemy, Is.True, "Expected the prototype enemy to be active.");
            Assert.That(installer.ActiveViewPosition.HasValue, Is.True, "Expected the prototype enemy view position.");
            Vector3 initialPosition = installer.ActiveViewPosition.Value;

            yield return WaitForCondition(
                () => installer.ActiveViewPosition.HasValue
                    && Vector3.Distance(initialPosition, installer.ActiveViewPosition.Value) > 0.01f,
                2.0,
                "Expected the prototype enemy view position to change.");
            yield return WaitForCondition(
                () => !installer.HasActiveEnemy,
                15.0,
                "Expected the prototype enemy to reach the path end within 15 real seconds.");
            yield return null;

            Assert.That(installer.ActiveEnemyState.HasValue, Is.True, "Expected the reached state to be retained.");
            Assert.That(installer.ActiveEnemyState.Value, Is.EqualTo(EnemyMovementState.Reached));
            Assert.That(installer.ActiveViewPosition, Is.Null, "Expected the reached enemy view to be removed.");
            int drifterCount = Array.FindAll(
                Resources.FindObjectsOfTypeAll<EnemyView>(),
                view => IsRuntimeSceneObject(view) && view.gameObject.name == "Drifter").Length;
            Assert.That(drifterCount, Is.Zero, "Expected no active or inactive Drifter after completion.");
        }

        [UnityTest]
        public IEnumerator BattlePrototypeScene_TimeScalesChangeMovementDistance()
        {
            SceneManager.LoadScene("Bootstrap", LoadSceneMode.Single);
            yield return WaitForCondition(
                () => SceneManager.GetActiveScene().name == "BattlePrototype",
                3.0,
                "Expected Bootstrap to route to the active BattlePrototype scene within 3 real seconds.");
            yield return WaitForCondition(
                () => Object.FindObjectsOfType<BattlePrototypeInstaller>().Length == 1
                    && Object.FindObjectsOfType<BattleRunner>().Length == 1,
                1.0,
                "Expected exactly one BattlePrototypeInstaller and BattleRunner.");

            BattlePrototypeInstaller installer = Object.FindObjectOfType<BattlePrototypeInstaller>();
            BattleRunner runner = Object.FindObjectOfType<BattleRunner>();
            Assert.That(runner.IsInitialized, Is.True, "Expected the scene BattleRunner to be initialized.");

            runner.SetScale(BattleTimeScale.Tactical);
            yield return null;
            Vector3 tacticalStart = RequireViewPosition(installer, "before Tactical sampling");
            long tacticalStartTick = runner.CurrentTick;
            yield return new WaitForSecondsRealtime(0.6f);
            yield return null;
            float tacticalDistance = Vector3.Distance(
                tacticalStart,
                RequireViewPosition(installer, "after Tactical sampling"));
            long tacticalTickDelta = runner.CurrentTick - tacticalStartTick;

            runner.SetScale(BattleTimeScale.Normal);
            yield return null;
            Vector3 normalStart = RequireViewPosition(installer, "before Normal sampling");
            long normalStartTick = runner.CurrentTick;
            yield return new WaitForSecondsRealtime(0.6f);
            yield return null;
            float normalDistance = Vector3.Distance(
                normalStart,
                RequireViewPosition(installer, "after Normal sampling"));
            long normalTickDelta = runner.CurrentTick - normalStartTick;

            runner.SetScale(BattleTimeScale.Fast);
            yield return null;
            Vector3 fastStart = RequireViewPosition(installer, "before Fast sampling");
            long fastStartTick = runner.CurrentTick;
            yield return new WaitForSecondsRealtime(0.6f);
            yield return null;
            float fastDistance = Vector3.Distance(
                fastStart,
                RequireViewPosition(installer, "after Fast sampling"));
            long fastTickDelta = runner.CurrentTick - fastStartTick;

            Assert.That(tacticalTickDelta, Is.GreaterThan(0), "Expected Tactical time to publish ticks.");
            Assert.That(normalTickDelta, Is.GreaterThan(0), "Expected Normal time to publish ticks.");
            Assert.That(fastTickDelta, Is.GreaterThan(0), "Expected Fast time to publish ticks.");
            Assert.That(
                normalTickDelta,
                Is.GreaterThan(tacticalTickDelta * 1.5),
                "Expected Normal time to publish more ticks than Tactical time.");
            Assert.That(
                fastTickDelta,
                Is.GreaterThan(normalTickDelta * 1.5),
                "Expected Fast time to publish more ticks than Normal time.");
            Assert.That(
                normalDistance,
                Is.GreaterThan(tacticalDistance * 1.5f),
                "Expected Normal movement to exceed Tactical movement despite 30 Hz quantization.");
            Assert.That(
                fastDistance,
                Is.GreaterThan(normalDistance * 1.5f),
                "Expected Fast movement to exceed Normal movement despite 30 Hz quantization.");
        }

        [UnityTest]
        public IEnumerator BattlePrototypeScene_StopNodeHoldsPositionWhileWaiting()
        {
            SceneManager.LoadScene("Bootstrap", LoadSceneMode.Single);
            yield return WaitForCondition(
                () => SceneManager.GetActiveScene().name == "BattlePrototype",
                3.0,
                "Expected Bootstrap to route to the active BattlePrototype scene within 3 real seconds.");
            yield return WaitForCondition(
                () => Object.FindObjectsOfType<BattlePrototypeInstaller>().Length == 1,
                1.0,
                "Expected exactly one BattlePrototypeInstaller in the prototype scene.");

            BattlePrototypeInstaller[] installers = Object.FindObjectsOfType<BattlePrototypeInstaller>();
            Assert.That(installers, Has.Length.EqualTo(1), "Expected exactly one BattlePrototypeInstaller.");
            BattlePrototypeInstaller installer = installers[0];
            yield return WaitForCondition(
                () => installer.ActiveEnemyState.HasValue
                    && installer.ActiveEnemyState.Value == EnemyMovementState.Waiting,
                6.0,
                "Expected the prototype enemy to enter Waiting at the Stop node within 6 real seconds.");
            yield return null;
            Vector3 waitingPosition = RequireViewPosition(installer, "when entering the Stop node");

            yield return new WaitForSecondsRealtime(0.3f);
            yield return null;

            Assert.That(installer.ActiveEnemyState.HasValue, Is.True, "Expected an enemy state after waiting.");
            Assert.That(installer.ActiveEnemyState.Value, Is.EqualTo(EnemyMovementState.Waiting));
            Assert.That(
                RequireViewPosition(installer, "after waiting at the Stop node"),
                Is.EqualTo(waitingPosition),
                "Expected the enemy view to remain fixed during the Stop wait.");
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

        private static Vector3 RequireViewPosition(BattlePrototypeInstaller installer, string context)
        {
            Vector3? position = installer.ActiveViewPosition;
            Assert.That(position.HasValue, Is.True, $"Expected an active enemy view position {context}.");
            return position.Value;
        }

        private static bool IsRuntimeSceneObject(Component component)
        {
            return component != null
                && component.gameObject.scene.IsValid()
                && component.gameObject.scene.isLoaded;
        }

        private static void ClearStaticInstance(Type type)
        {
            FieldInfo instance = type.GetField("_instance", BindingFlags.Static | BindingFlags.NonPublic);
            Assert.That(instance, Is.Not.Null, $"Expected {type.Name}._instance for test cleanup.");
            instance.SetValue(null, null);
        }

        private static IEnumerator WaitForCondition(
            Func<bool> condition,
            double timeout = 1.0,
            string failureMessage = "Condition was not met before the real-time timeout.")
        {
            double timeoutAt = Time.realtimeSinceStartupAsDouble + timeout;
            while (!condition() && Time.realtimeSinceStartupAsDouble < timeoutAt)
                yield return null;

            Assert.That(condition(), Is.True, failureMessage);
        }
    }
}
