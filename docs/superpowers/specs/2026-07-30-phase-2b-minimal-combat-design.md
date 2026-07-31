# Phase 2B Minimal Combat Vertical Slice Design

## Goal

Turn `BattlePrototype` from a movement demonstration into a small playable tower-defense battle. The player selects the single Pathfinder card, places it on the only legal ground tile, chooses one of four directions, and watches it block and attack a five-Drifter wave. The battle ends in victory when all enemies resolve while life remains, or defeat when the third enemy leaks.

This increment prioritizes a visible startup-to-outcome loop for a Unity client internship portfolio. Expected execution is one or two focused development sessions. The hard limit is five development days, not a target duration. Feature work freezes as soon as the complete loop first runs.

## Player Flow

```text
Bootstrap loads BattlePrototype
-> five Drifters spawn at intervals
-> player selects the Pathfinder card
-> the only legal deployment tile highlights
-> player clicks the tile
-> four direction arrows appear around it
-> player confirms North, East, South, or West
-> Pathfinder deploys and its attack range locks
-> Pathfinder blocks up to two Drifters and attacks automatically
-> enemies die or reach the goal and leak
-> five resolved enemies with life remaining produces Victory
-> the third leaked enemy produces Defeat immediately
```

Timely deployment should produce a victory with the authored values. Not deploying should produce a defeat. Facing toward the entry improves efficiency, but an incorrect direction is not deliberately balanced to guarantee defeat.

## Scope

### Included

- One authored Drifter wave containing five enemies.
- One Pathfinder card and one legal ground deployment tile.
- Card selection, tile selection, four-arrow facing selection, and deployment confirmation.
- A locked four-direction attack range containing the Pathfinder tile and one tile directly ahead.
- Pathfinder block capacity of two.
- Blocked enemies stop moving independently of colliders, physics, or NavMesh.
- Blocked targets have targeting priority in block-establishment order.
- Without blocked targets, Pathfinder attacks an in-range enemy with the least remaining path distance, then the lowest stable spawn sequence.
- Fixed attack damage, attack interval, enemy HP, death, leak settlement, life, and battle outcome.
- Minimal UGUI HUD and small code-driven combat feedback.
- Pure C# domain tests, focused PlayMode integration tests, one complete runtime smoke, and an internship-oriented increment review.

### Explicit Non-Goals

- Drag deployment, CP, deployment cost, retreat, redeployment, or skills.
- Multiple Agent cards, multiple deployment tiles, or multiple friendly units.
- Enemy attacks, Pathfinder HP, friendly defeat, healing, armor, resistance, or damage types.
- Air units, block requirements, taunt, special targeting, or multi-route combat.
- Animator integration, formal animation assets, advanced VFX, audio production, or UI polish framework.
- Object pooling, ScriptableObject content pipeline, level editor expansion, save/load, or replay integration.
- Exhaustive numeric extremes, all same-Tick event permutations, fault-injection matrices, or unsupported scale tests.
- A standalone Windows build for this small increment. A clean runtime smoke is sufficient; the next phase milestone or release candidate requires a standalone build.

## Architecture

### Stable Composition Boundary

Use composition instead of a `BattleSession` base class:

```text
BattleRules -> BattleSession -> read-only BattleState
Unity input -> DeployPathfinder command -> BattleSession
BattleState + presentation results -> Views and HUD
```

`BattleSession` is a reusable sealed entry point for one battle. It does not contain Unity types and does not know about GameObjects, Transforms, UI, animation, or scene loading. Different levels will eventually construct different `BattleRules`; they will not subclass the session.

This boundary is intentionally stable while the session internals remain small. Internal spawn, blocking, targeting, combat, and settlement logic may stay together until a second real unit, enemy type, or route demonstrates a useful split.

### BattleRules

`BattleRules` contains immutable rules and authored values for the current battle:

- Initial life.
- Enemy count and spawn interval in battle Ticks.
- Enemy path, HP, move speed, and stable spawn sequence policy.
- Legal deployment tile.
- Pathfinder attack, attack interval, block capacity, and north-facing range template.

The Phase 2B installer constructs this plain C# object directly. A later `LevelDefinition` may convert authored assets into `BattleRules`; Phase 2B does not create that data pipeline.

### BattleState

`BattleState` contains the mutable truth for the current battle:

