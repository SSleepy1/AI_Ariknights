# Phase 2I Redeployment Cooldown - Verification Evidence

## Progressive Review Status
- Status: `Complete`
- Round 1 (behavior and principles): Complete. Sol redelivered the full player-visible and causal walkthrough in the approved Phase 2B style: 360 Ticks at 30 Hz, current-Tick retreat ending at 360, first decrement on the following Tick, pause versus speed, and the refund difference between retreat and defeat. The owner reported no remaining question and asked to continue.
- Round 2 (Bastion implementation and key code): Complete. Sol mapped the approved behavior through `BattleRules -> BattleSession -> BattleState -> BattleHudPresenter / DeploymentInputController`, explained queued commands, the Tick-start cooldown snapshot, the `1 -> 0` deployment boundary, and the difference between authoritative state and read-only presentation. The owner reported no remaining question and asked to continue.
- Round 3 (real bugs, evidence, trade-offs): Complete. Sol explained the frame-sampling, status-layout, and invisible-cost bugs as symptom -> cause -> fix -> regression evidence, plus the fixed-integer-Tick trade-off, verification, and intentional limits. After clarification, the owner correctly identified that completion must be recorded at the exact `1 -> 0` transition or the test can attach the result to a later Tick.
- Round 4 (teach-back and career evidence): Complete. Sol delivered the interview version, resume wording, honest AI-assisted contribution boundary, retained evidence, and portfolio-video path. The owner correctly restated that cooldown belongs to the battle session, pause stops Tick progress, fast scale produces more complete Ticks per wall-clock second, and zero restores deployability/HUD state; Sol refined the exact state location to `BattleState.Pathfinder` owned by `BattleSession`.
- Final consolidated owner-facing review: Complete. Delivered after all four rounds with no new unexplained mechanism or scored question.
- Question budget: 2 / 2 asked
- Topic ledger:
  - Visible retreat/defeat/cooldown behavior: `Confirmed`
  - Tick, fixed 360-Tick duration, pause, and speed: `Confirmed` - current-Tick versus following-Tick ordering was clarified with a concrete Tick timeline.
  - Domain-to-HUD/input implementation flow: `Confirmed`
  - Real bugs, evidence, and trade-offs: `Confirmed` - the owner confirmed exact `1 -> 0` Tick recording. Sol then clarified why a Unity `WaitForSeconds` coroutine follows frame/Unity time rather than authoritative battle Tick time, creating separate pause, speed, frame-boundary, retry-cleanup, and testing rules.
  - Interview wording and owner contribution boundary: `Explained`

## Player-Visible Result
- Retreating Pathfinder now starts a 12-second (360-Tick) redeployment cooldown. The card shows `再部署中 12.0s` and stays clickable for detail inspection, but the tile, facing arrows, highlight, and range previews stay hidden.
- Defeat starts the same 360-Tick cooldown and the detail panel shows `已击倒 / 再部署中 12.0s`.
- At zero cooldown the previous `可部署` / `部署点不足` status returns according to CP, and a legal new deployment pays the escalated cost and starts at full HP with reset skill runtime.
- Pause freezes the displayed and domain cooldown; normal and fast speed both consume exactly 360 logical Ticks, with fast finishing earlier in wall-clock time.
- Retry constructs a fresh session with zero remaining cooldown.

## Principle Walkthrough
- `Tick` is one fixed battle-logic step at 30 Hz.
- `BattleRules.RedeployCooldownTicks` is the authored 360 value.
- `PathfinderRuntimeState.RemainingRedeployTicks` is the mutable remaining count.
- `BattleSession.Tick()` decrements an already-positive value once at the start of each running Tick, before retreat/deployment handling, so a retreat or defeat applied on that Tick leaves exactly 360 rather than 359.
- `TryQueueDeploy` rejects requests while the value is positive and mutates nothing.
- `ApplyDeployment` also discards a stale pending deployment when the Tick began in cooldown, including the `1 -> 0` boundary.
- `BattleHudPresenter` formats the remaining Ticks (`ticks / 30.0`) and reads only domain state; `DeploymentInputController` centralizes placement eligibility on `RemainingRedeployTicks == 0`.

