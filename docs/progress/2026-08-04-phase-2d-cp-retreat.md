# Phase 2D CP Deployment And Retreat Review

## Progressive Review Status

- Status: `Complete` - final consolidated owner-facing review delivered on `2026-08-05`.
- Round 1 - behavior and principles: `Completed`.
- Round 2 - Bastion implementation and key code: `Completed`.
- Round 3 - real bugs, evidence, and trade-offs: `Completed`.
- Round 4 - teach-back and career evidence: `Completed`.
- Final consolidated owner-facing review: `Completed` on `2026-08-05`.
- Topics to revisit: immediate command validation versus next-Tick application; CP and command atomicity; domain state versus View state; Unity `Destroy` end-of-frame timing; test discovery/import behavior; the Task 4 CP wait loop should gain a bounded tick limit in a future review.

## Player-Visible Result

The battle starts at 10 CP. Pathfinder costs 8, then 12, then 16; CP recovers by 1 every 30 domain ticks. The player selects the card, deployment tile, and a facing direction. Deployment applies on the next Tick. While Pathfinder is on the field, the original Bastion `CommandDock` shows `ON FIELD` and exposes `RETREAT`. Retreat applies on the next Tick, refunds `floor(min(last paid cost * 0.5, base cost))`, removes the Pathfinder View, releases blocks without rewinding enemy route progress, and permits a later redeployment.

The 1920x1080 artifact shows the bottom-right dock after the second deployment: CP 0, next cost 16, `ON FIELD`, and `RETREAT`, alongside the unchanged top-right LIFE / ENEMIES HUD.

## Principle Walkthrough

- Input data: `BattleRules` owns initial/max CP, the 30-Tick recovery interval, base cost 8, and the 8/12/16 progression.
- State changes: `BattleSession` accepts or rejects commands; `BattleState` and `PathfinderRuntimeState` hold CP, deployment history, cost, direction, and deployed state.
- Step-by-step mechanism: UI submits a command only. The next `BattleSession.Tick()` recovers CP, applies retreat, applies deployment, then continues spawn, block, attack, movement, leak, and outcome processing. `BattleHudPresenter` reads state; `BattlePrototypeInstaller` only synchronizes GameObject Views.
- Beginner concepts: a Tick is one deterministic domain update, not necessarily one rendered frame; a View is the visible GameObject, not the gameplay truth; `Destroy` completes at the end of a rendered frame.
- Common misconception: hiding or destroying the Pathfinder model is not a retreat. The domain must first change deployment/blocking state; the Installer then mirrors that truth.

## Engineering Story

- Architecture boundary: `BattleRules -> BattleSession -> BattleState -> HUD/Installer`. UI never edits CP or deployment state, and a Transform never feeds combat truth back into the domain.
- One meaningful trade-off: the increment omits a 35-second cooldown, multiple operators, TMP, and retreat animation. The short authored battle can therefore demonstrate a complete resource-choice loop instead of adding systems that cannot yet be judged in play.
- Why this scope fit the internship portfolio goal: it adds a visible decision, deterministic rules, authored UI, View lifecycle handling, and regression evidence without introducing a general economy or roster framework.

## Key Code Reading

```csharp
State.CurrentTick++;
_tickResults.Clear();
RecoverCommandPoints();
ApplyRetreat();
ApplyDeployment();
SpawnScheduledEnemy();
ClearInvalidRelationships();
EstablishBlocksForEnemiesAtDeploymentNode();
ResolvePathfinderAttack();
ResolveDeaths();
AdvanceAliveUnblockedEnemies();
ResolveLeaks();
ResolveOutcome();
```

This order is the invariant: queued commands become one atomic state transition before blocking, attacks, and movement. Retreat therefore releases an enemy before that Tick's movement, while deployment cannot expose a paid-but-not-deployed half-state.

## Real Bugs And Judgment

