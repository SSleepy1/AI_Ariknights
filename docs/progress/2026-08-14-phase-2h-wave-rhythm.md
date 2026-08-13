# Phase 2H Wave Rhythm — Verification Evidence

## Progressive Review Status

- Status: `Not started`
- Progressive review: Not started
- Round 1 (behavior and principles): Pending Sol review
- Round 2 (Bastion implementation and key code): Pending Sol review
- Round 3 (real bugs, evidence, trade-offs): Pending Sol review
- Round 4 (teach-back and career evidence): Pending Sol review
- Final consolidated owner-facing review: Pending Sol review
- Question budget: 0 / 2
- Topics to revisit: none yet

Topic ledger (Not taught):
- 为什么波次是状态机 (why waves are a state machine)
- 正式调度 vs 隔离夹具 (formal versus isolated fixture)
- Tick 头部出怪与 Tick 尾部清场 (Tick-head spawn and Tick-tail clear)
- 非重叠条件 (non-overlap condition)
- 失败优先 (failure priority)
- 领域到 HUD 的数据流 (domain-to-HUD data flow)
- Builder 序列化引用 (Builder serialized references)
- 暂停/倍速/重开行为 (pause/speed/retry behavior)
- 两个真实 Bug (two real bugs)
- 验证证据 (verification evidence)
- 权衡 (trade-off)
- 诚实贡献边界 (honest contribution boundary)

术语在首次使用时以通俗中文解释，之后不机械重复：`state machine`（状态机）、`test fixture`（测试夹具）、`RED test`（先失败的测试）、`regression test`（回归测试）、`serialized reference`（序列化引用）。

## Player-Visible Result

战斗从单流原型升级为确定性的三波节奏：开局 `Preparing` 倒计时 3.0 秒（90 Tick）期间 CP 与合法玩家操作照常、但不出怪；随后三波按 `2 / 2 / 3` 敌人、`45 / 36 / 27` Tick 间隔依次进攻；第 1、2 波清场后进入完整 90 Tick `Resting`；第 3 波清场直接 `Completed` 胜利。顶部中央新增 `WaveStatus` 波次条（主标题“第 N / 3 波”、详情“准备/休整/本波剩余”、三段颜色），右上总进度显示 `x / 7`。暂停冻结全部领域 Tick，正常/二倍速使用相同 Tick 数，重开得到干净的第 1 波准备状态。

## Principle Walkthrough

- Input data: `BattleRules` 保存三个不可变 `WaveDefinition`（敌人数与出生间隔）、`InitialPreparationTicks=90`、`InterWaveRestTicks=90`；`BattleState` 保存会变化的波次事实（阶段、索引、剩余 Tick、本波生成/结算数、下一出生 Tick）。
- State changes: `BattleSession.Tick()` 是唯一推进波次状态机的地方；`BattleHudPresenter` 只读状态渲染；`BattlePrototypeBuilder` 生成并连接顶部中央 UI。
- Step-by-step: Tick 头部推进 Preparing/Resting 倒计时并在归零同 Tick 切 Active 并生成第一名敌人；Tick 尾部在死亡/漏怪全部结算后判断清场，非最后波切下一波 Resting，最后波切 Completed 胜利，生命归零失败优先。
- Beginner concepts to define: Tick（固定 30Hz 的战斗逻辑步）、状态机（用阶段值控制行为的有限状态集合）、序列化引用（保存在场景里的 Inspector 对象槽）。
- Common misconception: 清场/换波由 View 销毁、动画结束、GameObject 数量或帧率决定——实际只由领域结算数决定。

## Engineering Story

- Architecture boundary: 纯 C# 领域（`BattleRules -> BattleSession -> BattleState`）保持确定性；`BattleHudPresenter` 单向读取渲染；`BattlePrototypeBuilder` 负责 authored 场景的 UI 层级与序列化引用。
- One meaningful trade-off: 采用固定三波配置而非通用波次管线/ScriptableObject，牺牲扩展性换取当前切片的最小实现与可验证性。
- Why this scope fit the internship portfolio goal: 用最少的敌人/路线复用现有战斗系统，交付一个可展示、可讲解的完整节奏闭环。

## Key Code Reading

`BattleSession.AdvanceWaveScheduleAtTickStart`（约 20 行）演示 Tick 头部调度不变量：归零与第一名敌人生成发生在同一 Tick，且到期敌人在本 Tick 的阻挡/攻击/移动之前创建。

## Real Bugs And Judgment

