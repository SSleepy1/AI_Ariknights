using System;
using System.Collections.Generic;
using Bastion.Core.Grid;
using Bastion.Core.Math;
using Bastion.Gameplay.Enemies;

namespace Bastion.Gameplay.Levels
{
    public static class LevelDefinitionValidator
    {
        public const int FewDeployableCellsThreshold = 4;
        public const int RouteTooShortInteriorCellThreshold = 3;
        public const int WaitTooLongTickThreshold = 300;
        public const int WaveCountScaleWarningThreshold = 12;
        public const int WaveDelayScaleWarningThreshold = 900;

        public static LevelValidationResult Validate(
            LevelDefinitionData data,
            IReadOnlyCollection<string> existingIds)
        {
            if (data == null) throw new ArgumentNullException(nameof(data));

            var errors = new List<LevelIssue>();
            var warnings = new List<LevelIssue>();
            var ids = existingIds ?? Array.Empty<string>();

            ValidateIdentity(data, ids, errors);
            bool sizeValid = ValidateSize(data, errors);

            LevelTerrain[,] terrain = null;
            if (sizeValid)
            {
                terrain = new LevelTerrain[data.Width, data.Height];
                ValidateCells(data, terrain, errors);
            }

            GridCoord? entry = null;
            GridCoord? goal = null;
            if (terrain != null)
            {
                ValidateEntryAndGoal(data, terrain, errors, out entry, out goal);
                ValidateDeployability(data, terrain, errors, warnings);
            }

            ValidateRoute(data, sizeValid, terrain, entry, goal, errors, warnings);
            ValidateWaits(data, errors, warnings);
            ValidateEndpoints(data, sizeValid, errors);
            ValidateWaves(data, errors, warnings);

            return new LevelValidationResult(errors, warnings);
        }

        private static void ValidateIdentity(
            LevelDefinitionData data, IReadOnlyCollection<string> existingIds, List<LevelIssue> errors)
        {
            if (string.IsNullOrWhiteSpace(data.Id))
            {
                errors.Add(new LevelIssue(LevelIssueCode.EmptyId, LevelIssueSeverity.Error,
                    "资产 ID 不能为空。"));
            }
            else if (ContainsId(existingIds, data.Id))
            {
                errors.Add(new LevelIssue(LevelIssueCode.DuplicateId, LevelIssueSeverity.Error,
                    $"资产 ID “{data.Id}” 已存在，请使用唯一 ID。"));
            }

            if (string.IsNullOrWhiteSpace(data.DisplayName))
            {
                errors.Add(new LevelIssue(LevelIssueCode.EmptyDisplayName, LevelIssueSeverity.Error,
                    "显示名称不能为空。"));
            }
        }

        private static bool ContainsId(IReadOnlyCollection<string> existingIds, string id)
        {
            foreach (string existing in existingIds)
            {
                if (string.Equals(existing, id, StringComparison.Ordinal)) return true;
            }

            return false;
        }

        private static bool ValidateSize(LevelDefinitionData data, List<LevelIssue> errors)
        {
            bool valid = true;
            if (data.Width < BattleGridGeometry.MinimumWidth ||
                data.Width > BattleGridGeometry.MaximumWidth)
            {
                errors.Add(new LevelIssue(LevelIssueCode.WidthOutOfRange, LevelIssueSeverity.Error,
                    $"宽度 {data.Width} 超出 {BattleGridGeometry.MinimumWidth}-{BattleGridGeometry.MaximumWidth} 列范围。"));
                valid = false;
            }

            if (data.Height < BattleGridGeometry.MinimumHeight ||
                data.Height > BattleGridGeometry.MaximumHeight)
            {
                errors.Add(new LevelIssue(LevelIssueCode.HeightOutOfRange, LevelIssueSeverity.Error,
                    $"高度 {data.Height} 超出 {BattleGridGeometry.MinimumHeight}-{BattleGridGeometry.MaximumHeight} 行范围。"));
                valid = false;
            }

            return valid;
        }

