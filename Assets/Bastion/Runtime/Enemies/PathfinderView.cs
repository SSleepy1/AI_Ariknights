using System;
using Bastion.Core.Grid;
using Bastion.Gameplay.Battle;
using Bastion.Gameplay.Levels;
using Bastion.Runtime.Battle;
using UnityEngine;
using UnityEngine.EventSystems;

namespace Bastion.Runtime.Enemies
{
    public sealed class PathfinderView : MonoBehaviour, IPointerClickHandler
    {
        private const float AttackDuration = 0.16f;
        private const float AttackDistance = 0.18f;
        private const float HitDuration = 0.14f;
        private const float HitDistance = 0.12f;
        private const float RepairDuration = 0.24f;
        private const float DefeatDuration = 0.36f;
        private const float DefeatSinkDistance = 0.35f;
        private static readonly Vector3 SelectionCenter = new Vector3(0f, 0.75f, 0f);
        private static readonly Vector3 SelectionSize = new Vector3(1.1f, 1.5f, 1.1f);
        private static readonly Color DefeatColor = new Color(1f, 0.18f, 0.12f, 1f);
        private static readonly Color RepairColor = new Color(0.25f, 1f, 0.72f, 1f);

        private PathfinderRuntimeState _state;
        private Action _onSelected;
        private float _worldY;
        private BattleGridGeometry _geometry;
        private Transform _visualRoot;
        private PathfinderRepairEffectView _repairEffect;
        private BoxCollider _selectionCollider;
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
        private float _repairElapsed;
        private bool _isRepairPlaying;
        private float _defeatElapsed;
        private bool _isDefeatPlaying;
        private Action _defeatCompleted;

        internal bool IsAttackPlaying => _isAttackPlaying;
        internal bool IsDamagePlaying => _isDamagePlaying;
        internal bool IsRepairPlaying => _isRepairPlaying;
        internal bool IsDefeatPlaying => _isDefeatPlaying;

        public void Bind(PathfinderRuntimeState state, float worldY, Action onSelected = null)
        {
            Bind(state, worldY, null, null, onSelected);
        }

        public void Bind(PathfinderRuntimeState state, float worldY,
            BattleRunner runner, Action onSelected = null)
        {
            Bind(state, worldY, null, runner, onSelected);
        }

        public void Bind(PathfinderRuntimeState state, float worldY,
            BattleGridGeometry geometry, BattleRunner runner, Action onSelected = null)
        {
            _state = state ?? throw new ArgumentNullException(nameof(state));
            if (float.IsNaN(worldY) || float.IsInfinity(worldY))
                throw new ArgumentOutOfRangeException(nameof(worldY));

            RestoreVisualState();
            _onSelected = onSelected;
            _worldY = worldY;
            _geometry = geometry;
            ResolveVisualState();
            _repairEffect?.Bind(_state, runner);
            EnsureSelectionCollider();
            _selectionCollider.enabled = true;
            Refresh();
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            if (eventData == null || eventData.button != PointerEventData.InputButton.Left ||
                _isDefeatPlaying || _selectionCollider == null || !_selectionCollider.enabled)
                return;

            _onSelected?.Invoke();
        }

        public void Refresh()
        {
            if (_state == null || !_state.IsDeployed)
            {
                _repairEffect?.Refresh();
                return;
            }

            if (_geometry == null)
            {
                _repairEffect?.Refresh();
                return;
            }

            var center = _geometry.GetWorldCenter(_state.Cell);
            transform.position = new Vector3(center.X, _worldY, center.Y);
            transform.rotation = Quaternion.Euler(0f, (int)_state.Facing * 90f, 0f);
            _repairEffect?.Refresh();
        }

        public void PlayAttack()
        {
            if (_isDefeatPlaying || _visualRoot == null)
                return;

            _attackStartOffset = _attackOffset;
            _attackPeakOffset = Vector3.forward * AttackDistance;
            _attackElapsed = 0f;
            _isAttackPlaying = true;
        }

        public void PresentDamage(Vector3 worldRecoilDirection)
        {
            if (_isDefeatPlaying)
                return;

            CancelRepairFeedback();
            Vector3 direction = new Vector3(
                worldRecoilDirection.x, 0f, worldRecoilDirection.z);
            if (direction.sqrMagnitude > 0f)
                direction.Normalize();
            _damageStartOffset = _damageOffset;
            _damagePeakOffset = transform.InverseTransformVector(direction * HitDistance);
            _colorState?.CaptureRestartState();
            if (_visualRoot == null && !(_colorState?.HasSlots ?? false))
                return;

            _damageElapsed = 0f;
            _isDamagePlaying = true;
        }

