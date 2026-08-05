using System;
using Bastion.Core.Time;
using Bastion.Gameplay.Battle;
using UnityEngine;
using UnityEngine.UI;

namespace Bastion.Runtime.Battle
{
    public sealed class BattleControlPresenter : MonoBehaviour
    {
        private enum ViewState
        {
            Running,
            PauseMenu,
            RetryConfirmation,
            Outcome
        }

        [SerializeField] private Button pauseButton;
        [SerializeField] private Button normalButton;
        [SerializeField] private Button fastButton;
        [SerializeField] private GameObject normalSelection;
        [SerializeField] private GameObject fastSelection;
        [SerializeField] private GameObject pauseOverlay;
        [SerializeField] private GameObject pauseMenu;
        [SerializeField] private GameObject retryConfirmation;
        [SerializeField] private Button resumeButton;
        [SerializeField] private Button openRetryButton;
        [SerializeField] private Button backButton;
        [SerializeField] private Button confirmRetryButton;
        [SerializeField] private GameObject outcomeShade;
        [SerializeField] private GameObject outcomePanel;
        [SerializeField] private Text outcomeTitleLabel;
        [SerializeField] private Text outcomeLifeLabel;
        [SerializeField] private Text outcomeProgressLabel;
        [SerializeField] private Button againButton;

        private BattleRunner _runner;
        private BattleSession _session;
        private Action<bool> _setBattleInteraction;
        private Func<bool> _requestRestart;
        private ViewState _viewState;
        private bool _restartPending;

        public bool IsConfigured => pauseButton != null && normalButton != null &&
            fastButton != null && normalSelection != null && fastSelection != null &&
            pauseOverlay != null && pauseMenu != null && retryConfirmation != null &&
            resumeButton != null && openRetryButton != null && backButton != null &&
            confirmRetryButton != null && outcomeShade != null && outcomePanel != null &&
            outcomeTitleLabel != null && outcomeLifeLabel != null &&
            outcomeProgressLabel != null && againButton != null;

        public void Bind(
            BattleRunner runner,
            BattleSession session,
            Action<bool> setBattleInteraction,
            Func<bool> requestRestart)
        {
            if (!IsConfigured)
                throw new InvalidOperationException("Battle controls are not configured.");

            _runner = runner ?? throw new ArgumentNullException(nameof(runner));
            _session = session ?? throw new ArgumentNullException(nameof(session));
            _setBattleInteraction = setBattleInteraction ??
                throw new ArgumentNullException(nameof(setBattleInteraction));
            _requestRestart = requestRestart ??
                throw new ArgumentNullException(nameof(requestRestart));
            _viewState = ViewState.Running;
            _restartPending = false;
            _setBattleInteraction(true);
            SetControlButtonsInteractable(true);
            Refresh();
        }

        public void Unbind()
        {
            _runner = null;
            _session = null;
            _setBattleInteraction = null;
            _requestRestart = null;
            _restartPending = false;
            pauseOverlay.SetActive(false);
            pauseMenu.SetActive(false);
            retryConfirmation.SetActive(false);
            outcomeShade.SetActive(false);
            outcomePanel.SetActive(false);
        }

        private void OnEnable()
        {
            if (!IsConfigured)
                return;

            pauseButton.onClick.AddListener(Pause);
            normalButton.onClick.AddListener(SetNormal);
            fastButton.onClick.AddListener(SetFast);
            resumeButton.onClick.AddListener(Resume);
            openRetryButton.onClick.AddListener(OpenRetry);
            backButton.onClick.AddListener(Back);
            confirmRetryButton.onClick.AddListener(RequestRestart);
            againButton.onClick.AddListener(RequestRestart);
        }