        private static void ValidateCells(
            LevelDefinitionData data, LevelTerrain[,] terrain, List<LevelIssue> errors)
        {
            var seen = new bool[data.Width, data.Height];
            for (int i = 0; i < data.Cells.Count; i++)
            {
                LevelCellData cell = data.Cells[i];
                if (!Enum.IsDefined(typeof(LevelTerrain), cell.Terrain))
                {
                    errors.Add(new LevelIssue(LevelIssueCode.UnknownTerrain, LevelIssueSeverity.Error,
                        $"第 {i} 条格子数据使用了未知地形类型。",
                        cellIndex: i, cellX: cell.X, cellZ: cell.Z));
                    continue;
                }

                if (cell.X < 0 || cell.X >= data.Width || cell.Z < 0 || cell.Z >= data.Height)
                {
                    errors.Add(new LevelIssue(LevelIssueCode.OutOfRangeCell, LevelIssueSeverity.Error,
                        $"格子 ({cell.X}, {cell.Z}) 超出地图范围。",
                        cellIndex: i, cellX: cell.X, cellZ: cell.Z));
                    continue;
                }

                if (seen[cell.X, cell.Z])
                {
                    errors.Add(new LevelIssue(LevelIssueCode.DuplicateCell, LevelIssueSeverity.Error,
                        $"格子 ({cell.X}, {cell.Z}) 在配置中重复出现。",
                        cellIndex: i, cellX: cell.X, cellZ: cell.Z));
                    continue;
                }

                seen[cell.X, cell.Z] = true;
                terrain[cell.X, cell.Z] = cell.Terrain;
            }

            int covered = 0;
            foreach (bool present in seen)
            {
                if (present) covered++;
            }

            if (covered != data.Width * data.Height)
            {
                errors.Add(new LevelIssue(LevelIssueCode.MissingCellData, LevelIssueSeverity.Error,
                    $"地图缺少完整格子数据：需要 {data.Width * data.Height} 条，实际只有 {covered} 条有效记录。"));
            }
        }

        private static void ValidateEntryAndGoal(
            LevelDefinitionData data,
            LevelTerrain[,] terrain,
            List<LevelIssue> errors,
            out GridCoord? entry,
            out GridCoord? goal)
        {
            var entries = new List<GridCoord>();
            var goals = new List<GridCoord>();
            for (int z = 0; z < data.Height; z++)
            {
                for (int x = 0; x < data.Width; x++)
                {
                    if (terrain[x, z] == LevelTerrain.Entry) entries.Add(new GridCoord(x, z));
                    if (terrain[x, z] == LevelTerrain.Goal) goals.Add(new GridCoord(x, z));
                }
            }

            if (entries.Count == 0)
            {
                errors.Add(new LevelIssue(LevelIssueCode.MissingEntry, LevelIssueSeverity.Error,
                    "地图缺少出生点：请用出生点画笔设置一个入口。"));
            }
            else if (entries.Count > 1)
            {
                foreach (GridCoord cell in entries)
                {
                    errors.Add(new LevelIssue(LevelIssueCode.MultipleEntries, LevelIssueSeverity.Error,
                        "地图只能有一个出生点。", cellX: cell.X, cellZ: cell.Z));
                }
            }

            if (goals.Count == 0)
            {
                errors.Add(new LevelIssue(LevelIssueCode.MissingGoal, LevelIssueSeverity.Error,
                    "地图缺少终点：请用终点画笔设置一个目标。"));
            }
            else if (goals.Count > 1)
            {
                foreach (GridCoord cell in goals)
                {
                    errors.Add(new LevelIssue(LevelIssueCode.MultipleGoals, LevelIssueSeverity.Error,
                        "地图只能有一个终点。", cellX: cell.X, cellZ: cell.Z));
                }
            }

            entry = entries.Count == 1 ? entries[0] : (GridCoord?)null;
            goal = goals.Count == 1 ? goals[0] : (GridCoord?)null;
        }