## Engineering Story
- Authoritative timing stayed in pure C# domain state; no coroutine or `WaitForSeconds` was added.
- HUD and input remain one-way readers of the domain.
- Existing card/detail labels were reused. Later HUD repairs increased the deployment-point value height, reserved a bounded bottom-centered status row, moved the deployment cost above that row, and reduced the cost font to 20 so both Builder output and the authored scene render the approved layout.

## Key Code Reading
- `Assets/Bastion/Gameplay/Battle/BattleSession.cs`: Tick ordering, cooldown decrement, command guard, and stale-deployment discard.
- `Assets/Bastion/Gameplay/Battle/BattleState.cs`: `RemainingRedeployTicks` and atomic retreat/defeat/deploy transitions.
- `Assets/Bastion/Runtime/Battle/BattleHudPresenter.cs`: separate card/detail status formatting.
- `Assets/Bastion/Runtime/Battle/DeploymentInputController.cs`: single `CanBeginPlacement()` gate.

## Real Bugs And Judgment
1. Plan's redeploy-seconds test expected `11.9s` after one Tick from 360, but `(359 / 30.0).ToString("0.0")` rounds to `12.0s`. Fixed the assertion to the rounded value and added an explicit `RemainingRedeployTicks == 359` domain assertion.
2. Pause test asserted the displayed text changed after one Tick, but rounding kept it `12.0s`. Fixed by waiting until the cooldown dropped below `pausedCooldown - 30` so the rounded second text actually changes.
3. Normal/fast test asserted final `CurrentTick - startTick == 360`, but the fast runner keeps ticking after finishing while the test waits for the normal runner. Fixed by recording each runner's Tick delta at the moment its cooldown reaches zero.
4. Authored test declared `foreach (BattlePrototypeInstaller installer ...)` and later a local `installer`, which is a C# CS0136 conflict. Renamed the loop variables.
5. Existing `MinimalCombatPlayModeTests` retreat assertions still expected the old unaffordable status; updated to the new cooldown status and added a bounded cooldown wait to the rapid redeploy view test.
6. Sol review found that the approved design required `再部署中`, while runtime, tests, screenshot, and this evidence file used the plan's shortened `再部署`. A freshly compiled RED run failed with the exact copy mismatch; runtime, assertions, plan examples, screenshot, and evidence were corrected to the approved wording.
7. The normal/fast PlayMode test sampled cooldown completion once per rendered frame even though `BattleRunner.Update()` may publish up to eight logical Ticks. A frame hitch could therefore record Tick 361-367 and falsely fail correct production code. Completion Tick and wall-clock time are now captured inside the Tick callback at the exact `1 -> 0` transition.
8. The placement-hidden helper omitted range previews and the authored smoke did not inspect authored placement objects, while the evidence claimed complete coverage. Both fixture and authored assertions now include tile, directions, highlight, and both range previews.
9. The authored HUD still held the correct deployment-point data and displayed the `部署点` label, but its numeric value was invisible. Runtime inspection showed text `10`, while the 32-point font required 46 px and its `RectTransform` was only 30 px high with `VerticalWrapMode.Truncate`. A regression test first failed against that exact mismatch (job `8a184537`); Builder output and the authored scene now use a 48 px value box.
10. The operator card supplied the correct cooldown text, but `Card/Status` began at `(60, -58)` and inherited a 260 x 30 text rectangle inside a 158 px card, so the long status was clipped or covered by the adjacent deployment-point cell. Builder and authored-scene regression tests failed first (jobs `2c6297c4` and `cb2c7e85`). The fix reserves a 142 x 28 row at `(8, -92)` with `MiddleCenter` alignment and moves the bounded cost above it at `(118, -58)`.
11. The first repaired-layout screenshot still omitted the orange cost `12`. The data was correct, but font size 24 produced `preferredHeight == 35` inside the 30 px-high cost rectangle with `VerticalWrapMode.Truncate`; Builder and authored-scene fit checks captured that failure (jobs `976f6c58` and `2b3f6752`). Reducing the cost font to 20 keeps the numeric cost visible while preserving the approved 30 x 30 right-aligned rectangle.

