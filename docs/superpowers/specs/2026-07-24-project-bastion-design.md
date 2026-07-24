# Project Bastion Design Specification

Date: 2026-07-24

Status: Approved for implementation planning

Target role: Unity client engineering internship

## 1. Product Definition

Project Bastion is an original 3D grid-based tower-defense vertical slice inspired by the strategic structure of Arknights. It is designed as a portfolio project that demonstrates combat architecture, editor tooling, testability, debugging and performance analysis.

The project must not use Arknights characters, names, art, audio, UI, maps, story, trademarks or copied numerical tables. The visual identity is an original low-poly industrial rescue command system.

### Constraints

- Schedule: 8-10 weeks, 15-20 hours per week.
- Platform: Windows PC, mouse-first controls, 16:9.
- Engine: Unity 2022.3 LTS with URP 14.
- Content: six agents, six enemy archetypes, three missions.
- Presentation: original or properly licensed low-poly assets.
- Priority: combat architecture and level tools over content quantity.

### Core Loop

```mermaid
flowchart LR
    A[Select mission] --> B[Select squad]
    B --> C[Read map and routes]
    C --> D[Accumulate command points]
    D --> E[Deploy and orient agents]
    E --> F[Block, target and fight]
    F --> G[Activate skills]
    G --> H{Mission ended?}
    H -- No --> D
    H -- Victory --> I[Results and replay]
    H -- Defeat --> J[Review and retry]
```

### Product Flow

`Boot -> Main Menu -> Mission Select -> Squad -> Battle -> Result -> Mission Select`

Settings, pause, replay browser and credits are secondary screens.

### Explicit Non-Goals

- Gacha, shop, base, story, account, chat or real-time multiplayer.
- Character progression, equipment, potential or complex economy.
- Mobile, WebGL, remote Addressables or production hot-update delivery.
- Dynamic rerouting caused by ordinary deployed units.
- Full Arknights class, branch, buff, elemental or visibility systems.
- Large character roster, voice acting or costly cinematics.

## 2. Acceptance Criteria

- A clean Windows build completes the full flow from boot to results.
- All three missions support victory, failure, pause, speed change, restart and exit.
- A basic agent or enemy can be added mainly through authored configuration.
- The level tool edits grids, routes and waves and detects invalid content before play.
- Core domain rules have automated EditMode coverage and key flows have PlayMode smoke coverage.
- Typical combat targets 60 FPS at 1080p with near-zero steady-state managed allocation.
- Offline mode preserves the complete single-player game.
- README evidence includes architecture, tests, performance measurements and operation instructions.
- A 2-3 minute gameplay/tool video and a technical retrospective are produced.

## 3. Architecture

Project tier: small complete game. Use pure C# domain logic, ScriptableObject-authored static configuration and thin MonoBehaviour presentation bridges. Avoid a general-purpose framework.

```mermaid
flowchart TB
    Boot[GameBootstrap] --> Flow[Application and scene flow]
    Flow --> Battle[Battle application layer]
    Battle --> Domain[Pure C# combat domain]
    Domain --> Config[ScriptableObject configuration]
    Battle --> View[MonoBehaviour presentation]
    Battle --> Replay[Command replay]
    Script[Restricted Lua layer] --> Domain
    Editor[Level editor and validators] --> Config
    Tests[EditMode tests] --> Domain
    Network[Optional replay API] --> Replay
```

### Assemblies

| Assembly | Responsibility | Dependencies |
|---|---|---|
| `Bastion.Core` | Common value types, time abstractions, result and DTO types | None |
| `Bastion.Gameplay` | Grid, routes, combat, skills, waves and replay domain | Core |
| `Bastion.Scripting` | MoonSharp host, restricted bindings and development reload | Core, Gameplay, MoonSharp |
| `Bastion.Runtime` | Bootstrap, scene integration, input, views, pools and audio | Core, Gameplay, Scripting, Unity |
| `Bastion.UI` | Frontend, squad, HUD, results and settings | Core, Runtime |
| `Bastion.Editor` | Level editor and validators | Gameplay, Runtime; Editor only |
| `Bastion.Tests` | EditMode domain tests | Core, Gameplay, Scripting |

The optional backend lives outside Unity at `Server/Bastion.ReplayApi`.

### Data Ownership

