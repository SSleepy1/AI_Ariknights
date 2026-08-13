using System;
using Bastion.Core.Time;
using Bastion.Gameplay.Battle;
using Bastion.Runtime.Battle;
using UnityEngine;

namespace Bastion.Runtime.Enemies
{
    public sealed class PathfinderRepairEffectView : MonoBehaviour
    {
        private const int MarkerCount = 3;
        private const int StrokesPerMarker = 2;
        private const float CycleDuration = 1f;
        private const float MarkerStartY = 0.15f;
        private const float MarkerTravelY = 1.1f;
        private const float OuterRingWidth = 0.055f;
        private const float InnerRingWidth = 0.035f;
        private static readonly Color RepairColor = new Color(0.2f, 1f, 0.72f, 0.9f);

        [SerializeField] private Transform repairEffectRoot;
        [SerializeField] private LineRenderer outerRing;
        [SerializeField] private LineRenderer innerRing;
        [SerializeField] private Transform[] markerRoots = new Transform[MarkerCount];
        [SerializeField] private LineRenderer[] markerStrokes =
            new LineRenderer[MarkerCount * StrokesPerMarker];

        private PathfinderRuntimeState _state;
        private BattleRunner _runner;
        private float _animationTime;
        private bool _isVisible;

        public bool IsConfigured =>
            repairEffectRoot != null &&
            repairEffectRoot.parent == transform &&
            outerRing != null &&
            outerRing.transform.parent == repairEffectRoot &&
            innerRing != null &&
            innerRing.transform.parent == repairEffectRoot &&
            outerRing != innerRing &&
            markerRoots != null &&
            markerRoots.Length == MarkerCount &&
            markerStrokes != null &&
            markerStrokes.Length == MarkerCount * StrokesPerMarker &&
            AllReferencesAssigned() &&
            AllReferencesHaveExpectedHierarchy() &&
            AllReferencesAreUnique();

        internal bool IsVisible => _isVisible;
        internal float AnimationTime => _animationTime;

        internal void Refresh() => RefreshVisibility();

        internal void Bind(PathfinderRuntimeState state, BattleRunner runner)
        {
            ResetAndHide();
            _state = state ?? throw new ArgumentNullException(nameof(state));
            _runner = runner;
            RefreshVisibility();
        }

        internal void ResetAndHide()
        {
            _state = null;
            _runner = null;
            _animationTime = 0f;
            SetVisible(false);
        }

        internal static float GetAnimationDelta(
            float unscaledDeltaTime, bool paused, BattleTimeScale scale)
        {
            if (float.IsNaN(unscaledDeltaTime) ||
                float.IsInfinity(unscaledDeltaTime) ||
                unscaledDeltaTime < 0f)
            {
                throw new ArgumentOutOfRangeException(nameof(unscaledDeltaTime));
            }

            if (paused)
                return 0f;

            float multiplier = scale switch
            {
                BattleTimeScale.Tactical => 0.5f,
                BattleTimeScale.Normal => 1f,
                BattleTimeScale.Fast => 2f,
                _ => throw new ArgumentOutOfRangeException(nameof(scale), scale, null)
            };
            return unscaledDeltaTime * multiplier;
        }

        private void Update()
        {
            RefreshVisibility();
            if (!_isVisible)
                return;

            bool hasClock = _runner != null &&
                _runner.IsInitialized &&
                !_runner.IsFaulted;
            bool paused = hasClock && _runner.IsPaused;
            BattleTimeScale scale = hasClock
                ? _runner.CurrentScale
                : BattleTimeScale.Normal;
            float delta = GetAnimationDelta(Time.unscaledDeltaTime, paused, scale);
            if (delta <= 0f)
                return;

            _animationTime = Mathf.Repeat(_animationTime + delta, CycleDuration);
            UpdateRings();
            UpdateMarkers();
        }

        private void RefreshVisibility()
        {
            bool shouldShow = IsConfigured &&
                _state != null &&
                _state.IsDeployed &&
                !_state.IsDefeated &&
                _state.Skill.Lifecycle == SkillLifecycleState.Active;
            SetVisible(shouldShow);
        }