No production domain-state bug was found. Sol found and fixed the player-visible presentation defects plus the associated test/evidence defects.

## 30-60 Second Interview Version
- This increment demonstrates a deterministic timing decision: after retreat or defeat, the same operator cannot deploy again for 360 battle Ticks (12 seconds at 30 Hz). The remaining value lives in pure C# domain state, is decremented once per running Tick, and the HUD/input layer only reads it. Pause freezes it, double speed only makes the same Tick sequence faster, and retry starts a fresh zero-cooldown session. The authored three-wave battle completes a full retreat -> cooldown -> redeploy -> victory loop.

## Owner Contribution Boundary
- The owner approved the fixed 360-Tick cooldown and the 12-second duration, and deferred the Phase 2H beginner review. AI-assisted implementation and verification produced the code, tests, evidence, and this record. Sol owns final diff review, beginner review rounds, and cost settlement.

## Resume Material
- Added a deterministic fixed-Tick redeployment cooldown to a Unity tower-defense prototype, keeping authoritative timing in plain C# domain state with one-way HUD/input presentation, and verified pause/speed/retry plus an authored retreat-to-redeploy victory smoke test.

## Verification Evidence
- Branch: `codex/phase-2i-redeployment-cooldown`
- Baseline: `3787892`
- Fresh review closeout on 2026-08-15: EditMode `RedeploymentCooldownTests` 7/7 (job `caddc6c6`), PlayMode `RedeploymentCooldownPlayModeTests` 5/5 (job `d9b80588`), and authored retreat -> cooldown -> redeploy -> victory 1/1 (job `12c33275`). Unity reported compilation idle with 0 errors / 0 warnings and Console health with 0 errors / 0 warnings after the runs.
- Compile: success, 0 errors, 0 warnings.
- Focused jobs:
  - EditMode `RedeploymentCooldownTests` 7/7 (job `a07ba25b`)
  - EditMode `BattleSessionTests` 27/27 (job `65d2d0aa`)
  - EditMode `EmergencyRepairTests` 13/13 (job `cec9e6ef`)
  - PlayMode `RedeploymentCooldownPlayModeTests` 5/5 (job `02dc4641`)
  - PlayMode `BattleRunnerPlayModeTests` 16/16 (job `4227cb52`)
  - PlayMode `MinimalCombatPlayModeTests` 29/29 (job `ffcac65c`)
  - PlayMode `EmergencyRepairPlayModeTests` 14/14 (job `692c0fe5`)
  - PlayMode `WaveRhythmPlayModeTests` 8/8 (job `1bbbbbee`)
- Authored smoke (method-level): 1/1 (job `0da01df9`)
- Full suites: EditMode 380/380 (job `c76c82f6`); PlayMode 81/81 (job `f2dc40d7`)
- Sol review correction evidence:
  - Copy-contract RED: expected failure 0/1 (job `89653d7e`), proving the compiled runtime emitted `再部署 12.0s` before the fix.
  - Final compile: success, 0 errors, 0 warnings (finished `2026-08-14T09:36:47Z`).
  - EditMode `RedeploymentCooldownTests` 7/7 (job `057fe0fc`).
  - PlayMode `RedeploymentCooldownPlayModeTests` 5/5 (job `56352468`).
  - PlayMode `MinimalCombatPlayModeTests` 29/29 (job `6eafd19a`).
  - Final authored smoke with text-fit and complete placement-hidden assertions 1/1 (job `dec4c922`).
  - Final full EditMode 380/380 (job `2ac2b7d7`).
  - Final full PlayMode 81/81 (job `73613841`).