ScriptableObjects contain authored static definitions: agents, enemies, skills, levels, waves, balance and audio catalogs. Pure C# objects contain per-session mutable state: battle, grid, actors, wave scheduler, deployment, targeting, damage, skills and replay. MonoBehaviours own Unity integration only: Transform, Animator, rendering, particles, audio and input raycasts.

Runtime and replay persistence use stable string IDs, never Unity instance IDs.

### Communication

- Direct method calls for ordered commands such as deploy, retreat and activate skill.
- C# events for one-to-many state notifications to UI and presentation.
- Interfaces only for real replacement seams such as clock, random source, save store and HTTP client.
- No global event bus, service locator or interface around every class.
- `GameBootstrap` is the only composition root and explicitly owns initialization order.

### Scene Contracts

`Bootstrap.unity` contains `AppRoot`, `GameBootstrap`, scene flow, save and audio hosts. `Frontend.unity` contains frontend and UI roots. `Battle.unity` contains the installer, runner, presenters, pools, replay controller, camera, lighting and HUD. Mission content is instantiated from `LevelDefinition`; battle scenes are not duplicated per mission.

## 4. Combat Simulation

### Time

- Domain simulation advances at fixed 30 Hz, independent of render rate.
- `1x` and `2x` alter simulation consumption; pause stops domain time while UI remains responsive.
- Selecting an agent enters 0.5x tactical slow time.
- Commands carry logical tick numbers.
- Random behavior uses a seeded, injected random source.

### Grid and Deployment

Grid types are `Ground`, `HighGround`, `Blocked`, `Entry`, `Goal` and optional `Hazard`. Deployable terrain is declared by unit data rather than inferred from a class label.

Deployment is select, preview legal cells, place, choose one of four orientations and confirm. Attack ranges are discrete cell templates rotated by orientation. Orientation is locked until retreat and redeployment. One regular unit occupies one cell.

### Paths and Waves

Each enemy binds to an authored route of `Move` and optional `Stop` nodes from an entry to a goal. Routes support multiple entries and goals, preview lines, timed waves, kill-gated waves and kill-or-timeout waves.

New ground routes use red preview lines and aerial routes use yellow lines. A route is shown 3-5 seconds before first movement. Elite enemies may spawn early and wait visibly.

Target priority uses remaining authored route length, not straight-line distance to the goal.

### Command Points

- Starting CP is level-authored, normally 10.
- Natural recovery is 1 CP per second.
- Maximum CP is 99.
- Default simultaneous deployment limit is six.

Deployment cost multipliers are `1.0`, `1.5` and `2.0` for the first, second and subsequent deployments, rounded down. A normal voluntary retreat refunds:

`floor(min(current cost * 0.5, base cost))`

Defeat refunds nothing. Both defeat and retreat advance the cost tier and begin redeployment cooldown. Normal cooldown is 35 seconds; mobile units use 12 seconds.

### Blocking

Blocking is capacity-based and separate from collision and pathfinding. Friendly units expose block capacity; ground enemies expose block demand. A relation is created only when remaining capacity covers demand.

Blocked enemies pause their existing route, attack their blocker and continue the same route after release. A blocker prioritizes enemies it blocks in relation creation order. Excess enemies pass through. Flying enemies cannot be normally blocked. The elite enemy uses demand two.

### Skills

Energy charge types are automatic, attack and attacked. Trigger types are manual, automatic and deployment-triggered. Skills use:

`Charging -> Ready -> Casting -> Active -> Recovering -> Charging`

Active skills do not charge. Attack charge occurs once per completed attack event, not per damage hit. Attacked charge occurs per incoming attack event even when final damage is zero. Automatic skills remain ready if no valid target exists.

Each agent has one skill. Two skills use Lua to compose effects while C# retains charge, legality, state transition and mutation authority.

### Damage and Speed

Supported damage types are physical, energy and rare true damage.

```text
physical = max(attack * multiplier - defense, attack * multiplier * 0.05)
energy   = max(attack * multiplier * (1 - resistance / 100), attack * multiplier * 0.05)
true     = attack * multiplier
```

The initial modifier pipeline is base value, flat additions, additive percentage bonuses, independent attack multiplier, defense/resistance, minimum damage and final result. Full Arknights modifier layering is out of scope.

Attack interval is:

`(base interval + flat interval modifier) * 100 / clamp(100 + speed modifier, 20, 600)`

### Attacks and Targeting

Attack flow is `Search -> Lock -> Windup -> Fire -> Hit -> Recovery`. Targets lock at windup. Immediate attacks resolve on fire. Projectiles resolve on hit using an attack snapshot captured on fire. Animation presents domain results and never independently decides damage.

