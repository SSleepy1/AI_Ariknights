using System;
using System.Collections.Generic;
using Bastion.Core.Math;
using Bastion.Gameplay.Battle;
using Bastion.Gameplay.Pathing;
using UnityEngine;

namespace Bastion.Runtime.Battle
{
    public sealed class RouteTelegraphView : MonoBehaviour
    {
        private const float DrawEndProgress = 0.70f;
        private const float HoldEndProgress = 0.85f;
        private const float DefaultPulseLength = 1.35f;
        private const float MinimumBaseYOffset = 0.20f;
        private const float MinimumPulseOffsetGap = 0.02f;

        private static readonly Color BaseColor = new Color(0.48f, 0.035f, 0.02f, 0.48f);
        private static readonly Color PulseColor = new Color(1f, 0.34f, 0.055f, 0.96f);
        private static readonly Quaternion GroundLineRotation = Quaternion.Euler(90f, 0f, 0f);

        [SerializeField] private LineRenderer baseLineRenderer;
        [SerializeField] private LineRenderer pulseLineRenderer;
        [SerializeField] private float baseYOffset = 0.14f;
        [SerializeField] private float pulseYOffset = 0.18f;
        [SerializeField] private float pulseLength = DefaultPulseLength;

        private readonly List<Vector3> _pulsePoints = new List<Vector3>(8);
        private BattleSession _session;
        private BattleRunner _runner;
        private Vector3[] _cachedPoints;
        private float[] _cumulativeDistances;
        private float _totalDistance;
        private float _normalizedProgress;
        private WavePhase _observedPhase;
        private int _observedWaveIndex;
        private bool _hasObservedPhase;

        public bool IsConfigured =>
            baseLineRenderer != null &&
            pulseLineRenderer != null &&
            baseLineRenderer != pulseLineRenderer;

        internal float NormalizedProgress => _normalizedProgress;

        internal bool IsVisible =>
            (baseLineRenderer != null && baseLineRenderer.enabled) ||
            (pulseLineRenderer != null && pulseLineRenderer.enabled);

        public void Bind(BattleSession session, BattleRunner runner)
        {
            _session = session ?? throw new ArgumentNullException(nameof(session));
            _runner = runner ?? throw new ArgumentNullException(nameof(runner));
            ConfigureGroundLines();
            ResetPresentation();
        }

        public void Unbind()
        {
            _session = null;
            _runner = null;
            ResetPresentation();
        }

        private void Update() => AdvancePresentation(Time.unscaledDeltaTime);

        internal void AdvancePresentation(float _)
        {
            if (!IsConfigured || _session == null || _runner == null)
            {
                Hide();
                return;
            }

            WavePhase phase = _session.State.WavePhase;
            if (phase == WavePhase.Active || phase == WavePhase.Completed ||
                _session.State.Outcome != BattleOutcome.Running)
            {
                _normalizedProgress = 0f;
                _hasObservedPhase = false;
                Hide();
                return;
            }

            if (phase != WavePhase.Preparing && phase != WavePhase.Resting)
            {
                Hide();
                return;
            }

            if (!_hasObservedPhase || _observedPhase != phase ||
                _observedWaveIndex != _session.State.CurrentWaveIndex)
            {
                _observedPhase = phase;
                _observedWaveIndex = _session.State.CurrentWaveIndex;
                _hasObservedPhase = true;
                _normalizedProgress = 0f;
                BuildPointCache();
            }

            int phaseDurationTicks = phase == WavePhase.Preparing
                ? _session.Rules.InitialPreparationTicks
                : _session.Rules.InterWaveRestTicks;
            int remainingTicks = Mathf.Clamp(
                _session.State.RemainingPhaseTicks, 0, phaseDurationTicks);
            _normalizedProgress = phaseDurationTicks > 0
                ? 1f - remainingTicks / (float)phaseDurationTicks
                : 1f;
            DrawCurrentProgress();
        }

        private void DrawCurrentProgress()
        {
            if (!IsConfigured || _cachedPoints == null || _cachedPoints.Length < 2)
            {
                Hide();
                return;
            }

            float fade = GetFade(_normalizedProgress);
            DrawBase(fade);

            float pulseProgress = Mathf.Clamp01(_normalizedProgress / DrawEndProgress);
            float pulseEndDistance = pulseProgress * _totalDistance;
            float configuredLength = pulseLength > 0f ? pulseLength : DefaultPulseLength;
            float pulseStartDistance = Mathf.Max(0f, pulseEndDistance - configuredLength);
            DrawPulse(pulseStartDistance, pulseEndDistance, fade);
        }

        private void DrawBase(float fade)
        {
            baseLineRenderer.positionCount = _cachedPoints.Length;
            for (int index = 0; index < _cachedPoints.Length; index++)
            {
                Vector3 point = _cachedPoints[index];
                point.y = baseYOffset;
                baseLineRenderer.SetPosition(index, point);
            }

            ApplyColor(baseLineRenderer, BaseColor, fade);
            baseLineRenderer.enabled = fade > 0f;
        }

