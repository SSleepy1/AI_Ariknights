using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using Bastion.Core.Math;
using Bastion.Core.Time;
using Bastion.Gameplay.Battle;
using Bastion.Gameplay.Pathing;
using Bastion.Runtime.Battle;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace Bastion.Tests.PlayMode
{
    public sealed class BattleControlPresenterPlayModeTests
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

        [UnityTest]
        public IEnumerator PauseResume_PreservesFastScaleAndGatesInteraction()
        {
            ControlFixture fixture = CreateFixture();
            fixture.Fast.onClick.Invoke();
            Assert.That(fixture.Runner.CurrentScale, Is.EqualTo(BattleTimeScale.Fast));

            fixture.Pause.onClick.Invoke();
            long runnerTick = fixture.Runner.CurrentTick;
            long sessionTick = fixture.Session.State.CurrentTick;
            yield return new WaitForSecondsRealtime(0.1f);

            Assert.That(fixture.Runner.CurrentTick, Is.EqualTo(runnerTick));
            Assert.That(fixture.Session.State.CurrentTick, Is.EqualTo(sessionTick));
            Assert.That(fixture.PauseMenu.activeSelf, Is.True);
            Assert.That(fixture.InteractionEnabled, Is.False);

            fixture.Resume.onClick.Invoke();
            Assert.That(fixture.Runner.IsPaused, Is.False);
            Assert.That(fixture.Runner.CurrentScale, Is.EqualTo(BattleTimeScale.Fast));
            Assert.That(fixture.InteractionEnabled, Is.True);
        }

        [Test]
        public void RetryConfirmation_ReturnKeepsPausedAndConfirmIsOneShot()
        {
            ControlFixture fixture = CreateFixture();
            int restartRequests = 0;
            fixture.Controls.Unbind();
            fixture.Controls.Bind(fixture.Runner, fixture.Session,
                enabled => fixture.InteractionEnabled = enabled,
                () => { restartRequests++; return true; });
            fixture.Pause.onClick.Invoke();
            fixture.OpenRetry.onClick.Invoke();
            Assert.That(fixture.RetryConfirmation.activeSelf, Is.True);

            fixture.Back.onClick.Invoke();
            Assert.That(fixture.PauseMenu.activeSelf, Is.True);
            Assert.That(fixture.Runner.IsPaused, Is.True);

            fixture.OpenRetry.onClick.Invoke();
            fixture.Confirm.onClick.Invoke();
            fixture.Confirm.onClick.Invoke();
            Assert.That(restartRequests, Is.EqualTo(1));
        }

        [UnityTest]
        public IEnumerator Defeat_ShowsDirectRetryAndPausesRunner()
        {
            ControlFixture fixture = CreateFixture();
            int restartRequests = 0;
            fixture.Controls.Unbind();
            fixture.Controls.Bind(fixture.Runner, fixture.Session,
                enabled => fixture.InteractionEnabled = enabled,
                () => { restartRequests++; return true; });
            for (int index = 0; index < fixture.Session.Rules.InitialLife; index++)
            {
                fixture.Session.SpawnEnemyForTests();
                fixture.Session.LeakForTests(index);
            }
            fixture.Session.Tick();
            yield return null;

            Assert.That(fixture.OutcomePanel.activeSelf, Is.True);
            Assert.That(fixture.OutcomeTitle.text, Is.EqualTo("任务失败"));
            Assert.That(fixture.OutcomeLife.text,
                Is.EqualTo("生命  " + fixture.Session.State.Life));
            Assert.That(fixture.OutcomeProgress.text,
                Is.EqualTo("敌人  " + fixture.Session.State.SettledEnemyCount + " / " +
                    fixture.Session.Rules.EnemyCount));
            Assert.That(fixture.PauseMenu.activeSelf, Is.False);
            Assert.That(fixture.RetryConfirmation.activeSelf, Is.False);
            Assert.That(fixture.Runner.IsPaused, Is.True);
            Assert.That(fixture.InteractionEnabled, Is.False);

            fixture.Again.onClick.Invoke();
            Assert.That(restartRequests, Is.EqualTo(1));
            Assert.That(fixture.RetryConfirmation.activeSelf, Is.False);
        }

        [UnityTest]
        public IEnumerator Victory_ShowsTaskCompleteAndDirectRetry()
        {
            ControlFixture fixture = CreateFixture();
            for (int index = 0; index < fixture.Session.Rules.EnemyCount; index++)
            {
                fixture.Session.SpawnEnemyForTests();
                fixture.Session.ApplyDamageForTests(index, 999);
            }
            fixture.Session.Tick();
            yield return null;

            Assert.That(fixture.Session.State.Outcome, Is.EqualTo(BattleOutcome.Victory));
            Assert.That(fixture.OutcomePanel.activeSelf, Is.True);
            Assert.That(fixture.OutcomeTitle.text, Is.EqualTo("任务完成"));
            Assert.That(fixture.Again.gameObject.activeInHierarchy, Is.True);
            Assert.That(fixture.RetryConfirmation.activeSelf, Is.False);
        }

        private sealed class ControlFixture
        {
            public GameObject Root;
            public BattleControlPresenter Controls;
            public BattleRunner Runner;
            public BattleSession Session;
            public Button Pause, Normal, Fast, Resume, OpenRetry, Back, Confirm, Again;
            public GameObject NormalSelection, FastSelection, PauseOverlay, PauseMenu;
            public GameObject RetryConfirmation, OutcomeShade, OutcomePanel;
            public Text OutcomeTitle, OutcomeLife, OutcomeProgress;
            public bool InteractionEnabled;
        }

        private ControlFixture CreateFixture()
        {
            var fixture = new ControlFixture { Root = new GameObject("BattleControlFixture") };
            fixture.Root.SetActive(false);
            fixture.Runner = fixture.Root.AddComponent<BattleRunner>();
            fixture.Controls = fixture.Root.AddComponent<BattleControlPresenter>();
            fixture.Runner.Initialize(30);
            fixture.Session = CreateSession();
            fixture.Pause = CreateButton("Pause", fixture.Root.transform);
            fixture.Normal = CreateButton("Normal", fixture.Root.transform);
            fixture.Fast = CreateButton("Fast", fixture.Root.transform);
            fixture.NormalSelection = CreateChild("NormalSelection", fixture.Root.transform);
            fixture.FastSelection = CreateChild("FastSelection", fixture.Root.transform);
            fixture.PauseOverlay = CreateChild("PauseOverlay", fixture.Root.transform);
            fixture.PauseMenu = CreateChild("PauseMenu", fixture.PauseOverlay.transform);
            fixture.RetryConfirmation = CreateChild(
                "RetryConfirmation", fixture.PauseOverlay.transform);
            fixture.Resume = CreateButton("Resume", fixture.PauseMenu.transform);
            fixture.OpenRetry = CreateButton("OpenRetry", fixture.PauseMenu.transform);
            fixture.Back = CreateButton("Back", fixture.RetryConfirmation.transform);
            fixture.Confirm = CreateButton("Confirm", fixture.RetryConfirmation.transform);
            fixture.OutcomeShade = CreateChild("OutcomeShade", fixture.Root.transform);
            fixture.OutcomePanel = CreateChild("OutcomePanel", fixture.Root.transform);
            fixture.OutcomeTitle = CreateText("OutcomeTitle", fixture.OutcomePanel.transform);
            fixture.OutcomeLife = CreateText("OutcomeLife", fixture.OutcomePanel.transform);
            fixture.OutcomeProgress = CreateText("OutcomeProgress", fixture.OutcomePanel.transform);
            fixture.Again = CreateButton("Again", fixture.OutcomePanel.transform);

            SetField(fixture.Controls, "pauseButton", fixture.Pause);
            SetField(fixture.Controls, "normalButton", fixture.Normal);
            SetField(fixture.Controls, "fastButton", fixture.Fast);
            SetField(fixture.Controls, "normalSelection", fixture.NormalSelection);
            SetField(fixture.Controls, "fastSelection", fixture.FastSelection);
            SetField(fixture.Controls, "pauseOverlay", fixture.PauseOverlay);
            SetField(fixture.Controls, "pauseMenu", fixture.PauseMenu);
            SetField(fixture.Controls, "retryConfirmation", fixture.RetryConfirmation);
            SetField(fixture.Controls, "resumeButton", fixture.Resume);
            SetField(fixture.Controls, "openRetryButton", fixture.OpenRetry);
            SetField(fixture.Controls, "backButton", fixture.Back);
            SetField(fixture.Controls, "confirmRetryButton", fixture.Confirm);
            SetField(fixture.Controls, "outcomeShade", fixture.OutcomeShade);
            SetField(fixture.Controls, "outcomePanel", fixture.OutcomePanel);
            SetField(fixture.Controls, "outcomeTitleLabel", fixture.OutcomeTitle);
            SetField(fixture.Controls, "outcomeLifeLabel", fixture.OutcomeLife);
            SetField(fixture.Controls, "outcomeProgressLabel", fixture.OutcomeProgress);
            SetField(fixture.Controls, "againButton", fixture.Again);

            fixture.Root.SetActive(true);
            fixture.InteractionEnabled = true;
            fixture.Controls.Bind(fixture.Runner, fixture.Session,
                enabled => fixture.InteractionEnabled = enabled, () => true);
            fixture.Runner.Tick += (_, _) => fixture.Session.Tick();
            _created.Add(fixture.Root);
            return fixture;
        }

        private static Button CreateButton(string name, Transform parent)
        {
            var gameObject = new GameObject(name, typeof(RectTransform), typeof(Button));
            gameObject.transform.SetParent(parent, false);
            return gameObject.GetComponent<Button>();
        }

        private static Text CreateText(string name, Transform parent)
        {
            var gameObject = new GameObject(name, typeof(RectTransform),
                typeof(CanvasRenderer), typeof(Text));
            gameObject.transform.SetParent(parent, false);
            return gameObject.GetComponent<Text>();
        }

        private static GameObject CreateChild(string name, Transform parent)
        {
            var gameObject = new GameObject(name);
            gameObject.transform.SetParent(parent, false);
            return gameObject;
        }

        private static BattleSession CreateSession()
        {
            return BattleSession.CreateWithoutAutomaticWavesForTests(BattleRules.CreatePrototype(new BattlePath(
                "control-presenter-test", new[]
                {
                    PathNode.Move(new Float2(-6f, -0.75f)),
                    PathNode.Move(new Float2(-1.5f, -0.75f)),
                    PathNode.Stop(new Float2(-1.5f, -0.75f), 1f),
                    PathNode.Move(new Float2(-0.75f, -0.75f)),
                    PathNode.Move(new Float2(-0.75f, 0.75f)),
                    PathNode.Move(new Float2(6f, 0.75f))
                })));
        }

        private static void SetField<T>(object target, string name, T value)
        {
            target.GetType().GetField(name,
                BindingFlags.Instance | BindingFlags.NonPublic).SetValue(target, value);
        }
    }
}