Friendly target ordering:

1. Validity and target-layer filtering.
2. Enemies blocked by the attacker.
3. Unit-specific priority.
4. Taunt level.
5. Shortest remaining route.
6. Stable spawn sequence.

Enemy target ordering:

1. The unit blocking this enemy.
2. Enemy-specific priority.
3. Taunt level.
4. Most recently deployed valid unit.
5. Stable entity sequence.

Healing targets wounded valid allies by lowest health ratio, greatest missing health and stable sequence.

## 5. Content

### Agents

| Agent | Role | Cost / Block | Skill | System demonstrated |
|---|---|---|---|---|
| Pathfinder | Opening economy and defense | 8 / 2 | Auto-charge 12; manually gain 6 CP | Natural and skill economy |
| Reclaimer | Kill economy and mobile damage | 9 / 1 | Gain 1 CP on own kill; attack-charge empowered hit | Kill ownership, attack charge, retreat |
| Bulwark | Main defender | 17 / 3 | Attacked-charge mitigation and temporary +1 block | Threat, capacity and attacked charge |
| Skywatch | Elevated physical output | 11 / 0 | Attack-charge automatic double shot; aerial priority | Aerial targeting and multi-hit attack |
| Arcweaver | Elevated energy area output | 18 / 0 | Manual area damage and slow | Energy, splash and status |
| Lifeline | Elevated single-target healing | 14 / 0 | Automatic emergency heal below 40% health | Healing selection and conditional trigger |

Bulwark and Arcweaver effects are Lua-authored through restricted commands.

### Enemies

| Enemy | Behavior | System tested |
|---|---|---|
| Drifter | Standard ground melee | Baseline defense |
| Rusher | Low health, high speed, groups | Timing and block overflow |
| Ironhide | High defense, low resistance | Damage-type selection |
| Wasp | Flying and unblockable | Aerial coverage |
| Bombardier | Ranged, normally attacks latest deployment | Deployment-order threat management |
| Siegebreaker | Elite, block demand two, defender debuff | Skill timing and capacity pressure |

Enemy states are `Spawn`, `Waiting`, `Moving`, `Blocked/Attacking`, `Dead` and `ReachGoal`. Wasp skips blocking.

### Missions

1. **Establish the Line**: route preview, CP, ground/elevated deployment, orientation, block capacity, economy skill and retreat. Fixed four-agent squad; no armor, flight or ranged enemies; 3 life; about five minutes.
2. **Fire Discipline**: energy versus high defense, area damage, flight, healing and attack-charge skills. All agents; routes merge into one fire zone; 3 life; six to seven minutes.
3. **Deployment Order**: enemy ranged threat, concurrent routes, attacked-charge defense, redeployment and the two-capacity elite. Elite is previewed while waiting; 1 life; seven to eight minutes.

Mission grading is victory with leaks for two stars and victory without life loss for three stars. Time, remaining CP, deployment, retreat and skill counts are leaderboard metadata only.

## 6. Authoring and Debug Tools

### Assets

Primary authored types are `AgentDefinition`, `EnemyDefinition`, `SkillDefinition` and `LevelDefinition`. Waves and spawn groups remain nested in the level asset to avoid asset fragmentation.

### Bastion Level Editor

A UI Toolkit EditorWindow provides:

- Scene View grid painting with click, box, fill and mirror operations.
- Route authoring with move/stop nodes, arrows, node indices and movement preview.
- A simplified wave list and time bar with spawn density summaries.
- Validation results with error, warning and info severity and click-to-locate behavior.
- Unity Undo integration and single-wave preview.

It is not a generic graph editor or runtime user level editor.

### Validation

Build-blocking checks cover unique non-empty IDs, required assets, valid Lua entry points, replay and level versions, route entry/goal integrity, traversable cells, movement-type compatibility, nonnegative finite timing, nonempty spawn groups, valid end conditions, required counter-capabilities and valid tutorial references.

Warnings cover weak route preview time, missing recommended damage/target capabilities and suspicious balance ranges.

### Runtime Diagnostics

Development-only overlays show logical tick, seed, CP, lives, waves, routes, remaining path, block relations, attack range, current target and target sorting, damage breakdown, skill state, pool use and replay checksums. Paused simulation supports one-tick stepping.

