using System;
using System.Collections.Generic;

namespace Bastion.Gameplay.Levels
{
    public enum LevelIssueSeverity
    {
        Error,
        Warning
    }

    public enum LevelIssueCode
    {
        WidthOutOfRange,
        HeightOutOfRange,
        EmptyId,
        EmptyDisplayName,
        DuplicateId,
        MissingCellData,
        DuplicateCell,
        OutOfRangeCell,
        UnknownTerrain,
        MissingEntry,
        MultipleEntries,
        MissingGoal,
        MultipleGoals,
        EntryGoalConflict,
        RouteMissing,
        RouteDoesNotStartAtEntry,
        RouteDoesNotEndAtGoal,
        RouteNodeOutOfRange,
        DuplicateRouteNode,
        RouteStepNotOrthogonal,
        RouteUsesImpassableTerrain,
        WaitSegmentOutOfRange,
        DuplicateWaitSegment,
        WaitTicksNotPositive,
        EntryEndpointDoesNotExitMap,
        GoalEndpointDoesNotExitMap,
        NoDeployableGround,
        FewDeployableCells,
        RouteTooShort,
        WaitTooLong,
        HighGroundWithoutOperator,
        EmptyWaves,
        WaveStartDelayNegative,
        WaveEnemyCountNotPositive,
        WaveSpawnIntervalNotPositive,
        WaveSpawnGroupsEmpty,
        SpawnGroupEnemyKindUnknown,
        SpawnGroupEnemyCountNotPositive,
        SpawnGroupSpawnIntervalNotPositive,
        SpawnGroupDelayNegative,
        FirstSpawnGroupDelayNotZero,
        WaveEnemyCountOverflow,
        WaveTotalEnemyCountOverflow,
        FirstWaveNoRoutePreview,
        WaveScaleOutsidePortfolioRange
    }

    public enum LevelWaveField
    {
        StartDelay,
        EnemyCount,
        SpawnInterval
    }

    public enum LevelSpawnGroupField
    {
        EnemyKind,
        EnemyCount,
        SpawnInterval,
        DelayAfterPreviousGroup
    }

    public readonly struct LevelIssue : IEquatable<LevelIssue>
    {
        public LevelIssue(
            LevelIssueCode code,
            LevelIssueSeverity severity,
            string message,
            int? cellIndex = null,
            int? cellX = null,
            int? cellZ = null,
            int? segmentIndex = null,
            int? waveIndex = null,
            LevelWaveField? waveField = null,
            int? spawnGroupIndex = null,
            LevelSpawnGroupField? spawnGroupField = null)
        {
            Code = code;
            Severity = severity;
            Message = message ?? string.Empty;
            CellIndex = cellIndex;
            CellX = cellX;
            CellZ = cellZ;
            SegmentIndex = segmentIndex;
            WaveIndex = waveIndex;
            WaveField = waveField;
            SpawnGroupIndex = spawnGroupIndex;
            SpawnGroupField = spawnGroupField;
        }

        public LevelIssueCode Code { get; }
        public LevelIssueSeverity Severity { get; }
        public string Message { get; }
        public int? CellIndex { get; }
        public int? CellX { get; }
        public int? CellZ { get; }
        public int? SegmentIndex { get; }
        public int? WaveIndex { get; }
        public LevelWaveField? WaveField { get; }
        public int? SpawnGroupIndex { get; }
        public LevelSpawnGroupField? SpawnGroupField { get; }

        public bool IsError => Severity == LevelIssueSeverity.Error;
        public bool IsWarning => Severity == LevelIssueSeverity.Warning;

        public bool Equals(LevelIssue other) => Code == other.Code && Severity == other.Severity;
        public override bool Equals(object obj) => obj is LevelIssue other && Equals(other);
        public override int GetHashCode() => HashCode.Combine((int)Code, (int)Severity);
        public override string ToString() => $"{Severity} {Code}: {Message}";
    }

    public sealed class LevelValidationResult
    {
        private readonly IReadOnlyList<LevelIssue> _errors;
        private readonly IReadOnlyList<LevelIssue> _warnings;
        private readonly IReadOnlyList<LevelIssue> _all;
        private readonly IReadOnlyList<LevelIssue> _waveErrors;
        private readonly IReadOnlyList<LevelIssue> _mapErrors;

        public LevelValidationResult(
            IReadOnlyList<LevelIssue> errors,
            IReadOnlyList<LevelIssue> warnings)
        {
            _errors = errors == null
                ? Array.Empty<LevelIssue>()
                : new List<LevelIssue>(errors);
            _warnings = warnings == null
                ? Array.Empty<LevelIssue>()
                : new List<LevelIssue>(warnings);

            var all = new List<LevelIssue>(_errors.Count + _warnings.Count);
            all.AddRange(_errors);
            all.AddRange(_warnings);
            _all = all;

            var waveErrors = new List<LevelIssue>();
            var mapErrors = new List<LevelIssue>();
            foreach (LevelIssue error in _errors)
            {
                if (IsWaveIssue(error.Code))
                {
                    waveErrors.Add(error);
                }
                else
                {
                    mapErrors.Add(error);
                }
            }

            _waveErrors = waveErrors;
            _mapErrors = mapErrors;
        }

        public IReadOnlyList<LevelIssue> Errors => _errors;
        public IReadOnlyList<LevelIssue> Warnings => _warnings;
        public IReadOnlyList<LevelIssue> All => _all;
        public IReadOnlyList<LevelIssue> WaveErrors => _waveErrors;
        public IReadOnlyList<LevelIssue> MapErrors => _mapErrors;
        public bool HasErrors => _errors.Count > 0;
        public bool HasWaveErrors => _waveErrors.Count > 0;
        public bool HasMapErrors => _mapErrors.Count > 0;
        public bool IsValid => _errors.Count == 0;

        public static bool IsWaveIssue(LevelIssueCode code)
        {
            switch (code)
            {
                case LevelIssueCode.EmptyWaves:
                case LevelIssueCode.WaveStartDelayNegative:
                case LevelIssueCode.WaveEnemyCountNotPositive:
                case LevelIssueCode.WaveSpawnIntervalNotPositive:
                case LevelIssueCode.WaveSpawnGroupsEmpty:
                case LevelIssueCode.SpawnGroupEnemyKindUnknown:
                case LevelIssueCode.SpawnGroupEnemyCountNotPositive:
                case LevelIssueCode.SpawnGroupSpawnIntervalNotPositive:
                case LevelIssueCode.SpawnGroupDelayNegative:
                case LevelIssueCode.FirstSpawnGroupDelayNotZero:
                case LevelIssueCode.WaveEnemyCountOverflow:
                case LevelIssueCode.WaveTotalEnemyCountOverflow:
                    return true;
                default:
                    return false;
            }
        }
    }
}
