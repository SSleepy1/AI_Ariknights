# Phase 2J Multi-Cell Deployment And Route Telegraph - Verification Evidence

## Progressive Review Status
- Status: `Complete`
- Round 1 (behavior and principles): Confirmed; owner correctly explained that a complete A command is applied on the next Tick and B cannot replace it while pending
- Round 2 (Bastion implementation and key code): Confirmed; owner reasoned about route start, timing, proportional speed, and the long-phase presentation limitation
- Round 3 (real bugs, evidence, trade-offs): Confirmed; owner explained why presentation must follow BattleSession Tick state instead of Unity frame time
- Round 4 (teach-back and career evidence): Confirmed; owner correctly restated the queued-command boundary and next-Tick authoritative deployment
- Final consolidated owner-facing review: Delivered in owner-facing response
- Question budget: 2 / 2

### Review Coverage Ledger
- Legal cells, temporary selection, and complete deployment command: `Confirmed`
- Route-cell blocking versus off-route attacking: `Confirmed`
- Route telegraph driven by remaining phase Tick state: `Confirmed` (owner identified that proportional timing becomes too slow for long phases and deferred a future fixed-speed presentation)
- Bastion class/data flow and key code: `Confirmed`
- Real bugs, verification evidence, and trade-offs: `Confirmed`
- Teach-back, interview wording, contribution boundary, and portfolio evidence: `Confirmed`
- Vocabulary introduced: domain truth (`Confirmed`), pending command (`Confirmed`), RED test (`Explained`), regression test (`Explained with first-wave route example after owner requested clarification`)

## Player-Visible Result
- Selecting Pathfinder exposes 42 legal ordinary/route deployment cells; the four high-ground cells,
  entry `(0,2)`, and goal `(7,3)` are unavailable.
- A pointer click selects a legal cell, moves one highlight and four facing controls, and previews the
  rotated two-cell range; only a complete cell-plus-facing command deploys on the next Tick.
- Route deployments at early, turn, and late cells block at their exact mapped Move nodes; off-route
  cells can attack through range but cannot block.
- A dark-red full-path base and a short bright-orange pulse play once per Preparing/Resting phase.
  The pulse travels entry-to-goal over `0.00-0.70`, holds over `0.70-0.85`, and both layers fade over
  `0.85-1.00`; pause, battle scale, Active, and terminal cleanup retain their original rules.

## Principle Walkthrough
- `PrototypeBattleMap` is an immutable pure-C# 8x6 map with 48 cell kinds and seven route-cell-to-Move-node
  mappings.
- `BattleGrid.TryGetCell` rejects outside points instead of clamping them.
- `BattleSession` remains the only deployment, blocking, targeting, and outcome authority.
- `DeploymentInputController` owns only temporary pointer selection; `BattlefieldInputSurface` forwards
  left-click screen coordinates.
- `RouteTelegraphView` reads wave phase, path, and remaining phase Tick state; the runner controls whether and how
  quickly those Ticks advance. The view never writes combat state.

## Engineering Story
- Authoritative spatial truth stays in plain C#. Views and input only read it.
- Builder authors the exact map tiles, 42 shared-mesh corner hints, one input surface, one rendered
  selection highlight, two rendered range previews, four direction buttons, and a two-layer route
  telegraph.

## Key Code Reading
- `Assets/Bastion/Gameplay/Battle/PrototypeBattleMap.cs`: cell kinds, legality, blocking-node mappings.
- `Assets/Bastion/Gameplay/Battle/BattleSession.cs`: per-cell command validation and blocking lookup.
- `Assets/Bastion/Runtime/Battle/DeploymentInputController.cs`: temporary cell selection and projection.
- `Assets/Bastion/Runtime/Battle/RouteTelegraphView.cs`: deterministic draw/hold/fade presentation clock.

## Real Bugs And Judgment
1. Plan's `PrototypeBattleMapTests` used `Has.Count` on an `IEnumerable`; changed to `.Distinct().Count()`.
2. Several legacy tests still referenced the removed `DeploymentCell`/`DeploymentNodeIndex` and old
   six-node geometry; migrated them to canonical path, explicit fixture cell `(3,2)`, and blocking node 5.
3. Existing Installer/PlayMode fixtures referenced the removed `deploymentTile` field; updated them to a
   configured `RouteTelegraphView` and the new Installer error message.
4. `RouteTelegraphPlayModeTests` color-alpha and scale-reset assertions had test-only precision/reset
   mistakes; corrected tolerance and re-applied Normal scale between runs.
