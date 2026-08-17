using System;
using System.Collections.Generic;
using System.Globalization;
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
        [SerializeField] private Text detailSkillNameLabel;
        [SerializeField] private Text detailSkillStatusLabel;
        [SerializeField] private Image detailSkillProgressFill;
        [SerializeField] private Button detailSkillButton;
        [SerializeField] private Text waveTitleLabel;
        [SerializeField] private Text waveDetailLabel;
        [SerializeField] private Image[] waveSegments;

        private static readonly Color CompletedWaveColor =
            new Color(0.32f, 0.84f, 0.88f, 1f);
        private static readonly Color CurrentWaveColor =
            new Color(1f, 0.55f, 0.2f, 1f);
        private static readonly Color FutureWaveColor =
            new Color(0.24f, 0.27f, 0.30f, 1f);

        private const float WaveSegmentStartX = 18f;
        private const float WaveSegmentEndX = 422f;
        private const float WaveSegmentGap = 4f;
        private const float WaveSegmentY = -56f;
        private const float WaveSegmentHeight = 8f;

        private readonly List<Image> _generatedWaveSegments = new List<Image>();
        private Image[] _activeWaveSegments = Array.Empty<Image>();

        private BattleSession _session;
        private DeploymentInputController _deploymentInput;
        private bool _interactionEnabled;
        private bool _detailOpen;

        public bool IsConfigured => lifeLabel != null && progressLabel != null &&
            commandPointsLabel != null && deploymentCostLabel != null && cardStatusLabel != null &&
            cardButton != null && retreatButton != null && closeDetailButton != null &&
            dismissDetailButton != null && operatorDetail != null && cardSelection != null &&
            detailNameLabel != null && detailStatusLabel != null && detailCostLabel != null &&
            detailHitPointsLabel != null && detailHitPointsFill != null &&
            detailSkillNameLabel != null && detailSkillStatusLabel != null &&
            detailSkillProgressFill != null && detailSkillButton != null &&
            HasValidWaveReferences();

        private bool HasValidWaveReferences()
        {
            if (waveTitleLabel == null || waveDetailLabel == null ||
                waveSegments == null || waveSegments.Length != 3)
                return false;
            if (waveTitleLabel == waveDetailLabel) return false;

            Transform root = waveTitleLabel.transform.parent;
            if (root == null || root.name != "WaveStatus" ||
                root.parent == null || root.parent.name != "HUD" ||
                waveDetailLabel.transform.parent != root)
                return false;

            var unique = new HashSet<Image>();
            for (int index = 0; index < waveSegments.Length; index++)
            {
                Image segment = waveSegments[index];
                if (segment == null || segment.transform.parent != root || !unique.Add(segment))
                    return false;
            }
            return true;
        }

        public void Bind(BattleSession session, DeploymentInputController deploymentInput)
        {
            _session = session ?? throw new ArgumentNullException(nameof(session));
            _deploymentInput = deploymentInput ?? throw new ArgumentNullException(nameof(deploymentInput));
            _interactionEnabled = true;
            _detailOpen = false;
            RebuildWaveIndicator();
            RefreshDetailVisibility();
            Refresh();
        }

        public void Unbind()
        {
            _interactionEnabled = false;
            _detailOpen = false;
            DestroyGeneratedWaveSegments();
            _activeWaveSegments = Array.Empty<Image>();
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
                detailSkillButton.onClick.AddListener(QueueSkillActivation);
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
                detailSkillButton.onClick.RemoveListener(QueueSkillActivation);
            }
        }

        private void OnDestroy()
        {
            DestroyGeneratedWaveSegments();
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
                state.Pathfinder.RemainingRedeployTicks == 0 &&
                state.CommandPoints >= state.Pathfinder.NextDeploymentCost)
                _deploymentInput.BeginPlacement();
        }

        private void Retreat()
        {
            if (_interactionEnabled && _session != null && _session.TryQueueRetreat())
                CloseDetail();
        }

        private void QueueSkillActivation()
        {
            if (_interactionEnabled && _session != null)
            {
                _session.TryQueueSkillActivation();
            }
        }

        private void RefreshDetailVisibility()
        {
            if (operatorDetail != null) operatorDetail.SetActive(_detailOpen);
            bool placementActive = _detailOpen && _session != null &&
                _session.State.Outcome == BattleOutcome.Running &&
                !_session.State.Pathfinder.IsDeployed &&
                _session.State.Pathfinder.RemainingRedeployTicks == 0 &&
                _session.State.CommandPoints >= _session.State.Pathfinder.NextDeploymentCost;
            if (dismissDetailButton != null)
                dismissDetailButton.gameObject.SetActive(_detailOpen && !placementActive);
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
            bool coolingDown = pathfinder.RemainingRedeployTicks > 0;
            string redeployStatus = "再部署中 " +
                FormatRedeploySeconds(pathfinder.RemainingRedeployTicks) + "s";
            string cardStatus = deployed ? "已部署" :
                coolingDown ? redeployStatus :
                affordable ? "可部署" : "部署点不足";
            string detailStatus = defeated && coolingDown
                ? "已击倒 / " + redeployStatus
                : cardStatus;
            int displayedHitPoints = deployed ? pathfinder.HitPoints :
                defeated ? 0 : pathfinder.MaxHitPoints;
            lifeLabel.text = state.Life.ToString();
            progressLabel.text = state.SettledEnemyCount + " / " + _session.Rules.EnemyCount;
            commandPointsLabel.text = state.CommandPoints.ToString();
            deploymentCostLabel.text = nextDeploymentCost.ToString();
            cardStatusLabel.text = cardStatus;
            detailNameLabel.text = "干员：寻路者";
            detailStatusLabel.text = detailStatus;
            detailCostLabel.text = "下次费用  " + nextDeploymentCost;
            detailHitPointsLabel.text = "生命  " + displayedHitPoints + " / " + pathfinder.MaxHitPoints;
            detailHitPointsFill.fillAmount = pathfinder.MaxHitPoints == 0 ? 0f :
                (float)displayedHitPoints / pathfinder.MaxHitPoints;
            detailHitPointsFill.color = defeated
                ? new Color(0.9f, 0.24f, 0.16f, 1f)
                : new Color(0.32f, 0.84f, 0.88f, 1f);
            RefreshSkill(pathfinder, running);
            RefreshWave(state);
            cardButton.interactable = running && _interactionEnabled;
            retreatButton.gameObject.SetActive(
                running && _interactionEnabled && _detailOpen && deployed);
            retreatButton.interactable = retreatButton.gameObject.activeSelf;
        }

        private void RebuildWaveIndicator()
        {
            if (!IsConfigured || _session == null)
                return;

            int waveCount = _session.Rules.Waves.Count;
            DestroyGeneratedWaveSegments();
            _activeWaveSegments = new Image[waveCount];

            for (int index = 0; index < waveCount; index++)
            {
                Image segment;
                if (index < waveSegments.Length)
                {
                    segment = waveSegments[index];
                    segment.gameObject.SetActive(true);
                }
                else
                {
                    Image template = waveSegments[waveSegments.Length - 1];
                    GameObject instance = UnityEngine.Object.Instantiate(
                        template.gameObject, template.transform.parent);
                    instance.name = "WaveSegment_" + (index + 1);
                    instance.transform.SetSiblingIndex(template.transform.GetSiblingIndex() + index);
                    segment = instance.GetComponent<Image>();
                    _generatedWaveSegments.Add(segment);
                }

                LayoutWaveSegment(segment, index, waveCount);
                _activeWaveSegments[index] = segment;
            }

            for (int index = waveCount; index < waveSegments.Length; index++)
                waveSegments[index].gameObject.SetActive(false);
        }

        private static void LayoutWaveSegment(Image segment, int index, int waveCount)
        {
            float gapTotal = waveCount > 1 ? WaveSegmentGap * (waveCount - 1) : 0f;
            float width = Mathf.Max(12f,
                (WaveSegmentEndX - WaveSegmentStartX - gapTotal) / waveCount);
            float x = WaveSegmentStartX + index * (width + WaveSegmentGap);

            RectTransform rect = segment.rectTransform;
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = new Vector2(0f, 1f);
            rect.pivot = new Vector2(0f, 1f);
            rect.anchoredPosition = new Vector2(x, WaveSegmentY);
            rect.sizeDelta = new Vector2(width, WaveSegmentHeight);
        }

        private void DestroyGeneratedWaveSegments()
        {
            for (int index = 0; index < _generatedWaveSegments.Count; index++)
            {
                Image segment = _generatedWaveSegments[index];
                if (segment == null)
                    continue;

                segment.gameObject.SetActive(false);
                UnityEngine.Object.Destroy(segment.gameObject);
            }

            _generatedWaveSegments.Clear();
        }

        private void RefreshWave(BattleState state)
        {
            int waveCount = _session.Rules.Waves.Count;
            int displayIndex = Math.Min(state.CurrentWaveIndex + 1, waveCount);
            waveTitleLabel.text = "\u6ce2\u6b21 " + displayIndex + " / " + waveCount;

            if (state.WavePhase == WavePhase.Preparing || state.WavePhase == WavePhase.Resting)
            {
                waveDetailLabel.text = "\u4e0b\u4e00\u6ce2 " +
                    FormatWaveSeconds(state.RemainingPhaseTicks) + "s";
            }
            else if (state.WavePhase == WavePhase.Active)
            {
                if (state.IsGroupDelayActive)
                {
                    waveDetailLabel.text = "\u4e0b\u4e00\u6279 " +
                        FormatWaveSeconds(state.RemainingGroupDelayTicks) + "s";
                }
                else
                {
                    int spawned = state.CurrentWaveIndex >= 0 &&
                        state.CurrentWaveIndex < state.WaveRecords.Count
                        ? state.WaveRecords[state.CurrentWaveIndex].SpawnedCount
                        : 0;
                    waveDetailLabel.text = "\u6b63\u5728\u51fa\u602a " + spawned + " / " +
                        _session.Rules.Waves[state.CurrentWaveIndex].EnemyCount;
                }
            }
            else if (state.WavePhase == WavePhase.Completed)
            {
                waveDetailLabel.text = state.Outcome == BattleOutcome.Running
                    ? "\u6e05\u7406\u5269\u4f59\u654c\u4eba"
                    : "\u5168\u90e8\u5b8c\u6210";
            }
            else
            {
                waveDetailLabel.text = "\u4e0b\u4e00\u6ce2 " +
                    FormatWaveSeconds(state.RemainingPhaseTicks) + "s";
            }

            for (int index = 0; index < _activeWaveSegments.Length; index++)
            {
                Image segment = _activeWaveSegments[index];
                if (segment == null)
                    continue;

                bool completed = index < state.CurrentWaveIndex;
                segment.color = completed ? CompletedWaveColor :
                    index == state.CurrentWaveIndex ? CurrentWaveColor : FutureWaveColor;
            }
        }

        private static string FormatWaveSeconds(int ticks) =>
            (ticks / 30.0).ToString("0.0", CultureInfo.InvariantCulture);

        private static string FormatRedeploySeconds(int ticks) =>
            (ticks / 30.0).ToString("0.0", CultureInfo.InvariantCulture);

        private void RefreshSkill(PathfinderRuntimeState pathfinder, bool running)
        {
            SkillDefinition skill = _session.Rules.PathfinderSkill;
            SkillRuntimeState runtime = pathfinder.Skill;
            bool interactable = false;

            detailSkillNameLabel.text = skill.DisplayName;
            if (pathfinder.IsDefeated)
            {
                detailSkillStatusLabel.text = "技能失效";
                detailSkillProgressFill.fillAmount = 0f;
            }
            else if (!pathfinder.IsDeployed)
            {
                detailSkillStatusLabel.text = "部署后充能";
                detailSkillProgressFill.fillAmount = 0f;
            }
            else if (_session.HasPendingSkillActivation)
            {
                detailSkillStatusLabel.text = "等待生效 / 已提交";
                detailSkillProgressFill.fillAmount = 1f;
            }
            else if (runtime.Lifecycle == SkillLifecycleState.Active)
            {
                double seconds = runtime.RemainingActiveTicks / 30.0;
                detailSkillStatusLabel.text = "修复中 / " + seconds.ToString("0.0",
                    CultureInfo.InvariantCulture) + "s";
                detailSkillProgressFill.fillAmount = (float)runtime.RemainingActiveTicks /
                    skill.ActiveDurationTicks;
            }
            else if (runtime.Lifecycle == SkillLifecycleState.Ready)
            {
                bool fullHealth = pathfinder.HitPoints >= pathfinder.MaxHitPoints;
                detailSkillStatusLabel.text = fullHealth ? "已准备 / 生命已满" : "已准备";
                detailSkillProgressFill.fillAmount = 1f;
                interactable = !fullHealth;
            }
            else
            {
                int percentage = Mathf.CeilToInt((float)runtime.Energy * 100f /
                    skill.ChargeRequirementTicks);
                detailSkillStatusLabel.text = "充能中 " + percentage + "%";
                detailSkillProgressFill.fillAmount = (float)runtime.Energy /
                    skill.ChargeRequirementTicks;
            }

            detailSkillButton.interactable = running && _interactionEnabled &&
                pathfinder.IsDeployed && !pathfinder.IsDefeated && interactable &&
                !_session.HasPendingSkillActivation;
        }
    }
}
