# Phase 2C Combat Feedback Design

## Purpose

Make the existing Phase 2B combat loop easier to read and stronger in a portfolio recording without changing combat rules. A viewer should immediately understand when Pathfinder attacks and which Drifter receives the hit.

## Player-Visible Outcome

When Pathfinder deals damage:

- Pathfinder makes a short mechanical forward strike and returns to its authored pose.
- The target Drifter flashes white, recoils slightly, and returns to its authored pose.
- The feedback remains readable at Normal and Fast battle speeds.

## Acceptance Checks

1. Every `DamageResolved` result restarts the Pathfinder strike. A target that remains alive restarts one Drifter hit response; a target settled as dead in the same Tick follows existing immediate View cleanup.
2. Pathfinder moves 0.18 world units along its facing during a 0.16-second strike, then returns to its starting visual offset within 0.01 world unit.
3. A surviving Drifter recoils 0.12 world units and flashes white during a 0.14-second response, then restores its starting visual offset within 0.01 world unit and restores its original material property blocks.
4. A repeated trigger restarts the current animation without queueing. Peak offsets and final poses remain relative to the recorded authored pose, so triggers cannot accumulate permanent offset or color changes.
5. Visual timing uses unscaled time, so Fast battle speed does not make feedback unreadably short.
6. Missing optional visual children or renderers degrade safely and never stop battle simulation.
7. The authored battle still reaches the existing victory and defeat outcomes with zero runtime errors.

## Non-Goals

- No death dissolve or leak animation.
- No impact line, particle effect, sound effect, damage number, or camera shake.
- No DOTween dependency, Animator Controller, AnimationClip, generic tween system, presentation event bus, or presentation coordinator.
- No changes to attack timing, damage, targeting, blocking, enemy movement, settlement, or battle outcomes.

## Visual Direction

Use the approved **Mechanical Pulse** language: restrained industrial motion, a short decisive lunge, a clean white impact flash, and a small recoil. Avoid arcade exaggeration and tactical targeting overlays.

The brainstorm reference is retained locally under `.superpowers/brainstorm/1785656000/` and is not a production asset.

## Architecture

Keep the existing one-shot presentation path:

```text
BattleSession
  -> BattlePresentationResult.DamageResolved
  -> BattlePrototypeInstaller
       -> PathfinderView.PlayAttack()
       -> EnemyView.PresentDamage()
```

`BattleSession` and `BattlePresentationResult` remain unchanged. The domain layer decides that damage occurred; Unity Views decide how to display it. The Installer continues to coordinate this one presentation event because only one attacker and one feedback style currently exist. A new coordinator would be speculative.

## Pathfinder Strike

`PathfinderView` resolves its visual transform by finding an existing child named `VisualRoot`. The authored Pathfinder Prefab contains this child. If it is missing, the View safely skips strike displacement rather than animating the logical root.

On bind, it records the authored local position. `PlayAttack()` starts or restarts one animation:

- Duration: 0.16 seconds.
- First half: move quickly to a 0.18-unit offset along the deployed facing.
- Second half: return to the recorded local position.
- Timing source: `Time.unscaledDeltaTime`.

The domain-facing root remains at the grid center. Only `VisualRoot` moves; the logical root is never used as an animation fallback.

## Drifter Hit Response

`EnemyView` finds `VisualRoot` and collects its child Renderers. The authored Drifter Prefab contains this child. On bind, it records the visual root's authored local position and each supported material slot's existing `MaterialPropertyBlock`, including whether the retrieved block was empty. If `VisualRoot` is missing, recoil is skipped while supported Renderer flash may still play.

`PresentDamage(Vector3 recoilDirection)` starts or restarts one response for a target that remains alive:

- Duration: 0.14 seconds.
- Recoil: up to 0.12 world units away from Pathfinder, followed by a return.
- Flash: white at impact, then restore the original material property blocks at completion.
- Timing source: `Time.unscaledDeltaTime`.

