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

- 固定 epsilon 尝试的 RED：定向 EditMode job `858fe8b0`，`29/30` 通过、`1` 失败。失败测试为 `Bastion.Tests.EditMode.Gameplay.EnemyMovementTests.Advance_ResumesOneSecondStopAfterThirtyTicksAtThirtyHertz`；第 30 个 30 Hz 等待 Tick 后期望 `Moving`，实际为 `Waiting`。
- 固定 epsilon 尝试的 GREEN：job `0e3e0bbd`，`31/31` 通过。该实现提交为 `33926e7`，后续质量审查认为固定 `1e-12` 秒容差不能随等待尺度一般化，现已被补偿累计实现取代。
- 补偿累计实现的 RED：fresh compile 错误 `0`、警告 `0` 后，定向 EditMode job `c53b47ca`，`32/33` 通过、`1` 失败。失败测试为 `Advance_ResumesHundredSecondStopAfterThreeThousandTicksAtThirtyHertz`；3000 个 30 Hz 等待 Tick 后期望 `Moving`，实际为 `Waiting`。相邻更大 `float` duration 的未结束边界测试同时通过。
- 相对 tolerance 实现的 GREEN：job `b865d9cd`，`33/33` 通过。后续复审发现该实现会吞掉真实的 previous-double 短缺，因此提交 `175b110` 已被离散 tick 边界实现取代。
- 精确边界 RED：fresh compile 错误 `0`、警告 `0` 后，job `add58be2`，`33/36` 通过、`3` 失败；`1f`、`float.Epsilon`、`float.MaxValue` 三种 Stop 在前一个正 double tick 后都错误切为 `Moving`。移除 tolerance 后的诊断 job `513bc102` 使这三项通过，但揭示纯 elapsed 比较会让 1 秒/30 tick 和 100 秒/3000 tick 仍然 `Waiting`。
- 离散 tick 决策的 GREEN：job `e812012c`，`36/36` 通过；固定 30 Hz 整 tick 边界、previous-double 短缺、mixed tick、连续 Stop 和结束 tick 不移动语义同时通过。
- Tick count 上界 RED：fresh compile 错误 `0`、警告 `0` 后，job `b78b164d`，`36/37` 通过、`1` 失败；required count 精确为 `2^63` 时期望禁用 tick count 并保持 `Waiting`，实际因 cast 边界错误切为 `Moving`。
- Tick count 上界 GREEN：将合法 required count 改为严格小于 `2^63` 后，job `6c8b43b6`，`37/37` 通过、失败 `0`。
- Tick product RED：job `41a9ed7a`，`37/38` 通过、`1` 失败；使用 `0.1` 的前一个 binary64 quantum 时，division 得到整数 ratio，但十个 quantum 的乘积不等于 1 秒，期望 exact fallback 保持 `Waiting`，实际错误切为 `Moving`。
- Tick product GREEN：增加严格反向乘积验证后，fresh compile 错误 `0`、警告 `0`，job `c590e3c0`，`38/38` 通过、失败 `0`。

### Stop timing decision

- Decision：固定 30 Hz 离散 battle tick 是生产时间真值。Stop duration 除以进入 Stop 时的 tick quantum 后，只有 ratio 严格等于 `[2, 2^63)` 内的整数，并且 `requiredCount * tickDuration == duration` 严格成立时，才启用整数 tick count；相同 quantum 达到 required count 即结束等待。所有判断均无 epsilon。
- Consequences：每个 Waiting tick 仍同步做 Neumaier 补偿累计。quantum 一旦变化，整数模式永久关闭，并从已经累计的 expansion 继续做无 tolerance 的精确比较；单 tick、非整数 tick 数、任意或 mixed duration 不会吞掉 previous-double 短缺。等待结束的 tick 仍只切换状态，下一 tick 才移动。

## Final verification

先前针对 tick count 上界实现 `f1e2664` 的最终验证已被下述乘积验证结果取代。以下最终验证针对代码提交 `5e30564ea134422df14200dbdf42f57f921024de`：

- fresh compile：耗时 `504 ms`，错误 `0`，警告 `0`。
- EditMode 全量测试：`302/302` 通过，job `931f580d`。
- PlayMode 全量测试：`28/28` 通过，job `8025e643`。
- 运行捕获 job `d159e86a`：配置 `15` 秒，实际观察 `15.002` 秒，`healthy = true`，运行时错误 `0`，`stoppedEarly = false`；在 `observing` 阶段直接调用 `scene_get_info` 确认活动场景为 clean `BattlePrototype`。
- 最终状态：活动 `Bootstrap` 场景 clean，Editor 已停止，debug 错误 `0`。
- `git diff --check`：通过。

上述 job 结果来自本地 UnitySkills，本进度文档只保存验证结果摘要；仓库不包含原始机器日志。

## 本地提交

核心交付范围为 `80f226f` 到 `82ef4b9`（包含两端），共 `34` 个提交：其中 `33` 个实现/测试提交从第一笔敌人移动运行时测试推进到移动原型 Builder 的事务恢复，另有 `1` 个计划校准提交 `4cfaba6`，用于对齐运行时生命周期描述，不称为实现提交。该范围是阶段 2A 的历史主体，不是当前实现的终止提交。

交付范围之前另有设计提交 `60741fc` 和实施计划提交 `95ff053`，二者不属于上述核心交付范围。固定 epsilon 修复 `33926e7`、相对 tolerance 修复 `175b110`、初始离散 tick 边界修复 `741de66` 和上界修复 `f1e2664` 已由乘积验证修复 `5e30564` 取代。里程碑与验证文档提交包括 `d66deb2`、`beedbbb`、`bd89364`、`a88b08a`、`be735ce`、`0f090fa`、`53e633f`，也不属于核心交付范围；本节由后续文档提交继续更新。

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

