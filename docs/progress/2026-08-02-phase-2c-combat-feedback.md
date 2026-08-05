# Phase 2C Combat Feedback

## Progressive Review Status

- Status: `Complete` - 四轮渐进互动复盘于 2026-08-05 完成。
- Round 1 - behavior and principles: `Complete`。理解伤害由固定 Tick 战斗域先结算，突进、后坐和白闪只表现已经发生的 `DamageResolved`，丢帧或缺失动画不能改变 HP 与胜负。
- Round 2 - Bastion implementation and key code: `Complete`。理解外层 Enemy Root 只是跟随领域位置的 Unity 容器，玩家看到的是其子级 `VisualRoot` 下的 Renderer；后坐只改变局部视觉偏移。理解 indexed MaterialPropertyBlock 保存、白闪与完整恢复流程。
- Round 3 - real bugs, evidence, and trade-offs: `Complete`。复盘了重复受击读取过期 `_workingBlock`，以及固定等待 `0.14` 秒造成 PlayMode 竞态；用户正确说明每次应从 Renderer 当前材质槽重新读取显示状态。
- Round 4 - teach-back and career evidence: `Complete`。用户能够复述战斗与表现分离、逻辑根与 `VisualRoot` 分离；已校准 HP 位于纯 C# BattleState/BattleEnemy，而不是绑定在模型上，外层根节点也不参与领域计算。
- Final consolidated owner-facing review: `Complete` - 2026-08-05 在四轮互动之后单独交付。
- Topics to revisit: 领域数据与 Unity GameObject 的区别；outer root 是领域位置的显示镜像而不是计算来源；世界坐标与局部坐标；当前 restart 状态与 bind-time 原始状态；indexed MPB；带超时的状态式异步等待。

## Player-Visible Result

Pathfinder now makes a short forward strike whenever damage resolves. A surviving Drifter flashes white, recoils away from Pathfinder, and returns to its authored pose. The response uses unscaled time, so it remains readable at Normal and Fast battle speeds without changing combat timing or outcomes.

## Principle Walkthrough

- Input data: `BattleSession` 在固定 Tick 中修改 `BattleEnemy.HP` 并产生一次性 `DamageResolved`；领域位置保存在 `EnemyRuntimeState.Position`，不是 Unity Transform。
- State changes: HP、死亡和胜负属于持续战斗状态；突进、后坐、白闪、动画计时和材质插值只属于 Unity View。
- Step-by-step mechanism: BattleSession 扣血并发出结果；Installer 按敌人 sequence 找到 View；PathfinderView 播放突进；存活 EnemyView 让 `VisualRoot` 后坐并对白色插值；结束、重绑或禁用时恢复记录的姿态和 indexed MPB。
- Beginner concepts: outer root 是跟随领域位置的不可见容器；`VisualRoot.localPosition` 是模型相对父节点的临时偏移；Renderer 负责绘制模型；MaterialPropertyBlock 为单个 Renderer / 材质槽覆盖 Shader 参数而不修改共享材质。
- Common misconception: Enemy Root 不是战斗领域实体，也不负责 HP 或路径计算。领域数据先决定结果，EnemyView 再把 `EnemyRuntimeState.Position` 写到 Root Transform；动画只移动 VisualRoot。

## Engineering Story

- Architecture boundary: `BattleSession` remains the source of combat truth and emits `DamageResolved`; `BattlePrototypeInstaller` routes that result, while `PathfinderView` and `EnemyView` own presentation-only animation.
- One meaningful trade-off: the two Views use small local update loops instead of adding an Animator, tween dependency, or presentation coordinator. This keeps the current one-attacker slice direct while preserving a clear point to refactor if feedback types multiply.
- Why this scope fit the internship portfolio goal: it makes the existing battle immediately easier to read in a short recording while demonstrating separation between deterministic gameplay state and Unity presentation state.

## Key Code Reading

```csharp
public void CaptureRestartState()
{
    if (_renderer == null)
        return;
    _renderer.GetPropertyBlock(_workingBlock, _materialIndex);
    RestartColor = _workingBlock.HasColor(_colorPropertyId)
        ? _workingBlock.GetColor(_colorPropertyId)
        : OriginalColor;
}

public void Restore()
{
    if (_renderer == null)
        return;
    _renderer.SetPropertyBlock(
        _originalBlockWasEmpty ? null : _originalBlock, _materialIndex);
}
```