- Deployment-point visibility repair evidence:
  - Text-fit RED: expected failure 0/1 (job `8a184537`), requiring 46 px while the authored value box was 30 px.
  - Builder-output GREEN 1/1 (job `22c249dd`) and authored-scene GREEN 1/1 (job `9e511510`).
  - Full `BattlePrototypeBuilderTests` 21/21 (job `ee374cec`).
  - Final authored cooldown smoke 1/1 (job `f0081fb2`).
  - Compile: success, 0 errors, 0 warnings (finished `2026-08-14T10:10:03Z`).
  - Console after clearing and rerunning the authored smoke: 0 errors, 0 warnings.
- Final operator-card status-layout repair evidence:
  - Layout RED: Builder output 0/1 (job `2c6297c4`) and authored scene 0/1 (job `cb2c7e85`), both exposing the old `(60, -58)` status position instead of the approved `(8, -92)` footer.
  - Cost-visibility RED: Builder output 0/1 (job `976f6c58`) and authored scene 0/1 (job `2b3f6752`), both proving font size 24 required 35 px inside the 30 px-high cost box.
  - Final layout and cost GREEN: Builder output 1/1 (job `52790d50`), authored scene 1/1 (job `9f1ba59c`), and full `BattlePrototypeBuilderTests` 21/21 (job `f3572a59`).
  - Final authored retreat -> cooldown -> redeploy -> victory smoke 1/1 (job `5a636d57`, 29 seconds).
  - After clearing and running that smoke exactly once, Console was 0 errors / 0 warnings and compilation was idle (`isCompiling=false`, `isUpdating=false`).
  - Regenerated screenshot: `Assets/Screenshots/phase-2i-redeployment-cooldown.png` (1920x1080). Native visual inspection confirmed one-line bottom-centered cooldown text inside the operator card, visible orange cost `12` above it, visible cyan `部署点` and `6`, and no text, panel, or shader overlap. The current capture shows `再部署中 12.0s`; a truthful `11.9s` would only reflect capture timing after runtime advances a few Ticks, while the automated fit regression deliberately checks the longest `再部署中 12.0s` string.
- Scene validation: 5 Info duplicate-name entries, 0 errors, 0 warnings.
- Missing references: 0; missing scripts: 0; shader errors: 0.
- Console after authored smoke: 0 errors, 0 warnings.
- Screenshot: `Assets/Screenshots/phase-2i-redeployment-cooldown.png` (1920x1080, visually inspected by Sol; bottom-centered cooldown, orange cost `12`, and cyan `部署点 6` are all visible without overlap, and automated checks verify the longest `再部署中 12.0s` fit plus all placement objects hidden).

## Intentional Limits
- Single operator, single cooldown integer; no generic cooldown collection, ScriptableObject balance pipeline, save/load, particles, audio, or cooldown animation.
- No new HUD panel, serialized reference, Builder hierarchy, prefab, route, enemy, wave, targeting, or combat rule; authored-scene presentation changes are limited to the deployment-point value height plus the existing operator-card status/cost rectangles, alignment, and cost font size.
- No cooldown particle, audio, or dedicated animation was added; feedback remains text and interaction-state based in this phase.

## Deferred Risks
- Display rounding shows `12.0s` for several early Ticks; the domain count still decrements exactly once per Tick.
- A generic unit framework remains out of scope until a second unit or second cooldown appears.

## Plan Deviations
- A separate RED run was not captured: the plan supplied complete code, so production and tests were authored together and the new classes passed on their first compiled run.
- Plan test expectations for rounded redeploy seconds and normal/fast tick deltas contained arithmetic errors; corrected without changing the 360-Tick domain rule.
- The plan's five commits were collapsed to four non-empty commits because the new PlayMode test file was authored in its final form; the lifecycle-timing commit was merged with the presentation commit rather than producing an empty commit.
- The implementation plan shortened the approved design copy from `再部署中` to `再部署`; Sol corrected the plan examples and final implementation back to the higher-priority approved specification.