阅读 `Assets/Bastion/Gameplay/Enemies/EnemyMovementSystem.cs` 的 `Advance` Waiting 分支、`ConfigureWaitTickCount` 和 `HasCompletedWait` 方法：

```csharp
AddWaitElapsed(enemy, tickDuration);
if (enemy.WaitUsesTickCount && tickDuration == enemy.WaitTickDuration)
{
    enemy.WaitTickCount++;
}
else
{
    enemy.WaitUsesTickCount = false;
}
```

整数模式只接受严格整数 ratio 和完全相同的 tick quantum；没有时间 epsilon。mixed tick 降级后，`HasCompletedWait` 按 high/comp expansion 分支比较，不先把二者相加丢失低位。Waiting 分支最后仍立即返回，所以等待结束 tick 只切换状态，下一 tick 才移动。

### Bug 判断题

题目：敌人在一个 Tick 内刚好抵达 Stop 后，可以先扣除等待时间，再用当前 Tick 剩余预算继续移动；这种写法是否正确？

答案：不正确。当前规则要求抵达 Stop 后立即进入 `Waiting` 并结束该 Tick；后续 Tick 才减少 `WaitRemaining`，等待结束后的再下一个推进才继续移动。复用当前 Tick 的剩余预算会缩短停留并破坏固定 Tick 的既定语义。类似地，不能把 View 的 `Transform` 当作战斗真值，因为它只是逻辑位置的单向显示。

### 30-60 秒面试说法

“阶段 2A 中，我参与定义并验证了单敌人移动闭环。Bootstrap 会自动进入 BattlePrototype，并保留唯一的 BattleRunner，以 30 Hz 固定 Tick 推进普通 C# 敌人状态。路径由有顺序的 Move / Stop 节点组成，每个 Tick 按速度乘以 Tick 时长增加移动进度；跨普通节点时保留剩余距离，目标换成下一节点后轨迹自然转弯。Unity View 只显示逻辑位置，不参与移动计算，也暂时不做插值或动态转身。这个增量通过了 EditMode、PlayMode 和运行观察，但没有把 wave、漏怪或攻击说成已完成。”

## 渐进复盘状态

- **状态：**2026-08-03 完成四轮渐进互动复盘。
- **第 1 轮，行为与原理：已完成。**已经理解路径由有顺序的 Move / Stop 节点组成；敌人到达当前目标后会把下一个节点设为新目标，新线段方向不同，因此移动轨迹自然转弯。当前逻辑轨迹会转弯，但 `EnemyView` 尚未让可见模型根据路线动态转身。
- **第 2 轮，项目实现：已完成。**已经解释坐标差、线段长度、单位方向、移动进度、直接坐标移动与 Rigidbody 施力的区别、逻辑坐标到 Unity View 的映射，以及多个敌人共享或分别引用 `BattlePath` 的扩展方式。
- **第 3 轮，问题与验证：已完成。**已经理解跨短线段时必须把本 Tick 剩余距离带到下一线段，否则节点越多实际速度越慢；也理解 30 Hz 下直接累加浮点时间可能让 1 秒 Stop 多等一个 Tick，整 Tick 等待优先使用整数计数。判断题正确选择在同一 Tick 中继续使用剩余距离。
- **第 4 轮，表达与沉淀：已完成。**用户能够复述“目标节点、速度乘以 `1/30` 秒、到达后前往下一节点”三步；校准后的表述为：路径由按顺序排列的目标节点组成，每个 Tick 按速度乘以 Tick 时长移动，到达当前目标后把下一节点设为新目标，因此轨迹转弯。
- **最终完整模块复盘：**关闭。owner 于 2026-08-05 确认此前已完成复习；四轮内容和本文件事实记录共同构成持久化关闭记录，本次不重复发送互动复盘或重新发送完整长版复盘。
- **顺序：**这是对当时依赖顺序的历史记录；后续功能已经另行实现，但本次文档补齐不授权任何新模块。

### 真实参与边界

- **AI 辅助：**C# 移动系统、固定 Tick 与 Stop 边界实现，自动化测试、Editor Builder、验证执行和文档初稿。
- **用户参与：**批准玩家可见范围，在 Unity 中验收项目，并完成路径定义、坐标匀速移动、多路线共享、拐点剩余距离和 Stop 计时的原理复盘与判断。
- **面试边界：**可以说明自己参与需求判断、验收和规则验证，并能够解释本模块的数据流与关键 Bug；不能声称在没有 AI 辅助的情况下独立编写了全部移动与精度实现。

### 简历候选素材

- 参与 Unity 塔防原型敌人路径移动模块的设计验收与规则验证，梳理基于路径节点和 30 Hz 固定 Tick 的匀速推进、跨节点剩余距离与 Stop 等待语义，并结合 302 项 EditMode、28 项 PlayMode 测试验证移动闭环。

### 后续复习项

- 区分“逻辑轨迹在拐点改变方向”和“可见模型动态旋转”；后者当前尚未实现。
- 记住一般公式是 `速度 × Tick 时长`，`1/30` 只适用于当前 30 Hz 设置。
- 了解浮点累计可能造成等待边界误差即可；补偿累计和极端数值上界不是当前实习面试必答内容。

## 下一增量

下一增量是 leak resolution（到达目标后的漏怪结算）或 basic combat；本记录不表示二者已实现。