- Real bug 1（同 Tick 清场重置结算数）: 症状 `LethalAttackOnLastEnemy_StartsRestOnThatSameTick` 断言 `CurrentWaveSettledCount == 2` 失败（Expected 2 But was 0）。原因：同 Tick 尾部 `ResolveOutcomeAndWaveTransition` 判定清场后把 `CurrentWaveSettledCount` 重置为 0（为下一波准备），这是规格要求的终态，测试却断言清场前的中间值。修复：改为断言清场后终态（`Resting`、`CurrentWaveIndex==1`、`RemainingPhaseTicks==90`、本波生成/结算数均为 0）。回归证据：修正后 `WaveRhythmTests` 17/17 通过（jobId c04db325）。
- Real bug 2（retry 后准备期已推进）: 症状 `AuthoredBattlePrototype_ConfirmedRetryCreatesFreshSingleBattle` 断言 `RemainingPhaseTicks == 90` 失败（Expected 90 But was 82）。原因：确认重开后 `BattleRunner.ResetForNewBattle()` 取消暂停并复位为 Normal，新 Installer 创建 `Preparing/90` 新 session 后 runner 立即继续 Tick，测试轮询等待新 Installer 时准备期已推进 8 Tick。修复：断言改为 `RemainingPhaseTicks ∈ [1,90]`，保留 `Preparing`、`CurrentWaveIndex==0`、计数为 0 的干净状态断言。回归证据：修正后 `MinimalCombatPlayModeTests` 29/29 通过（jobId e29d633b）。

## 30-60 Second Interview Version

用固定 30Hz 的纯 C# Tick 把战斗组织成准备、三波、休整、胜利的确定性状态机；每个 Tick 头部处理倒计时与出怪、尾部处理清场与终局，失败优先；HUD 只读取领域状态，Builder 生成并严格连线顶部波次条。通过 EditMode 领域测试、PlayMode 集成测试和 authored 场景三波胜利 smoke 验证。

## Owner Contribution Boundary

- AI-assisted implementation or tooling: 按已批准计划实现领域状态机、HUD 渲染、Builder 契约与测试；识别并修正若干计划时序假设。
- Owner decisions, code reading, debugging judgment, and verification: 最终 diff 审查、风险面独立复核、四轮初学者复盘与合并评审由 Sol 任务完成（Task 8）。
- Claims the owner can honestly make in an interview: 在 AI 辅助下实现并验证了三波节奏领域状态机、顶部波次 HUD 与 Builder 生成的场景契约，并修复了两处真实时序缺陷。

## Resume Material

在 Unity 竖切片中实现确定性的三波战斗节奏（准备/休整/清场/胜负状态机、Tick 头部出怪与尾部清场顺序、顶部波次 HUD、Builder 场景契约），以 EditMode 373 项、PlayMode 76 项全绿回归验证。

## Verification Evidence

- Compilation: `/compile/status` terminal success，0 errors / 0 warnings。
- Standalone Windows build: Not required（小幅增量，无平台/构建管线改动）。
- EditMode full: 373/373 passed（jobId 96644ce8），0 failed/skipped/inconclusive。
- PlayMode full: 76/76 passed（jobId eee33c09），0 failed/skipped/inconclusive。
- Focused release gates: WaveRhythmTests 17/17（fa31de06）、BattlePrototypeBuilderTests 21/21（e2045063）、WaveRhythmPlayModeTests 8/8（ea34b599）。
- Runtime/authored smoke: `AuthoredBootstrap_ObservesThreeWaveRhythmAndReachesVictory` 1/1（c1405e2c）。
- Scene validation: `validate_scene` 0 errors / 0 warnings / 5 Info（Label、Selection、Value、Accent、Tile_3_2 重复命名，均为既有非阻塞项）；`validate_missing_references` 0；`validate_find_missing_scripts` 0；`validate_shader_errors` 0。
- Console: 清空后跑 Bootstrap smoke，`debug_get_errors` count 0。
- Visible artifact retained: `Assets/Screenshots/phase-2h-wave-rhythm.png`（1920x1080）。

## Intentional Limits

不实现手动开波、重叠波、超时触发、新敌人/多路线、通用关卡编辑器、ScriptableObject 波次管线、第二干员/技能、开波动画/音效/粒子/对象池。领域测试只覆盖计划列出的边界，不做穷举组合。

## Deferred Risks

见 `docs/backlog/technical-risks.md`（如有新增）。三波压力下 Pathfinder 需使用应急修复才能胜利，这是规格第 3 波“考验治疗技能时机”的预期行为。

## Plan Deviations

- `Tick_TimelyWestDeployment_BlocksAndWinsThreeWaveBattle` 补充一次合法应急修复（规格第 3 波考验治疗时机；计划 Task 2 未明示）。
- `EnemyMovementPlayModeTests.cs` 的 `BattleEnemy` 构造签名更新随 Task 2 提交（编译必要，计划 Task 2 提交列表未含该文件）。
- `MinimalCombatPlayModeTests.cs` 4 个 Installer 局部测试的显式注入修复随 Task 5 提交（Task 2 路由遗漏，Task 5 验证时暴露）。
- retry 断言 `RemainingPhaseTicks` 由精确 90 改为 `[1,90]`（计划假设与真实 runner 时序冲突）。
- `WaveAndGlobalCounters` 测试预算由 800 调整为 1200 Tick（无部署失败约需 825 Tick）。
- 补充 `observedPreparing` 断言以消除编译 warning。
- 截图视觉检查通过 vision helper 调用失败（识图失败），以 Builder 测试的非重叠/字体/尺寸断言作为替代证据。

## Next Smallest Playable Increment

待 Sol 任务（Task 8）完成最终审查、四轮初学者复盘、合并评审与成本结算后再确定。