        public void PresentRepair()
        {
            if (_visualRoot == null || _isDefeatPlaying || _isDamagePlaying)
                return;

            _colorState?.Restore();
            _colorState?.CaptureRestartState();
            _repairElapsed = 0f;
            _isRepairPlaying = true;
        }

        public void PlayDefeat(Action onCompleted)
        {
            if (_isDefeatPlaying)
                return;

            if (_selectionCollider != null)
                _selectionCollider.enabled = false;
            _onSelected = null;
            _repairEffect?.ResetAndHide();
            ClearOrdinaryFeedback();
            if (_visualRoot != null)
                _visualRoot.localPosition = _authoredVisualLocalPosition;
            _colorState?.Restore();
            _colorState?.CaptureRestartState();
            _defeatCompleted = onCompleted;
            _defeatElapsed = 0f;
            _isDefeatPlaying = true;
        }

        private void Update()
        {
            if (_isDefeatPlaying)
            {
                UpdateDefeat();
                return;
            }

            UpdateAttackOffset();
            UpdateDamageOffset();
            UpdateRepairFeedback();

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

        private void UpdateRepairFeedback()
        {
            if (!_isRepairPlaying)
                return;

            _repairElapsed += Time.unscaledDeltaTime;
            float halfDuration = RepairDuration * 0.5f;
            if (_repairElapsed >= RepairDuration)
            {
                _repairElapsed = 0f;
                _isRepairPlaying = false;
                _colorState?.Restore();
                return;
            }

            if (_repairElapsed <= halfDuration)
            {
                _colorState?.LerpRestartTo(RepairColor, _repairElapsed / halfDuration);
            }
            else
            {
                _colorState?.LerpTargetToOriginal(RepairColor,
                    (_repairElapsed - halfDuration) / halfDuration);
            }
        }

        private void UpdateDefeat()
        {
            _defeatElapsed += Time.unscaledDeltaTime;
            float amount = Mathf.Clamp01(_defeatElapsed / DefeatDuration);
            if (_visualRoot != null)
                _visualRoot.localPosition = _authoredVisualLocalPosition +
                    Vector3.down * (DefeatSinkDistance * amount);
            _colorState?.LerpRestartTo(DefeatColor, amount);

            if (_defeatElapsed < DefeatDuration)
                return;

            if (_visualRoot != null)
                _visualRoot.localPosition = _authoredVisualLocalPosition;
            _colorState?.Restore();
            _defeatElapsed = 0f;
            _isDefeatPlaying = false;
            Action completed = _defeatCompleted;
            _defeatCompleted = null;
            completed?.Invoke();
        }

        private void OnDisable() => RestoreVisualState();

        private void EnsureSelectionCollider()
        {
            if (_selectionCollider == null)
                _selectionCollider = GetComponent<BoxCollider>();
            if (_selectionCollider == null)
                _selectionCollider = gameObject.AddComponent<BoxCollider>();

            _selectionCollider.isTrigger = true;
            _selectionCollider.center = SelectionCenter;
            _selectionCollider.size = SelectionSize;
        }

        private void ResolveVisualState()
        {
            _visualRoot = transform.Find("VisualRoot");
            if (_visualRoot != null)
                _authoredVisualLocalPosition = _visualRoot.localPosition;

            Transform rendererRoot = _visualRoot != null ? _visualRoot : transform;
            _colorState = new IndexedRendererColorState(rendererRoot);
            _repairEffect = GetComponent<PathfinderRepairEffectView>();
        }

        private void ClearOrdinaryFeedback()
        {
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
            _repairElapsed = 0f;
            _isRepairPlaying = false;
        }

        private void CancelRepairFeedback()
        {
            if (!_isRepairPlaying)
                return;

            _colorState?.Restore();
            _repairElapsed = 0f;
            _isRepairPlaying = false;
        }

        private void RestoreVisualState()
        {
            if (_visualRoot != null)
                _visualRoot.localPosition = _authoredVisualLocalPosition;
            _colorState?.Restore();
            _repairEffect?.ResetAndHide();
            ClearOrdinaryFeedback();
            _defeatElapsed = 0f;
            _isDefeatPlaying = false;
            _defeatCompleted = null;
        }

        private void LateUpdate() => Refresh();
    }
}