        private static void ValidateDeployability(
            LevelDefinitionData data,
            LevelTerrain[,] terrain,
            List<LevelIssue> errors,
            List<LevelIssue> warnings)
        {
            int deployable = 0;
            bool hasHighGround = false;
            for (int z = 0; z < data.Height; z++)
            {
                for (int x = 0; x < data.Width; x++)
                {
                    if (terrain[x, z] == LevelTerrain.Ground) deployable++;
                    if (terrain[x, z] == LevelTerrain.HighGround) hasHighGround = true;
                }
            }

            if (deployable == 0)
            {
                errors.Add(new LevelIssue(LevelIssueCode.NoDeployableGround, LevelIssueSeverity.Error,
                    "没有任何普通地面或路线格可供 Pathfinder 部署。"));
            }
            else if (deployable < FewDeployableCellsThreshold)
            {
                warnings.Add(new LevelIssue(LevelIssueCode.FewDeployableCells, LevelIssueSeverity.Warning,
                    $"可部署格数量过少：只有 {deployable} 个普通地面格。"));
            }

            if (hasHighGround)
            {
                warnings.Add(new LevelIssue(LevelIssueCode.HighGroundWithoutOperator, LevelIssueSeverity.Warning,
                    "地图包含高台，但当前编队没有可部署在高台的干员；高台暂只保留地形信息。"));
            }
        }

        private static void ValidateRoute(
            LevelDefinitionData data,
            bool sizeValid,
            LevelTerrain[,] terrain,
            GridCoord? entry,
            GridCoord? goal,
            List<LevelIssue> errors,
            List<LevelIssue> warnings)
        {
            IReadOnlyList<GridCoord> route = data.Route;
            if (route.Count == 0)
            {
                errors.Add(new LevelIssue(LevelIssueCode.RouteMissing, LevelIssueSeverity.Error,
                    "路线为空：请从出生点开始依次绘制路线直到终点。"));
                return;
            }

            if (route[0] == route[route.Count - 1])
            {
                errors.Add(new LevelIssue(LevelIssueCode.EntryGoalConflict, LevelIssueSeverity.Error,
                    "路线起点与终点不能是同一个格子。",
                    cellX: route[0].X, cellZ: route[0].Z));
            }

            if (entry.HasValue && route[0] != entry.Value)
            {
                errors.Add(new LevelIssue(LevelIssueCode.RouteDoesNotStartAtEntry, LevelIssueSeverity.Error,
                    "路线必须从出生点格子开始。", cellX: route[0].X, cellZ: route[0].Z));
            }

            if (goal.HasValue && route[route.Count - 1] != goal.Value)
            {
                GridCoord last = route[route.Count - 1];
                errors.Add(new LevelIssue(LevelIssueCode.RouteDoesNotEndAtGoal, LevelIssueSeverity.Error,
                    "路线必须在终点格子结束。", cellX: last.X, cellZ: last.Z));
            }

            if (!sizeValid)
            {
                return;
            }

            var geometry = new BattleGridGeometry(data.Width, data.Height);
            var seen = new bool[geometry.CellCount];
            for (int i = 0; i < route.Count; i++)
            {
                GridCoord node = route[i];
                if (!geometry.IsValidCell(node))
                {
                    errors.Add(new LevelIssue(LevelIssueCode.RouteNodeOutOfRange, LevelIssueSeverity.Error,
                        $"路线节点 ({node.X}, {node.Z}) 超出地图范围。",
                        cellX: node.X, cellZ: node.Z));
                    continue;
                }

                int cellIndex = geometry.GetCellIndex(node);
                if (seen[cellIndex])
                {
                    errors.Add(new LevelIssue(LevelIssueCode.DuplicateRouteNode, LevelIssueSeverity.Error,
                        $"路线节点 ({node.X}, {node.Z}) 重复出现。",
                        cellX: node.X, cellZ: node.Z));
                    continue;
                }

                seen[cellIndex] = true;

                if (i > 0)
                {
                    GridCoord previous = route[i - 1];
                    if (geometry.IsValidCell(previous) &&
                        Math.Abs(node.X - previous.X) + Math.Abs(node.Z - previous.Z) != 1)
                    {
                        errors.Add(new LevelIssue(LevelIssueCode.RouteStepNotOrthogonal, LevelIssueSeverity.Error,
                            $"路线从 ({previous.X}, {previous.Z}) 到 ({node.X}, {node.Z}) 不是相邻的正交格子。",
                            segmentIndex: i - 1, cellX: node.X, cellZ: node.Z));
                    }
                }

                if (terrain != null && i > 0 && i < route.Count - 1)
                {
                    LevelTerrain nodeTerrain = terrain[node.X, node.Z];
                    if (nodeTerrain == LevelTerrain.HighGround || nodeTerrain == LevelTerrain.Blocked)
                    {
                        errors.Add(new LevelIssue(LevelIssueCode.RouteUsesImpassableTerrain, LevelIssueSeverity.Error,
                            $"路线经过的格子 ({node.X}, {node.Z}) 是{(nodeTerrain == LevelTerrain.HighGround ? "高台" : "不可通行")}地形，敌人无法通过。",
                            cellX: node.X, cellZ: node.Z));
                    }
                }
            }

            if (route.Count >= 2)
            {
                int interiorCells = route.Count - 2;
                if (interiorCells < RouteTooShortInteriorCellThreshold)
                {
                    warnings.Add(new LevelIssue(LevelIssueCode.RouteTooShort, LevelIssueSeverity.Warning,
                        $"路线过短：只有 {interiorCells} 个内部路线格，敌人会很快抵达终点。"));
                }
            }
        }