- Current battle Tick.
- Current life.
- Spawned and resolved enemy counts.
- `Running`, `Victory`, or `Defeat` outcome.
- Pathfinder deployment, tile, facing, cooldown, target, and blocked enemies.
- Current enemy runtime states.

External consumers receive read-only access. State mutation stays inside `BattleSession` and its private helpers.

All spawn, attack, cooldown, and acceptance Tick numbers in this design are `BattleSession`-local. A new session begins at local Tick 0 even though the persistent `BattleRunner.CurrentTick` continues across scene loads. The runtime adapter advances the session once per published runner Tick but never uses the runner's absolute Tick as battle time.

### Deployment Command Boundary

Card selection, legal-tile highlighting, and direction preview are temporary Unity input state. They do not mutate domain state. After the player chooses all three steps, the input layer submits one complete command:

```text
DeployPathfinder(authoredTile, confirmedDirection)
```

`TryQueueDeploy` validates that the battle is running, Pathfinder is undeployed, the tile is the authored legal tile, and the direction is cardinal. It returns accepted or rejected immediately without throwing for player mistakes. An accepted command is applied at the start of the next 30 Hz battle Tick. The input UI stays pending until read-only battle state confirms deployment, then hides placement controls. Duplicate or invalid commands leave battle state unchanged.

### Enemy Runtime State

The existing movement state remains the position and route truth. Combat adds:

- Max and current HP.
- Stable spawn sequence.
- `Alive`, `Dead`, or `Leaked` settlement state.
- Optional blocker relationship.
- Remaining path distance used by targeting.

`Dead` and `Leaked` are mutually exclusive terminal states. An enemy settles at most once.

## Fixed Tick Order

Every 30 Hz Tick uses one deterministic order:

1. Apply the queued complete Pathfinder deployment command, if any.
2. Spawn enemies scheduled for the current Tick.
3. Remove invalid target and block references.
4. Establish Pathfinder blocks for eligible enemies already waiting at its tile, up to capacity two, ordered by stable spawn sequence.
5. Select a target and advance Pathfinder attack cooldown; a completed attack resolves damage immediately.
6. Set zero-HP enemies to `Dead`, release their blocks, and count their settlement once.
7. Advance every alive, unblocked enemy along its path. Arrival at the Pathfinder tile attempts to establish a block before any residual movement budget crosses that node.
8. Set enemies that reached the goal to `Leaked`, reduce life once, and count their settlement once.
9. Enter `Defeat` immediately when life reaches zero. Otherwise enter `Victory` once spawning is complete and all five enemies are settled.

Once the battle reaches either outcome, no later Tick spawns, moves, attacks, damages, leaks, or settles entities.

### Blocking

The path includes an explicit Move node aligned with the authored deployment tile. An alive ground enemy arriving at that node establishes a block if Pathfinder has available capacity. This arrival check occurs inside movement before residual Tick distance can continue to the next segment. On a successful block, the enemy stops at that Move node and discards the current Tick's unused movement budget. After release it moves only from a later Tick's new budget. If both block slots are occupied, later enemies preserve and consume their residual movement normally.

When a blocked enemy dies, the relationship is removed. Another eligible enemy may take the freed slot on a later Tick. Blocking does not use collisions or Transform proximity.

### Targeting

Target selection is deterministic:

1. Alive enemies currently blocked by Pathfinder, ordered by block-establishment order.
2. Other alive enemies in the rotated attack range, ordered by least remaining path distance.
3. Stable spawn sequence breaks ties.

The Pathfinder range uses the existing `AttackRange`, `GridCoord`, and `GridDirection` APIs. The north template contains the origin cell and `(0, 1)`; it rotates to the confirmed facing.

The existing art grid uses 1.5 world units per cell. Tile `(x, z)` has center `(-5.25 + 1.5x, -3.75 + 1.5z)`. An enemy's logical `Float2` position maps to a cell with `floor((worldX + 6.0) / 1.5)` and `floor((worldZ + 4.5) / 1.5)`, clamped to the authored 8 by 6 grid. These half-open cell intervals give boundary points one deterministic owner. Blocking still requires arrival at the explicit deployment Move node; cell membership alone never establishes a block.

### Attacking and Damage

Pathfinder uses one fixed attack interval and fixed integer damage. Deployment sets `nextAttackTick` to the current Tick, so Pathfinder may attack immediately if a legal target exists. Before each attack it selects a currently legal target. After an attack it sets `nextAttackTick = currentTick + 18`. Having no target does not move this deadline, so the first later legal target may be attacked immediately. An attack locks and resolves its target in the same battle Tick; Phase 2B has no projectile travel or windup simulation. Damage directly reduces domain HP. HP reaching zero causes domain death in the same Tick before movement or leak resolution.