Per-session development statistics can export JSON or CSV for wave timing, unit damage/healing/tanking, CP flow, block overflow, peak active enemies, frame time and allocation.

## 7. Lua and Replay Networking

### Restricted Lua

Use MoonSharp for a learning-sized scripting layer: two skills and one optional level event, with development-only manual reload.

Lua can request approved effects such as damage, heal, status and block-capacity change through a restricted context. It cannot access GameObjects, Transforms, files, network, reflection or arbitrary battle state. It never runs in per-frame or normal attack hot paths.

Load and calls validate entry points and catch exceptions. A failed call logs script ID, version, tick and line, cancels that effect and leaves battle running. Replay rejects script-version mismatch.

Production resource/code hot update is explicitly deferred to a separate future lab, preferably YooAsset plus HybridCLR for a domestic mobile-client learning track.

### Replay

Replay records level and script versions, game version, seed, squad and tick-stamped deploy, retreat, skill and speed commands. Lightweight state hashes detect divergence. Same-version Windows replay is the target; cross-version compatibility is not.

Local replay is P1. Optional HTTP sharing is P2 and limited to upload, list, download and per-level leaderboard through ASP.NET Core Minimal API and SQLite. No account system or serious anti-cheat is claimed.

Networking is offline-first: 10-second timeout, manual list retry, no automatic upload retry, response size/version/command validation and no impact on single-player when unavailable.

## 8. UI and Presentation

Runtime UI uses UGUI and TextMeshPro; the editor uses UI Toolkit. Reference resolution is 1920x1080 with support for common 16:9 resolutions.

The original visual language is low-poly industrial rescue command: charcoal and cool gray foundations, warm orange commands, cyan energy, teal healing, red-orange ground danger and yellow-white aerial routes. Do not mimic Arknights iconography, layouts or branding.

The battle HUD places mission/enemy/life data at top-left, pause/speed at top-right and deployable agents/CP at bottom. Selecting an actor shows stats, range, skill and retreat. Deployment gives legal/illegal overlays, ghost preview, orientation, impact feedback and distinct retreat versus defeat presentation.

Use a fixed oblique perspective camera. URP presentation uses one main light, baked environment lighting, restrained real-time shadows and a global Volume with ACES, light bloom, color adjustment and minimal vignette. No gameplay depth of field. Custom rendering is limited to grid overlay and selection highlight if simpler mesh/material solutions are insufficient.

The minimum audio set includes menu and battle music, UI actions, deploy/retreat/CP/skill feedback, physical/energy/heal hits, enemy death/leak and result cues. All assets require documented licenses in `THIRD_PARTY_NOTICES.md`.

## 9. Reliability, Testing and Performance

### Tests

Plan 35-50 EditMode tests for coordinates, ranges, routes, clock, damage, speed, targeting, threat, blocking, CP, deployment costs, skill charge, waves, results, replay, Lua boundaries and save handling.

Plan 6-10 PlayMode tests for bootstrap, scene initialization, deployment presentation, complete enemy path, pause/speed, results, short replay and pool reset.

All content validators run before candidate builds. Manual acceptance covers interaction clarity, soft locks, pause/restart, retreat/defeat feedback, route fairness, offline behavior and Lua failure isolation.

### Performance Targets

- 1080p at 60 FPS on the documented test machine.
- Typical main thread below 12 ms and GPU below 14 ms.
- Near-zero steady-state managed allocation in battle.
- Stress budget: 50 enemies, 6 agents, 30 projectiles and 40 short VFX.
- Draw-call goal near or below 150, validated rather than assumed.

One `BattleRunner` advances domain simulation. Domain actors have no MonoBehaviour Update. Views interpolate active state. Target search runs at controlled simulation cadence using spatial buckets/registries. Enemies, projectiles, damage numbers, common VFX and overlays are pooled. Hot paths avoid LINQ, closures, repeated component lookup and release-build log formatting.

Optimization is Profiler-driven; Jobs, Burst and ECS are not planned without measured need.

### Persistence and Failure Handling

Save data contains version, settings, mission progress, best results, anonymous client ID and local replay index. Writes use temporary file plus replacement. Corruption preserves a backup and restores defaults. Mid-battle state is not saved.

Scene loading and HTTP use the simplest Unity-owned asynchronous mechanisms with explicit cancellation ownership. UniTask is not introduced. DOTween may animate UI but never drives combat state.

## 10. Schedule and Scope Control

