using System;
using System.Collections.Generic;
using Bastion.Gameplay.Enemies;
using Bastion.Gameplay.Battle;
using UnityEngine;

namespace Bastion.Runtime.Enemies
{
    public sealed class EnemyView : MonoBehaviour
    {
        private const float HitDuration = 0.14f;
        private const float HitDistance = 0.12f;

        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int ColorId = Shader.PropertyToID("_Color");

        private readonly List<RendererSlotState> _rendererSlots = new List<RendererSlotState>();
        private EnemyRuntimeState _state;
        private float _worldY;
        private BattleEnemy _enemy;
        private Transform _visualRoot;
        private Vector3 _authoredVisualLocalPosition;
        private Vector3 _damageStartLocalPosition;
        private Vector3 _damagePeakLocalPosition;
        private float _damageElapsed;
        private bool _isDamagePlaying;

        internal bool IsDamagePlaying => _isDamagePlaying;

        public void Bind(EnemyRuntimeState state, float worldY)
        {
            if (state == null)
                throw new ArgumentNullException(nameof(state));
            if (float.IsNaN(worldY) || float.IsInfinity(worldY))
                throw new ArgumentOutOfRangeException(nameof(worldY));

            RestoreVisualState();
            _rendererSlots.Clear();
            _state = state;
            _enemy = null;
            _worldY = worldY;
            ResolveVisualState();
            Refresh();
        }

        public void Bind(BattleEnemy enemy, float worldY)
        {
            if (enemy == null)
                throw new ArgumentNullException(nameof(enemy));
            _enemy = enemy;
            Bind(enemy.RuntimeState, worldY);
            _enemy = enemy;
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

        public void RefreshHealth() { }

        public void PresentDamage(Vector3 recoilDirection)
        {
            Vector3 horizontalDirection = new Vector3(recoilDirection.x, 0f, recoilDirection.z);
            if (horizontalDirection.sqrMagnitude > 0f)
                horizontalDirection.Normalize();

            if (_visualRoot != null)
            {
                _damageStartLocalPosition = _visualRoot.localPosition;
                Vector3 authoredWorldPosition = transform.TransformPoint(_authoredVisualLocalPosition);
                _damagePeakLocalPosition = transform.InverseTransformPoint(
                    authoredWorldPosition + horizontalDirection * HitDistance);
            }

            for (int index = 0; index < _rendererSlots.Count; index++)
                _rendererSlots[index].CaptureRestartState();

            if (_visualRoot == null && _rendererSlots.Count == 0)
                return;

            _damageElapsed = 0f;
            _isDamagePlaying = true;
        }

        private void Update()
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
                RestoreVisualState();
                return;
            }

            if (_visualRoot != null)
            {
                _visualRoot.localPosition = _damageElapsed <= halfDuration
                    ? Vector3.Lerp(_damageStartLocalPosition, _damagePeakLocalPosition,
                        _damageElapsed / halfDuration)
                    : Vector3.Lerp(_damagePeakLocalPosition, _authoredVisualLocalPosition,
                        (_damageElapsed - halfDuration) / halfDuration);
            }

            for (int index = 0; index < _rendererSlots.Count; index++)
            {
                RendererSlotState slot = _rendererSlots[index];
                Color color = _damageElapsed <= halfDuration
                    ? Color.Lerp(slot.RestartColor, Color.white, _damageElapsed / halfDuration)
                    : Color.Lerp(Color.white, slot.OriginalColor,
                        (_damageElapsed - halfDuration) / halfDuration);
                slot.ApplyColor(color);
            }
        }

        private void OnDisable() => RestoreVisualState();

        private void LateUpdate()
        {
            Refresh();
        }

        private void ResolveVisualState()
        {
            _visualRoot = transform.Find("VisualRoot");
            if (_visualRoot != null)
                _authoredVisualLocalPosition = _visualRoot.localPosition;

            Transform rendererRoot = _visualRoot != null ? _visualRoot : transform;
            Renderer[] renderers = rendererRoot.GetComponentsInChildren<Renderer>(true);
            for (int rendererIndex = 0; rendererIndex < renderers.Length; rendererIndex++)
            {
                Renderer renderer = renderers[rendererIndex];
                Material[] sharedMaterials = renderer.sharedMaterials;
                for (int materialIndex = 0; materialIndex < sharedMaterials.Length; materialIndex++)
                {
                    Material material = sharedMaterials[materialIndex];
                    if (material == null)
                        continue;
                    int colorPropertyId = material.HasProperty(BaseColorId)
                        ? BaseColorId
                        : material.HasProperty(ColorId) ? ColorId : -1;
                    if (colorPropertyId < 0)
                        continue;
                    _rendererSlots.Add(new RendererSlotState(
                        renderer, materialIndex, colorPropertyId, material));
                }
            }
        }

        private void RestoreVisualState()
        {
            if (_visualRoot != null)
                _visualRoot.localPosition = _authoredVisualLocalPosition;
            for (int index = 0; index < _rendererSlots.Count; index++)
                _rendererSlots[index].Restore();
            _damageElapsed = 0f;
            _isDamagePlaying = false;
        }

        private sealed class RendererSlotState
        {
            private readonly Renderer _renderer;
            private readonly int _materialIndex;
            private readonly int _colorPropertyId;
            private readonly MaterialPropertyBlock _originalBlock;
            private readonly bool _originalBlockWasEmpty;
            private readonly MaterialPropertyBlock _workingBlock = new MaterialPropertyBlock();

            public RendererSlotState(
                Renderer renderer,
                int materialIndex,
                int colorPropertyId,
                Material sharedMaterial)
            {
                _renderer = renderer;
                _materialIndex = materialIndex;
                _colorPropertyId = colorPropertyId;
                _originalBlock = new MaterialPropertyBlock();
                renderer.GetPropertyBlock(_originalBlock, materialIndex);
                _originalBlockWasEmpty = _originalBlock.isEmpty;
                OriginalColor = _originalBlock.HasColor(colorPropertyId)
                    ? _originalBlock.GetColor(colorPropertyId)
                    : sharedMaterial.GetColor(colorPropertyId);
                RestartColor = OriginalColor;
            }

            public Color OriginalColor { get; }
            public Color RestartColor { get; private set; }

            public void CaptureRestartState()
            {
                if (_renderer == null)
                    return;
                _renderer.GetPropertyBlock(_workingBlock, _materialIndex);
                RestartColor = _workingBlock.HasColor(_colorPropertyId)
                    ? _workingBlock.GetColor(_colorPropertyId)
                    : OriginalColor;
            }

            public void ApplyColor(Color color)
            {
                if (_renderer == null)
                    return;
                _workingBlock.SetColor(_colorPropertyId, color);
                _renderer.SetPropertyBlock(_workingBlock, _materialIndex);
            }

            public void Restore()
            {
                if (_renderer == null)
                    return;
                _renderer.SetPropertyBlock(
                    _originalBlockWasEmpty ? null : _originalBlock, _materialIndex);
            }
        }
    }
}