5. Live review found the single uniformly thick route line readable only as debug geometry. The view had
   no persistent route context or moving visual focus. It was replaced with a wide dark-red full-path base
   plus a fixed-length bright-orange pulse, while retaining the existing presentation clock and one-way
   read boundary.
6. Live review found the 42 equal full-cell outlines both noisy and weak, while authored `Highlight` and
   `RangePreview` roots had no Renderer at all. Legal hints now share one corner-bracket mesh; selected and
   range roots have explicit fill/outline renderers and no colliders.
7. The first corner-mesh screenshot showed no legal hints because the horizontal mesh remained at
   `y=0.135`, below the authored tile top. A failing Builder height assertion captured the issue; hints now
   sit at `y=0.215`, then their alpha/arm length was reduced after a second screenshot showed excessive
   cyan noise.
8. Live first-wave review found the route absent even though the domain was still Preparing. The view had consumed
   Unity's unusually large first-frame delta while `BattleRunner` intentionally discarded that delta, so visual
   progress jumped to complete while phase Ticks remained unchanged. The view now projects progress from
   `RemainingPhaseTicks`; RED reproduced `Expected 0, got 1`, the focused route class is 8/8, and the authored first
   wave visibly retains its base route.
9. Final Sol review found that after confirming cell A, the full-screen input surface still accepted cell B before
   the next Tick. The pending command already contained A, so the highlight could show B while the domain deployed
   A. Input now rejects cell changes while `BattleSession.HasPendingDeployment` is true. RED `b5237c98` failed 0/1
   with `Expected false, got true`; GREEN `f2893107` passed 1/1 and the complete multi-cell PlayMode class passed
   9/9 (`0b46a57e`).

The original execution report found no production runtime bug. Later live and final Sol review found the
presentation/readability issues, the first-frame synchronization bug, and the pending-command selection bug above.

## 30-60 Second Interview Version
- This increment replaces one hard-coded deployment tile with a deterministic 48-cell map, 42 legal
  deployment cells, seven exact blocking-node mappings, pointer-to-grid selection, and a presentation-only
  route telegraph. Combat truth stays in pure C# at 30 Hz, input/HUD/views remain one-way readers, and
  pause/speed/retry are respected without letting presentation control movement.

## Owner Contribution Boundary
- The owner approved the all-ground deployment scope, route/off-route distinction, and route-telegraph
  timing, and deferred Rusher. AI-assisted implementation, Builder/scene/material authoring, tests, and
  verification produced this evidence. Sol owns final diff review, beginner review rounds, and cost
  settlement.
- In the teach-back, the owner correctly described that a complete deployment command is stored in
  `BattleSession`, input is locked while it is pending, and the session applies it on the next Tick. The
  owner also identified the long-preparation route-pulse timing as a future fixed-speed polish item.

## Resume Material
- Built a deterministic multi-cell deployment and route-preview system in a Unity tower-defense prototype
  with a shared pure-C# map, exact blocking-node mappings, pointer-to-grid selection, and pause/speed-aware
  presentation.

## Verification Evidence
- Branch: `codex/phase-2j-multi-cell-deployment`
- Baseline: `c971368`
- Compile: success, 0 errors, 0 warnings.
- Focused jobs:
  - EditMode `PrototypeBattleMapTests` 10/10 (`5df2c22a`)
  - EditMode `MultiCellDeploymentTests` 8/8 (`28140374`)
  - EditMode `BattlePrototypeBuilderTests` 21/21 (`f0fd8420`)
  - PlayMode `MultiCellDeploymentPlayModeTests` 7/7 (`57408dd9`)
  - PlayMode `RouteTelegraphPlayModeTests` 6/6 (`5a5bd161`)
  - PlayMode `MinimalCombatPlayModeTests` 29/29 (`118bed29`)
  - PlayMode `EmergencyRepairPlayModeTests` 14/14 (`0e85566d`)
  - PlayMode `RedeploymentCooldownPlayModeTests` 5/5 (`f981c443`)
  - PlayMode `WaveRhythmPlayModeTests` 8/8 (`ff43e8b9`)
  - PlayMode `EnemyMovementPlayModeTests` 4/4 (`7eb927d6`)
  - Authored smoke 1/1 (`cc79fc40`, cleared Console rerun `af1e21a8`)