The invariant is per-slot ownership: every restart reads the currently displayed indexed block, while completion restores the originally captured indexed block or clears only that originally empty index. Renderer-wide state is never cleared.

## Real Bugs And Judgment

- Real bug 1: completed feedback restored the Renderer but a reused `_workingBlock` could still contain the prior animation's white/intermediate value. A later hit could start from stale memory or fail to replay the intended flash. `CaptureRestartState()` now rereads the current indexed block from the Renderer on every trigger, while final restoration still uses the bind-time saved block. `EnemyView_RepeatedDamageRestartsAndRestoresSavedIndexedBlock` verifies mid-animation restart, final pose/color/smoothness restoration, and a completed-animation replay that reaches white again.
- Real bug 2: a later full PlayMode regression intermittently checked restoration after a fixed `0.14` seconds before `EnemyView.Update()` had executed its completion frame. The production animation was unchanged; the test now waits until `IsDamagePlaying == false` with a realtime deadline. Focused job `985a7ec1` and the following full PlayMode run passed.
- Scored question: every hit must obtain its restart color from the Renderer currently displayed indexed block, not trust reused `_workingBlock` memory. The user correctly explained the cached block may no longer match the actual current material-slot values.

## 30-60 Second Interview Version

The combat rules already produced damage, but the result was visually easy to miss. I kept `BattleSession` unchanged and routed its existing `DamageResolved` result into two small View animations: a Pathfinder lunge and a surviving Drifter flash plus recoil. The main trade-off was using focused local update loops instead of introducing an animation framework. Enemy logical motion still owns the root Transform, visual motion touches only `VisualRoot`, and material state is preserved per Renderer material index. Fresh regression runs passed 317 EditMode and 35 PlayMode tests, including the authored Fast-speed victory smoke and retained screenshot.

## Owner Contribution Boundary

- AI-assisted implementation or tooling: AI 协助规划与编写 View 动画、indexed MPB 恢复和 PlayMode 测试，运行 UnitySkills 验证并整理截图及文档。
- Owner decisions, code reading, debugging judgment, and verification: 用户批准短突进、白闪、后坐与不改变战斗规则的设计，明确敌人受击只移动 `VisualRoot`，参与运行验收，并完成领域结果、outer root、VisualRoot、Renderer、indexed MPB、重复触发和状态式测试等待的原理复盘。
- Claims the owner can honestly make in an interview: 用户可以说明自己主导并验收了战斗反馈目标，理解并能讲解 `DamageResolved` 到 View 的单向数据流、逻辑位置与视觉偏移分离、逐材质槽状态恢复和两个真实回归问题；实现过程包含 AI 辅助，不声称全部代码由个人独立编写。

## Resume Material

- 主导并验收 AI 辅助的 Unity 战斗反馈增量，将既有 `DamageResolved` 路由为 Pathfinder 突进与 Drifter 白闪/后坐，在不修改战斗域的前提下保持 VisualRoot 和 indexed MaterialPropertyBlock 可恢复，并通过 317 项 EditMode、35 项 PlayMode 及 Fast Victory 运行验证。

## Verification Evidence

- Compilation: Unity diagnosis healthy with 0 active errors and 0 warnings after recompile.
- Standalone Windows build: Not required; this increment changes presentation-only View behavior and does not touch build configuration or pipeline code.
- EditMode: 317/317 passed, Unity test job `de8e6077`.
- PlayMode: 35/35 passed, Unity test job `16e763d4`.
- Runtime or standalone smoke test: the authored `BattlePrototype` ran at Fast speed, visibly started both feedback animations, and reached victory with blocking observed and life remaining.
- Visible artifact retained (video/screenshot/build/README): `Assets/Screenshots/phase-2c-combat-feedback.png`.

## Intentional Limits

This increment deliberately excludes death and leak animation, particles, audio, damage numbers, camera shake, animation assets, tween infrastructure, domain-rule changes, exhaustive shader/frame-rate matrices, and a standalone build. The minimum feedback loop is visible and verified without widening the slice.

## Deferred Risks

No concrete deferred risk was added during this increment. See `docs/backlog/technical-risks.md`.

## Next Smallest Playable Increment

Add a CP-backed deployment and retreat loop so the player can make one visible resource trade-off during the authored battle rather than deploying Pathfinder only once for free.

## Final Consolidated Review

四轮渐进复盘完成后，于 2026-08-05 单独交付完整 owner-facing 模块复盘；该汇总只整合已讲解的行为、实现、真实问题、证据、取舍和求职材料，不引入新的机制或测验。
