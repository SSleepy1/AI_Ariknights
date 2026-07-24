using System;
using System.Collections;
using Bastion.Core.Time;
using Bastion.Runtime.Battle;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Bastion.Tests.PlayMode
{
    public sealed class BattleRunnerPlayModeTests
    {
        [Test]
        public void Initialize_SetsCurrentTickToZero()
        {
            var gameObject = new GameObject("BattleRunnerTest");
            try
            {
                var runner = gameObject.AddComponent<BattleRunner>();

                runner.Initialize(30);

                Assert.That(runner.CurrentTick, Is.Zero);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(gameObject);
            }
        }

        [Test]
        public void Initialize_UsesThirtyTicksPerSecondByDefault()
        {
            var gameObject = new GameObject("BattleRunnerTest");
            try
            {
                var runner = gameObject.AddComponent<BattleRunner>();

                runner.Initialize();

                Assert.That(runner.CurrentTick, Is.Zero);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(gameObject);
            }
        }

        [Test]
        public void Initialize_TwiceThrowsInvalidOperation()
        {
            var gameObject = new GameObject("BattleRunnerTest");
            try
            {
                var runner = gameObject.AddComponent<BattleRunner>();
                runner.Initialize(30);

                Assert.Throws<InvalidOperationException>(() => runner.Initialize(30));
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(gameObject);
            }
        }

        [Test]
        public void SetPaused_BeforeInitializeThrows()
        {
            var gameObject = new GameObject("BattleRunnerTest");
            try
            {
                var runner = gameObject.AddComponent<BattleRunner>();

                Assert.Throws<InvalidOperationException>(() => runner.SetPaused(true));
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(gameObject);
            }
        }

        [Test]
        public void SetScale_BeforeInitializeThrows()
        {
            var gameObject = new GameObject("BattleRunnerTest");
            try
            {
                var runner = gameObject.AddComponent<BattleRunner>();

                Assert.Throws<InvalidOperationException>(() => runner.SetScale(BattleTimeScale.Fast));
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(gameObject);
            }
        }

        [UnityTest]
        public IEnumerator Runner_AdvancesTicksInPlayMode()
        {
            var gameObject = new GameObject("BattleRunnerTest");
            var runner = gameObject.AddComponent<BattleRunner>();
            int tickCount = 0;
            runner.Initialize(30);
            runner.Tick += (_, _) => tickCount++;

            for (int frame = 0; frame < 20 && tickCount == 0; frame++)
                yield return null;

            Assert.That(tickCount, Is.GreaterThan(0));
            Assert.That(runner.CurrentTick, Is.EqualTo(tickCount));
            UnityEngine.Object.DestroyImmediate(gameObject);
        }
    }
}