This ordering ensures a lethal attack at the deployment tile settles death before that enemy can leak. Repeat damage against a terminal enemy is ignored.

## State Synchronization and Presentation Results

Continuous truth and one-shot presentation have different paths:

- Logical position updates only in the 30 Hz domain Tick.
- Enemy and Pathfinder Views read the latest logical position and facing during render updates.
- HP, battle life, resolved count, and outcome remain readable from `BattleState`.
- HP bars and HUD initialize from state and refresh after relevant results.

`BattleSession.Tick` returns a read-only list of presentation results produced by that Tick for one-shot feedback only:

- `DamageResolved` for Pathfinder swing, Drifter flash, damage number, and HP refresh.
- `EnemyDied` for death presentation and View removal.
- `EnemyLeaked` for leak feedback and life refresh.
- `BattleEnded` for the victory or defeat overlay.

These results do not perform damage or modify battle state. They are not a global event bus. Position, spawning, and deployment do not need presentation-result types when their current state is sufficient.

## Unity Scene Contract

`BattlePrototype` keeps its verified environment and adds explicit references:

```text
[Battle]
  BattlePrototypeInstaller
  DeploymentInputController
  BattleHudPresenter
[Agents]
  runtime Pathfinder View
[Enemies]
  runtime Drifter Views
[Deployment]
  authored legal tile
  legal-tile highlight
  attack-range preview
  four direction arrows
[UI]
  BattleHUD
```

The scene Builder assigns references through serialized fields. Runtime code must not depend on a chain of name-based `Find` calls.

### PathfinderView

- Copies logical tile position and confirmed facing to the Transform.
- Plays a short code-driven swing after `DamageResolved`.
- Does not choose targets, track cooldown, or apply damage.

### EnemyView

- Continues copying logical position to its Transform.
- Initializes HP presentation from domain state.
- Flashes briefly and refreshes HP after `DamageResolved`.
- Displays a short damage number when retained by the time budget.
- Removes or hides itself after `EnemyDied` or `EnemyLeaked` as directed by the installer.

### DeploymentInputController

- Receives card selection from the HUD.
- Highlights only the authored legal deployment tile.
- Sends tile choice and displays four directional arrow buttons around that tile.
- Rotates and displays the attack range preview for the hovered or selected direction.
- Queues one complete tile-and-direction command, waits for read-only state to confirm deployment, then hides placement UI.

### BattleHudPresenter

Runtime UGUI displays:

- Top-left life, beginning at `LIFE 3`.
- Top-right resolved progress, beginning at `ENEMIES 0 / 5`.
- One bottom-center Pathfinder card and its selected/deployed state.
- Center-screen `VICTORY` or `DEFEAT` overlay.

The HUD does not expose unit details, CP, pause controls, skills, or a general UI framework.

## Prototype Balance

Initial authored values:

| Rule | Value |
|---|---:|
| Battle life | 3 |
| Drifter count | 5 |
| Drifter HP | 180 |
| Drifter move speed | 1.5 units/second |
| Spawn interval | 1.5 seconds |
| Pathfinder damage | 30 |
| Pathfinder attack interval | 0.6 seconds |
| Pathfinder block capacity | 2 |
| Pathfinder range | own tile plus one tile ahead |

At 30 Hz, the 1.5-second spawn interval is authored as 45 Ticks and the 0.6-second attack interval as 18 Ticks. Phase 2B uses integer Tick deadlines for these two fixed schedules instead of adding another fractional timer abstraction.

The values should make timely deployment win and no deployment lose. At 180 HP, a West-facing Pathfinder can soften an approaching Drifter but cannot kill every enemy before the deployment node; the acceptance path must visibly establish a block before at least one death. One normal-game balancing adjustment is allowed after the full loop first runs. That adjustment changes only authored constants and acceptance expectations; it does not create a generalized balance framework.

### Reproducible Acceptance Scenarios

The current route is authored as:

```text
(-6.0, -0.75)
-> (-1.5, -0.75)
-> Stop 1 second
-> deployment node at Tile_3_2 center (-0.75, -0.75)
-> (-0.75, 0.75)
-> (6.0, 0.75)
```