- Real bug 1: Task 3's authored Builder still produced legacy `HUD/Card`, while the presenter needed new CP/cost/status/retreat serialized references. RED jobs `a6a42eaa` and `d4ceed30` failed with a HUD null reference and `Legacy HUD/Card must not remain`. The Builder created `HUD/CommandDock`, removed the old card, and assigned all references. The authored contract and fresh full EditMode run now pass.
- Real bug 2: Task 4's `SyncPathfinderView()` returned immediately when the domain was undeployed, leaving the old model alive. RED PlayMode job `0af9b604` was 0/1: expected zero withdrawn Views, actual one. The undeployed branch now destroys the old GameObject and clears the reference; fresh PlayMode plus runtime evidence shows View `1 -> 0 -> 1` across retreat and redeployment.
- Final verification finding: full PlayMode job `a915c410` exposed one stale installer fixture after the HUD contract expanded. The fixture lacked four new HUD references, so Installer validation logged an unexpected error. Commit `e9993c7` updated only that fixture; focused job `090effa5` passed 1/1 and fresh full PlayMode passed 37/37.

## 30-60 Second Interview Version

I helped define and review a CP-based deployment loop for a deterministic tower-defense prototype. Battle rules and command processing stay in a pure C# session: UI only queues deploy or retreat, and the next 30 Hz Tick applies cost, refund, blocking, and movement in a fixed order. We chose a small 8/12/16 cost curve and partial refund rather than adding cooldowns or multiple operators. Regression suites and an authored Bootstrap smoke verified CP 10 to 2, retreat/refund, enemy movement continuity, View removal and recreation, second deployment, and a legal Victory.

## Owner Teach-Back And Corrections

The owner restated the main flow as: UI collects the deployment cell and facing; the battle system processes the command on a Tick; the deployed Pathfinder can establish blocking and attack; retreat changes the blocked enemy's `IsBlocked` state so it can continue moving; and the visible unit follows the battle result.

Confirmed understanding:

- `BattleSession` owns combat outcomes while HUD and GameObject Views present them.
- Releasing `IsBlocked` before movement lets the enemy continue from its existing route position in the same Tick.
- If combat facts are correct and enemies move but a model remains visible, investigate View synchronization before changing domain rules.

Corrections retained for spaced review:

- `TryQueueDeploy()` validates the completed command immediately; the accepted command waits until the next Tick only for atomic cost deduction and deployment-state mutation.
- The Tick does not generically "record operator attributes." Deployment stores the approved cell, facing, paid cost, deployment count, next cost, and attack timing; blocking is evaluated later in the ordered Tick.
- Deployment does not guarantee an attack. Pathfinder attacks only when a legal target exists and the attack timing permits it.

Interview-ready Chinese version:

> UI 先收集完整的部署地格和朝向，并立即检查命令是否合法，但不会直接修改 CP 或场上状态。下一次固定 Tick 会把扣费和部署作为一次完整状态变化执行，再按顺序处理阻挡、攻击和敌人移动。撤退也在 Tick 中完成退款、离场和解除阻挡，因此敌人会从原来的路线位置继续移动。Unity 的 HUD 和模型只读取这些结果；如果战斗数据正确而模型没有消失，我会优先检查 View 生命周期同步。

## Owner Contribution Boundary

- AI-assisted implementation or tooling: AI agents assisted planning, implementation, UnitySkills automation, test execution, runtime inspection, screenshot capture, and documentation drafting.
- Owner decisions, code reading, debugging judgment, and verification: the owner approved the behavior, CP values, bottom-right UI direction, Tick/blocking/domain order, and scope trade-offs; explained why unblock must precede movement; and correctly localized a stale model to View synchronization from the evidence that CP, `IsBlocked`, and enemy movement were already correct. The distinction between immediate command validation and next-Tick application was corrected during teach-back and remains a review topic.
- Claims the owner can honestly make in an interview: the owner directed and reviewed the feature's product and engineering decisions, can explain the state flow and key bugs, and verified the resulting playable loop; this was AI-assisted work, not a claim of sole independent coding.

## Resume Material

- Directed and reviewed an AI-assisted Unity combat increment that added deterministic CP deployment, atomic retreat/refund, View lifecycle synchronization, an authored command dock, and verified redeployment through 329 EditMode and 37 PlayMode tests plus a runtime Victory smoke.

## Verification Evidence