        private void DrawPulse(float startDistance, float endDistance, float fade)
        {
            BuildSegmentPoints(startDistance, endDistance, pulseYOffset, _pulsePoints);
            pulseLineRenderer.positionCount = _pulsePoints.Count;
            for (int index = 0; index < _pulsePoints.Count; index++)
                pulseLineRenderer.SetPosition(index, _pulsePoints[index]);

            ApplyColor(pulseLineRenderer, PulseColor, fade);
            pulseLineRenderer.enabled = fade > 0f && _pulsePoints.Count >= 2 &&
                                        endDistance > startDistance;
        }

        private void BuildSegmentPoints(float startDistance, float endDistance,
            float yOffset, List<Vector3> points)
        {
            points.Clear();
            if (_cachedPoints == null || _cachedPoints.Length < 2 ||
                endDistance <= startDistance)
                return;

            float clampedStart = Mathf.Clamp(startDistance, 0f, _totalDistance);
            float clampedEnd = Mathf.Clamp(endDistance, clampedStart, _totalDistance);
            points.Add(GetPointAtDistance(clampedStart, yOffset));

            for (int index = 1; index < _cachedPoints.Length - 1; index++)
            {
                float nodeDistance = _cumulativeDistances[index - 1];
                if (nodeDistance > clampedStart && nodeDistance < clampedEnd)
                {
                    Vector3 node = _cachedPoints[index];
                    node.y = yOffset;
                    points.Add(node);
                }
            }

            Vector3 end = GetPointAtDistance(clampedEnd, yOffset);
            if (points.Count == 0 || points[points.Count - 1] != end)
                points.Add(end);
        }

        private Vector3 GetPointAtDistance(float distance, float yOffset)
        {
            if (distance <= 0f)
            {
                Vector3 first = _cachedPoints[0];
                first.y = yOffset;
                return first;
            }

            for (int index = 1; index < _cachedPoints.Length; index++)
            {
                float segmentEnd = _cumulativeDistances[index - 1];
                if (distance > segmentEnd)
                    continue;

                float segmentStart = index >= 2
                    ? _cumulativeDistances[index - 2]
                    : 0f;
                float segmentLength = segmentEnd - segmentStart;
                float t = segmentLength <= 0f
                    ? 0f
                    : Mathf.Clamp01((distance - segmentStart) / segmentLength);
                Vector3 point = Vector3.Lerp(_cachedPoints[index - 1], _cachedPoints[index], t);
                point.y = yOffset;
                return point;
            }

            Vector3 last = _cachedPoints[_cachedPoints.Length - 1];
            last.y = yOffset;
            return last;
        }

        private static float GetFade(float progress)
        {
            if (progress < HoldEndProgress)
                return 1f;

            return 1f - Mathf.Clamp01((progress - HoldEndProgress) /
                                      (1f - HoldEndProgress));
        }

        private static void ApplyColor(LineRenderer renderer, Color baseColor, float fade)
        {
            Color color = baseColor;
            color.a *= Mathf.Clamp01(fade);
            renderer.startColor = color;
            renderer.endColor = color;
        }

        private void ConfigureGroundLines()
        {
            ConfigureGroundLine(baseLineRenderer);
            ConfigureGroundLine(pulseLineRenderer);
            baseYOffset = Mathf.Max(baseYOffset, MinimumBaseYOffset);
            pulseYOffset = Mathf.Max(pulseYOffset, baseYOffset + MinimumPulseOffsetGap);
        }

        private static void ConfigureGroundLine(LineRenderer line)
        {
            if (line == null)
                return;

            line.alignment = LineAlignment.TransformZ;
            // The generated ribbon faces opposite Transform.forward with back-face culling.
            line.transform.localRotation = GroundLineRotation;
        }

        private void BuildPointCache()
        {
            BattlePath path = _session.Rules.Path;
            var unique = new List<Vector3>(path.NodeCount);
            for (int index = 0; index < path.NodeCount; index++)
            {
                Float2 position = path[index].Position;
                Vector3 point = new Vector3(position.X, 0f, position.Y);
                if (unique.Count > 0 && unique[unique.Count - 1] == point)
                    continue;
                unique.Add(point);
            }

            _cachedPoints = unique.ToArray();
            _cumulativeDistances = new float[Math.Max(0, _cachedPoints.Length - 1)];
            _totalDistance = 0f;
            for (int index = 0; index < _cumulativeDistances.Length; index++)
            {
                _totalDistance += Vector3.Distance(_cachedPoints[index], _cachedPoints[index + 1]);
                _cumulativeDistances[index] = _totalDistance;
            }
        }

        private void ResetPresentation()
        {
            _normalizedProgress = 0f;
            _hasObservedPhase = false;
            _cachedPoints = null;
            _cumulativeDistances = null;
            _pulsePoints.Clear();
            _totalDistance = 0f;
            Hide();
        }

        private void Hide()
        {
            HideLine(baseLineRenderer);
            HideLine(pulseLineRenderer);
        }

        private static void HideLine(LineRenderer renderer)
        {
            if (renderer == null)
                return;

            renderer.positionCount = 0;
            renderer.enabled = false;
        }

        private void OnDisable() => ResetPresentation();
    }
}
