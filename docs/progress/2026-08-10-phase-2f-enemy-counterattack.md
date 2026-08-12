# Phase 2F Enemy Counterattack And Pathfinder Life Review

## Progressive Review Status

- Status: `Complete` - implementation, verification, all four owner-facing rounds, and the consolidated review are complete.
- Round 1 - behavior and principles: `Completed` - owner correctly identified Tick 230 as the first attack and that domain HP changes before animation.
- Round 2 - Bastion implementation and key code: `Completed` - class responsibilities, one-way result routing, and the key enemy-attack code were explained.
- Round 3 - real bugs, evidence, and trade-offs: `Completed` - real defect chains, release gates, verification evidence, and intentional scope limits were explained; owner got the outcome of the lethal same-Tick case but initially attributed it to blocking rather than death-resolution order.
- Round 4 - teach-back and career evidence: `Completed` - owner explained the lethal same-Tick order and both attack eligibility checks; the over-broad statement that Pathfinder attacks only blocked enemies was corrected to blocked-target priority followed by in-range targeting.
- Final consolidated owner-facing review: `Completed` - delivered after the four separate rounds without adding another scored question.
- Question budget: `2 / 2` scored questions used.
- Topics to revisit: Pathfinder target selection prioritizes blocked enemies but may select an unblocked enemy in attack range; retiring View versus active View can be reviewed again if the owner asks.

### Review Coverage Ledger

| Topic | State | Evidence / next action |
|---|---|---|
| Enemy first-hit delay and repeated attack interval | `Confirmed` | Owner calculated Tick 230 from block Tick 200 plus the 30-Tick interval. Do not re-quiz. |
| Same-Tick Pathfinder attack, enemy death, counterattack, defeat release, and movement | `Confirmed` | Owner restated attack -> death -> block release -> counterattack eligibility; clarified that death is the authoritative state and current code also fails the later blocked check. |
| Pathfinder target selection priority | `Explained` | Blocked enemies are selected first; when none exist, a living enemy inside the facing-dependent attack range may still be selected. |
| BattleState truth versus one-shot presentation results and View animation | `Explained` | Owner already confirmed HP changes before animation; Round 2 maps that principle to the concrete classes. |
| Root Transform versus child `VisualRoot` | `Explained` | Round 3 connects authoritative domain position with attack lunge, recoil, and defeat sink on the visible child only. |
| Indexed `MaterialPropertyBlock` capture and restoration | `Explained` | Round 3 explains per-material-slot capture/restore and why renderer-wide clearing loses unrelated state. |
| Defeated retiring View and immediate full-HP redeployment | `Explained` | Round 3 explained that the retiring model is no longer an active battle unit while a new deployment receives fresh domain state and a new View. |
| Real bugs, TDD evidence, and completion conditions | `Explained` | Round 3 covers zero attack direction, UI overlap, Chinese text clipping, RED/regression evidence, and condition-based completion. `RED test` and `regression test` were defined once for this module; do not repeat them unless the owner requests clarification. |
| Interview wording and honest contribution boundary | `Explained` | Round 4 and the consolidated review provide the interview version, resume bullet, portfolio evidence, and explicit AI/owner contribution boundary. |

## Player-Visible Result

Blocked enemies now wait one full attack interval before counterattacking and then attack on a fixed Tick schedule. Enemy models lunge, Pathfinder recoils and flashes, and the lower-left detail panel reads current/max life from battle state. A defeated Pathfinder releases every blocked enemy in the same Tick, becomes unclickable, flashes red and sinks, while a new full-life Pathfinder can be deployed before the old defeat animation finishes. A timely west-facing deployment still reaches Victory with positive but reduced Pathfinder life.

The retained 1920x1080 screenshot shows a live counterattack state: the detail panel is open, the operator identity is readable, and life is `340 / 360` with a matching fill bar. This is an intermediate captured state, not a claim that every completed battle ends at exactly 340 HP.

## Principle Walkthrough