- Compilation: final forced compile finished `2026-08-04T09:48:03.3401771Z` in 236 ms with 0 errors and 0 warnings; `debug_get_errors` returned 0. The compile endpoint is synchronous status evidence and does not assign a test-style job ID.
- Authored scene validation: `BattlePrototype.unity` was non-dirty; missing references 0; EventSystem, BattleHudPresenter, and CommandDock each exactly one. The general validator reported 0 errors / 0 warnings and four non-blocking duplicate-name Info entries (`Tile_3_2`, `Value`, `Accent`, `Label`). The fresh authored contract covers all eight HUD references.
- Standalone Windows build: `Not required` because this is a small gameplay/UI increment with no build or platform pipeline change.
- EditMode: discovery job `3f3abe63` found 329; full job `0f05245e` passed 329/329 with failed/skipped/inconclusive/other all 0.
- PlayMode: discovery job `48b7c102` found 37; full job `63e80112` passed 37/37 with failed/skipped/inconclusive/other all 0. This includes `AuthoredBattlePrototype_WestDeploymentReachesVictoryAndBlocksEnemy` as deterministic block/attack evidence.
- Runtime smoke: main Bootstrap play job `44a309e9`. Paused initial HUD read CP 10 / cost 8 / `PATHFINDER`; Card -> DeploymentTileButton -> West produced CP 2 / cost 12 / `ON FIELD` / View 1. `ObservedBlockedEnemy` became true while outcome remained Running. Retreat changed CP 6 -> 10, status to `PATHFINDER`, View 1 -> 0, and enemies continued forward (for example Drifter-3 x -5.7 -> -5.3). At CP 12 the second event chain produced CP 0 / cost 16 / `ON FIELD` / View 1, then reached Victory with LIFE 1.
- Runtime console: follow-up runtime capture job `71e086c6` started capture after PlayMode reload and reached Victory/LIFE 2. Capture source was `capture`: 0 warnings, errors, exceptions, or asserts; its only entry was a UnitySkills self-test Log. A prior pre-reload capture was correctly excluded after UnitySkills reset it during domain reload and logged its own `Thread was being aborted` transport error.
- Visible artifact retained: authored direct-play capture job `a597123c`, `Assets/Screenshots/phase-2d-cp-retreat.png` and `.meta`. Actual file is 1920x1080, 16:9, non-empty; original/high inspection confirmed readable CP/cost/status/RETREAT and LIFE/ENEMIES, correct orientation, and no clipping or overlap. The dock is authored at right/bottom 24 px; contract tests lock the exact geometry.

## Acceptance Review

1. CP starts at 10, recovers every 30 Tick to 99, and stops after outcome: covered by domain tests and full EditMode.
2. Invalid/insufficient/duplicate deployment requests are side-effect free: covered by domain tests.
3. Accepted deployment deducts and deploys atomically on the next Tick: covered by Tick-order tests and runtime CP 10 -> 2.
4. Retreat applies atomically, refunds from last paid cost, releases blocks, and preserves route progress: covered by EditMode and live CP/movement evidence.
5. Costs progress 8 -> 12 -> 16 and the player-visible loop reaches a second deployment: covered live.
6. Pathfinder View and HUD remain synchronized through `1 -> 0 -> 1`: covered by lifecycle PlayMode and live inspection.
7. The bottom-right dock has 24 px authored offsets and no overlap at 1920x1080: covered by Builder geometry tests and visual inspection.
8. Existing movement, blocking, targeting, damage, feedback, material restoration, victory, and defeat paths remain green: covered by fresh full suites and authored runtime Victory.

## Intentional Limits

No 35-second cooldown, multiple operators, roster, skills, TMP migration, retreat animation, audio, or general economy framework was added. These would expand the surface before the current resource-choice loop receives owner-facing review.

## Deferred Risks

No new backlog file was created. Minor review topic: the CP wait loop in the Task 4 lifecycle test should use a bounded Tick count so a future regression fails clearly instead of waiting indefinitely; it is not a current blocker.

## Next Smallest Playable Increment

Not authorized. Complete the pending Phase 2D and earlier module reviews, then let the owner approve the next player-visible increment.

## Final Consolidated Review

`Completed` on `2026-08-05`. The owner-facing long-form review was delivered after all four progressive rounds without introducing new mechanics or an additional quiz.
