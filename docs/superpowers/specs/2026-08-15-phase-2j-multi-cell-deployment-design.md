# Phase 2J: Multi-Cell Deployment And Route Telegraph

## Status

- Module order approved by owner on 2026-08-15: implement multi-cell deployment before the Rusher enemy.
- Deployment scope approved: option `C`, all ordinary ground and route cells are legal for Pathfinder.
- Route-telegraph timing approved: option `A`, replay before every wave becomes Active.
- All design sections were approved in conversation on 2026-08-15.
- Default module cap: `RMB 80`, based only on the project cost ledger and owner-reported billing.
- This document is a design specification only. Do not write runtime code, tests, Builder changes, or scene edits until the owner reviews this file and an implementation plan is approved.

## Player-Visible Outcome

Selecting the Pathfinder card exposes every legal ordinary-ground deployment cell on the existing 8 by 6 battlefield. The player can choose a cell, inspect the rotated two-cell attack range, choose one of four directions, and submit one complete deployment command.

Pathfinder can establish a block only when deployed on a cell crossed by the authored enemy path. A legal cell outside the path can still attack enemies covered by its range but cannot block enemies that never pass through that cell. High ground, the enemy entry, and the goal remain illegal for Pathfinder.

Before the first wave and during every inter-wave rest, an original Bastion red-orange danger line travels from the entry along the exact authored path to the goal and fades out. The line is hidden when the wave becomes Active. It tells the player where enemies will travel without changing pathing, blocking, spawning, or outcomes.

## Terminology

- Legal deployment cell: a grid coordinate on which the current unit is allowed to deploy.
- Route cell: a legal ordinary-ground cell whose center is an explicit Move node on the enemy path and can therefore establish blocking.
- Off-route ground cell: a legal Pathfinder cell without a blocking Move node. It may attack through its range but cannot establish blocking.
- Ray-plane projection: convert a pointer screen position into a world point by intersecting the camera ray with the battlefield ground plane, reject points outside the battlefield footprint, then convert an in-bounds point to a grid coordinate.
- Route telegraph: presentation-only feedback that previews the authored path before a wave; it never controls domain movement.
- Regression test: a test retained after implementation or a repair so the same behavior cannot silently break later.

## Scope

### Included

1. Replace the prototype's single legal deployment cell with one immutable 8 by 6 prototype map definition shared by rules, input, Builder, validation, and tests.
2. Define exactly 48 unique in-bounds cells: 42 Pathfinder-legal cells and 6 illegal cells.
3. Let pointer input select any legal cell through one projected battlefield input surface instead of 42 independent screen-space Buttons.
4. Keep the existing complete-command boundary: cell selection is temporary presentation state; only a legal cell plus a confirmed cardinal direction can queue deployment.
5. Preserve a single Pathfinder runtime state. Store only its selected cell and facing; do not create a multi-unit collection.
6. Map every deployable route cell to one explicit authored Move node so blocking occurs at the selected path position.
7. Allow legal off-route deployment and ordinary range-based attacks without blocking.
8. Regenerate the prototype environment so only the actual L-shaped route uses the road language; other legal cells use ordinary-ground presentation.
9. Show all 42 legal-cell hints only while placement mode is active, plus one selected-cell highlight, four direction controls, and the existing two-cell range preview.
10. Add a presentation-only route telegraph before every wave Active phase, including pause, speed, retry, terminal cleanup, and Builder contracts.
11. Add focused domain, input, presentation, Builder, authored-scene, and regression evidence.

### Explicitly Not Included

- Rusher or any other new enemy; Rusher remains the next proposed module, not part of Phase 2J.
- A second operator, high-ground operator, multi-operator collection, deployment cap, or unit roster framework.
- High-ground deployment, dynamic pathfinding, NavMesh rerouting, physics-based blocking, or collider-driven combat truth.
- A ScriptableObject level pipeline, map editor, general route editor, arbitrary map dimensions, multiple paths, multiple entries, or multiple goals.
- Particles, audio, camera shake, copied Arknights assets, icons, materials, colors, layouts, or terminology.
- Changes to CP recovery, deployment costs, refunds, cooldown duration, attack rules, skill values, wave counts, or enemy stats.

