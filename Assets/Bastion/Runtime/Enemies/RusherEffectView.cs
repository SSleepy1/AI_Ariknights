using Bastion.Core.Time;
using Bastion.Gameplay.Battle;
using Bastion.Gameplay.Enemies;
using Bastion.Runtime.Battle;
using UnityEngine;

namespace Bastion.Runtime.Enemies
{
    public sealed class RusherEffectView : MonoBehaviour
    {
        private const float MaxForwardLeanDegrees = 14f;
        private const float FlashDuration = 0.22f;
        private const int FlashMaterialIndex = 0;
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
        private Vector3 _authoredFlashLocalPosition;
        private Vector3 _authoredFlashLocalScale = Vector3.one;
        private MaterialPropertyBlock _originalFlashBlock;
        private MaterialPropertyBlock _workingFlashBlock;
        private float _flashElapsed;
        private float _flashStartScale;
        private float _flashEndScale;
        private bool _originalFlashBlockWasEmpty;
        private bool _isFlashing;
        private bool _hasBound;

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

            if (_hasBound)
                RestoreVisualState();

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
            _authoredFlashLocalPosition = flashRenderer.transform.localPosition;
            _authoredFlashLocalScale = flashRenderer.transform.localScale;
            _originalFlashBlock = new MaterialPropertyBlock();
            flashRenderer.GetPropertyBlock(_originalFlashBlock, FlashMaterialIndex);
            _originalFlashBlockWasEmpty = _originalFlashBlock.isEmpty;
            _workingFlashBlock = new MaterialPropertyBlock();
            _hasBound = true;
            trailRenderer.positionCount = 2;
            trailRenderer.useWorldSpace = false;
            trailRenderer.sharedMaterial = trailMaterial;
            flashRenderer.useWorldSpace = false;
            flashRenderer.sharedMaterial = impactMaterial;
            ConfigureEffectGeometry();
            RestoreVisualState();
            SetFlashObjectActive(false);
            enabled = true;
        }

        public void PresentImpact(int damage)
        {
            if (!isActiveAndEnabled || !IsConfigured)
                return;

            _flashElapsed = 0f;
            _isFlashing = true;
            float damageRatio = Mathf.InverseLerp(20f, 40f, damage);
            _flashStartScale = Mathf.Lerp(0.85f, 1.15f, damageRatio);
            _flashEndScale = Mathf.Lerp(1.45f, 2f, damageRatio);
            flashRenderer.startWidth = Mathf.Lerp(0.1f, 0.15f, damageRatio);
            flashRenderer.endWidth = flashRenderer.startWidth;
            flashRenderer.transform.localPosition = new Vector3(0f, 0.78f, 0.52f);
            flashRenderer.transform.localScale = Vector3.one * _flashStartScale;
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
                    Quaternion.Euler(chargeRatio * MaxForwardLeanDegrees, 0f, 0f);
            }

            if (trailRenderer != null)
            {
                bool moving = _enemy.Movement == EnemyMovementState.Moving && !_enemy.IsBlocked;
                float visibleRatio = moving ? chargeRatio : 0f;
                float trailLength = Mathf.Lerp(0.2f, 0.95f, chargeRatio);
                trailRenderer.startColor = new Color(
                    1f, 0.68f, 0.14f, 0.3f * visibleRatio);
                trailRenderer.endColor = new Color(1f, 0.88f, 0.32f, 0.92f * visibleRatio);
                trailRenderer.startWidth = 0.025f + chargeRatio * 0.015f;
                trailRenderer.endWidth = 0.06f + chargeRatio * 0.05f;
                trailRenderer.SetPosition(0, new Vector3(0f, 0.72f, -trailLength));
                trailRenderer.SetPosition(1, new Vector3(0f, 0.72f, 0.08f));
                trailRenderer.enabled = moving && chargeRatio > 0.01f;
            }

            if (_isFlashing)
            {
                float delta = Time.unscaledDeltaTime * PresentationScaleMultiplier(_runner);
                _flashElapsed += delta;
                float amount = Mathf.Clamp01(_flashElapsed / FlashDuration);
                float scale = Mathf.SmoothStep(_flashStartScale, _flashEndScale, amount);
                flashRenderer.transform.localScale = Vector3.one * scale;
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
            if (!_hasBound)
                return;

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
                flashRenderer.transform.localPosition = _authoredFlashLocalPosition;
                flashRenderer.transform.localScale = _authoredFlashLocalScale;
                if (!_originalFlashBlockWasEmpty && _originalFlashBlock != null)
                    flashRenderer.SetPropertyBlock(
                        _originalFlashBlock, FlashMaterialIndex);
                else
                    flashRenderer.SetPropertyBlock(null, FlashMaterialIndex);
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
            flashRenderer.GetPropertyBlock(_workingFlashBlock, FlashMaterialIndex);
            int propertyId = impactMaterial != null && impactMaterial.HasProperty(BaseColorId)
                ? BaseColorId
                : ColorId;
            _workingFlashBlock.SetColor(propertyId, color);
            flashRenderer.SetPropertyBlock(_workingFlashBlock, FlashMaterialIndex);
        }

        private void ConfigureEffectGeometry()
        {
            trailRenderer.numCapVertices = 4;
            trailRenderer.numCornerVertices = 2;

            flashRenderer.positionCount = 9;
            flashRenderer.numCapVertices = 4;
            flashRenderer.numCornerVertices = 4;
            flashRenderer.startColor = Color.white;
            flashRenderer.endColor = Color.white;
            flashRenderer.SetPosition(0, new Vector3(0f, 0.58f, 0f));
            flashRenderer.SetPosition(1, new Vector3(0.15f, 0.16f, 0f));
            flashRenderer.SetPosition(2, new Vector3(0.52f, 0f, 0f));
            flashRenderer.SetPosition(3, new Vector3(0.15f, -0.16f, 0f));
            flashRenderer.SetPosition(4, new Vector3(0f, -0.58f, 0f));
            flashRenderer.SetPosition(5, new Vector3(-0.15f, -0.16f, 0f));
            flashRenderer.SetPosition(6, new Vector3(-0.52f, 0f, 0f));
            flashRenderer.SetPosition(7, new Vector3(-0.15f, 0.16f, 0f));
            flashRenderer.SetPosition(8, new Vector3(0f, 0.58f, 0f));
        }

        private void SetFlashObjectActive(bool active)
        {
            if (flashRenderer != null)
                flashRenderer.enabled = active;
        }
    }
}