| Week | Goal | Verified increment |
|---|---|---|
| 1 | Repository and domain foundation | Git, assemblies, bootstrap, 30 Hz clock, grid/path values, tests |
| 2 | Enemy movement and basic combat | Routes, state machine, targeting, attacks, damage, gizmos |
| 3 | Deployment and blocking | CP, placement, orientation, retreat/redeploy, block and threat |
| 4 | Agents and skills | Six graybox agents, charge types, healing, statuses and pools |
| 5 | First vertical slice | Mission one, HUD, tutorial, outcomes, pause/speed/restart |
| 6 | Tooling and content | Level editor MVP, route/wave editing, validators, mission two |
| 7 | Complete product loop | Mission three, frontend, squad, settings, results and save |
| 8 | Lua, local replay and profiling | Restricted scripts, replay and stress optimization |
| 9 | Optional network and polish | Minimal API, URP, VFX, audio and UI motion |
| 10 | Portfolio delivery | Builds, regression, README, report, video and retrospective |

### Milestones

- **M1, week 3:** spawn, route, deploy, orient, block, target, attack, leak/death, retreat and redeploy.
- **M2, week 5:** mission one completes from frontend to result and can fail/restart.
- **M3, week 7:** all content and product flow work; feature scope freezes.
- **M4, week 9:** portfolio candidate has evidence for Lua/replay/performance and principal presentation.

### Priorities

P0: combat simulation, grid/path/deployment, blocking/targeting/damage/skills, six-by-six content, three missions, product UI, basic level editor/validation, tests, Windows build and portfolio evidence.

P1: debug stepping, Lua, local replay, polished low-poly assets, URP/audio/UI feedback and statistics export.

P2: online replay sharing, leaderboard, 3D menu background, hazard cells, camera movement and extra VFX.

### Degradation Order

Remove leaderboard, online sharing, Lua level event, one Lua skill, hazard cells, extra menu/result motion, unique third-mission environment, editor time-bar complexity and excess third-mission content in that order. Do not sacrifice P0. Reducing the six-by-six roster is the last resort and must change portfolio claims.

## 11. Release Gate and Deliverables

Every candidate requires clean compilation, passing EditMode and PlayMode tests, zero level validation errors, clean-save boot-to-result completion, offline completion, isolated Lua failure, working local replay, Development Build stress evidence, Release Build playthrough and license/privacy review.

Final deliverables are the Windows build, Unity repository, optional replay API, three missions, level editor, tests, performance report, README/architecture diagrams, license record, 2-3 minute demo, technical walkthrough/notes, resume entry and interview retrospective.

Only implemented, verified features may appear in the final resume.

## 12. Research Basis

Mechanics were researched before gameplay design using community-maintained technical references and tutorial transcriptions. They inform abstract system design, not copied content.

- [PRTS combat mechanics](https://prts.wiki/w/%E4%BD%9C%E6%88%98%E6%9C%BA%E5%88%B6)
- [PRTS deployment cost](https://prts.wiki/w/%E9%83%A8%E7%BD%B2%E8%B4%B9%E7%94%A8)
- [PRTS damage categories](https://prts.wiki/w/%E4%BC%A4%E5%AE%B3%E5%88%86%E7%B1%BB)
- [Terra Wiki pathing](https://arknights.wiki.gg/wiki/Pathing)
- [Terra Wiki blocking](https://arknights.wiki.gg/wiki/Attribute/Block)
- [Terra Wiki aggression](https://arknights.wiki.gg/wiki/Aggression)
- [Terra Wiki deployment points](https://arknights.wiki.gg/wiki/Deployment_Point)
- [Terra Wiki skill points](https://arknights.wiki.gg/wiki/Skill_Point)
- [Terra Wiki damage](https://arknights.wiki.gg/wiki/Damage)
- [TR-2 range/orientation](https://arknights.wiki.gg/wiki/TR-2)
- [TR-4 vanguard/blocking](https://arknights.wiki.gg/wiki/TR-4)
- [TR-5 armor/arts](https://arknights.wiki.gg/wiki/TR-5)
- [TR-6 defender/area damage](https://arknights.wiki.gg/wiki/TR-6)
- [TR-8 routes/roadblocks](https://arknights.wiki.gg/wiki/TR-8)
- [TR-10 deployment-order threat](https://arknights.wiki.gg/wiki/TR-10)

Community references are not official engine specifications. Uncertain edge cases are intentionally omitted or simplified and must be explicit in this project's tests.
