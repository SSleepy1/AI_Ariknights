# Phase 2C Combat Feedback

## Player-Visible Result

Pathfinder now makes a short forward strike whenever damage resolves. A surviving Drifter flashes white, recoils away from Pathfinder, and returns to its authored pose. The response uses unscaled time, so it remains readable at Normal and Fast battle speeds without changing combat timing or outcomes.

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

## Bug Judgment

- Question: Can a completed hit leave the cached white flash in memory and make the next hit start or finish with the wrong material state?
- Answer: No in the implemented lifecycle.
- Reason: each `PresentDamage` refreshes the working block from the Renderer before interpolation, and completion restores the saved indexed state. The completed-animation replay test specifically exposed stale cache retention during TDD and now verifies that a later hit reaches white again before restoring the original block.

## 30-60 Second Interview Version

The combat rules already produced damage, but the result was visually easy to miss. I kept `BattleSession` unchanged and routed its existing `DamageResolved` result into two small View animations: a Pathfinder lunge and a surviving Drifter flash plus recoil. The main trade-off was using focused local update loops instead of introducing an animation framework. Enemy logical motion still owns the root Transform, visual motion touches only `VisualRoot`, and material state is preserved per Renderer material index. Fresh regression runs passed 317 EditMode and 35 PlayMode tests, including the authored Fast-speed victory smoke and retained screenshot.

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