        private static void ValidateWaits(
            LevelDefinitionData data, List<LevelIssue> errors, List<LevelIssue> warnings)
        {
            int segmentCount = data.Route.Count - 1;
            var seenSegments = new HashSet<int>();
            foreach (LevelWaitData wait in data.Waits)
            {
                if (segmentCount < 1 ||
                    wait.SegmentIndex < 0 ||
                    wait.SegmentIndex >= segmentCount)
                {
                    errors.Add(new LevelIssue(LevelIssueCode.WaitSegmentOutOfRange, LevelIssueSeverity.Error,
                        $"等待标记引用了不存在的路线段 {wait.SegmentIndex}。",
                        segmentIndex: wait.SegmentIndex));
                    continue;
                }

                if (!seenSegments.Add(wait.SegmentIndex))
                {
                    errors.Add(new LevelIssue(LevelIssueCode.DuplicateWaitSegment, LevelIssueSeverity.Error,
                        $"路线段 {wait.SegmentIndex} 已存在等待标记，每条路线段最多一个。",
                        segmentIndex: wait.SegmentIndex));
                    continue;
                }

                if (wait.WaitTicks <= 0)
                {
                    errors.Add(new LevelIssue(LevelIssueCode.WaitTicksNotPositive, LevelIssueSeverity.Error,
                        $"等待时间必须是正整数 Tick，当前为 {wait.WaitTicks}。",
                        segmentIndex: wait.SegmentIndex));
                    continue;
                }

                if (wait.WaitTicks > WaitTooLongTickThreshold)
                {
                    warnings.Add(new LevelIssue(LevelIssueCode.WaitTooLong, LevelIssueSeverity.Warning,
                        $"路线段 {wait.SegmentIndex} 的等待时间 {wait.WaitTicks} Tick（约 {wait.WaitTicks / 30.0:0.#} 秒）明显过长。",
                        segmentIndex: wait.SegmentIndex));
                }
            }
        }