The victory scenario selects Pathfinder immediately, submits `DeployPathfinder(Tile_3_2, West)` no later than local Tick 45, observes at least one Drifter become blocked before dying, and must reach `Victory` by local Tick 600. The defeat scenario creates a fresh session at local Tick 0 after reloading the battle, submits no deployment, and must reach `Defeat` on the third leak by local Tick 600. The runtime smoke executes these two scenarios sequentially from a clean Bootstrap load; it does not create additional permutation tests.

## Failure Handling

- Missing required scene references disable the installer or input controller with one clear error before battle mutation.
- Invalid player command order is rejected without changing state.
- Duplicate deployment confirmation is ignored after successful deployment.
- Terminal enemies ignore later damage, movement, block, and settlement requests.
- Terminal battle state ignores later commands and Tick simulation.
- A presentation failure may omit feedback but must not change domain state or fault the persistent `BattleRunner`.

## Acceptance Checks

1. The player can select the Pathfinder card, choose `Tile_3_2`, select one of four arrows, and deploy a correctly oriented Pathfinder through one accepted complete command.
2. Pathfinder blocks at most two Drifters, and blocked enemies stop logical movement until released.
3. Pathfinder targets blocked enemies first; otherwise it targets an in-range enemy nearest the goal with a stable tie-break.
4. Attacks reduce HP, lethal damage produces exactly one death settlement, and dead enemies cannot leak.
5. Unkilled enemies reaching the goal produce exactly one leak settlement and reduce battle life once.
6. Deployment on `Tile_3_2` facing West by local Tick 45 visibly blocks at least one Drifter, settles all five enemies with life remaining, and produces one victory by local Tick 600; a fresh no-deployment session produces one defeat on the third leak by local Tick 600.
7. HUD and Views display the current domain state and one-shot feedback without modifying combat truth.

## Test Budget

### EditMode

- One normal battle path proving deployment, blocking, attacks, deaths, and victory.
- One settlement invariant proving death and leak are mutually exclusive and counted once.
- One targeting test proving blocked priority, then remaining-path and stable-sequence ordering.
- One failure test proving the third legal leak produces one irreversible defeat.

### PlayMode

- One interaction path from card to tile to direction to visible Pathfinder deployment.
- One reachable lifecycle test proving disabling or unloading the battle composition removes Tick/input subscriptions.
- One complete Bootstrap runtime path for victory and one no-deployment failure path. These may share fixture setup and are not expanded into event-order permutations.

### Deliberately Deferred

- Extreme HP, integer limits, NaN/Infinity matrices, and all same-Tick order permutations.
- One-thousand-enemy performance testing and object pooling.
- Disk failure injection and generalized Builder transaction work.
- Standalone Windows build for this small increment.

Any new review finding passes through the project risk gate. A non-blocking edge case is recorded in `docs/backlog/technical-risks.md` and does not trigger repeated review loops without new reachability or impact evidence.

## Execution Budget and Feature Freeze

- Expected: one or two focused development sessions.
- Hard limit: five development days.
- Freeze: as soon as the complete player flow first reaches a correct victory and defeat, no new mechanics are added.
- If still incomplete after two sessions: remove damage numbers, range-preview polish, and swing detail.
- If still incomplete by day four: retain only card/tile/direction deployment, blocking, damage, death/leak, outcome, and readable HUD.
- Day five, if reached: verification, runtime recording, documentation, and internship review only.

## Highest Reachable Risks

### Death and Leak Double Settlement

A lethal attack and goal arrival can compete in one Tick. The fixed order resolves lethal damage and death before movement and leak. Explicit terminal settlement plus one invariant test prevents duplicate count and life loss.

### Stale Block or Target Relationship

Death, leak, disable, or scene teardown can leave stale references. Each Tick clears invalid relationships before new blocks or targeting. The runtime composition unsubscribes from the persistent runner when disabled or unloaded.

## Internship Review Requirement

After verification, create or update the Phase 2B progress record using `docs/templates/internship-increment-review.md`. It must include:

- The player-visible deployment-to-outcome loop.
- The `BattleRules -> BattleSession -> BattleState` composition boundary and why inheritance was rejected.
- A key code reading of at most 20 lines.
- A death-versus-leak bug judgment question and answer.
- A factual 30-60 second interview explanation.
- Fresh compile, EditMode, PlayMode, and runtime smoke evidence.
- Intentional limits and links to deferred technical risks.
- The next smallest playable increment.
