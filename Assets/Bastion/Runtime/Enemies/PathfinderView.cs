using System;
using Bastion.Core.Grid;
using Bastion.Gameplay.Battle;
using UnityEngine;

namespace Bastion.Runtime.Enemies
{
    public sealed class PathfinderView : MonoBehaviour
    {
        private const float AttackDuration = 0.16f;
        private const float AttackDistance = 0.18f;

        private PathfinderRuntimeState _state;
        private float _worldY;
        private Transform _visualRoot;
        private Vector3 _authoredVisualLocalPosition;
        private Vector3 _attackStartLocalPosition;
        private float _attackElapsed;
        private bool _isAttackPlaying;

        internal bool IsAttackPlaying => _isAttackPlaying;

        public void Bind(PathfinderRuntimeState state, float worldY)
        {
            _state = state ?? throw new ArgumentNullException(nameof(state));
            if (float.IsNaN(worldY) || float.IsInfinity(worldY))
                throw new ArgumentOutOfRangeException(nameof(worldY));

            RestoreAuthoredPose();
            _worldY = worldY;
            _visualRoot = transform.Find("VisualRoot");
            if (_visualRoot != null)
                _authoredVisualLocalPosition = _visualRoot.localPosition;
            Refresh();
        }

        public void Refresh()
        {
            if (_state == null || !_state.IsDeployed)
                return;

            var center = BattleGrid.GetWorldCenter(_state.Cell);
            transform.position = new Vector3(center.X, _worldY, center.Y);
            transform.rotation = Quaternion.Euler(0f, (int)_state.Facing * 90f, 0f);
        }

        public void PlayAttack()
        {
            if (_visualRoot == null)
                return;

            _attackStartLocalPosition = _visualRoot.localPosition;
            _attackElapsed = 0f;
            _isAttackPlaying = true;
        }

        private void Update()
        {
            if (!_isAttackPlaying)
                return;
            if (_visualRoot == null)
            {
                _isAttackPlaying = false;
                return;
            }

            float previousElapsed = _attackElapsed;
            _attackElapsed += Time.unscaledDeltaTime;
            float halfDuration = AttackDuration * 0.5f;
            if (previousElapsed < halfDuration && _attackElapsed > halfDuration)
                _attackElapsed = halfDuration;
            if (_attackElapsed >= AttackDuration)
            {
                RestoreAuthoredPose();
                return;
            }

            Vector3 peak = _authoredVisualLocalPosition + Vector3.forward * AttackDistance;
            _visualRoot.localPosition = _attackElapsed <= halfDuration
                ? Vector3.Lerp(_attackStartLocalPosition, peak, _attackElapsed / halfDuration)
                : Vector3.Lerp(peak, _authoredVisualLocalPosition,
                    (_attackElapsed - halfDuration) / halfDuration);
        }

        private void OnDisable() => RestoreAuthoredPose();

        private void RestoreAuthoredPose()
        {
            if (_visualRoot != null)
                _visualRoot.localPosition = _authoredVisualLocalPosition;
            _attackElapsed = 0f;
            _isAttackPlaying = false;
        }

        private void LateUpdate() => Refresh();
    }
}
