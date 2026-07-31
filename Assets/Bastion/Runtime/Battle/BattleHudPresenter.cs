using System;
using Bastion.Gameplay.Battle;
using UnityEngine;
using UnityEngine.UI;

namespace Bastion.Runtime.Battle
{
    public sealed class BattleHudPresenter : MonoBehaviour
    {
        [SerializeField] private Text lifeLabel;
        [SerializeField] private Text progressLabel;
        [SerializeField] private Text outcomeLabel;
        [SerializeField] private Button cardButton;

        private BattleSession _session;
        private DeploymentInputController _deploymentInput;

        public bool IsConfigured => lifeLabel != null && progressLabel != null && outcomeLabel != null &&
            cardButton != null;

        public void Bind(BattleSession session, DeploymentInputController deploymentInput)
        {
            _session = session ?? throw new ArgumentNullException(nameof(session));
            _deploymentInput = deploymentInput ?? throw new ArgumentNullException(nameof(deploymentInput));
            Refresh();
        }

        public void Unbind()
        {
            _session = null;
            _deploymentInput = null;
        }

        private void OnEnable()
        {
            if (IsConfigured)
                cardButton.onClick.AddListener(BeginPlacement);
        }

        private void Update() => Refresh();

        private void OnDisable()
        {
            if (IsConfigured)
                cardButton.onClick.RemoveListener(BeginPlacement);
        }

        private void BeginPlacement()
        {
            if (_deploymentInput != null)
                _deploymentInput.BeginPlacement();
        }

        private void Refresh()
        {
            if (_session == null)
                return;

            BattleState state = _session.State;
            lifeLabel.text = "LIFE " + state.Life;
            progressLabel.text = "ENEMIES " + state.SettledEnemyCount + " / " + _session.Rules.EnemyCount;
            outcomeLabel.text = state.Outcome == BattleOutcome.Running
                ? string.Empty
                : state.Outcome == BattleOutcome.Victory ? "VICTORY" : "DEFEAT";
            cardButton.interactable = !state.Pathfinder.IsDeployed && state.Outcome == BattleOutcome.Running;
        }
    }
}
