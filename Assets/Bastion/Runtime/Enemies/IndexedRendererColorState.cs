using System;
using System.Collections.Generic;
using UnityEngine;

namespace Bastion.Runtime.Enemies
{
    internal sealed class IndexedRendererColorState
    {
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int ColorId = Shader.PropertyToID("_Color");

        private readonly List<Slot> _slots = new List<Slot>();

        public IndexedRendererColorState(Transform rendererRoot)
        {
            if (rendererRoot == null)
                throw new ArgumentNullException(nameof(rendererRoot));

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
                    if (colorPropertyId >= 0)
                        _slots.Add(new Slot(renderer, materialIndex, colorPropertyId, material));
                }
            }
        }

        public bool HasSlots => _slots.Count > 0;

        public void CaptureRestartState()
        {
            for (int index = 0; index < _slots.Count; index++)
                _slots[index].CaptureRestartState();
        }

        public void LerpRestartTo(Color target, float amount)
        {
            for (int index = 0; index < _slots.Count; index++)
                _slots[index].ApplyColor(Color.Lerp(_slots[index].RestartColor, target, amount));
        }

        public void LerpTargetToOriginal(Color target, float amount)
        {
            for (int index = 0; index < _slots.Count; index++)
                _slots[index].ApplyColor(Color.Lerp(target, _slots[index].OriginalColor, amount));
        }

        public void Restore()
        {
            for (int index = 0; index < _slots.Count; index++)
                _slots[index].Restore();
        }

        private sealed class Slot
        {
            private readonly Renderer _renderer;
            private readonly int _materialIndex;
            private readonly int _colorPropertyId;
            private readonly MaterialPropertyBlock _originalBlock;
            private readonly bool _originalBlockWasEmpty;
            private readonly MaterialPropertyBlock _workingBlock = new MaterialPropertyBlock();

            public Slot(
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

                _workingBlock.Clear();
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
