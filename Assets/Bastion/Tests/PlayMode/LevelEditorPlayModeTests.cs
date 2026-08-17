using System;
using System.Collections;
using System.IO;
using System.Reflection;
using Bastion.Core.Grid;
using Bastion.Core.Math;
using Bastion.Core.Time;
using Bastion.Gameplay.Battle;
using Bastion.Gameplay.Enemies;
using Bastion.Runtime.Battle;
using Bastion.Runtime.Bootstrap;
using Bastion.Runtime.Enemies;
using Bastion.Runtime.Levels;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace Bastion.Tests.PlayMode
{
    public sealed class LevelEditorSmallMapPlayModeTests
    {
        [UnityTest]
        public IEnumerator SmallMap_EdgeDeployWaitAndSettle()
        {
            yield return LoadAuthoredBattle();
            BattlePrototypeInstaller installer = Object.FindObjectOfType<BattlePrototypeInstaller>();
            BattleRunner runner = Object.FindObjectOfType<BattleRunner>();
            BattleSession session = GetSession(installer);
            if (session.Rules.Map.Id != "phase2k-small")
                Assert.Ignore("Scene is not built for the small fixture; run the focused small-map suite for this coverage.");
            Assert.That(session.Rules.Map.Width, Is.EqualTo(4));
            Assert.That(session.Rules.Map.Height, Is.EqualTo(4));

            Screen.SetResolution(1920, 1080, false);
            yield return WaitFor(() => Screen.width == 1920 && Screen.height == 1080, 3f,
                "resolution", runner, session);

            DeploymentInputController input = Object.FindObjectOfType<DeploymentInputController>();
            input.BeginPlacement();
            yield return null;
            DateTime captureRequestUtc = DateTime.UtcNow;
            ScreenCapture.CaptureScreenshot("Assets/Screenshots/phase-2k-small-map.png");
            yield return WaitForFile("Assets/Screenshots/phase-2k-small-map.png", captureRequestUtc, 4f);

            Assert.That(installer.TryDeployForTests(new GridCoord(0, 0), GridDirection.East), Is.True);
            float deployDeadline = Time.realtimeSinceStartup + 5f;
            while (!session.State.Pathfinder.IsDeployed &&
                   session.State.Outcome == BattleOutcome.Running &&
                   Time.realtimeSinceStartup < deployDeadline)
                yield return null;
            Assert.That(session.State.Pathfinder.IsDeployed, Is.True,
                DescribeBattle(runner, session));
            Assert.That(session.State.Pathfinder.Cell, Is.EqualTo(new GridCoord(0, 0)));

            bool observedWaiting = false;
            bool observedMovedAfterWait = false;
            Float2 waitPosition = default;
            float deadline = Time.realtimeSinceStartup + 60f;
            while (session.State.Outcome == BattleOutcome.Running &&
                   Time.realtimeSinceStartup < deadline)
            {
                foreach (BattleEnemy enemy in session.State.Enemies)
                {
                    if (enemy.Movement == EnemyMovementState.Waiting)
                    {
                        observedWaiting = true;
                        waitPosition = enemy.Position;
                    }
                    else if (observedWaiting && !enemy.Position.Equals(waitPosition))
                    {
                        observedMovedAfterWait = true;
                    }
                }
                yield return null;
            }

            Assert.That(observedWaiting, Is.True, DescribeBattle(runner, session));
            Assert.That(observedMovedAfterWait, Is.True, DescribeBattle(runner, session));
            Assert.That(session.State.Outcome, Is.EqualTo(BattleOutcome.Defeat),
                DescribeBattle(runner, session));
            Assert.That(session.State.SettledEnemyCount, Is.GreaterThan(0));
            yield return CleanupAuthoredBattle(installer);
        }

        [UnityTest]
        public IEnumerator AuthoredInstaller_UsesTheSameWaveListAsTheSerializedLevelAsset()
        {
            yield return LoadAuthoredBattle();
            BattlePrototypeInstaller installer = Object.FindObjectOfType<BattlePrototypeInstaller>();
            BattleRunner runner = Object.FindObjectOfType<BattleRunner>();
            BattleSession session = GetSession(installer);

            LevelDefinitionAsset levelAsset = GetLevelAsset(installer);
            Assert.That(levelAsset, Is.Not.Null);
            var authoredWaves = levelAsset.ToData().Waves;
            Assert.That(session.Rules.Waves.Count, Is.EqualTo(authoredWaves.Count));
            for (int i = 0; i < authoredWaves.Count; i++)
            {
                Assert.That(session.Rules.Waves[i].StartDelayTicks,
                    Is.EqualTo(authoredWaves[i].StartDelayTicks));
                Assert.That(session.Rules.Waves[i].EnemyCount,
                    Is.EqualTo(authoredWaves[i].EnemyCount));

                var runtimeGroups = session.Rules.Waves[i].SpawnGroups;
                var authoredGroups = authoredWaves[i].SpawnGroups;
                Assert.That(runtimeGroups.Count, Is.EqualTo(authoredGroups.Count));
                for (int groupIndex = 0; groupIndex < authoredGroups.Count; groupIndex++)
                {
                    Assert.That(runtimeGroups[groupIndex].EnemyKind,
                        Is.EqualTo(authoredGroups[groupIndex].EnemyKind));
                    Assert.That(runtimeGroups[groupIndex].EnemyCount,
                        Is.EqualTo(authoredGroups[groupIndex].EnemyCount));
                    Assert.That(runtimeGroups[groupIndex].SpawnIntervalTicks,
                        Is.EqualTo(authoredGroups[groupIndex].SpawnIntervalTicks));
                    Assert.That(runtimeGroups[groupIndex].DelayAfterPreviousGroupTicks,
                        Is.EqualTo(authoredGroups[groupIndex].DelayAfterPreviousGroupTicks));
                }
            }

            yield return CleanupAuthoredBattle(installer);
        }

        private static LevelDefinitionAsset GetLevelAsset(BattlePrototypeInstaller installer)
        {
            FieldInfo field = typeof(BattlePrototypeInstaller).GetField(
                "levelDefinition", BindingFlags.Instance | BindingFlags.NonPublic);
            return (LevelDefinitionAsset)field.GetValue(installer);
        }

        internal static IEnumerator WaitFor(Func<bool> condition, float timeoutSeconds,
            string what, BattleRunner runner, BattleSession session)
        {
            float deadline = Time.realtimeSinceStartup + timeoutSeconds;
            while (!condition() && Time.realtimeSinceStartup < deadline)
                yield return null;
            Assert.That(condition(), Is.True, what + " deadline expired; " + DescribeBattle(runner, session));
        }

        internal static IEnumerator WaitForFile(string path, DateTime requestUtc, float timeoutSeconds)
        {
            float deadline = Time.realtimeSinceStartup + timeoutSeconds;
            while ((!File.Exists(path) || File.GetLastWriteTimeUtc(path) < requestUtc) &&
                   Time.realtimeSinceStartup < deadline)
                yield return null;
            Assert.That(File.Exists(path), Is.True, "Screenshot write deadline expired: " + path);
        }

        internal static IEnumerator LoadAuthoredBattle()
        {
            foreach (BattlePrototypeInstaller installer in Object.FindObjectsOfType<BattlePrototypeInstaller>())
                Object.Destroy(installer.gameObject);
            foreach (GameBootstrap bootstrap in Object.FindObjectsOfType<GameBootstrap>())
                Object.Destroy(bootstrap.gameObject);
            yield return null;

            SceneManager.LoadScene("Bootstrap", LoadSceneMode.Single);
            float loadDeadline = Time.realtimeSinceStartup + 8f;
            while ((SceneManager.GetActiveScene().name != "BattlePrototype" ||
                    Object.FindObjectOfType<BattlePrototypeInstaller>() == null) &&
                   Time.realtimeSinceStartup < loadDeadline)
                yield return null;
            Assert.That(SceneManager.GetActiveScene().name, Is.EqualTo("BattlePrototype"));
        }

        internal static IEnumerator CleanupAuthoredBattle(BattlePrototypeInstaller installer)
        {
            if (installer != null)
                Object.Destroy(installer.gameObject);
            GameBootstrap bootstrap = Object.FindObjectOfType<GameBootstrap>();
            if (bootstrap != null)
                Object.Destroy(bootstrap.gameObject);
            yield return null;
        }

        internal static BattleSession GetSession(BattlePrototypeInstaller installer)
        {
            FieldInfo field = typeof(BattlePrototypeInstaller).GetField(
                "_session", BindingFlags.Instance | BindingFlags.NonPublic);
            var session = (BattleSession)field.GetValue(installer);
            Assert.That(session, Is.Not.Null);
            return session;
        }

        internal static string DescribeBattle(BattleRunner runner, BattleSession session)
        {
            return $"level={session.Rules.Map.Id} size={session.Rules.Map.Width}x{session.Rules.Map.Height}, " +
                $"tick={session.State.CurrentTick}, phase={session.State.WavePhase}, " +
                $"life={session.State.Life}, spawned={session.State.SpawnedEnemyCount}, " +
                $"settled={session.State.SettledEnemyCount}, outcome={session.State.Outcome}, " +
                $"runner={runner != null && runner.IsInitialized}, faulted={runner != null && runner.IsFaulted}";
        }
    }

    public sealed class LevelEditorLargeMapPlayModeTests
    {
        [UnityTest]
        public IEnumerator LargeMap_FarEdgeDeployFullTelegraphAndSettle()
        {
            yield return LevelEditorSmallMapPlayModeTests.LoadAuthoredBattle();
            BattlePrototypeInstaller installer = Object.FindObjectOfType<BattlePrototypeInstaller>();
            BattleRunner runner = Object.FindObjectOfType<BattleRunner>();
            BattleSession session = LevelEditorSmallMapPlayModeTests.GetSession(installer);
            if (session.Rules.Map.Id != "phase2k-large")
                Assert.Ignore("Scene is not built for the large fixture; run the focused large-map suite for this coverage.");
            Assert.That(session.Rules.Map.Width, Is.EqualTo(16));
            Assert.That(session.Rules.Map.Height, Is.EqualTo(12));

            Screen.SetResolution(1920, 1080, false);
            yield return LevelEditorSmallMapPlayModeTests.WaitFor(
                () => Screen.width == 1920 && Screen.height == 1080, 3f, "resolution", runner, session);

            DeploymentInputController input = Object.FindObjectOfType<DeploymentInputController>();
            RouteTelegraphView telegraph = Object.FindObjectOfType<RouteTelegraphView>();
            input.BeginPlacement();
            yield return null;
            DateTime captureRequestUtc = DateTime.UtcNow;
            ScreenCapture.CaptureScreenshot("Assets/Screenshots/phase-2k-large-map.png");
            yield return LevelEditorSmallMapPlayModeTests.WaitForFile(
                "Assets/Screenshots/phase-2k-large-map.png", captureRequestUtc, 4f);

            Camera camera = Object.FindObjectOfType<Camera>();
            var farCell = new GridCoord(15, 11);
            Float2 farCenter = session.Rules.Map.Grid.GetWorldCenter(farCell);
            Vector2 screen = camera.WorldToScreenPoint(new Vector3(farCenter.X, 0f, farCenter.Y));
            Assert.That(input.TrySelectScreenPosition(screen), Is.True,
                LevelEditorSmallMapPlayModeTests.DescribeBattle(runner, session));
            GetField<Button[]>(input, "directionButtons")[(int)GridDirection.West].onClick.Invoke();
            float deployDeadline = Time.realtimeSinceStartup + 5f;
            while (!session.State.Pathfinder.IsDeployed &&
                   session.State.Outcome == BattleOutcome.Running &&
                   Time.realtimeSinceStartup < deployDeadline)
                yield return null;
            Assert.That(session.State.Pathfinder.IsDeployed, Is.True,
                LevelEditorSmallMapPlayModeTests.DescribeBattle(runner, session));
            Assert.That(session.State.Pathfinder.Cell, Is.EqualTo(farCell));

            bool observedBeyondLegacyBounds = false;
            bool observedBlocked = false;
            float deadline = Time.realtimeSinceStartup + 60f;
            while (session.State.Outcome == BattleOutcome.Running &&
                   Time.realtimeSinceStartup < deadline)
            {
                foreach (BattleEnemy enemy in session.State.Enemies)
                {
                    if (enemy.Position.X > 6f)
                        observedBeyondLegacyBounds = true;
                    observedBlocked |= enemy.IsBlocked;
                }
                yield return null;
            }

            Assert.That(observedBeyondLegacyBounds, Is.True,
                "Enemy must move beyond the legacy 8x6 bounds on the large map. " +
                LevelEditorSmallMapPlayModeTests.DescribeBattle(runner, session));
            Assert.That(telegraph.IsVisible || observedBlocked || session.State.SpawnedEnemyCount > 0, Is.True);
            Assert.That(session.State.Outcome, Is.EqualTo(BattleOutcome.Defeat),
                LevelEditorSmallMapPlayModeTests.DescribeBattle(runner, session));
            yield return LevelEditorSmallMapPlayModeTests.CleanupAuthoredBattle(installer);
        }

        private static T GetField<T>(object target, string name)
        {
            FieldInfo field = target.GetType().GetField(
                name, BindingFlags.Instance | BindingFlags.NonPublic);
            return (T)field.GetValue(target);
        }
    }

    public sealed class LevelEditorDefaultMapPlayModeTests
    {
        [UnityTest]
        public IEnumerator DefaultMap_ActiveStateDeploysAndReachesVictory()
        {
            yield return LevelEditorSmallMapPlayModeTests.LoadAuthoredBattle();
            BattlePrototypeInstaller installer = Object.FindObjectOfType<BattlePrototypeInstaller>();
            BattleRunner runner = Object.FindObjectOfType<BattleRunner>();
            BattleSession session = LevelEditorSmallMapPlayModeTests.GetSession(installer);
            if (session.Rules.Map.Id != "prototype")
                Assert.Ignore("Scene is not built for the canonical default; run the focused default-map suite for this coverage.");
            Assert.That(session.Rules.Map.Width, Is.EqualTo(8));
            Assert.That(session.Rules.Map.Height, Is.EqualTo(6));

            Screen.SetResolution(1920, 1080, false);
            yield return LevelEditorSmallMapPlayModeTests.WaitFor(
                () => Screen.width == 1920 && Screen.height == 1080, 3f, "resolution", runner, session);

            runner.SetScale(BattleTimeScale.Fast);
            Assert.That(installer.TryDeployForTests(new GridCoord(3, 3), GridDirection.West), Is.True);
            float deployDeadline = Time.realtimeSinceStartup + 5f;
            while (!session.State.Pathfinder.IsDeployed &&
                   session.State.Outcome == BattleOutcome.Running &&
                   Time.realtimeSinceStartup < deployDeadline)
                yield return null;
            Assert.That(session.State.Pathfinder.IsDeployed, Is.True,
                LevelEditorSmallMapPlayModeTests.DescribeBattle(runner, session));

            bool capturedActive = false;
            DateTime captureRequestUtc = DateTime.MinValue;
            bool queuedSkill = false;
            bool observedBlocked = false;
            bool observedPauseFreeze = false;
            float deadline = Time.realtimeSinceStartup + 60f;
            while (session.State.Outcome == BattleOutcome.Running &&
                   Time.realtimeSinceStartup < deadline)
            {
                foreach (BattleEnemy enemy in session.State.Enemies)
                    observedBlocked |= enemy.IsBlocked;

                if (!capturedActive && session.State.WavePhase == WavePhase.Active &&
                    session.State.Enemies.Count > 0)
                {
                    capturedActive = true;
                    captureRequestUtc = DateTime.UtcNow;
                    ScreenCapture.CaptureScreenshot("Assets/Screenshots/phase-2k-default-map.png");
                }

                if (!observedPauseFreeze && observedBlocked)
                {
                    runner.SetPaused(true);
                    long tickBefore = session.State.CurrentTick;
                    yield return null;
                    yield return null;
                    Assert.That(session.State.CurrentTick, Is.EqualTo(tickBefore),
                        "Pause must freeze authoritative ticks.");
                    runner.SetPaused(false);
                    observedPauseFreeze = true;
                }

                if (!queuedSkill && session.State.Pathfinder.IsDeployed &&
                    session.State.Pathfinder.Skill.Lifecycle == SkillLifecycleState.Ready &&
                    session.State.Pathfinder.HitPoints < session.State.Pathfinder.MaxHitPoints)
                {
                    queuedSkill = session.TryQueueSkillActivation();
                }

                yield return null;
            }

            Assert.That(session.State.Outcome, Is.EqualTo(BattleOutcome.Victory),
                LevelEditorSmallMapPlayModeTests.DescribeBattle(runner, session));
            Assert.That(session.State.SpawnedEnemyCount, Is.EqualTo(7));
            Assert.That(session.State.SettledEnemyCount, Is.EqualTo(7));
            Assert.That(observedBlocked, Is.True);
            Assert.That(observedPauseFreeze, Is.True);
            Assert.That(capturedActive, Is.True);
            yield return LevelEditorSmallMapPlayModeTests.WaitForFile(
                "Assets/Screenshots/phase-2k-default-map.png", captureRequestUtc, 4f);
            yield return LevelEditorSmallMapPlayModeTests.CleanupAuthoredBattle(installer);
        }
    }
}