## Approved Prototype Map

The prototype remains an 8 by 6 grid with zero-based `(x, z)` coordinates.

### Illegal Pathfinder cells

- High ground: `(2,1)`, `(5,1)`, `(2,4)`, `(5,4)`.
- Entry: `(0,2)`.
- Goal: `(7,3)`.

### Deployable route cells

- Early horizontal route: `(1,2)`, `(2,2)`, `(3,2)`.
- Turn and late horizontal route: `(3,3)`, `(4,3)`, `(5,3)`, `(6,3)`.

These seven cells have explicit blocking-node mappings.

### Deployable off-route cells

Every remaining in-bounds cell is legal ordinary ground for Pathfinder. There are 35 such cells. Together with the seven route cells, the legal total is exactly 42.

The prototype map definition must reject duplicate coordinates, missing cells, out-of-bounds cells, unknown kinds, a route cell without a valid Move-node mapping, or a mapped node whose position is not the cell's exact world center.

## Authored Path Contract

The visible route remains geometrically identical: enter from the left on row `z=2`, travel to `x=3`, turn toward row `z=3`, then travel right to the goal.

The path adds Move nodes at each of the seven deployable route-cell centers. The existing one-second Stop position between the early route cells remains part of the path and is not itself deployable. Adding intermediate Move nodes must not change total geometric path distance, Stop duration, movement speed, turn direction, spawn timing, or goal position.

Each route-cell definition stores or resolves one exact Move-node index. Blocking never infers truth from Transform proximity, Collider overlap, tile appearance, or the current node number alone.

## Deployment Interaction

### Entering placement mode

1. The card can begin placement only when the battle interaction is enabled, the outcome is Running, Pathfinder is not deployed, redeployment cooldown is zero, and existing CP rules allow the card action.
2. Beginning placement hides stale selection state, enables the battlefield input surface, and shows exactly 42 legal-cell hints.
3. High ground, entry, and goal do not show legal hints.

### Selecting a cell

1. A pointer click on the battlefield input surface is projected to the fixed battlefield plane. A non-clamping `BattleGrid.TryGetCell`-style boundary first rejects points outside `x in [-6, 6)` or `z in [-4.5, 4.5)`, then converts an in-bounds point to `(x, z)`.
2. Clicks on HUD controls are handled by those controls and do not reach the battlefield surface.
3. Clicks outside the grid or on one of the six illegal cells leave CP, pending commands, runtime cell, facing, cooldown, and deployment count unchanged.
4. Clicking a legal cell stores only temporary input state, moves the selected highlight, and centers the four direction controls on that cell.
5. Clicking another legal cell before direction confirmation replaces the temporary selection without mutating battle state.

### Confirming facing

1. Hovering or selecting a direction rotates the existing two-cell attack-range preview around the temporary cell.
2. Direction confirmation calls `BattleSession.TryQueueDeploy(selectedCell, direction)`.
3. `BattleSession` validates the cell against the same immutable map definition and validates all existing CP, outcome, deployment, cooldown, pending-command, and direction invariants.
4. An accepted complete command applies on the next battle Tick. A rejected or stale command mutates nothing.
5. Input remains a projection of domain legality. Hiding a hint or Button is never the authoritative deployment rule.

### Cleanup

Placement hints, selected highlight, direction controls, and range previews hide when deployment is applied, placement is cancelled, interaction is disabled, the card becomes ineligible, the battle reaches Victory or Defeat, the scene reloads, or the component unbinds.

## Blocking And Combat Behavior