The Installer supplies a normalized horizontal recoil direction from `targetPosition - pathfinderPosition`. When that vector is shorter than 0.01 world unit, the sole fallback is Pathfinder facing. The View does not infer damage or inspect future battle state.

Renderer feedback uses indexed `MaterialPropertyBlock` operations for each material slot. On bind, the View stores each slot's existing block and whether `MaterialPropertyBlock.isEmpty` was true. `_BaseColor` is used when the shared Material exposes it; `_Color` is the fallback. Completion, rebind, and disable restore the saved block, or call indexed `SetPropertyBlock(null, materialIndex)` when the original block was empty. The implementation never accesses `renderer.material` or `renderer.materials`. Unsupported slots are skipped while recoil still plays.

When an animation restarts, its current displayed offset and color are the interpolation start, but its peak and final state are always calculated from the fixed authored pose and saved property blocks. Only the latest response completes; responses do not queue.

## Trigger Ordering

For each `DamageResolved` result:

1. Trigger or restart the Pathfinder strike.
2. Look up the target View.
3. If the target View exists and the target remains alive, trigger or restart target recoil and flash.
4. Refresh health if the target View still exists and a health display exists.

If the target View no longer exists, ignore the target visual event. Do not recreate settled enemy Views. A target that dies in the same Tick is destroyed by the existing `EnemyDied` handling without waiting 0.14 seconds; death presentation remains outside this increment.

## Lifecycle And Recovery

- `Bind` restores any previously saved pose and property blocks before recording the new authored pose and blocks.
- `OnDisable` restores the recorded local position and saved material property blocks.
- Repeated triggers restart from the current displayed pose but always converge on the recorded authored pose.
- Disabling the Installer or unloading the scene keeps the existing unsubscribe and View cleanup behavior.
- Missing `VisualRoot`, zero Renderers, or unsupported shader color properties are safe fallbacks, not configuration errors. Missing `VisualRoot` never causes animation writes to a logical root Transform.

## Testing

Use the smallest useful PlayMode coverage:

1. Pathfinder strike reaches a 0.18-unit forward offset within 0.01 world unit and restores its authored position within 0.01 world unit after 0.16 seconds plus at most one rendered frame.
2. A surviving Drifter hit response reaches a 0.12-unit recoil within 0.01 world unit, sets the authored URP/Lit `_BaseColor` slot to white within 0.01 per color channel, and restores position and the original indexed property block after 0.14 seconds plus at most one rendered frame. Restoration checks the original supported color values and whether the slot again has no override when its saved block was empty.
3. Triggering a second response halfway through the first restarts it and still restores the authored pose within 0.01 world unit and the saved property-block state.
4. One Installer-level test uses a target that survives the hit. After `session.Tick()` produces `DamageResolved`, it snapshots target HP and domain position, routes presentation, and proves those two values remain unchanged while both View animations start.
5. Existing full EditMode and PlayMode suites remain green.
6. One authored-scene runtime smoke at Fast speed observes the feedback and reports zero runtime errors.

Do not add exhaustive frame-rate matrices, renderer/shader permutations, animation curve assets, or standalone Windows builds for this small presentation-only increment.

## Scope And Timebox

- Target: one focused development session.
- Hard limit: two development days.
- Feature freeze: the first authored-scene attack visibly lunges, flashes, recoils, restores, and completes a healthy runtime smoke.
- Highest reachable risks: visual offsets fighting logical movement, and material/color state leaking across repeated hits or disable.

## Internship Review Gate

After the runtime smoke, persist an internship-oriented progress record with:

- The player-visible readability improvement.
- The domain-versus-presentation boundary.
- One code excerpt of no more than 20 lines.
- A repeated-hit or View-lifecycle bug judgment.
- Fresh test counts, runtime capture evidence, and the retained visual artifact.
- Explicit exclusions and the next smallest player-visible increment.
