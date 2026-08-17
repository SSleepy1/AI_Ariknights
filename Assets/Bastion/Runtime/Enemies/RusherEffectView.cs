using Bastion.Core.Time;
using Bastion.Gameplay.Battle;
using Bastion.Gameplay.Enemies;
using Bastion.Runtime.Battle;
using UnityEngine;

namespace Bastion.Runtime.Enemies
{
    public sealed class RusherEffectView : MonoBehaviour
    {
        private const float MaxTiltDegrees = 9f;
        private const float FlashDuration = 0.22f;
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int ColorId = Shader.PropertyToID("_Color");

        [SerializeField] private LineRenderer trailRenderer;
        [SerializeField] private LineRenderer flashRenderer;
        [SerializeField] private Material trailMaterial;
        [SerializeField] private Material impactMaterial;

        private BattleEnemy _enemy;
        private BattleRunner _runner;
        private Transform _visualRoot;
        private Transform _effectRoot;
        private Quaternion _authoredVisualRotation = Quaternion.identity;
        private Vector3 _authoredVisualLocalPosition;
        private MaterialPropertyBlock _originalFlashBlock;
        private MaterialPropertyBlock _workingFlashBlock;
        private float _flashElapsed;
        private bool _isFlashing;

        public bool IsConfigured =>
            trailRenderer != null && flashRenderer != null &&
            trailMaterial != null && impactMaterial != null &&
            _visualRoot != null && _effectRoot != null;

        public LineRenderer TrailRenderer => trailRenderer;
        public LineRenderer FlashRenderer => flashRenderer;
        public Material TrailMaterial => trailMaterial;
        public Material ImpactMaterial => impactMaterial;

        public void Bind(
            BattleEnemy enemy,
            float worldY,
            BattleRunner runner,
            Material serializedTrailMaterial,
            Material serializedImpactMaterial)
        {
            if (enemy == null)
                throw new System.ArgumentNullException(nameof(enemy));

            _enemy = enemy;
            _runner = runner;
            trailMaterial = serializedTrailMaterial != null ? serializedTrailMaterial : trailMaterial;
            impactMaterial = serializedImpactMaterial != null ? serializedImpactMaterial : impactMaterial;
            _visualRoot = transform.Find("VisualRoot");
            _effectRoot = _visualRoot != null ? _visualRoot.Find("RushEffectRoot") : null;
            if (!IsConfigured)
            {
                enabled = false;
                return;
            }

            _authoredVisualRotation = _visualRoot.localRotation;
            _authoredVisualLocalPosition = _visualRoot.localPosition;
            _originalFlashBlock = new MaterialPropertyBlock();
            flashRenderer.GetPropertyBlock(_originalFlashBlock);
            _workingFlashBlock = new MaterialPropertyBlock();
            RestoreVisualState();
            trailRenderer.positionCount = 2;
            trailRenderer.useWorldSpace = false;
            trailRenderer.sharedMaterial = trailMaterial;
            flashRenderer.useWorldSpace = false;
            flashRenderer.sharedMaterial = impactMaterial;
            flashRenderer.positionCount = 2;
            SetFlashObjectActive(false);
            enabled = true;
        }

        public void PresentImpact(int damage)
        {
            if (!isActiveAndEnabled || !IsConfigured)
                return;

            _flashElapsed = 0f;
            _isFlashing = true;
            SetFlashObjectActive(true);
            SetFlashColor(FlashColor(0.9f));
        }

        public void RefreshState()
        {
            if (_enemy == null || !IsConfigured)
                return;

            if (_runner != null && _runner.IsPaused)
                return;

            float chargeRatio = Mathf.Clamp01(_enemy.ChargeTicks / 90f);
            if (_visualRoot != null)
            {
                _visualRoot.localRotation = _authoredVisualRotation *
                    Quaternion.Euler(0f, 0f, -chargeRatio * MaxTiltDegrees);
            }

            if (trailRenderer != null)
            {
                bool moving = _enemy.Movement == EnemyMovementState.Moving && !_enemy.IsBlocked;
                float visibleRatio = moving ? chargeRatio : 0f;
                trailRenderer.startColor = new Color(1f, 0.55f, 0.15f, 0.9f * visibleRatio);
                trailRenderer.endColor = new Color(1f, 0.28f, 0.05f, 0f);
                trailRenderer.startWidth = 0.03f + chargeRatio * 0.07f;
                trailRenderer.endWidth = 0.005f;
                trailRenderer.SetPosition(0, new Vector3(0f, 0f, -0.05f - chargeRatio * 0.4f));
                trailRenderer.SetPosition(1, new Vector3(0f, 0f, 0.05f));
                trailRenderer.enabled = moving && chargeRatio > 0.01f;
            }

            if (_isFlashing)
            {
                float delta = Time.unscaledDeltaTime * PresentationScaleMultiplier(_runner);
                _flashElapsed += delta;
                float amount = Mathf.Clamp01(_flashElapsed / FlashDuration);
                SetFlashColor(FlashColor(Mathf.Lerp(0.9f, 0f, amount)));
                if (_flashElapsed >= FlashDuration)
                {
                    _isFlashing = false;
                    SetFlashObjectActive(false);
                }
            }
        }

        public void RestoreVisualState()
        {
            if (_visualRoot != null)
            {
                _visualRoot.localRotation = _authoredVisualRotation;
                _visualRoot.localPosition = _authoredVisualLocalPosition;
            }

            if (trailRenderer != null)
            {
                trailRenderer.enabled = false;
                trailRenderer.startColor = Color.white;
                trailRenderer.endColor = Color.white;
                trailRenderer.startWidth = 0.03f;
                trailRenderer.endWidth = 0.005f;
            }

            if (flashRenderer != null)
            {
                SetFlashObjectActive(false);
                if (_originalFlashBlock != null)
                    flashRenderer.SetPropertyBlock(_originalFlashBlock);
                else
                    flashRenderer.SetPropertyBlock(null);
            }

            _isFlashing = false;
        }

        private void OnDisable() => RestoreVisualState();

        private static float PresentationScaleMultiplier(BattleRunner runner)
        {
            if (runner == null)
                return 1f;
            switch (runner.CurrentScale)
            {
                case BattleTimeScale.Fast:
                    return 2f;
                case BattleTimeScale.Tactical:
                    return 0.5f;
                default:
                    return 1f;
            }
        }

        private Color FlashColor(float alpha)
        {
            Color color = impactMaterial != null ? impactMaterial.color : new Color(1f, 0.8f, 0.35f, 1f);
            color.a = alpha;
            return color;
        }

        private void SetFlashColor(Color color)
        {
            if (flashRenderer == null)
                return;

            _workingFlashBlock.Clear();
            flashRenderer.GetPropertyBlock(_workingFlashBlock);
            int propertyId = impactMaterial != null && impactMaterial.HasProperty(BaseColorId)
                ? BaseColorId
                : ColorId;
            _workingFlashBlock.SetColor(propertyId, color);
            flashRenderer.SetPropertyBlock(_workingFlashBlock);
        }

        private void SetFlashObjectActive(bool active)
        {
            if (flashRenderer != null)
                flashRenderer.enabled = active;
        }
    }
}