- When Pathfinder is deployed on one of the seven route cells, the active blocking Move-node index comes from that cell's explicit map definition.
- Movement may stop an eligible living ground enemy at that node when block capacity is available.
- Establishing blocks still uses deterministic enemy order and immediate capacity updates.
- An enemy that already passed the selected blocking position is never moved backward or re-captured when capacity later becomes available.
- Deploying on one of the 35 off-route cells yields no blocking node. Enemy movement is not stopped for Pathfinder, but target selection may still attack enemies whose grid cells are in the rotated range.
- Retreat or defeat releases existing relationships exactly as before. Redeployment uses the new selected cell and does not fall back to `(3,2)`.
- Pathfinder and enemy logical positions stay in domain state; views only display them.

## Prototype Environment And Placement Presentation

- Actual path cells use the road material and shape language, forming one readable L-shaped route from entry to goal.
- Off-route legal cells use the ordinary-ground language, even if the older art prototype rendered an entire row as road.
- The four high-ground cells retain their raised silhouettes and remain illegal for Pathfinder.
- Entry and goal remain vertical, readable markers and are never covered by legal-cell hints.
- Legal hints appear only in placement mode. They use Bastion cyan, remain below characters and direction UI, and do not obscure the red-orange route telegraph.
- One movable selected-cell highlight and the two existing range-preview objects are reused. Do not create 42 sets of direction controls or attack-range objects.
- One full battlefield UI input surface receives map clicks. Do not create 42 screen-space deployment Buttons or one `Update` loop per cell.

## Route Telegraph

### Timing

- Starting a `Preparing` or `Resting` phase resets and begins one telegraph playback.
- At normal speed, normalized phase-presentation progress `0.00-0.70` draws the bright route from entry to goal, `0.70-0.85` holds the completed line, and `0.85-1.00` fades it out. Progress duration is the current Preparing/Resting tick budget divided by 30 Hz, so the authored 90-Tick phases use a three-second presentation timeline at Normal scale.
- At Active, Victory, Defeat, unbind, disable, or scene reload, the route line is hidden immediately.
- The line does not loop repeatedly inside one preparation/rest phase.

### Pause and speed

- Pausing freezes the route animation at its current presentation progress.
- Tactical, normal, and fast scales affect presentation delta consistently with the existing runner-aware repair feedback.
- Fast scale shortens wall-clock playback but does not skip the entry-to-goal order.
- Retry starts a new initial Preparing playback with no progress retained from the old scene.

### Rendering boundary

- A dedicated `RouteTelegraphView` reads the current wave phase, `BattlePath`, and `BattleRunner` pause/scale state.
- A `LineRenderer`-based visual follows the authored path points at a small positive Y offset to avoid ground occlusion.
- The telegraph may interpolate visually between path nodes, but it never writes movement positions, wave state, path data, blocks, damage, or outcomes.
- Frame loss may make visual progress jump, but entering Active still hides the line. Presentation completion never delays the wave.
- Use an original transparent red-orange danger material. No copied visual assets or exact branded effect are permitted.

## Architecture And Data Flow

```text
immutable prototype map + BattlePath + BattleRules
    -> DeploymentInputController temporary cell/facing selection
    -> BattleSession pending complete command
    -> BattleSession.Tick()
    -> BattleState.Pathfinder.Cell / Facing
    -> blocking node lookup + movement / targeting / combat
    -> BattlePrototypeInstaller
    -> PathfinderView / placement previews / HUD

BattleState.WavePhase + BattlePath + BattleRunner pause/scale
    -> RouteTelegraphView
    -> red-orange entry-to-goal presentation only
```

- Pure C# authored facts own the 48 cell kinds, deployment legality, and seven route-cell blocking mappings.
- `BattleSession` remains the only authority that accepts and applies deployment commands.
- `PathfinderRuntimeState` continues to hold one deployed cell and facing.
- `DeploymentInputController` owns temporary pointer selection and preview state only.
- `BattlePrototypeBuilder` generates the shared map presentation, legal-cell preview objects, input surface, route telegraph hierarchy/material, and serialized references.
- `BattlePrototypeInstaller` binds the session, runner, input, HUD, and route telegraph, and clears them on lifecycle transitions.
- No View, Renderer, pointer event, animation, or Transform decides legal deployment, blocking, movement, or battle outcome.