- Input data: `BattleRules` defines Pathfinder max life 360, enemy damage 20, and an enemy attack interval of 30 Ticks.
- State changes: establishing a block schedules the enemy's first attack; due attacks subtract domain HP; zero HP marks Pathfinder defeated, clears deployment, and releases blocks.
- Step-by-step mechanism: the Pathfinder attacks first, dead enemies settle, surviving due enemies counterattack in sequence order, Pathfinder defeat is resolved, released enemies move, leaks settle, and outcome is decided.
- Beginner concepts to define: a Tick is one deterministic battle update; domain state is the authoritative data even with no models; a presentation result is a one-time notice telling Unity which feedback to play; a View is the visible GameObject; `VisualRoot` is the child model moved only for visual feedback.
- Common misconception: the attack animation does not cause damage. `BattleSession` has already changed HP before the Installer routes a result to the Views and HUD.

## Engineering Story

- Architecture boundary: `BattleRules -> BattleSession -> BattleState + BattlePresentationResult -> BattlePrototypeInstaller -> EnemyView / PathfinderView / BattleHudPresenter`.
- One meaningful trade-off: Phase 2F extends the current single-operator/single-enemy battle instead of introducing a generic combatant, armor, damage type, healing, skill, or roster framework. This keeps Tick order explicit and interview-readable.
- Why this scope fit the internship portfolio goal: the increment demonstrates deterministic combat ordering, domain/presentation separation, Unity object lifecycle handling, material-state safety, localized HUD authoring, and regression-based debugging in one playable slice.

## Key Code Reading

```csharp
ResolvePathfinderAttack();
ResolveDeaths();
ResolveEnemyAttacks();
ResolvePathfinderDefeat();
AdvanceAliveUnblockedEnemies();
ResolveLeaks();
ResolveOutcome();
```

This order is the central invariant. An enemy killed by Pathfinder cannot counterattack later in the same Tick. If a surviving enemy deals lethal damage, Pathfinder defeat releases all blocks before movement, so released enemies continue along their current route in that same Tick rather than waiting for the next rendered frame.

## Real Bugs And Judgment

- Real bug 1 - overlapping attacker position: the blocked enemy and Pathfinder can share the same logical cell center. Subtracting their positions then produced a zero attack direction, so domain damage occurred but the enemy lunge could disappear. Commit `21ac8f9` falls back to the direction opposite Pathfinder facing when the vector is zero; the result-routing and full PlayMode suites cover the path.
- Real bug 2 - life bar and retreat overlap: Builder placed `Retreat` at `(208, 48)` inside a bottom action area, making it overlap the life bar. RED job `41b111fb` expected `(208, 0)` and observed `(208, 48)`. Commit `f2641ef` corrected the authored position; scene contracts, authored smoke, and screenshot inspection verify the separation.
- Real bug 3 - Chinese identity text clipping: the title, large `寻` portrait, and operator name inherited the generic 30-pixel text-box height, so Source Han Sans CN truncated them even though their string values and references were correct. RED job `5f4e19d4` reproduced Title `30 < 34`; a second RED job `7473ff2e` used Unity's font calculation and reproduced Portrait `76 < preferredHeight 92`. Commit `9d8f912` sets `34 / 92 / 36`, adds a `preferredHeight` regression contract, rebuilds the scene, and the final screenshot shows all three texts.

## 30-60 Second Interview Version

I directed and reviewed an AI-assisted Unity combat increment that added deterministic enemy counterattacks and a complete Pathfinder life cycle. The pure C# `BattleSession` owns attack timing, HP, defeat, block release, movement, and outcome in a fixed Tick order; Unity Views only consume one-shot results to play lunge, recoil, flash, and defeat feedback on child `VisualRoot` objects. We preserved indexed material property blocks exactly, allowed an old defeat View to retire while a fresh deployment appears, and verified the result with 338 EditMode tests, 53 PlayMode tests, an authored Bootstrap-to-Victory smoke, scene validation, and a clean Console.

## Owner Contribution Boundary