        private void SetVisible(bool visible)
        {
            _isVisible = visible && IsConfigured;
            if (repairEffectRoot != null &&
                repairEffectRoot.gameObject.activeSelf != _isVisible)
            {
                repairEffectRoot.gameObject.SetActive(_isVisible);
            }

            if (!_isVisible)
                _animationTime = 0f;
        }

        private void UpdateRings()
        {
            float pulse = 0.5f + 0.5f *
                Mathf.Sin(_animationTime * Mathf.PI * 2f);
            outerRing.widthMultiplier = OuterRingWidth * Mathf.Lerp(0.9f, 1.2f, pulse);
            innerRing.widthMultiplier = InnerRingWidth * Mathf.Lerp(0.9f, 1.15f, pulse);
            Color ringColor = RepairColor;
            ringColor.a = Mathf.Lerp(0.55f, 0.9f, pulse);
            outerRing.startColor = ringColor;
            outerRing.endColor = ringColor;
            ringColor.a *= 0.78f;
            innerRing.startColor = ringColor;
            innerRing.endColor = ringColor;
        }

        private void UpdateMarkers()
        {
            for (int markerIndex = 0; markerIndex < MarkerCount; markerIndex++)
            {
                float phase = Mathf.Repeat(
                    _animationTime / CycleDuration + markerIndex / (float)MarkerCount, 1f);
                Vector3 position = markerRoots[markerIndex].localPosition;
                position.y = MarkerStartY + MarkerTravelY * phase;
                markerRoots[markerIndex].localPosition = position;

                float alpha = Mathf.Sin(phase * Mathf.PI);
                Color color = RepairColor;
                color.a = alpha * 0.9f;
                int firstStroke = markerIndex * StrokesPerMarker;
                for (int strokeOffset = 0;
                     strokeOffset < StrokesPerMarker;
                     strokeOffset++)
                {
                    LineRenderer stroke = markerStrokes[firstStroke + strokeOffset];
                    stroke.startColor = color;
                    stroke.endColor = color;
                }
            }
        }

        private bool AllReferencesAssigned()
        {
            for (int index = 0; index < markerRoots.Length; index++)
            {
                if (markerRoots[index] == null)
                    return false;
            }

            for (int index = 0; index < markerStrokes.Length; index++)
            {
                if (markerStrokes[index] == null)
                    return false;
            }

            return true;
        }

        private bool AllReferencesHaveExpectedHierarchy()
        {
            for (int markerIndex = 0; markerIndex < markerRoots.Length; markerIndex++)
            {
                Transform markerRoot = markerRoots[markerIndex];
                if (markerRoot.parent != repairEffectRoot)
                    return false;

                int firstStroke = markerIndex * StrokesPerMarker;
                for (int strokeOffset = 0;
                     strokeOffset < StrokesPerMarker;
                     strokeOffset++)
                {
                    if (markerStrokes[firstStroke + strokeOffset].transform.parent != markerRoot)
                        return false;
                }
            }

            return true;
        }

        private bool AllReferencesAreUnique()
        {
            for (int markerIndex = 0; markerIndex < markerRoots.Length; markerIndex++)
            {
                for (int otherIndex = markerIndex + 1;
                     otherIndex < markerRoots.Length;
                     otherIndex++)
                {
                    if (markerRoots[markerIndex] == markerRoots[otherIndex])
                        return false;
                }
            }

            for (int strokeIndex = 0; strokeIndex < markerStrokes.Length; strokeIndex++)
            {
                LineRenderer stroke = markerStrokes[strokeIndex];
                if (stroke == outerRing || stroke == innerRing)
                    return false;

                for (int otherIndex = strokeIndex + 1;
                     otherIndex < markerStrokes.Length;
                     otherIndex++)
                {
                    if (stroke == markerStrokes[otherIndex])
                        return false;
                }
            }

            return true;
        }

        private void OnDisable() => ResetAndHide();
    }
}