## Failure Handling

- Pointer clicks outside the grid, on illegal cells, or through unrelated HUD controls produce no battle-state mutation and no exception.
- A stale selected cell is revalidated at direction confirmation and again by `BattleSession` before queue acceptance.
- A pending deployment that becomes illegal before application is discarded without CP loss or partial Pathfinder mutation.
- Invalid prototype-map or route-node configuration fails pure C# construction with a precise argument/configuration exception.
- Missing Builder objects, serialized references, preview counts, path points, or materials fail Builder/Installer validation with a clear message. The prototype must not enter a partially configured interactive state.
- Telegraph rendering failure cannot alter wave scheduling. A missing required telegraph contract prevents the authored prototype from initializing, while isolated domain sessions remain independent from Unity presentation.

## Acceptance Checks

1. The prototype definition contains 48 unique cells: 42 Pathfinder-legal, four HighGround, one Entry, and one Goal. All legal and illegal coordinates match this specification.
2. Selecting Pathfinder shows 42 hints. Pointer selection can move among legal cells, invalid clicks mutate nothing, direction preview rotates around the selected cell, and only a complete legal cell-plus-facing command deploys on the next Tick.
3. Early, turn, and late route deployments stop/block at their exact mapped Move nodes. An enemy that passed the active node never snaps backward or becomes re-blocked there.
4. A legal off-route deployment cannot block, can attack when its rotated range covers a living enemy, and cannot attack when the range misses.
5. Retreat, defeat, cooldown, cost escalation, repair skill, enemy counterattack, pause/speed, retry, wave scheduling, and terminal outcomes preserve their existing domain rules from any selected cell.
6. The telegraph plays once during every Preparing/Resting phase, follows entry-to-goal order, freezes under pause, follows battle scale, fades, and is inactive during Active and terminal states.
7. One authored Bootstrap smoke visibly exercises route telegraph, a non-default route-cell deployment, blocking, combat, three-wave Victory, clean lifecycle, and a screenshot without overlapping HUD, route, hint, range, or shader presentation.

## Verification Budget

### EditMode

- Map-definition tests iterate all 48 coordinates once and assert exact kinds, counts, uniqueness, bounds, and legality.
- Configuration tests assert every route cell maps to a Move node at the exact `BattleGrid` world center and the inserted nodes preserve geometric path distance and the existing Stop.
- Deployment tests iterate the 42 legal and six illegal cells without creating 48 separate test methods.
- Focused combat tests cover one early route cell, the turn, one late route cell, one adjacent off-route attacking cell, one off-route miss, and passed-node no-recapture.
- Existing cooldown, CP, retreat, skill, counterattack, wave, death/leak, and battle-outcome regression classes remain in the affected verification set.

### PlayMode

- One focused input fixture verifies projection, exact minimum/maximum map boundaries, legal selection replacement, illegal/outside clicks, direction positioning, range preview, complete command submission, cleanup, and no 42-Button implementation.
- One focused telegraph fixture verifies phase entry/reset, entry-to-goal progress, fade/hide, pause freeze, tactical/normal/fast ordering, retry/unbind cleanup, and logical-root independence.
- Builder tests verify exact map materials/kinds, 42 hint objects, one input surface, one selected highlight, four direction controls, two range previews, route telegraph hierarchy/material, and strict serialized references.
- One authored smoke covers the full acceptance path. Do not run a separate authored battle for each legal cell.

### Completion evidence

- Fresh successful compilation with zero errors and warnings.
- Risk-proportionate focused tests followed by full EditMode and PlayMode suites.
- Scene, missing-reference, missing-script, and shader validation.
- Console cleared before the single final authored smoke and checked afterward for new warnings/errors.
- One 1920 by 1080 screenshot captured during Preparing with the route telegraph and placement hints visible, then manually inspected for route readability, legal-cell distinction, Chinese HUD fit, and non-overlap.
- `git diff --check`, explicit staging, focused local commits, and no push unless the owner separately requests it with proxy confirmation.

