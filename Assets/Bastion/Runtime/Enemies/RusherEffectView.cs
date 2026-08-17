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

        private BattleEnemy _enemy;
        private BattleRunner _runner;
        private Transform _visualRoot;
        private Transform _effectRoot;
        private Quaternion _authoredVisualRotation = Quaternion.identity;
        private Vector3 _authoredVisualLocalPosition;
        private TrailRenderer _trail;
        private GameObject _flashObject;
        private Renderer _flashRenderer;
        private Material _flashMaterial;
        private float _flashElapsed;
        private bool _isFlashing;

        public void Bind(
            BattleEnemy enemy,
            float worldY,
            BattleRunner runner,
            Material trailMaterial,
            Material impactMaterial)
        {
            if (enemy == null)
                throw new System.ArgumentNullException(nameof(enemy));

            _enemy = enemy;
            _runner = runner;
            RestoreVisualState();

            _visualRoot = transform.Find("VisualRoot");
            if (_visualRoot == null)
                _visualRoot = transform;
            _effectRoot = _visualRoot.Find("RushEffectRoot");
            if (_effectRoot == null)
            {
                var effectObject = new GameObject("RushEffectRoot");
                _effectRoot = effectObject.transform;
                _effectRoot.SetParent(_visualRoot, false);
            }

            _authoredVisualRotation = _visualRoot.localRotation;
            _authoredVisualLocalPosition = _visualRoot.localPosition;

            _trail = _effectRoot.GetComponentInChildren<TrailRenderer>(true);
            if (_trail == null)
                _trail = _effectRoot.gameObject.AddComponent<TrailRenderer>();
            _trail.sharedMaterial = trailMaterial != null
                ? trailMaterial
                : new Material(Shader.Find("Sprites/Default"));
            _trail.time = 0f;
            _trail.startWidth = 0.04f;
            _trail.endWidth = 0.01f;
            _trail.startColor = new Color(1f, 0.55f, 0.15f, 0.9f);
            _trail.endColor = new Color(1f, 0.28f, 0.05f, 0f);
            _trail.emitting = false;
            _trail.enabled = true;

            if (impactMaterial != null)
            {
                _flashMaterial = new Material(impactMaterial);
            }

            enabled = true;
        }

        public void PresentImpact(int damage)
        {
            if (!isActiveAndEnabled || _effectRoot == null)
                return;

            EnsureFlashObject();
            _flashElapsed = 0f;
            _isFlashing = true;
            _flashObject.SetActive(true);
            if (_flashRenderer != null)
            {
                Color color = _flashMaterial != null
                    ? _flashMaterial.color
                    : new Color(1f, 0.65f, 0.2f, 0.9f);
                SetFlashColor(color);
            }
        }

        public void RefreshState()
        {
            if (_enemy == null)
                return;

            if (_runner != null && _runner.IsPaused)
            {
                if (_trail != null)
                    _trail.emitting = false;
                return;
            }

            float chargeRatio = _enemy.ChargeTicks / 90f;
            if (_visualRoot != null)
            {
                _visualRoot.localRotation = _authoredVisualRotation *
                    Quaternion.Euler(0f, 0f, -chargeRatio * MaxTiltDegrees);
            }

            if (_trail != null)
            {
                _trail.time = 0.12f + chargeRatio * 0.45f;
                _trail.startWidth = 0.04f + chargeRatio * 0.08f;
                bool moving = _enemy.Movement == EnemyMovementState.Moving && !_enemy.IsBlocked;
                _trail.emitting = moving && chargeRatio > 0.01f;
            }

            if (_isFlashing)
            {
                _flashElapsed += Time.unscaledDeltaTime;
                float amount = Mathf.Clamp01(_flashElapsed / FlashDuration);
                float alpha = Mathf.Lerp(0.9f, 0f, amount);
                Color color = _flashMaterial != null
                    ? _flashMaterial.color
                    : new Color(1f, 0.65f, 0.2f, alpha);
                color.a = alpha;
                SetFlashColor(color);
                if (_flashElapsed >= FlashDuration)
                {
                    _isFlashing = false;
                    if (_flashObject != null)
                        _flashObject.SetActive(false);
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

            if (_trail != null)
                _trail.emitting = false;
            if (_flashObject != null)
                _flashObject.SetActive(false);
            _isFlashing = false;
        }

        private void OnDisable() => RestoreVisualState();

        private void EnsureFlashObject()
        {
            if (_flashObject != null)
                return;

            _flashObject = GameObject.CreatePrimitive(PrimitiveType.Quad);
            _flashObject.name = "RushImpactFlash";
            _flashObject.transform.SetParent(_effectRoot, false);
            _flashObject.transform.localPosition = new Vector3(0f, 0.2f, 0.4f);
            _flashObject.transform.localScale = new Vector3(0.45f, 0.45f, 1f);
            _flashRenderer = _flashObject.GetComponent<Renderer>();
            if (_flashRenderer != null)
            {
                if (_flashMaterial == null)
                    _flashMaterial = new Material(Shader.Find("Sprites/Default"));
                _flashRenderer.sharedMaterial = _flashMaterial;
            }
        }

        private void SetFlashColor(Color color)
        {
            if (_flashRenderer == null || _flashMaterial == null)
                return;
            _flashMaterial.color = color;
        }
    }
}