        private void OnDisable()
        {
            if (!IsConfigured)
                return;

            pauseButton.onClick.RemoveListener(Pause);
            normalButton.onClick.RemoveListener(SetNormal);
            fastButton.onClick.RemoveListener(SetFast);
            resumeButton.onClick.RemoveListener(Resume);
            openRetryButton.onClick.RemoveListener(OpenRetry);
            backButton.onClick.RemoveListener(Back);
            confirmRetryButton.onClick.RemoveListener(RequestRestart);
            againButton.onClick.RemoveListener(RequestRestart);
        }

        private void Update()
        {
            if (_session == null || _runner == null)
                return;

            if (_session.State.Outcome != BattleOutcome.Running &&
                _viewState != ViewState.Outcome)
            {
                _runner.SetPaused(true);
                _setBattleInteraction(false);
                _viewState = ViewState.Outcome;
            }

            Refresh();
        }

        private void SetNormal()
        {
            if (_viewState == ViewState.Running && IsBattleRunning())
                _runner.SetScale(BattleTimeScale.Normal);
        }

        private void SetFast()
        {
            if (_viewState == ViewState.Running && IsBattleRunning())
                _runner.SetScale(BattleTimeScale.Fast);
        }

        private void Pause()
        {
            if (_viewState != ViewState.Running || !IsBattleRunning())
                return;

            _runner.SetPaused(true);
            _setBattleInteraction(false);
            _viewState = ViewState.PauseMenu;
            Refresh();
        }

        private void Resume()
        {
            if (_viewState != ViewState.PauseMenu)
                return;

            _runner.SetPaused(false);
            _setBattleInteraction(true);
            _viewState = ViewState.Running;
            Refresh();
        }

        private void OpenRetry()
        {
            if (_viewState != ViewState.PauseMenu)
                return;

            _viewState = ViewState.RetryConfirmation;
            Refresh();
        }

        private void Back()
        {
            if (_viewState != ViewState.RetryConfirmation)
                return;

            _viewState = ViewState.PauseMenu;
            Refresh();
        }

        private void RequestRestart()
        {
            if (_restartPending ||
                (_viewState != ViewState.RetryConfirmation && _viewState != ViewState.Outcome))
                return;

            _restartPending = true;
            SetControlButtonsInteractable(false);
            if (!_requestRestart())
            {
                _restartPending = false;
                SetControlButtonsInteractable(true);
            }
        }

        private bool IsBattleRunning() =>
            _runner != null && _session != null && !_runner.IsFaulted &&
            _session.State.Outcome == BattleOutcome.Running;

        private void SetControlButtonsInteractable(bool interactable)
        {
            resumeButton.interactable = interactable;
            openRetryButton.interactable = interactable;
            backButton.interactable = interactable;
            confirmRetryButton.interactable = interactable;
            againButton.interactable = interactable;
        }

        private void Refresh()
        {
            if (_runner == null || _session == null)
                return;

            bool pauseVisible = _viewState == ViewState.PauseMenu ||
                _viewState == ViewState.RetryConfirmation;
            pauseOverlay.SetActive(pauseVisible);
            pauseMenu.SetActive(_viewState == ViewState.PauseMenu);
            retryConfirmation.SetActive(_viewState == ViewState.RetryConfirmation);
            outcomeShade.SetActive(_viewState == ViewState.Outcome);
            outcomePanel.SetActive(_viewState == ViewState.Outcome);
            normalSelection.SetActive(_runner.CurrentScale == BattleTimeScale.Normal);
            fastSelection.SetActive(_runner.CurrentScale == BattleTimeScale.Fast);
            pauseButton.interactable = _viewState == ViewState.Running && IsBattleRunning();
            normalButton.interactable = pauseButton.interactable;
            fastButton.interactable = pauseButton.interactable;
            outcomeTitleLabel.text = _session.State.Outcome == BattleOutcome.Victory
                ? "任务完成" : "任务失败";
            outcomeLifeLabel.text = "生命  " + _session.State.Life;
            outcomeProgressLabel.text = "敌人  " + _session.State.SettledEnemyCount + " / " +
                _session.Rules.EnemyCount;
        }
    }
}
