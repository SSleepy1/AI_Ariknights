# Phase 2I Supplement: Redeployment Status Layout

## Status

- Owner selected visual option `A` and approved the detailed design on 2026-08-14.
- This document is a narrow presentation supplement to `2026-08-14-phase-2i-redeployment-cooldown-design.md`.
- It overrides that document's "no new HUD layout" limit only for the existing operator-card status and cost placement described below.
- No combat, cooldown, input, or lifecycle behavior changes are authorized.

## Player-Visible Outcome

The operator-card status appears on one centered line along the bottom of the blue card. The longest current state, `再部署中 12.0s`, remains fully visible inside the card and never enters the cyan deployment-point cell. The orange deployment cost remains readable above the status row.

The same reserved status row presents `可部署`, `已部署`, and `部署点不足`, so the card does not move between states.

## Current Defect

The card is 158 px wide, but `Card/Status` begins at x=60 and inherits the shared 260 px text width. Its rectangle therefore extends beyond the card into the adjacent deployment-point cell. The cooldown text is visibly clipped or covered even though `BattleHudPresenter` supplies the correct string.

This is a Unity presentation defect, not a `BattleSession` or cooldown-state defect.

## Approved Layout

### Status row

- Keep the existing `Card/Status` Text and serialized presenter reference.
- Keep the existing 158 x 128 operator card and 264 x 128 command dock.
- Reserve an internal bottom row with 8 px left, right, and bottom margins.
- Use a 142 x 28 Text rectangle at top-left-relative position `(8, -92)`.
- Use `TextAnchor.MiddleCenter`, font size 15, and the current muted status color.
- Keep all current status strings on one line. Their preferred width and height must fit the rectangle.
- Do not add a new decorative panel, icon, animation, or serialized reference.

### Deployment cost

- Keep the existing `Card/Cost` Text and orange color.
- Move it above the status row into a bounded 30 x 30 rectangle at `(118, -58)`.
- Use right alignment so one- and two-digit costs remain visually anchored to the card's right edge.
- The cost rectangle must not overlap the status row or the deployment-point cell.

## Architecture And Data Flow

```text
BattleSession cooldown and CP state
    -> BattleHudPresenter.Refresh()
    -> existing Card/Status and Card/Cost Text values
    -> BattlePrototypeBuilder-authored RectTransforms
    -> visible bottom-centered status and bounded cost
```

- `BattleSession` remains authoritative for cooldown and command points.
- `BattleHudPresenter` continues to format and assign the same strings and values.
- `BattlePrototypeBuilder` owns the reusable layout contract.
- `BattlePrototype.unity` must match Builder output so direct scene play shows the same layout.

## Acceptance Checks

1. `再部署中 12.0s` is fully visible on one centered line inside the operator card.
2. The status rectangle is completely contained by the operator card and does not overlap the deployment-point cell.
3. The status and deployment-cost rectangles do not overlap.
4. `可部署`, `已部署`, and `部署点不足` use the same stable status row.
5. Builder output and the authored `BattlePrototype` scene satisfy the same layout assertions.
6. The authored cooldown smoke still completes retreat, cooldown, redeployment, and victory with no Console error or warning.
7. A fresh 1920 x 1080 screenshot visibly shows the centered cooldown text and deployment-point value without overlap.

## Verification Strategy

- Capture a failing EditMode regression first against the current Builder and authored scene.
- Assert containment and non-overlap using RectTransform world rectangles rather than comparing only hand-picked coordinates.
- Assert alignment plus preferred text width and height for `再部署中 12.0s`.
- Run the full `BattlePrototypeBuilderTests` fixture after the focused tests pass.
- Run the existing authored Phase 2I cooldown smoke, then inspect its screenshot and clear-run-check the Console.
- A full project test suite is not required for this presentation-only repair unless focused verification exposes a wider regression.

## Explicit Non-Goals

- No cooldown duration, Tick ordering, pause, speed, retry, retreat, defeat, CP, or deployment-rule change.
- No change to detail-panel status text.
- No new operator, scrolling dock, portrait asset, icon, tooltip, animation, particle, audio, or font migration.
- No overall HUD resize, recolor, or imitation of an Arknights screen composition.
- No Builder refactor or generic card-layout framework.

## Risks And Mitigations

- **Long text still wraps:** lock preferred width/height against the authored rectangle and verify the actual cooldown string.
- **Cost collides with the footer:** give cost and status bounded rectangles and assert they do not overlap.
- **Builder and authored scene drift:** keep equivalent assertions for both sources and verify direct scene play.
- **Unity save serialization noise:** save only the intended scene changes and inspect the scene diff before staging.

## Timebox And Freeze Point

- Treat this as a medium visible issue with a 30-minute implementation/debug budget.
- Freeze after the focused regression, Builder fixture, authored smoke, clean Console, visual screenshot, progress-note update, and focused local commit.
- Do not push.

## Next Gate

After owner review of this written specification, create the implementation plan. Do not edit Builder code, tests, or the authored scene before that approval.
