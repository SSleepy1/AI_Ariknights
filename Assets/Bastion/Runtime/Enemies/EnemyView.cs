using System;
using Bastion.Gameplay.Enemies;
using Bastion.Gameplay.Battle;
using Bastion.Runtime.Battle;
using UnityEngine;

namespace Bastion.Runtime.Enemies
{
    public sealed class EnemyView : MonoBehaviour
    {
        private const float AttackDuration = 0.16f;
        private const float AttackDistance = 0.14f;
        private const float HitDuration = 0.14f;
        private const float HitDistance = 0.12f;

        private EnemyRuntimeState _state;
        private float _worldY;
        private BattleEnemy _enemy;
        private Transform _visualRoot;
        private Vector3 _authoredVisualLocalPosition;
        private IndexedRendererColorState _colorState;
        private Vector3 _attackOffset;
        private Vector3 _attackStartOffset;
        private Vector3 _attackPeakOffset;
        private float _attackElapsed;
        private bool _isAttackPlaying;
        private Vector3 _damageOffset;
        private Vector3 _damageStartOffset;
        private Vector3 _damagePeakOffset;
        private float _damageElapsed;
        private bool _isDamagePlaying;
        private BattleRunner _runner;
        private Material _rusherTrailMaterial;
        private Material _rusherImpactMaterial;
        private RusherEffectView _rusherEffect;

        internal bool IsAttackPlaying => _isAttackPlaying;
        internal bool IsDamagePlaying => _isDamagePlaying;

        public void Bind(EnemyRuntimeState state, float worldY)
        {
            if (state == null)
                throw new ArgumentNullException(nameof(state));
            if (float.IsNaN(worldY) || float.IsInfinity(worldY))
                throw new ArgumentOutOfRangeException(nameof(worldY));

            RestoreVisualState();
            _state = state;
            _enemy = null;
            _worldY = worldY;
            ResolveVisualState();
            Refresh();
        }

        public void Bind(BattleEnemy enemy, float worldY)
        {
            Bind(enemy, worldY, null, null, null);
        }

        public void Bind(
            BattleEnemy enemy,
            float worldY,
            BattleRunner runner = null,
            Material rusherTrailMaterial = null,
            Material rusherImpactMaterial = null)
        {
            if (enemy == null)
                throw new ArgumentNullException(nameof(enemy));
            _enemy = enemy;
            _runner = runner;
            _rusherTrailMaterial = rusherTrailMaterial;
            _rusherImpactMaterial = rusherImpactMaterial;
            Bind(enemy.RuntimeState, worldY);
            _enemy = enemy;
            BindRusherEffect();
        }

        public void Bind(BattleEnemy enemy)
        {
            if (enemy == null)
                throw new ArgumentNullException(nameof(enemy));
            Bind(enemy, _worldY);
        }

        public void Refresh()
        {
            if (_state == null)
                return;

            transform.position = new Vector3(_state.Position.X, _worldY, _state.Position.Y);
        }

        private void BindRusherEffect()
        {
            if (_enemy != null && _enemy.EnemyKind == EnemyKind.Rusher)
            {
                if (_rusherEffect == null)
                    _rusherEffect = GetComponent<RusherEffectView>() ??
                        gameObject.AddComponent<RusherEffectView>();
                _rusherEffect.Bind(_enemy, _worldY, _runner, _rusherTrailMaterial, _rusherImpactMaterial);
            }
            else if (_rusherEffect != null)
            {
                _rusherEffect.RestoreVisualState();
                _rusherEffect.enabled = false;
            }
        }

        public void RefreshHealth() { }

        public void PresentAttack(Vector3 worldDirection)
        {
            Vector3 horizontalDirection = new Vector3(worldDirection.x, 0f, worldDirection.z);
            if (_visualRoot == null || horizontalDirection.sqrMagnitude <= 0f)
                return;

            horizontalDirection.Normalize();
            _attackStartOffset = _attackOffset;
            _attackPeakOffset = transform.InverseTransformVector(
                horizontalDirection * AttackDistance);
            _attackElapsed = 0f;
            _isAttackPlaying = true;
        }

        public void PresentRusherImpact(int damage)
        {
            if (_rusherEffect != null)
                _rusherEffect.PresentImpact(damage);
        }

