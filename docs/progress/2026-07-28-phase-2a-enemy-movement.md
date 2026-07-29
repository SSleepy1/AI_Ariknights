# 阶段 2A：单敌人路径移动闭环

实施日期：2026-07-28 至 2026-07-29

## 完成范围

阶段 2A 已完成单敌人移动闭环。游戏从 `Bootstrap` 启动后自动加载 `BattlePrototype`；`[AppRoot]` 持久化，因此场景切换后仍恰好保有一个已初始化的持久 `BattleRunner`，以 30 Hz 领域 Tick 驱动演示。场景只生成一个 `Drifter`，路径为 `(-6, -0.75) -> (-1.5, -0.75) -> Stop 1 秒 -> (-1.5, 0.75) -> (6, 0.75)`，运行状态为 `Moving`、`Waiting`、`Reached`。

战斗逻辑位置是移动真值。`EnemyView` 只将最新逻辑二维位置单向映射到 Unity `Transform`，本阶段不做视觉插值；敌人进入 `Reached` 后解除 Tick 连接并销毁 View。战斗时钟支持 `Tactical`、`Normal`、`Fast` 三档，分别按 0.5x、1x、2x 推进固定 Tick。

Editor Builder 可重复生成 `BattlePrototype`、配置 Bootstrap 启动目标和 Build Settings。重建以工作场景和备份执行事务；失败时恢复目标场景、Bootstrap 和 Build Settings，回滚不完整时保留恢复资产并报告路径。

## 验证证据

Task 7 的先前里程碑证据如下：

- Unity：`2022.3.57f1c2`。
- 编译：错误 `0`，警告 `0`，耗时 `501 ms`，完成于 `2026-07-29T10:15:10.7005231Z`。
- EditMode 全量测试：`293/293` 通过，job `acd339a1`。
- PlayMode 全量测试：`28/28` 通过，job `d14dcd8e`。
- 运行捕获 job `5e8c60c5`：实际观察 `15.003` 秒，`healthy = true`，错误 `0`，`stoppedEarly = false`。
- 运行捕获 job `623bd2c6`：实际观察 `15.001` 秒，错误 `0`；在 `observing` 阶段连续 `7` 次 `scene_get_info` 均为 `BattlePrototype`。
- 捕获完成后已退出 Play Mode，活动 `Bootstrap` 场景 clean。

### Stop timer TDD evidence

- RED：定向 EditMode job `858fe8b0`，`29/30` 通过、`1` 失败。失败测试为 `Bastion.Tests.EditMode.Gameplay.EnemyMovementTests.Advance_ResumesOneSecondStopAfterThirtyTicksAtThirtyHertz`；第 30 个 30 Hz 等待 Tick 后期望 `Moving`，实际为 `Waiting`。
- GREEN：应用 Stop 时间容差修复后，定向 EditMode job `0e3e0bbd`，`31/31` 通过、失败 `0`。
- 上述 RED/GREEN 结果已在后续审计中通过 UnitySkills `test_get_result` 按 job ID 重新查询确认。

## Final verification

先前针对 `d66deb27` 的最终验证已被下述结果取代，因为 Stop 计时修复改变了当前实现。以下最终验证针对代码提交 `33926e71aa6d716874b3490eae500092cd7a6cb5`：

- fresh compile：耗时 `484 ms`，错误 `0`，警告 `0`。
- EditMode 全量测试：`295/295` 通过，job `49acd75d`。
- PlayMode 全量测试：`28/28` 通过，job `7e185291`。
- 运行捕获 job `ccbcbb5a`：配置 `15` 秒，实际观察 `15.002` 秒，`healthy = true`，运行时错误 `0`，`stoppedEarly = false`；进入 `observing` 后正常退出 Play Mode，job 状态 `completed`。
- 最终状态：活动 `Bootstrap` 场景 clean，Editor 已停止，debug 错误 `0`。
- `git diff --check`：通过。

上述 job 结果来自本地 UnitySkills，本进度文档只保存验证结果摘要；仓库不包含原始机器日志。

## 本地提交

