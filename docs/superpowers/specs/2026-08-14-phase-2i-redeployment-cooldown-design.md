# Phase 2I: Pathfinder Redeployment Cooldown

## Status

- Design direction approved by owner: `A`, 2026-08-14.
- Cooldown duration approved: `12 seconds = 360 battle Ticks`.
- This document is a design specification only. No implementation is authorized until the owner reviews this file and an implementation plan is approved.
- Phase 2H beginner review remains deferred by the owner and is not marked complete by this increment.

## Player-Visible Outcome

After Pathfinder retreats or is defeated, the operator card remains visible but cannot begin deployment during a 12-second redeployment cooldown. The card shows the remaining cooldown and becomes deployable when the remaining value reaches zero. A new deployment still uses the existing deployment-cost escalation and starts at full HP with a reset skill runtime.

The current three-wave battle is long enough to demonstrate one complete retreat, cooldown, and redeployment loop. The duration is an authored prototype value, not a final balance claim.

## Terminology

- `Tick`: one fixed battle-logic step. Bastion runs the domain at 30 Tick per normal real-time second.
- Cooldown: a period after an action during which the same action is temporarily unavailable.
- Domain state: the authoritative C# data that determines the battle result, independent of GameObjects and animation.
- Regression test: a test kept after a fix so the same defect is caught if it returns later.

## Scope

### Included

1. Add a `360`-Tick redeployment cooldown to the Pathfinder runtime state.
2. Start the cooldown when a queued retreat is applied on a Tick.
3. Start the cooldown when Pathfinder defeat is resolved on a Tick.
4. Decrease an already-existing cooldown once per running battle Tick.
5. Reject deployment while cooldown is greater than zero without changing CP, deployment count, cell, or facing.
6. Present remaining cooldown in the existing operator card and detail panel.
7. Preserve pause, normal speed, double speed, retry, cost escalation, block release, and skill reset behavior.
8. Add focused EditMode, PlayMode, and authored-scene regression evidence.

### Explicitly Not Included

- A second operator, multiple cooldown slots, or a generic unit framework.
- Different cooldowns for different unit classes.
- Cooldown particles, audio, or a new HUD layout.
- Save/load of cooldown state.
- ScriptableObject or external balance authoring.
- New enemies, routes, waves, targeting, or combat rules.
- A manual time-based coroutine or `WaitForSeconds` implementation.

## Approved Behavior

### Retreat

1. HUD queues a retreat command through `BattleSession`; it does not mutate runtime state directly.
2. On the next running Tick, `BattleSession` applies the retreat.
3. Applying retreat refunds the existing amount, releases all enemy blocks, clears the deployed flag, resets HP and skill runtime as current behavior already specifies, and sets `RemainingRedeployTicks` to `360`.
4. The first cooldown decrement happens on the next Tick, not on the same Tick that starts the cooldown.

### Defeat

1. Enemy damage can reduce Pathfinder HP to zero during the existing combat order.
2. `ResolvePathfinderDefeat` marks Pathfinder defeated, releases all blocks, emits the existing presentation result, and sets `RemainingRedeployTicks` to `360`.
3. Defeat does not refund CP. Existing deployment-cost escalation remains unchanged.

### Cooldown and deployment

- At the beginning of each running Tick, an already-positive cooldown decreases by one, with a floor of zero.
- `TryQueueDeploy` rejects requests while the cooldown is positive.
- Deployment also defensively requires zero remaining cooldown before applying a pending deployment.
- The Tick whose decrement changes the value from `1` to `0` does not retroactively create a deployment command. The player can deploy from the next input opportunity.
- A fresh `BattleSession` and a confirmed Retry start with zero remaining cooldown.
- Terminal Victory or Defeat stops the runner, so no cooldown progresses after the battle ends.

### Pause and speed

- Pause stops the `BattleRunner`, so cooldown, enemy movement, attacks, waves, and skills all remain unchanged.
- Double speed causes the runner to produce the same logical Tick sequence faster in wall-clock time. It does not change `360` into `180`, and does not change the per-Tick domain rules.