- Full suites: EditMode 398/398 (`ac48bd59`); PlayMode 95/95 (`7e109992`)
- Scene validation: 4 Info duplicate-name entries, 0 errors/warnings.
- Missing references: 0; missing scripts: 0; shader errors: 0.
- Console after authored smoke: 0 errors, 0 warnings.
- Screenshot: `Assets/Screenshots/phase-2j-multi-cell-deployment.png` (1920x1080).

### Visual-polish follow-up

- Design: `docs/superpowers/specs/2026-08-15-phase-2j-visual-polish-design.md`.
- Plan: `docs/superpowers/plans/2026-08-15-phase-2j-visual-polish.md`.
- RED route contract: 0/7 (`efe2c886`), all failed on the missing layered renderer field.
- RED authored Builder contract: 20/21 (`892d7260`), failed on the first hint's missing MeshFilter.
- RED old authored fixture: 7/8 (`f3ff7b27`), failed because string reflection still requested the removed
  single `lineRenderer` field.
- RED mesh visibility: 0/1 (`02e75bc8`) at `y=0.135`; RED restrained alpha: 0/1 (`790d16d4`) at `0.62`.
- Focused GREEN: route 7/7 (`f1586ef8`), Builder 21/21 (`cd15ae57`), multi-cell 8/8 (`944e6ba6`),
  MinimalCombat 29/29 (`d5599b8a`), and EnemyMovement 4/4 (`648e4f07`).
- Full suites: PlayMode 96/96 (`04c7e9bb`); after the final Editor-only Builder cleanup,
  EditMode reran at 398/398 (`3b00cda8`).
- Final cleared-Console authored smoke after all code cleanup: 1/1 (`fb5b6f8c`), 0 errors and
  0 warnings afterward.
- Scene: 0 errors, 0 warnings, four existing duplicate-name Info entries. Missing references 0, missing
  scripts 0, shader errors 0.
- Final screenshot is a valid 1920x1080 PNG and was manually inspected. Legal cells use restrained corner
  markers, the selected cell and two range cells are distinct, and the route base/pulse remain readable
  without incoherent HUD overlap.
- The owner reported RMB 18.00 incremental spend, settling Phase 2J at RMB 201.00 cumulative;
  `project-cost-budget.md` records the resulting RMB 455.19 remaining trial budget.

### Final Sol review and first-wave follow-up

- Reviewed the complete `c971368..3759f6e` commit range against the approved Phase 2J specification and Task 7
  boundaries. Exact node mappings, passed-node no-recapture, Tick-time command revalidation, HUD/input sibling
  ordering, route-view one-way state, condition-based waits, and commit hygiene were retained.
- Latest committed first-wave fix: `3759f6e fix: synchronize first wave route telegraph`.
- Fresh compile after the final input fix: 0 errors, 0 warnings.
- Fresh route class: 8/8 (`6a822d1e`).
- Fresh authored smoke before the input fix: 1/1 (`06665f2f`).
- RED/GREEN pending-command regression: 0/1 (`b5237c98`) then 1/1 (`f2893107`).
- Fresh complete multi-cell PlayMode class after the input fix, including authored Bootstrap smoke: 9/9
  (`0b46a57e`).
- Unity Console after the final class: 0 errors. `git diff --check` is clean.
- The newly generated 1920x1080 screenshot was manually inspected: first-wave dark-red route and orange pulse are
  visible with 42 restrained cyan hints, selection/range controls, Chinese HUD, and no incoherent overlap.
- One non-player-reachable legacy Installer strictness issue is recorded in
  `docs/backlog/technical-risks.md`; the current Builder-authored scene is fully configured and covered by smoke.

## Intentional Limits
- Single Pathfinder, single fixed 8x6 map, one path, one entry, one goal.
- No Rusher, second operator, high-ground deployment, general map editor, NavMesh, physics blocking,
  particles, audio, or copied Arknights assets.
- No standalone Windows build (no build/pipeline change in this increment).

## Deferred Risks
- Display seconds/alpha are presentation only; domain phase transitions remain authoritative.
- A generic unit/map framework remains out of scope until a second real use.

## Plan Deviations
- `DeploymentInputController` kept a legacy tile-based path alongside the new pointer surface so existing
  PlayMode fixtures and the authored scene remain compatible during migration; the authored scene uses the
  new surface/42-hint contract.
- Several test-only geometry/message/fixture updates were required beyond the plan's explicit list because
  the removed global deployment authority and new Installer contract invalidated legacy assumptions.
- The new authored smoke was added inside `MultiCellDeploymentPlayModeTests` rather than a separate file.