All asynchronous waits use observable conditions plus diagnostic deadlines. Fixed time is permitted only when animation progress itself is the behavior under test; elapsed time alone never proves scene readiness, phase completion, battle outcome, or test-job completion.

## Trade-offs

### All ordinary ground versus selected sites

Allowing all 42 ordinary/route cells gives the player genuine spatial freedom and establishes a reusable map legality boundary. It also permits ineffective placements far from the route. The existing rotated range preview and the new route telegraph make that consequence visible before confirmation rather than silently restricting the player to designer-selected sites.

### Explicit blocking mappings versus proximity

Seven explicit route-cell-to-Move-node mappings require more authored data than a distance check, but they keep blocking deterministic and prevent Collider size, frame rate, or Transform position from changing combat truth.

### One prototype map versus a general authoring pipeline

This phase adds one immutable pure C# map definition shared by domain and Builder. It does not add ScriptableObject assets or a map editor. A second real map with different dimensions, paths, or terrain rules is the trigger to design a broader authoring format.

### Route feedback versus spectacle

The route telegraph adds only information needed to understand deployment and blocking. It deliberately excludes particles, audio, camera motion, and decorative effects that do not improve the current decision.

## Reachable Risks And Mitigations

- Wrong block location after generalization: validate exact cell-center Move nodes and retain early/turn/late plus passed-node tests.
- Scene/domain map disagreement: generate presentation and validation from the same immutable definition; assert all 48 cells and 42 hints.
- Angled-camera click selects the wrong cell: use one ground plane and `BattleGrid` conversion, with center, boundary, outside-grid, and HUD-interception PlayMode cases.
- Forty-two hints obscure combat: show them only in placement mode, use restrained cyan outlines, and keep one selected highlight/range layer above the legal hints.
- Telegraph conflicts with placement colors: use red-orange for path danger, cyan for legality/range, fixed height/layer ordering, and one combined screenshot inspection.
- Presentation timer drifts from wave state: Active and terminal domain phases forcibly hide the line; presentation never gates the phase transition.
- Scope growth into Rusher or multiple units: freeze after the seven acceptance checks and record adjacent ideas for the next approved module.

## Cost, Timebox, And Freeze Point

- Default owner-approved ordinary-module cap: `RMB 80`.
- At an owner-reported Phase 2J spend of `RMB 56`, freeze optional visual polish, extra animation variants, and non-blocking test expansion.
- At `RMB 80`, add no new behavior. Preserve the smallest runnable multi-cell/telegraph path, fix only blockers introduced by the module, run truthful minimum verification, and hand back incomplete scope unless the owner explicitly raises the cap.
- Freeze feature scope when the seven acceptance checks, final authored smoke, clean Console, validations, screenshot, progress evidence, and focused local commits exist.
- Rusher begins only as a separately approved later increment after Phase 2J implementation, verification, four beginner review rounds, consolidated review, and cost settlement.

## Internship And Portfolio Value

This increment demonstrates how one hard-coded prototype deployment point becomes a deterministic spatial system without turning the project into a generic framework. The interview story covers shared authored map truth, pointer-to-grid conversion, complete-command validation, explicit path-node blocking, one-way domain-to-view flow, and presentation timing that respects pause/speed without controlling combat.

The owner approved the all-ground behavior, the route/off-route distinction, the route-telegraph timing, and the scope split that defers Rusher. AI-assisted implementation, tests, Builder changes, verification, and documentation must remain inside the honest contribution boundary recorded at completion.

## Next Gate

The owner must review and approve this written specification. After that approval, use the writing-plans workflow to create a task-by-task implementation plan. Do not implement runtime, tests, Builder, scene, material, or prefab changes before the plan is written and reviewed.
