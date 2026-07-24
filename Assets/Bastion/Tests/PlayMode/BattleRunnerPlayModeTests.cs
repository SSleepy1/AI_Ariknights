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

            for (int frame = 0; frame < 20 && !tickDuration.HasValue; frame++)
                yield return null;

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
        public IEnumerator Runner_AdvancesTicksInPlayMode()
        {
            GameObject gameObject = CreateGameObject();
            var runner = gameObject.AddComponent<BattleRunner>();
            int tickCount = 0;
            runner.Initialize(30);
            runner.Tick += (_, _) => tickCount++;

            for (int frame = 0; frame < 20 && tickCount == 0; frame++)
                yield return null;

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

        [UnityTest]
        public IEnumerator TickSubscriberException_DisablesRunner()
        {
            GameObject gameObject = CreateGameObject();
            var runner = gameObject.AddComponent<BattleRunner>();
            bool subscriberInvoked = false;
            runner.Initialize(30);
            runner.Tick += (_, _) =>
            {
                subscriberInvoked = true;
                throw new InvalidOperationException("tick failure");
            };
            LogAssert.Expect(LogType.Exception, new Regex("InvalidOperationException: tick failure"));

            for (int frame = 0; frame < 20 && !subscriberInvoked; frame++)
                yield return null;

            Assert.That(subscriberInvoked, Is.True);
            Assert.That(runner.enabled, Is.False);
            long stoppedTick = runner.CurrentTick;
            yield return null;
            yield return null;
            Assert.That(runner.CurrentTick, Is.EqualTo(stoppedTick));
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
    }
}