        private static void ValidateWaves(
            LevelDefinitionData data, List<LevelIssue> errors, List<LevelIssue> warnings)
        {
            IReadOnlyList<LevelWaveData> waves = data.Waves;
            if (waves.Count == 0)
            {
                errors.Add(new LevelIssue(LevelIssueCode.EmptyWaves, LevelIssueSeverity.Error,
                    "此关卡还没有波次：请添加至少一波，或对旧关卡使用“填入默认三波”。"));
                return;
            }

            long totalEnemyCount = 0L;
            bool scaleWarningAdded = false;
            for (int i = 0; i < waves.Count; i++)
            {
                LevelWaveData wave = waves[i];

                if (wave.StartDelayTicks < 0)
                {
                    errors.Add(new LevelIssue(LevelIssueCode.WaveStartDelayNegative, LevelIssueSeverity.Error,
                        $"第 {i + 1} 波的开始前等待不能小于 0 秒，当前为 {LevelWaveData.TicksToSeconds(wave.StartDelayTicks):0.#} 秒。",
                        waveIndex: i, waveField: LevelWaveField.StartDelay));
                }

                IReadOnlyList<LevelSpawnGroupData> groups = wave.SpawnGroups;
                if (groups.Count == 0)
                {
                    errors.Add(new LevelIssue(LevelIssueCode.WaveSpawnGroupsEmpty, LevelIssueSeverity.Error,
                        $"第 {i + 1} 波还没有出怪批次：请为每波至少添加一个批次。",
                        waveIndex: i));
                }
                else
                {
                    for (int j = 0; j < groups.Count; j++)
                    {
                        LevelSpawnGroupData group = groups[j];
                        int displayGroupIndex = j + 1;

                        if (!Enum.IsDefined(typeof(EnemyKind), group.EnemyKind))
                        {
                            errors.Add(new LevelIssue(LevelIssueCode.SpawnGroupEnemyKindUnknown, LevelIssueSeverity.Error,
                                $"第 {i + 1} 波第 {displayGroupIndex} 批的敌人类型未知：请选择“漂游者”或“突进者”。",
                                waveIndex: i, spawnGroupIndex: j, spawnGroupField: LevelSpawnGroupField.EnemyKind));
                        }

                        if (group.EnemyCount < 1)
                        {
                            errors.Add(new LevelIssue(LevelIssueCode.SpawnGroupEnemyCountNotPositive, LevelIssueSeverity.Error,
                                $"第 {i + 1} 波第 {displayGroupIndex} 批的敌人数量必须至少为 1，当前为 {group.EnemyCount}。",
                                waveIndex: i, spawnGroupIndex: j, spawnGroupField: LevelSpawnGroupField.EnemyCount));
                        }

                        if (group.SpawnIntervalTicks <= 0)
                        {
                            errors.Add(new LevelIssue(LevelIssueCode.SpawnGroupSpawnIntervalNotPositive, LevelIssueSeverity.Error,
                                $"第 {i + 1} 波第 {displayGroupIndex} 批的出怪间隔必须大于 0 秒，当前为 {LevelWaveData.TicksToSeconds(group.SpawnIntervalTicks):0.#} 秒。",
                                waveIndex: i, spawnGroupIndex: j, spawnGroupField: LevelSpawnGroupField.SpawnInterval));
                        }

                        if (j == 0)
                        {
                            if (group.DelayAfterPreviousGroupTicks != 0)
                            {
                                errors.Add(new LevelIssue(LevelIssueCode.FirstSpawnGroupDelayNotZero, LevelIssueSeverity.Error,
                                    $"第 {i + 1} 波第 1 批没有上一批，等待必须固定为 0 秒，当前为 {LevelWaveData.TicksToSeconds(group.DelayAfterPreviousGroupTicks):0.#} 秒。",
                                    waveIndex: i, spawnGroupIndex: j, spawnGroupField: LevelSpawnGroupField.DelayAfterPreviousGroup));
                            }
                        }
                        else if (group.DelayAfterPreviousGroupTicks < 0)
                        {
                            errors.Add(new LevelIssue(LevelIssueCode.SpawnGroupDelayNegative, LevelIssueSeverity.Error,
                                $"第 {i + 1} 波第 {displayGroupIndex} 批与上一批的等待不能小于 0 秒，当前为 {LevelWaveData.TicksToSeconds(group.DelayAfterPreviousGroupTicks):0.#} 秒。",
                                waveIndex: i, spawnGroupIndex: j, spawnGroupField: LevelSpawnGroupField.DelayAfterPreviousGroup));
                        }
                    }
                }

                if (wave.EnemyCountTotal > int.MaxValue)
                {
                    errors.Add(new LevelIssue(LevelIssueCode.WaveEnemyCountOverflow, LevelIssueSeverity.Error,
                        $"第 {i + 1} 波的出怪批次敌人数量之和超过可表示范围，无法转换为战斗规则。",
                        waveIndex: i));
                }
                else if (wave.EnemyCountTotal >= 1)
                {
                    totalEnemyCount += wave.EnemyCountTotal;
                }

                if (!scaleWarningAdded &&
                    wave.EnemyCountTotal >= 1 &&
                    (wave.EnemyCountTotal > WaveCountScaleWarningThreshold ||
                     wave.StartDelayTicks > WaveDelayScaleWarningThreshold))
                {
                    warnings.Add(new LevelIssue(LevelIssueCode.WaveScaleOutsidePortfolioRange, LevelIssueSeverity.Warning,
                        $"第 {i + 1} 波的敌人数量或等待时间明显超出当前作品集关卡的正常范围；该配置可以试玩，但请确认它是否符合本关卡的演示意图。",
                        waveIndex: i));
                    scaleWarningAdded = true;
                }
            }

            if (totalEnemyCount > int.MaxValue)
            {
                errors.Add(new LevelIssue(LevelIssueCode.WaveTotalEnemyCountOverflow, LevelIssueSeverity.Error,
                    "所有波次的敌人数之和超过可表示范围，无法转换为战斗规则。"));
            }

            if (waves[0].StartDelayTicks == 0)
            {
                warnings.Add(new LevelIssue(LevelIssueCode.FirstWaveNoRoutePreview, LevelIssueSeverity.Warning,
                    "第一波开始前等待为 0 秒，玩家将没有阅读红色路线预告的准备时间。",
                    waveIndex: 0, waveField: LevelWaveField.StartDelay));
            }
        }

