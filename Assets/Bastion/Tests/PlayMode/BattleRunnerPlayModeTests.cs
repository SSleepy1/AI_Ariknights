using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using System.Text.RegularExpressions;
using Bastion.Core.Time;
using Bastion.Runtime.Battle;
using Bastion.Runtime.Bootstrap;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Bastion.Tests.PlayMode
{
    public sealed class BattleRunnerPlayModeTests
    {
        private readonly List<GameObject> _created = new List<GameObject>();

        [UnityTearDown]
        public IEnumerator Cleanup()
        {
            foreach (GameObject gameObject in _created)
            {
                if (gameObject != null)
                    UnityEngine.Object.Destroy(gameObject);
            }

            _created.Clear();
            yield return null;
        }

        [Test]
        public void Initialize_SetsCurrentTickToZero()
        {
            GameObject gameObject = CreateGameObject();
            var runner = gameObject.AddComponent<BattleRunner>();

            runner.Initialize(30);

            Assert.That(runner.CurrentTick, Is.Zero);
        }

        [UnityTest]
        public IEnumerator Initialize_UsesThirtyTicksPerSecondByDefault()
        {
            GameObject gameObject = CreateGameObject();
            var runner = gameObject.AddComponent<BattleRunner>();
            double? tickDuration = null;
            runner.Initialize();
            runner.Tick += (_, duration) => tickDuration = duration;

            yield return WaitForCondition(() => tickDuration.HasValue);

            Assert.That(tickDuration.HasValue, Is.True);
            Assert.That(tickDuration.Value, Is.EqualTo(1.0 / 30.0).Within(1e-6));
        }

        [Test]
        public void Initialize_TwiceThrowsInvalidOperation()
        {
            GameObject gameObject = CreateGameObject();
            var runner = gameObject.AddComponent<BattleRunner>();
            runner.Initialize(30);

            Assert.Throws<InvalidOperationException>(() => runner.Initialize(30));
        }

        [Test]
        public void SetPaused_BeforeInitializeThrows()
        {
            GameObject gameObject = CreateGameObject();
            var runner = gameObject.AddComponent<BattleRunner>();

            Assert.Throws<InvalidOperationException>(() => runner.SetPaused(true));
        }

        [Test]
        public void SetScale_BeforeInitializeThrows()
        {
            GameObject gameObject = CreateGameObject();
            var runner = gameObject.AddComponent<BattleRunner>();

            Assert.Throws<InvalidOperationException>(() => runner.SetScale(BattleTimeScale.Fast));
        }

        [UnityTest]
        public IEnumerator ResetForNewBattle_RestoresTickPauseAndNormalScale()
        {
            GameObject gameObject = CreateGameObject();
            var runner = gameObject.AddComponent<BattleRunner>();
            runner.Initialize(30);
            yield return WaitForCondition(() => runner.CurrentTick > 0);
            runner.SetScale(BattleTimeScale.Fast);
            runner.SetPaused(true);

            runner.ResetForNewBattle();

            Assert.That(runner.CurrentTick, Is.Zero);
            Assert.That(runner.IsPaused, Is.False);
            Assert.That(runner.CurrentScale, Is.EqualTo(BattleTimeScale.Normal));
            Assert.That(runner.IsInitialized, Is.True);
            Assert.That(runner.IsFaulted, Is.False);
        }

        [UnityTest]
        public IEnumerator ResetForNewBattle_DoesNotDuplicateTickSubscribers()
        {
            GameObject gameObject = CreateGameObject();
            var runner = gameObject.AddComponent<BattleRunner>();
            int calls = 0;
            runner.Initialize(30);
            runner.Tick += (_, _) => calls++;
            runner.SetPaused(true);

            runner.ResetForNewBattle();
            yield return WaitForCondition(() => calls > 0);

            Assert.That(calls, Is.EqualTo(runner.CurrentTick));
        }

        [UnityTest]
        public IEnumerator Runner_AdvancesTicksInPlayMode()
        {
            GameObject gameObject = CreateGameObject();
            var runner = gameObject.AddComponent<BattleRunner>();
            int tickCount = 0;
            runner.Initialize(30);
            runner.Tick += (_, _) => tickCount++;

            yield return WaitForCondition(() => tickCount > 0);

            Assert.That(tickCount, Is.GreaterThan(0));
            Assert.That(runner.CurrentTick, Is.EqualTo(tickCount));
        }

        [UnityTest]
        public IEnumerator DuplicateBootstrap_DestroysSecondRoot()
        {
            GameObject first = CreateGameObject(false);
            GameObject second = CreateGameObject(false);
            AddBootstrap(first);
            AddBootstrap(second);

            first.SetActive(true);
            yield return null;
            second.SetActive(true);
            yield return null;

            Assert.That(UnityEngine.Object.FindObjectsOfType<GameBootstrap>().Length, Is.EqualTo(1));
            Assert.That(second == null, Is.True);
        }

        [Test]
        public void Bootstrap_LoadsConfiguredSceneOnlyWhenItDiffersFromActiveScene()
        {
            MethodInfo method = typeof(GameBootstrap).GetMethod(
                "ShouldLoadStartupScene",
                BindingFlags.NonPublic | BindingFlags.Static);

            Assert.That(method, Is.Not.Null);
            Assert.That(method.Invoke(null, new object[] { "BattlePrototype", "Bootstrap" }), Is.True);
            Assert.That(method.Invoke(null, new object[] { "BattlePrototype", "BattlePrototype" }), Is.False);
            Assert.That(method.Invoke(null, new object[] { "BattlePrototype", "Other" }), Is.False);
            Assert.That(method.Invoke(null, new object[] { "Bootstrap", "Bootstrap" }), Is.False);
            Assert.That(method.Invoke(null, new object[] { string.Empty, "Bootstrap" }), Is.False);
            Assert.That(method.Invoke(null, new object[] { "   ", "Bootstrap" }), Is.False);
        }

        [Test]
        public void Bootstrap_DefersStartupSceneLoadByOneFrame()
        {
            GameObject gameObject = CreateGameObject(false);
            AddBootstrap(gameObject);
            var bootstrap = gameObject.GetComponent<GameBootstrap>();
            MethodInfo method = typeof(GameBootstrap).GetMethod(
                "LoadStartupSceneAfterInitialization",
                BindingFlags.NonPublic | BindingFlags.Instance);

            Assert.That(method, Is.Not.Null);
            Assert.That(method.ReturnType, Is.EqualTo(typeof(IEnumerator)));
            var routine = (IEnumerator)method.Invoke(bootstrap, null);

            Assert.That(routine.MoveNext(), Is.True);
            Assert.That(routine.Current, Is.Null);
        }

        [Test]
        public void Bootstrap_LoadFailureClearsStartupSceneRequest()
        {
            GameObject gameObject = CreateGameObject(false);
            AddBootstrap(gameObject);
            var bootstrap = gameObject.GetComponent<GameBootstrap>();
            FieldInfo requestedField = typeof(GameBootstrap).GetField(
                "_startupSceneRequested",
                BindingFlags.NonPublic | BindingFlags.Instance);
            FieldInfo sceneNameField = typeof(GameBootstrap).GetField(
                "startupSceneName",
                BindingFlags.NonPublic | BindingFlags.Instance);
            MethodInfo method = typeof(GameBootstrap).GetMethod(
                "LoadStartupScene",
                BindingFlags.NonPublic | BindingFlags.Instance);
            var expected = new InvalidOperationException("load failed");
            Action<string> loadScene = _ => throw expected;
            Assert.That(method, Is.Not.Null);
            requestedField.SetValue(bootstrap, true);
            sceneNameField.SetValue(bootstrap, "BattlePrototype");

            TargetInvocationException exception = Assert.Throws<TargetInvocationException>(
                () => method.Invoke(bootstrap, new object[] { loadScene }));

            Assert.That(exception.InnerException, Is.SameAs(expected));
            Assert.That(requestedField.GetValue(bootstrap), Is.False);
        }

        [Test]
        public void Runner_ExposesInitializationState()
        {
            GameObject gameObject = CreateGameObject();
            var runner = gameObject.AddComponent<BattleRunner>();
            PropertyInfo property = typeof(BattleRunner).GetProperty("IsInitialized");

            Assert.That(property, Is.Not.Null);
            Assert.That(property.GetValue(runner), Is.False);
            runner.Initialize();
            Assert.That(property.GetValue(runner), Is.True);
        }

        [UnityTest]
        public IEnumerator Bootstrap_OnEnableReclaimsInstanceAndReinitializesRunner()
        {
            GameObject first = CreateGameObject(false);
            AddBootstrap(first);
            var firstRunner = first.GetComponent<BattleRunner>();
            var firstBootstrap = first.GetComponent<GameBootstrap>();
            first.SetActive(true);
            yield return null;

            typeof(GameBootstrap)
                .GetField("_instance", BindingFlags.NonPublic | BindingFlags.Static)
                .SetValue(null, null);
            typeof(BattleRunner)
                .GetField("_clock", BindingFlags.NonPublic | BindingFlags.Instance)
                .SetValue(firstRunner, null);
            typeof(BattleRunner)
                .GetField("_initialized", BindingFlags.NonPublic | BindingFlags.Instance)
                .SetValue(firstRunner, false);
            typeof(BattleRunner)
                .GetField("_publishedTick", BindingFlags.NonPublic | BindingFlags.Instance)
                .SetValue(firstRunner, 0L);
            typeof(BattleRunner)
                .GetField("Tick", BindingFlags.NonPublic | BindingFlags.Instance)
                .SetValue(firstRunner, null);

            firstBootstrap.enabled = false;
            firstBootstrap.enabled = true;
            yield return null;

            long firstPublishedTick = 0;
            firstRunner.Tick += (tick, _) =>
            {
                if (firstPublishedTick == 0)
                    firstPublishedTick = tick;
            };
            Assert.That(firstRunner.CurrentTick, Is.Zero);
            yield return WaitForCondition(() => firstPublishedTick > 0);

            GameObject second = CreateGameObject(false);
            AddBootstrap(second);
            second.SetActive(true);
            yield return null;

            Assert.DoesNotThrow(() => firstRunner.SetPaused(false));
            Assert.That(firstPublishedTick, Is.EqualTo(1));
            Assert.That(firstRunner.CurrentTick, Is.GreaterThanOrEqualTo(firstPublishedTick));
            Assert.That(second == null, Is.True);
        }

        [UnityTest]
        public IEnumerator TickSubscriberException_DisablesRunner()
        {
            GameObject gameObject = CreateGameObject();
            var runner = gameObject.AddComponent<BattleRunner>();
            bool subscriberInvoked = false;
            runner.Initialize(30);
            Assert.That(runner.IsFaulted, Is.False);
            runner.Tick += (_, _) =>
            {
                subscriberInvoked = true;
                throw new InvalidOperationException("tick failure");
            };
            LogAssert.Expect(LogType.Exception, new Regex("InvalidOperationException: tick failure"));
            long publishedTick = runner.CurrentTick;

            yield return WaitForCondition(() => subscriberInvoked);

            Assert.That(subscriberInvoked, Is.True);
            Assert.That(runner.enabled, Is.False);
            Assert.That(runner.IsFaulted, Is.True);
            Assert.That(runner.CurrentTick, Is.EqualTo(publishedTick));
            yield return null;
            yield return null;
            Assert.That(runner.CurrentTick, Is.EqualTo(publishedTick));
        }

        [UnityTest]
        public IEnumerator TickSubscriberException_PermanentlyFaultsRunnerAfterEarlierSubscriberRuns()
        {
            GameObject gameObject = CreateGameObject();
            var runner = gameObject.AddComponent<BattleRunner>();
            int earlierSubscriberCalls = 0;
            int laterSubscriberCalls = 0;
            int postFaultCalls = 0;
            Action<long, double> earlierSubscriber = (_, _) => earlierSubscriberCalls++;
            Action<long, double> failingSubscriber = (_, _) =>
                throw new InvalidOperationException("later tick failure");
            Action<long, double> laterSubscriber = (_, _) => laterSubscriberCalls++;
            runner.Initialize(30);
            runner.Tick += earlierSubscriber;
            runner.Tick += failingSubscriber;
            runner.Tick += laterSubscriber;
            LogAssert.Expect(LogType.Exception, new Regex("InvalidOperationException: later tick failure"));
            long publishedTick = runner.CurrentTick;

            yield return WaitForCondition(() => earlierSubscriberCalls > 0);

            Assert.That(earlierSubscriberCalls, Is.EqualTo(1));
            Assert.That(laterSubscriberCalls, Is.Zero);
            Assert.That(runner.CurrentTick, Is.EqualTo(publishedTick));
            runner.Tick -= earlierSubscriber;
            runner.Tick -= failingSubscriber;
            runner.Tick -= laterSubscriber;
            runner.Tick += (_, _) => postFaultCalls++;
            runner.enabled = true;

            yield return WaitForCondition(() => postFaultCalls > 0);

            Assert.That(postFaultCalls, Is.Zero);
            Assert.That(runner.CurrentTick, Is.EqualTo(publishedTick));
        }

        private GameObject CreateGameObject(bool active = true)
        {
            var gameObject = new GameObject("BattleRunnerTest");
            gameObject.SetActive(active);
            _created.Add(gameObject);
            return gameObject;
        }

        private static void AddBootstrap(GameObject gameObject)
        {
            var runner = gameObject.AddComponent<BattleRunner>();
            var bootstrap = gameObject.AddComponent<GameBootstrap>();
            typeof(GameBootstrap)
                .GetField("battleRunner", BindingFlags.NonPublic | BindingFlags.Instance)
                .SetValue(bootstrap, runner);
        }

        private static IEnumerator WaitForCondition(Func<bool> condition)
        {
            double timeoutAt = Time.realtimeSinceStartupAsDouble + 1.0;
            while (!condition() && Time.realtimeSinceStartupAsDouble < timeoutAt)
                yield return null;
        }
    }
}
