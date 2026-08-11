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
        [SerializeField] private Text commandPointsLabel;
        [SerializeField] private Text deploymentCostLabel;
        [SerializeField] private Text cardStatusLabel;
        [SerializeField] private Button cardButton;
        [SerializeField] private Button retreatButton;
        [SerializeField] private Button closeDetailButton;
        [SerializeField] private Button dismissDetailButton;
        [SerializeField] private GameObject operatorDetail;
        [SerializeField] private GameObject cardSelection;
        [SerializeField] private Text detailNameLabel;
        [SerializeField] private Text detailStatusLabel;
        [SerializeField] private Text detailCostLabel;
        [SerializeField] private Text detailHitPointsLabel;
        [SerializeField] private Image detailHitPointsFill;

        private BattleSession _session;
        private DeploymentInputController _deploymentInput;
        private bool _interactionEnabled;
        private bool _detailOpen;

        public bool IsConfigured => lifeLabel != null && progressLabel != null &&
            commandPointsLabel != null && deploymentCostLabel != null && cardStatusLabel != null &&
            cardButton != null && retreatButton != null && closeDetailButton != null &&
            dismissDetailButton != null && operatorDetail != null && cardSelection != null &&
            detailNameLabel != null && detailStatusLabel != null && detailCostLabel != null &&
            detailHitPointsLabel != null && detailHitPointsFill != null;

        public void Bind(BattleSession session, DeploymentInputController deploymentInput)
        {
            _session = session ?? throw new ArgumentNullException(nameof(session));
            _deploymentInput = deploymentInput ?? throw new ArgumentNullException(nameof(deploymentInput));
            _interactionEnabled = true;
            _detailOpen = false;
            RefreshDetailVisibility();
            Refresh();
        }

        public void Unbind()
        {
            _interactionEnabled = false;
            _detailOpen = false;
            RefreshDetailVisibility();
            _session = null;
            _deploymentInput = null;
        }

        public void SetInteractionEnabled(bool enabled)
        {
            _interactionEnabled = enabled;
            if (!enabled)
                CloseDetail();
            Refresh();
        }

        public void CloseDetail()
        {
            _detailOpen = false;
            _deploymentInput?.CancelPlacement();
            RefreshDetailVisibility();
        }

        private void OnEnable()
        {
            if (IsConfigured)
            {
                cardButton.onClick.AddListener(ToggleOperatorDetail);
                retreatButton.onClick.AddListener(Retreat);
                closeDetailButton.onClick.AddListener(CloseDetail);
                dismissDetailButton.onClick.AddListener(CloseDetail);
            }
        }

        private void Update() => Refresh();

        private void OnDisable()
        {
            if (IsConfigured)
            {
                cardButton.onClick.RemoveListener(ToggleOperatorDetail);
                retreatButton.onClick.RemoveListener(Retreat);
                closeDetailButton.onClick.RemoveListener(CloseDetail);
                dismissDetailButton.onClick.RemoveListener(CloseDetail);
            }
        }

        public void ToggleOperatorDetail()
        {
            if (!_interactionEnabled || _session == null ||
                _session.State.Outcome != BattleOutcome.Running)
                return;

            if (_detailOpen)
            {
                CloseDetail();
                return;
            }

            _detailOpen = true;
            RefreshDetailVisibility();
            BattleState state = _session.State;
            if (!state.Pathfinder.IsDeployed &&
                state.CommandPoints >= state.Pathfinder.NextDeploymentCost)
                _deploymentInput.BeginPlacement();
        }

        private void Retreat()
        {
            if (_interactionEnabled && _session != null && _session.TryQueueRetreat())
                CloseDetail();
        }

        private void RefreshDetailVisibility()
        {
            if (operatorDetail != null) operatorDetail.SetActive(_detailOpen);
            if (dismissDetailButton != null) dismissDetailButton.gameObject.SetActive(_detailOpen);
            if (cardSelection != null) cardSelection.SetActive(_detailOpen);
        }

        private void Refresh()
        {
            if (_session == null)
                return;

            BattleState state = _session.State;
            bool running = state.Outcome == BattleOutcome.Running;
            var pathfinder = state.Pathfinder;
            bool defeated = pathfinder.IsDefeated;
            bool deployed = pathfinder.IsDeployed;
            bool affordable = state.CommandPoints >= pathfinder.NextDeploymentCost;
            int nextDeploymentCost = pathfinder.NextDeploymentCost;
            string status = deployed ? "已部署" : defeated ? "已击倒" :
                affordable ? "可部署" : "部署点不足";
            int displayedHitPoints = deployed ? pathfinder.HitPoints :
                defeated ? 0 : pathfinder.MaxHitPoints;
            lifeLabel.text = state.Life.ToString();
            progressLabel.text = state.SettledEnemyCount + " / " + _session.Rules.EnemyCount;
            commandPointsLabel.text = state.CommandPoints.ToString();
            deploymentCostLabel.text = nextDeploymentCost.ToString();
            cardStatusLabel.text = status;
            detailNameLabel.text = "干员：寻路者";
            detailStatusLabel.text = status;
            detailCostLabel.text = "下次费用  " + nextDeploymentCost;
            detailHitPointsLabel.text = "生命  " + displayedHitPoints + " / " + pathfinder.MaxHitPoints;
            detailHitPointsFill.fillAmount = pathfinder.MaxHitPoints == 0 ? 0f :
                (float)displayedHitPoints / pathfinder.MaxHitPoints;
            detailHitPointsFill.color = defeated
                ? new Color(0.9f, 0.24f, 0.16f, 1f)
                : new Color(0.32f, 0.84f, 0.88f, 1f);
            cardButton.interactable = running && _interactionEnabled;
            retreatButton.gameObject.SetActive(
                running && _interactionEnabled && _detailOpen && deployed);
            retreatButton.interactable = retreatButton.gameObject.activeSelf;
        }
    }
}