- AI-assisted implementation or tooling: AI agents assisted specification, plan execution, C# implementation, Builder/scene generation, tests, UnitySkills automation, screenshot capture, review, and documentation drafting.
- Owner decisions, code reading, debugging judgment, and verification: the owner approved the counterattack specification and fixed Tick order, chose death before leak settlement and block release before movement, required Arknights-inspired information hierarchy without copied assets, required Chinese UI and operator identity, and required beginner-first reviews plus condition-based completion checks.
- Claims the owner can honestly make in an interview: after completing the four review rounds and teach-back, the owner can describe and defend the behavior, architecture boundary, Tick-order decisions, real bugs, and verification evidence. This is AI-assisted work, not a claim of sole independent implementation.

## Resume Material

- Directed and reviewed an AI-assisted Unity combat increment with deterministic 30 Hz enemy counterattacks, Pathfinder HP/defeat/redeployment, one-way View feedback, indexed material-state restoration, and regression evidence across 338 EditMode and 53 PlayMode tests.

## Verification Evidence

- Branch and commits: `codex/phase-2f-enemy-counterattack`; feature and repair commits from `114fa7b` through `9d8f912`. No push was performed.
- Compilation and Console: final Unity health batch on 2026-08-12 reported `isCompiling=false`, `isUpdating=false`, and 0 errors/exceptions.
- Scene validation: `BattlePrototype` reported 0 errors, 0 warnings, 0 missing references, and 0 missing scripts including Prefabs. Five duplicate-name Info groups remain for generated generic names: `Label`, `Tile_3_2`, `Selection`, `Value`, and `Accent`.
- Standalone Windows build: `Not required` because this is a small gameplay/UI increment with no build or platform pipeline change.
- EditMode: final full job `7e9a8561` passed 338/338; failures, skips, inconclusive, and other results were 0.
- PlayMode: final full job `e9ee4f7f` passed 53/53; failures, skips, inconclusive, and other results were 0.
- Focused domain order: job `f6398569` passed the lethal first counterattack, later-attacker stop, release, same-Tick movement, and redeployment path.
- Focused View lifecycle: job `e360feb7` passed rapid redeployment while the old defeated View was still retiring.
- Authored runtime smoke and screenshot: final authored Bootstrap/West/Victory job `a09bc63d` passed. It waited for actual deployment, attack animation, damage animation, reduced HP text, and terminal outcome rather than using elapsed time as success evidence. Victory, positive life, `0 < HitPoints < 360`, and fresh screenshot creation were asserted.
- Visible artifact retained: `Assets/Screenshots/phase-2f-enemy-counterattack.png` and `.meta`, 1920x1080. Manual inspection confirmed readable Chinese identity and `340 / 360`, matching fill width, no life-bar/button overlap, upright gameplay objects, and no copied Arknights assets.
- Release gates: root position writes exist only in `EnemyView.Refresh()` and `PathfinderView.Refresh()`; attack, hit, and defeat feedback move child `VisualRoot`. Indexed color restoration uses `GetPropertyBlock(..., materialIndex)` and indexed `SetPropertyBlock(..., materialIndex)`; no renderer-wide clear or `renderer.material(s)` access exists.

## Intentional Limits

No armor, damage types, healing, skills, ranged enemies, multiple operator types, redeployment cooldown, generic combatant framework, pooling, audio, or standalone build was added. The prototype keeps one fixed enemy damage/rate and one Pathfinder life pool so the complete loop remains visible, deterministic, and explainable.

## Deferred Risks

No new blocking risk was found. A previously reviewed minor test-isolation debt remains in `Disable_RemovesUiListenersAndStopsInstallerTicks`: several inline UI fixture objects are not parented to the fixture owner. It did not affect the complete 53/53 PlayMode run and should be revisited only when that fixture changes or leaked objects reproduce a failure.

## Next Smallest Playable Increment

Not selected. The Phase 2F review gate is now complete; choose the next demonstrable module separately rather than expanding Phase 2F.

## Final Consolidated Review

`Completed`. All four owner-facing rounds occurred separately. The consolidated review was delivered afterward as a study and interview reference, using only mechanisms already taught or clarified during those rounds.