        private static void ValidateEndpoints(
            LevelDefinitionData data, bool sizeValid, List<LevelIssue> errors)
        {
            if (!sizeValid || data.Route.Count < 2)
            {
                return;
            }

            var geometry = new BattleGridGeometry(data.Width, data.Height);
            IReadOnlyList<GridCoord> route = data.Route;
            GridCoord first = route[0];
            GridCoord last = route[route.Count - 1];
            if (!geometry.IsValidCell(first) || !geometry.IsValidCell(last))
            {
                return;
            }

            const float halfCell = BattleGridGeometry.CellSize / 2f;

            GridCoord firstNeighbor = route[1];
            int firstDirX = firstNeighbor.X - first.X;
            int firstDirZ = firstNeighbor.Z - first.Z;
            Float2 firstCenter = geometry.GetWorldCenter(first);
            var entryEndpoint = new Float2(
                firstCenter.X - firstDirX * halfCell,
                firstCenter.Y - firstDirZ * halfCell);
            if (!IsOnMapBoundary(geometry, entryEndpoint))
            {
                errors.Add(new LevelIssue(LevelIssueCode.EntryEndpointDoesNotExitMap, LevelIssueSeverity.Error,
                    "出生点的外部端点没有离开地图边界：请把出生点放在地图边缘，并让路线第一步朝地图外侧的反方向。",
                    cellX: first.X, cellZ: first.Z));
            }

            GridCoord lastPrevious = route[route.Count - 2];
            int lastDirX = last.X - lastPrevious.X;
            int lastDirZ = last.Z - lastPrevious.Z;
            Float2 lastCenter = geometry.GetWorldCenter(last);
            var goalEndpoint = new Float2(
                lastCenter.X + lastDirX * halfCell,
                lastCenter.Y + lastDirZ * halfCell);
            if (!IsOnMapBoundary(geometry, goalEndpoint))
            {
                errors.Add(new LevelIssue(LevelIssueCode.GoalEndpointDoesNotExitMap, LevelIssueSeverity.Error,
                    "终点的外部端点没有离开地图边界：请把终点放在地图边缘，并让路线最后一步朝地图外侧。",
                    cellX: last.X, cellZ: last.Z));
            }
        }

        private static bool IsOnMapBoundary(BattleGridGeometry geometry, Float2 point)
        {
            bool onVerticalBoundary =
                (point.X == geometry.Minimum.X || point.X == geometry.Maximum.X) &&
                point.Y >= geometry.Minimum.Y && point.Y <= geometry.Maximum.Y;
            bool onHorizontalBoundary =
                (point.Y == geometry.Minimum.Y || point.Y == geometry.Maximum.Y) &&
                point.X >= geometry.Minimum.X && point.X <= geometry.Maximum.X;
            return onVerticalBoundary || onHorizontalBoundary;
        }
    }
}
