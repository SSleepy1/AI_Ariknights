using System;
using System.Collections.Generic;
using Bastion.Core.Math;
using Bastion.Core.Time;
using Bastion.Gameplay.Battle;
using Bastion.Gameplay.Pathing;
using UnityEngine;

namespace Bastion.Runtime.Battle
{
    public sealed class RouteTelegraphView : MonoBehaviour
    {
        [SerializeField] private LineRenderer lineRenderer;
        [SerializeField] private float yOffset = 0.12f;

        private readonly Color _baseStartColor = new Color(1f, 0.24f, 0.08f, 0.9f);
        private readonly Color _baseEndColor = new Color(1f, 0.24f, 0.08f, 0.9f);
        private BattleSession _session;
        private BattleRunner _runner;
        private Vector3[] _cachedPoints;
        private float[] _cumulativeDistances;
        private float _totalDistance;
        private float _normalizedProgress;
        private WavePhase _observedPhase;
        private int _observedWaveIndex;
        private bool _hasObservedPhase;

        public bool IsConfigured => lineRenderer != null;
        internal float NormalizedProgress => _normalizedProgress;
        internal bool IsVisible => lineRenderer != null && lineRenderer.enabled;

        public void Bind(BattleSession session, BattleRunner runner)
        {
            _session = session ?? throw new ArgumentNullException(nameof(session));
            _runner = runner ?? throw new ArgumentNullException(nameof(runner));
            ResetPresentation();
        }

        public void Unbind()
        {
            _session = null;
            _runner = null;
            ResetPresentation();
        }

        private void Update() => AdvancePresentation(Time.unscaledDeltaTime);

        internal void AdvancePresentation(float unscaledDeltaTime)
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

            if (_runner.IsPaused)
            {
                DrawCurrentProgress();
                return;
            }

            int phaseDurationTicks = phase == WavePhase.Preparing
                ? _session.Rules.InitialPreparationTicks
                : _session.Rules.InterWaveRestTicks;
            float phaseDurationSeconds = phaseDurationTicks / 30f;
            float scaleMultiplier = GetScaleMultiplier(_runner.CurrentScale);
            _normalizedProgress = Mathf.Clamp01(_normalizedProgress +
                unscaledDeltaTime * scaleMultiplier / phaseDurationSeconds);
            DrawCurrentProgress();
        }

        private void DrawCurrentProgress()
        {
            if (!IsConfigured || _cachedPoints == null || _cachedPoints.Length < 2)
            {
                Hide();
                return;
            }

            float drawDistance;
            float alpha;
            if (_normalizedProgress < 0.70f)
            {
                drawDistance = Mathf.Clamp01(_normalizedProgress / 0.70f) * _totalDistance;
                alpha = 1f;
            }
            else if (_normalizedProgress < 0.85f)
            {
                drawDistance = _totalDistance;
                alpha = 1f;
            }
            else
            {
                drawDistance = _totalDistance;
                alpha = 1f - (_normalizedProgress - 0.85f) / 0.15f;
            }

            List<Vector3> visiblePoints = BuildVisiblePoints(drawDistance);
            lineRenderer.positionCount = visiblePoints.Count;
            lineRenderer.SetPositions(visiblePoints.ToArray());
            lineRenderer.startColor = new Color(_baseStartColor.r, _baseStartColor.g,
                _baseStartColor.b, _baseStartColor.a * Mathf.Clamp01(alpha));
            lineRenderer.endColor = new Color(_baseEndColor.r, _baseEndColor.g,
                _baseEndColor.b, _baseEndColor.a * Mathf.Clamp01(alpha));
            lineRenderer.enabled = visiblePoints.Count >= 2;
        }

        private List<Vector3> BuildVisiblePoints(float drawDistance)
        {
            var points = new List<Vector3> { _cachedPoints[0] };
            for (int index = 1; index < _cachedPoints.Length; index++)
            {
                float segmentDistance = _cumulativeDistances[index - 1];
                if (segmentDistance >= drawDistance)
                {
                    float startDistance = index >= 2
                        ? _cumulativeDistances[index - 2]
                        : 0f;
                    float remaining = drawDistance - startDistance;
                    float t = segmentDistance <= startDistance
                        ? 0f
                        : Mathf.Clamp01(remaining / (segmentDistance - startDistance));
                    points.Add(Vector3.Lerp(_cachedPoints[index - 1], _cachedPoints[index], t));
                    break;
                }

                points.Add(_cachedPoints[index]);
            }

            return points;
        }

        private void BuildPointCache()
        {
            BattlePath path = _session.Rules.Path;
            var unique = new List<Vector3>();
            for (int index = 0; index < path.NodeCount; index++)
            {
                Float2 position = path[index].Position;
                Vector3 point = new Vector3(position.X, yOffset, position.Y);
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
            _totalDistance = 0f;
            Hide();
        }

        private void Hide()
        {
            if (lineRenderer != null)
            {
                lineRenderer.positionCount = 0;
                lineRenderer.enabled = false;
            }
        }

        private static float GetScaleMultiplier(BattleTimeScale scale)
        {
            switch (scale)
            {
                case BattleTimeScale.Tactical: return 0.5f;
                case BattleTimeScale.Normal: return 1f;
                case BattleTimeScale.Fast: return 2f;
                default: return 1f;
            }
        }

        private void OnDisable() => ResetPresentation();
    }
}