核心交付范围为 `80f226f` 到 `82ef4b9`（包含两端），共 `34` 个提交：其中 `33` 个实现/测试提交从第一笔敌人移动运行时测试推进到移动原型 Builder 的事务恢复，另有 `1` 个计划校准提交 `4cfaba6`，用于对齐运行时生命周期描述，不称为实现提交。该范围是阶段 2A 的历史主体，不是当前实现的终止提交。

交付范围之前另有设计提交 `60741fc` 和实施计划提交 `95ff053`，二者不属于上述核心交付范围。最终审查后的正确性修复为 `33926e7`（Stop timer 浮点漂移修复及回归测试）。里程碑与验证文档提交为 `d66deb2`、`beedbbb`、`bd89364`，也不属于核心交付范围；本节由后续文档提交继续更新，以记录本次审计补证。

关键实现包括：

- 敌人领域状态与 `Moving / Waiting / Reached` 状态转换。
- 固定 Tick 路径推进、跨 Move 节点剩余距离处理和 Stop 等待语义。
- Bootstrap 启动路由、唯一持久 BattleRunner、运行时 Installer 与单向 View。
- `BattlePrototype` 场景契约和可重复、事务安全的 Editor Builder。

## 已知限制

- 仅有一个 `Drifter`。
- View 无插值。
- 无 wave。
- 无漏怪扣血。
- 无阻挡、索敌、攻击、伤害或对象池。

## 学习卡

### 项目讲述

这一增量先闭合最小可见链路，而不是直接叠加完整战斗：Bootstrap 提供唯一持久 BattleRunner，30 Hz Tick 推进普通 C# 敌人状态，Installer 只负责装配，View 只显示领域结果。这样后续加入漏怪结算或基础战斗时，可以继续以逻辑状态为真值，不依赖帧率和 Transform。

### 关键代码阅读

阅读 `Assets/Bastion/Gameplay/Enemies/EnemyMovementSystem.cs:44-59`：

```csharp
double remainingDistance = movementBudget;
while (enemy.State == EnemyMovementState.Moving)
{
    if (enemy.NextNodeIndex >= enemy.Path.NodeCount)
    {
        enemy.State = EnemyMovementState.Reached;
        return;
    }

    PathNode node = enemy.Path[enemy.NextNodeIndex];
    if (node.Kind == PathNodeKind.Stop)
    {
        enemy.NextNodeIndex++;
        enemy.WaitRemaining = node.Duration;
        enemy.State = EnemyMovementState.Waiting;
        return;
    }
```

这段代码允许 `while` 在一个 Tick 内继续跨越 Move 节点，但遇到 Stop 会立即切换到 `Waiting` 并返回，因此当前 Tick 的剩余移动预算不会穿过等待点。

### Bug 判断题

题目：敌人在一个 Tick 内刚好抵达 Stop 后，可以先扣除等待时间，再用当前 Tick 剩余预算继续移动；这种写法是否正确？

答案：不正确。当前规则要求抵达 Stop 后立即进入 `Waiting` 并结束该 Tick；后续 Tick 才减少 `WaitRemaining`，等待结束后的再下一个推进才继续移动。复用当前 Tick 的剩余预算会缩短停留并破坏固定 Tick 的既定语义。类似地，不能把 View 的 `Transform` 当作战斗真值，因为它只是逻辑位置的单向显示。

### 30-60 秒面试说法

“阶段 2A 我先实现了单敌人移动的最小闭环。Bootstrap 会自动进入 BattlePrototype，并保留唯一的 BattleRunner，以 30 Hz 固定 Tick 推进一个普通 C# 的敌人状态。Drifter 沿折线路径移动，在 Stop 节点等待 1 秒，状态只包含 Moving、Waiting 和 Reached；一个 Tick 跨越普通节点时会保留剩余距离，但遇到 Stop 就结束本次推进。Unity View 只单向显示最新逻辑位置，不参与战斗计算，也暂时不做插值，到达后销毁。这个增量还包括三档时间倍率、自动化测试，以及可回滚的可重复场景 Builder，但没有把 wave、漏怪扣血或攻击系统说成已完成。”

## 下一增量

下一增量是 leak resolution（到达目标后的漏怪结算）或 basic combat；本记录不表示二者已实现。