        public void PresentDamage(Vector3 recoilDirection)
        {
            Vector3 horizontalDirection = new Vector3(recoilDirection.x, 0f, recoilDirection.z);
            if (horizontalDirection.sqrMagnitude > 0f)
                horizontalDirection.Normalize();

            if (_visualRoot != null)
            {
                _damageStartOffset = _damageOffset;
                _damagePeakOffset = transform.InverseTransformVector(
                    horizontalDirection * HitDistance);
            }

            _colorState?.CaptureRestartState();

            if (_visualRoot == null && !(_colorState?.HasSlots ?? false))
                return;

            _damageElapsed = 0f;
            _isDamagePlaying = true;
        }

        private void Update()
        {
            UpdateAttackOffset();
            UpdateDamageOffset();

            if (_visualRoot != null)
                _visualRoot.localPosition =
                    _authoredVisualLocalPosition + _attackOffset + _damageOffset;
        }

        private void UpdateAttackOffset()
        {
            if (!_isAttackPlaying)
                return;

            float previousElapsed = _attackElapsed;
            _attackElapsed += Time.unscaledDeltaTime;
            float halfDuration = AttackDuration * 0.5f;
            if (previousElapsed < halfDuration && _attackElapsed > halfDuration)
                _attackElapsed = halfDuration;
            if (_attackElapsed >= AttackDuration)
            {
                _attackOffset = Vector3.zero;
                _attackElapsed = 0f;
                _isAttackPlaying = false;
                return;
            }

            _attackOffset = _attackElapsed <= halfDuration
                ? Vector3.Lerp(_attackStartOffset, _attackPeakOffset,
                    _attackElapsed / halfDuration)
                : Vector3.Lerp(_attackPeakOffset, Vector3.zero,
                    (_attackElapsed - halfDuration) / halfDuration);
        }

        private void UpdateDamageOffset()
        {
            if (!_isDamagePlaying)
                return;

            float previousElapsed = _damageElapsed;
            _damageElapsed += Time.unscaledDeltaTime;
            float halfDuration = HitDuration * 0.5f;
            if (previousElapsed < halfDuration && _damageElapsed > halfDuration)
                _damageElapsed = halfDuration;
            if (_damageElapsed >= HitDuration)
            {
                _damageOffset = Vector3.zero;
                _damageElapsed = 0f;
                _isDamagePlaying = false;
                _colorState?.Restore();
                return;
            }

            if (_damageElapsed <= halfDuration)
            {
                float amount = _damageElapsed / halfDuration;
                _damageOffset = Vector3.Lerp(_damageStartOffset, _damagePeakOffset, amount);
                _colorState?.LerpRestartTo(Color.white, amount);
            }
            else
            {
                float amount = (_damageElapsed - halfDuration) / halfDuration;
                _damageOffset = Vector3.Lerp(_damagePeakOffset, Vector3.zero, amount);
                _colorState?.LerpTargetToOriginal(Color.white, amount);
            }
        }

        private void OnDisable() => RestoreVisualState();

        private void LateUpdate()
        {
            Refresh();
            if (_rusherEffect != null && _rusherEffect.isActiveAndEnabled)
                _rusherEffect.RefreshState();
        }

        private void ResolveVisualState()
        {
            _visualRoot = transform.Find("VisualRoot");
            if (_visualRoot != null)
                _authoredVisualLocalPosition = _visualRoot.localPosition;

            Transform rendererRoot = _visualRoot != null ? _visualRoot : transform;
            _colorState = new IndexedRendererColorState(rendererRoot);
        }

        private void RestoreVisualState()
        {
            if (_visualRoot != null)
                _visualRoot.localPosition = _authoredVisualLocalPosition;
            _colorState?.Restore();
            if (_rusherEffect != null)
                _rusherEffect.RestoreVisualState();
            _attackOffset = Vector3.zero;
            _attackStartOffset = Vector3.zero;
            _attackPeakOffset = Vector3.zero;
            _attackElapsed = 0f;
            _isAttackPlaying = false;
            _damageOffset = Vector3.zero;
            _damageStartOffset = Vector3.zero;
            _damagePeakOffset = Vector3.zero;
            _damageElapsed = 0f;
            _isDamagePlaying = false;
        }
    }
}
