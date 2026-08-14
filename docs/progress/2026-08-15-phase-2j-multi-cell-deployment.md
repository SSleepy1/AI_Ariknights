# Phase 2J Multi-Cell Deployment And Route Telegraph - Verification Evidence

## Progressive Review Status
- Status: `Not started`
- Round 1 (behavior and principles): Pending Sol review
- Round 2 (Bastion implementation and key code): Pending Sol review
- Round 3 (real bugs, evidence, trade-offs): Pending Sol review
- Round 4 (teach-back and career evidence): Pending Sol review
- Final consolidated owner-facing review: Pending Sol review
- Question budget: 0 / 2

## Player-Visible Result
- Selecting Pathfinder exposes 42 legal ordinary/route deployment cells; the four high-ground cells,
  entry `(0,2)`, and goal `(7,3)` are unavailable.
- A pointer click selects a legal cell, moves one highlight and four facing controls, and previews the
  rotated two-cell range; only a complete cell-plus-facing command deploys on the next Tick.
- Route deployments at early, turn, and late cells block at their exact mapped Move nodes; off-route
  cells can attack through range but cannot block.
- A red-orange route line plays once per Preparing/Resting phase, draws for `0.00-0.70`, holds for
  `0.70-0.85`, fades for `0.85-1.00`, freezes on pause, follows battle scale, and hides in Active or
  terminal states.

## Principle Walkthrough
- `PrototypeBattleMap` is an immutable pure-C# 8x6 map with 48 cell kinds and seven route-cell-to-Move-node
  mappings.
- `BattleGrid.TryGetCell` rejects outside points instead of clamping them.
- `BattleSession` remains the only deployment, blocking, targeting, and outcome authority.
- `DeploymentInputController` owns only temporary pointer selection; `BattlefieldInputSurface` forwards
  left-click screen coordinates.
- `RouteTelegraphView` reads wave phase, path, and runner state and never writes combat state.

## Engineering Story
- Authoritative spatial truth stays in plain C#. Views and input only read it.
- Builder authors the exact map tiles, 42 hint LineRenderers, one input surface, one selection highlight,
  two range previews, four direction buttons, and one route telegraph.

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

No production runtime bug remained after these test-spec corrections; full suites pass.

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
