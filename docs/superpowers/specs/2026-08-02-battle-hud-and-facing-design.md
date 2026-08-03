# Project Bastion Battle HUD And Facing Design

Date: 2026-08-02

Status: Approved for implementation

## 1. Player-Visible Outcome

The battle scene presents life and enemy progress as a compact tactical bar in the top-right corner instead of loose text near the middle of the screen. Entry, Goal, and every Drifter model face one quarter-turn to the right from their current authored direction.

The change improves battle readability without changing combat rules, damage, movement, blocking, targeting, deployment, or outcomes.

## 2. Design Authority

This specification records the user's approved option A and replaces the earlier option B selection.

Use the Project Bastion design research only for information hierarchy and restrained presentation. Do not copy Arknights UI composition, icons, fonts, panel silhouettes, terminology, brand colors, assets, or values.

## 3. HUD Layout

### 3.1 Canvas And Root

- Keep the existing UGUI and legacy `Text` components.
- Configure the battle `CanvasScaler` for `Scale With Screen Size` with a `1920 x 1080` reference resolution and `0.5` width-height match.
- Stretch the `HUD` root across the Canvas so each child can use screen-edge anchors reliably.
- Add a `StatusBar` child anchored and pivoted to the top-right.
- Give `StatusBar` a reference size of `308 x 64` and a `24 px` top/right inset.

These values are stable reference-resolution measurements. The Canvas scaler handles other common 16:9 resolutions.

### 3.2 Status Cells

Lay out two adjacent cells with a `2 px` gap:

| Cell | Width | Label | Value | Accent |
|---|---:|---|---|---|
| Life | `112 px` | `LIFE` | Current battle life | Cyan |
| Enemy progress | `194 px` | `ENEMIES` | Settled enemies / total enemies | Warm orange |

Each cell uses:

- A charcoal panel around 90% opacity.
- A `3 px` accent strip on its left edge.
- A small cool-gray uppercase label.
- A larger high-contrast white value.
- No icon, gradient, glow, copied font, or decorative animation.

The enemy value keeps the current meaning: `SettledEnemyCount / EnemyCount`. A settled enemy is one that has died or leaked. It is not the number currently alive on the map.

### 3.3 Existing UI

- Keep the Pathfinder card's current behavior and rendered screen position. Because the `HUD` root changes from a small centered rectangle to a full-Canvas rectangle, calculate an equivalent anchor and offset; do not reuse the old coordinate blindly.
- Keep deployment tile and facing controls unchanged.
- Keep the victory or defeat message centered.
- Do not add placeholder pause or speed buttons.
- Status cells, the Pathfinder card, and centered outcome text must not overlap at the reference resolution.

## 4. Facing

### 4.1 Entry And Goal

Preserve Entry and Goal's authored `-90 degrees` X pitch, which keeps each marker plane upright, then apply a world-space Y yaw of `+90 degrees`. Assign that yaw-times-pitch composite as an absolute final rotation rather than adding 90 degrees each time the Builder runs, so rebuilding the scene twice gives the same result.

### 4.2 Enemies

Set the Drifter prefab's `VisualRoot` child to a final local Y rotation of `+90 degrees`.

In plain terms, the enemy has two layers:

- The outer enemy object records where it truly stands on the battle path.
- `VisualRoot` is the visible model inside that object.

Rotate the visible model only. Do not rotate or animate the outer enemy object. `EnemyView.LateUpdate()` continues copying the domain position to the outer object, while hit recoil continues moving only `VisualRoot`. Damage feedback must return the model to its authored local position without changing the approved facing.

## 5. Data And Behavior

`BattleHudPresenter` continues reading:

- `BattleState.Life` for life.
- `BattleState.SettledEnemyCount` and `BattleRules.EnemyCount` for progress.
- `BattleState.Outcome` for victory or defeat.

Do not introduce new domain state, events, snapshots, refresh infrastructure, or text technology. This increment changes authored layout and facing only.

## 6. Builder Contract

`BattlePrototypeBuilder` remains the source of truth for the generated battle scene. Rebuilding must:

- Produce one complete top-right `StatusBar` hierarchy.
- Preserve valid serialized references in `BattleHudPresenter`.
- Preserve the existing Pathfinder card and deployment controls.
- Apply the final Entry and Goal rotations.
- Remain idempotent: two consecutive builds produce the same hierarchy, positions, and rotations.

The Drifter visual rotation belongs to the prefab's authored `VisualRoot`, not to runtime combat state.

## 7. Verification

### 7.1 Automated Checks

- EditMode Builder test: `HUD` stretches to the Canvas and `StatusBar` uses the approved top-right anchor, inset, and size.
- EditMode Builder test: life, enemy progress, Pathfinder card, and outcome elements do not overlap at the reference resolution.
- EditMode Builder test: Entry and Goal preserve their upright `-90 degrees` X pitch and face Y `+90 degrees`, including after a second build; each marker plane remains perpendicular to the ground.
- Prefab or PlayMode check: a spawned Drifter's `VisualRoot` faces Y `+90 degrees`.
- PlayMode check: damage recoil returns `VisualRoot` to its authored position and preserves its authored rotation.

Keep the tests focused on these visible and lifecycle risks. Do not add exhaustive resolution, rotation, or timing matrices.

### 7.2 Runtime Smoke

Run the authored battle scene through a complete playable path and confirm:

1. The status bar remains in the top-right and stays readable.
2. Labels and values fit without clipping or overlap.
3. Entry, Goal, and spawned enemies face right.
4. Enemies still follow the same path and settle correctly.
5. Hit recoil and white flash still play and restore correctly.
6. Victory or defeat remains visible.
7. The Unity Console contains no unexpected errors.

Retain one runtime screenshot as visual evidence.

## 8. Risks And Mitigations

### HUD Root Movement

Changing the `HUD` root anchors could unintentionally move the Pathfinder card. Anchor `StatusBar` independently and convert the card to an equivalent full-Canvas anchor and offset so its rendered screen position remains unchanged. Cover the relationship with the Builder contract test.

### Logical And Visual Transform Conflict

Rotating or animating the outer enemy object could conflict with the code that continuously refreshes its battle position. Keep facing and hit feedback on `VisualRoot`; keep the outer object reserved for the true battle position.

### Builder Accumulation

Adding 90 degrees on every build would rotate authored objects repeatedly. Assign absolute final rotations and verify a second build produces the same result.

## 9. Non-Goals

- TextMeshPro migration or new font assets.
- New icons, portraits, particles, audio, or motion graphics.
- Pause, speed, wave, CP, retreat, or redeployment UI.
- HUD refresh or event-flow refactoring.
- Combat-domain, movement, blocking, targeting, damage, or settlement changes.
- New agents, enemies, routes, or data assets.
- General UI theme or layout framework.

## 10. Feature Freeze

Freeze this increment when the authored scene shows the approved top-right status bar and right-facing Entry, Goal, and enemies; focused automated checks pass; one complete runtime smoke is healthy; and the screenshot and internship review are recorded.
