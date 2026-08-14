# Phase 2H Wave Rhythm — Verification Evidence

## Progressive Review Status

- Status: `Complete; review and cost settlement recorded`
- Progressive review: Completed 2026-08-14
- Round 1 (behavior and principles): Completed 2026-08-14; owner correctly explained that a wave cannot rest while a spawned enemy remains unsettled and that a same-Tick life-zero leak resolves as defeat because failure has priority. Fast-scale timing remains listed for reinforcement during Round 2.
- Round 2 (Bastion implementation and key code): Completed 2026-08-14; owner reviewed the frame-versus-Tick distinction, no-Tick render behavior, the `BattleRules -> BattleSession -> BattleState -> BattleHudPresenter` responsibility chain, and the formal-schedule versus isolated-fixture boundary. Owner then independently ran and inspected the passing `Tick_BlocksEnemyStoppedAtDeploymentNode` EditMode test in Unity Test Runner.
- Round 3 (real bugs, evidence, trade-offs): Completed 2026-08-14; owner reviewed the Chinese WaveTitle clipping defect and retry timing defect as symptom -> cause -> RED evidence -> fix -> GREEN evidence, the final test/smoke/scene evidence, and the fixed-config versus general-pipeline trade-off.
- Round 4 (teach-back and career evidence): Completed 2026-08-14; owner gave a beginner-first summary of wave stages, local fixture versus formal scheduling, and RED/GREEN intent. Sol corrected the responsibility boundary: `BattleSession` executes gameplay logic and mutates `BattleState`, which stores mutable facts; `BattleHudPresenter` reads the Session state and does not decide rules. Owner contribution boundary and career evidence delivered after the teach-back.
- Final consolidated owner-facing review: Completed 2026-08-14; delivered after four separate interactive rounds without a new question.
- Question budget: 2 / 2
- Topics to revisit: none; fixed-Tick versus render-frame distinction reinforced in the final consolidation.

Topic ledger (Taught):
- 为什么波次是状态机 (why waves are a state machine)
- Tick 头部出怪与 Tick 尾部清场 (Tick-head spawn and Tick-tail clear)
- 非重叠条件 (non-overlap condition)
- 失败优先 (failure priority)
- 暂停/倍速与积压 Tick 上限 (pause/speed and the pending-Tick cap; reinforced in final consolidation)
- 正式调度 vs 隔离夹具 (formal versus isolated fixture)
- 领域到 HUD 的数据流 (domain-to-HUD data flow)
- Builder 序列化引用 (Builder serialized references)
- 重开行为 (retry behavior)
- 两个真实 Bug (two real bugs)
- 验证证据 (verification evidence)
- 权衡 (trade-off)
- 诚实贡献边界 (honest contribution boundary)

术语在首次使用时以通俗中文解释，之后不机械重复：`state machine`（状态机）、`test fixture`（测试夹具）、`RED test`（先失败的测试）、`regression test`（回归测试）、`serialized reference`（序列化引用）。

## Cost Settlement

- Owner-reported Phase 2H incremental spend: RMB 6.00 on 2026-08-14.
- Start cumulative: RMB 172.00.
- Derived end cumulative: RMB 178.00.
- Derived Phase 2H cost: RMB 6.00, 7.5% of the RMB 80 module cap.
- Remaining additional trial budget: RMB 478.19.
- Settlement source: owner report only; no live billing access was used.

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

- Real bug 1（波次标题被字体高度裁切）: 症状是 authored 截图顶部只显示“休整 3.0s”，看不到规格要求的“第 2 / 3 波”。原因是项目中文字体在字号 20 下的 `preferredHeight` 为 29，而 Builder 生成的 `WaveTitle` 高度只有 28，且 `VerticalOverflow` 为 `Truncate`，整行被裁掉。修复是把 Builder 和真实场景的标题高度调整为 32，并加入 `AssertReadableChineseTextHeight` 回归断言。RED 证据：`BattlePrototypeBuilderTests` job `2d941f89` 为 20/21，明确报 29 对 28；GREEN 证据：job `dfa42dfa` 为 21/21，截图人工确认标题可见。
- Real bug 2（retry 把场景加载时间算进新战斗）: 症状是 `AuthoredBattlePrototype_ConfirmedRetryCreatesFreshSingleBattle` 观察到新 Session 只有 82 个准备 Tick。原因是旧 `RequestRestart()` 在同步加载场景前重置时钟，加载后的第一帧 `BattleRunner.Update()` 把加载耗时转换成最多 8 个战斗 Tick。修复是把 `ResetForNewBattle()` 移到新 Installer 创建 Session 的位置，并让 Runner 丢弃重置后的第一次 Update 时间差；测试恢复精确 `RemainingPhaseTicks == 90`。RED 证据：job `c2bc9e4c` 为 0/1，Expected 90、But was 82；GREEN 证据：job `866cb814` 为 1/1。

