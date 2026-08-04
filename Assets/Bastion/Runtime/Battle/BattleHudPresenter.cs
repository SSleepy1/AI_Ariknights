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
        [SerializeField] private Text commandPointsLabel;
        [SerializeField] private Text deploymentCostLabel;
        [SerializeField] private Text cardStatusLabel;
        [SerializeField] private Button cardButton;
        [SerializeField] private Button retreatButton;

        private BattleSession _session;
        private DeploymentInputController _deploymentInput;

        public bool IsConfigured => lifeLabel != null && progressLabel != null && outcomeLabel != null &&
            commandPointsLabel != null && deploymentCostLabel != null && cardStatusLabel != null &&
            cardButton != null && retreatButton != null;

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
            {
                cardButton.onClick.AddListener(BeginPlacement);
                retreatButton.onClick.AddListener(Retreat);
            }
        }

        private void Update() => Refresh();

        private void OnDisable()
        {
            if (IsConfigured)
            {
                cardButton.onClick.RemoveListener(BeginPlacement);
                retreatButton.onClick.RemoveListener(Retreat);
            }
        }

        private void BeginPlacement()
        {
            if (_deploymentInput != null)
                _deploymentInput.BeginPlacement();
        }

        private void Retreat()
        {
            _session?.TryQueueRetreat();
        }

        private void Refresh()
        {
            if (_session == null)
                return;

            BattleState state = _session.State;
            bool battleRunning = state.Outcome == BattleOutcome.Running;
            bool pathfinderDeployed = state.Pathfinder.IsDeployed;
            int nextDeploymentCost = state.Pathfinder.NextDeploymentCost;
            lifeLabel.text = state.Life.ToString();
            progressLabel.text = state.SettledEnemyCount + " / " + _session.Rules.EnemyCount;
            outcomeLabel.text = state.Outcome == BattleOutcome.Running
                ? string.Empty
                : state.Outcome == BattleOutcome.Victory ? "VICTORY" : "DEFEAT";
            commandPointsLabel.text = state.CommandPoints.ToString();
            deploymentCostLabel.text = nextDeploymentCost.ToString();
            cardStatusLabel.text = pathfinderDeployed ? "ON FIELD" : "PATHFINDER";
            cardButton.interactable = battleRunning && !pathfinderDeployed &&
                state.CommandPoints >= nextDeploymentCost;
            retreatButton.gameObject.SetActive(battleRunning && pathfinderDeployed);
            retreatButton.interactable = battleRunning && pathfinderDeployed;
        }
    }
}