## Architecture and Data Flow

```text
operator card input
    -> BattleHudPresenter / deployment input
    -> BattleSession pending command
    -> BattleSession.Tick()
    -> PathfinderRuntimeState.RemainingRedeployTicks
    -> BattleHudPresenter.Refresh()
    -> card/detail text and interactability
```

- `BattleRules` owns the authored `RedeployCooldownTicks` value.
- `PathfinderRuntimeState` owns the mutable remaining value and lifecycle transitions.
- `BattleSession` owns command validation, Tick ordering, retreat/defeat transitions, and deployment authority.
- `BattleHudPresenter` reads domain state and presents status. It never counts down independently.
- `PathfinderView` continues to represent only the deployed/defeated model. It never decides cooldown completion.
- `BattlePrototypeBuilder` reuses the existing card and detail labels; no new serialized reference is required unless current text capacity proves insufficient.

## HUD Contract

- While deployed: preserve the existing `已部署` state.
- After voluntary retreat with positive cooldown: show `再部署中` and the remaining seconds.
- After defeat with positive cooldown: show `已击倒 / 再部署中` and the remaining seconds in the detail state.
- At zero cooldown and sufficient CP: show `可部署`.
- At zero cooldown with insufficient CP: preserve the existing unaffordable status.
- The card can still be opened to inspect details during cooldown, but placement mode cannot begin.
- Display seconds are derived from remaining Tick count (`ticks / 30.0`) and are presentation only.

## Acceptance and Verification

### Domain EditMode

- Initial state has zero cooldown.
- Retreat applies exactly 360 cooldown Ticks and preserves the existing refund/block-release rules.
- Defeat applies exactly 360 cooldown Ticks and does not refund CP.
- After 359 eligible Ticks one Tick remains; after the 360th eligible Tick the value is zero.
- Deploy requests during cooldown return false and leave CP, deployment count, cell, and facing unchanged.
- Deployment after cooldown succeeds when existing cell, facing, and CP rules are valid.
- Cost escalation and skill reset behavior remain unchanged across retreat and redeployment.

### PlayMode and authored smoke

- HUD shows cooldown text and disables placement while cooldown is positive.
- Pause leaves the displayed and domain cooldown unchanged.
- Double speed reaches zero in fewer wall-clock seconds while consuming the same 360 logical Ticks.
- Authored smoke completes retreat -> cooldown -> redeploy and reaches the existing battle outcome without Console errors after the test setup is cleared.

### Integrity

- Compilation reports no errors.
- Full or risk-proportionate EditMode and PlayMode suites pass.
- Scene validation reports no missing references or scripts and no shader errors.
- `git diff --check` passes before local commit.

## Design Trade-off

The prototype uses one explicit integer in Pathfinder state instead of a generic cooldown collection or ScriptableObject pipeline. This is intentionally less extensible, but it keeps the current one-unit slice readable, deterministic, and easy to explain in an internship interview. A second real unit or second cooldown is the trigger for extracting a reusable abstraction.

## Reachable Risks and Mitigations

- Off-by-one timing: start the value on retreat/defeat and decrement only values that existed before the current Tick; lock the boundary with exact 359/360 tests.
- UI and domain disagreement: make the HUD derive both status and seconds from the same remaining Tick property; add a PlayMode assertion.
- Retry state leakage: construct a fresh session with zero cooldown and retain the existing retry regression test pattern.
- Current battle may not naturally exercise redeployment if the player never retreats: add one authored smoke path that intentionally queues a legal retreat and waits for the observable zero condition with a bounded deadline.

## Portfolio Value

This increment demonstrates a complete timing decision: the player trades current battlefield coverage and released blocks for a refund now and delayed future deployment. The honest interview claim is that the cooldown is a deterministic domain rule driven by fixed Ticks, with pause/speed handled by the global runner and UI kept read-only.

## Next Gate

After owner review of this written specification, create the implementation plan. Do not write runtime code, Builder changes, tests, or scene edits before that approval.