## 30-60 Second Interview Version

用固定 30Hz 的纯 C# Tick 把战斗组织成准备、三波、休整、胜利的确定性状态机；每个 Tick 头部处理倒计时与出怪、尾部处理清场与终局，失败优先；HUD 只读取领域状态，Builder 生成并严格连线顶部波次条。通过 EditMode 领域测试、PlayMode 集成测试和 authored 场景三波胜利 smoke 验证。

## Owner Contribution Boundary

- AI-assisted implementation or tooling: 按已批准计划实现领域状态机、HUD 渲染、Builder 契约与测试；在 Sol 复核中修复波次标题裁切和重开计时两处真实缺陷。
- Owner decisions, code reading, debugging judgment, and verification: 最终 diff 审查、风险面独立复核、四轮初学者复盘与合并评审由 Sol 任务完成（Task 8）。
- Claims the owner can honestly make in an interview: 在 AI 辅助下实现并验证了三波节奏领域状态机、顶部波次 HUD 与 Builder 生成的场景契约，并修复了一个 HUD 可见性缺陷和一个重开计时缺陷。

## Resume Material

在 Unity 竖切片中实现确定性的三波战斗节奏（准备/休整/清场/胜负状态机、Tick 头部出怪与尾部清场顺序、顶部波次 HUD、Builder 场景契约），以 EditMode 373 项、PlayMode 76 项全绿回归验证。

## Verification Evidence

- Compilation: `/compile/status` terminal success，0 errors / 0 warnings。
- Standalone Windows build: Not required（小幅增量，无平台/构建管线改动）。
- EditMode full: 373/373 passed（最终复核 job `f6989309`），0 failed/skipped/inconclusive。
- PlayMode full: 76/76 passed（最终复核 job `1bf33bc8`），0 failed/skipped/inconclusive。
- Focused release gates: WaveRhythmTests 17/17（`21dd5bbc`）、BattlePrototypeBuilderTests 21/21（`dfa42dfa`）、BattleRunnerPlayModeTests 16/16（`4b14c335`）、WaveRhythmPlayModeTests 8/8（`d81ad75c`）、Retry 1/1（`866cb814`）。
- Runtime/authored smoke: `AuthoredBootstrap_ObservesThreeWaveRhythmAndReachesVictory` 1/1（最终复核 job `45086286`）。
- Scene validation: `validate_scene` 0 errors / 0 warnings / 5 Info（Label、Selection、Value、Accent、Tile_3_2 重复命名，均为既有非阻塞项）；`validate_missing_references` 0；`validate_find_missing_scripts` 0；`validate_shader_errors` 0。
- Console: 最终清空后 `debug_get_errors` count 0；全量测试留下的 9 条错误均来自故意验证错误路径的负向测试。
- Visible artifact retained: `Assets/Screenshots/phase-2h-wave-rhythm.png`（1920x1080）；修复后人工确认“第 2 / 3 波”可见且布局无重叠。

## Intentional Limits

不实现手动开波、重叠波、超时触发、新敌人/多路线、通用关卡编辑器、ScriptableObject 波次管线、第二干员/技能、开波动画/音效/粒子/对象池。领域测试只覆盖计划列出的边界，不做穷举组合。

## Deferred Risks

见 `docs/backlog/technical-risks.md`（如有新增）。三波压力下 Pathfinder 需使用应急修复才能胜利，这是规格第 3 波“考验治疗技能时机”的预期行为。

## Plan Deviations

- `Tick_TimelyWestDeployment_BlocksAndWinsThreeWaveBattle` 补充一次合法应急修复（规格第 3 波考验治疗时机；计划 Task 2 未明示）。
- `EnemyMovementPlayModeTests.cs` 的 `BattleEnemy` 构造签名更新随 Task 2 提交（编译必要，计划 Task 2 提交列表未含该文件）。
- `MinimalCombatPlayModeTests.cs` 4 个 Installer 局部测试的显式注入修复随 Task 5 提交（Task 2 路由遗漏，Task 5 验证时暴露）。
- retry 断言曾临时放宽为 `[1,90]` 以记录时序冲突，Sol 复核后改回精确 90，并修复了 Runner 的加载时间偷跑。
- `WaveAndGlobalCounters` 测试预算由 800 调整为 1200 Tick（无部署失败约需 825 Tick）。
- 补充 `observedPreparing` 断言以消除编译 warning。
- 初始代理报告的 vision helper 调用失败；Sol 通过 Unity 原生截图查看确认标题裁切，并在修复后再次确认标题可见。

## Next Smallest Playable Increment

待 Sol 任务（Task 8）完成最终审查、四轮初学者复盘、合并评审与成本结算后再确定。
