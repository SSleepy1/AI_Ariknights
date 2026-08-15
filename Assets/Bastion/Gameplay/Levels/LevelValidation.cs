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
        HighGroundWithoutOperator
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
            int? segmentIndex = null)
        {
            Code = code;
            Severity = severity;
            Message = message ?? string.Empty;
            CellIndex = cellIndex;
            CellX = cellX;
            CellZ = cellZ;
            SegmentIndex = segmentIndex;
        }

        public LevelIssueCode Code { get; }
        public LevelIssueSeverity Severity { get; }
        public string Message { get; }
        public int? CellIndex { get; }
        public int? CellX { get; }
        public int? CellZ { get; }
        public int? SegmentIndex { get; }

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
        }

        public IReadOnlyList<LevelIssue> Errors => _errors;
        public IReadOnlyList<LevelIssue> Warnings => _warnings;
        public IReadOnlyList<LevelIssue> All => _all;
        public bool HasErrors => _errors.Count > 0;
        public bool IsValid => _errors.Count == 0;
    }
}
