# Project Bastion: Arknights Design Research Reference

This reference distills the supplied OpenCode research into durable Project Bastion rules. It is not an implementation specification and cannot override the user's current request or the latest approved increment specification.

## Contents

1. [Reference Boundary](#1-reference-boundary)
2. [Core Decision Structure](#2-core-decision-structure)
3. [Combat Simulation](#3-combat-simulation)
4. [Units, Enemies, And Levels](#4-units-enemies-and-levels)
5. [Presentation And HUD](#5-presentation-and-hud)
6. [Authoring And Debugging](#6-authoring-and-debugging)
7. [Performance And Determinism](#7-performance-and-determinism)
8. [Scope And Decision Checklist](#8-scope-and-decision-checklist)

## 1. Reference Boundary

Project Bastion is an original 3D grid tower-defense vertical slice. Arknights is a research object for strategic structure, not a content template.

Extract these principles:

- Fixed routes plus static deployment create spatial decisions.
- Block capacity creates lane-management decisions.
- Facing and discrete attack ranges make placement legible.
- Deployment resources, order, and redeployment create timing decisions.
- Path progress provides a tactically meaningful targeting order.
- Waves and route telegraphs teach before they punish.
- Domain simulation remains independent from animation.
- Feedback is restrained, readable, and information-first.

Never copy:

- Characters, class names, skills, values, or balance tables.
- Maps, stage flows, routes, or enemy compositions.
- UI layouts, panel silhouettes, icons, fonts, brand colors, or terminology.
- Models, textures, animation, audio, narrative, trademarks, or unauthorized assets.
- Internal code, data, or undocumented behavior.

Translate every borrowed principle through Bastion's own industrial rescue-command world, rules, values, and visual language.

## 2. Core Decision Structure

### 2.1 Fixed Paths And Static Deployment

Enemies follow authored path nodes. Normal deployed ground units do not dynamically reroute them.

This keeps pressure authorable, route previews truthful, behavior deterministic, and failures explainable. Do not substitute runtime NavMesh rerouting for the authored-path model.

### 2.2 Grid, Facing, And Discrete Ranges

A deployment command contains the unit, grid cell, and one of North, East, South, or West. Attack range is a discrete cell template rotated by that facing.

Rules:

- Evaluate range in the logical grid, not with Collider distance.
- Lock facing after confirmation unless a future approved rule changes it.
- Use the same rotation rule for preview and combat.
- Let Transform display domain facing; never derive range truth from Transform.

### 2.3 Blocking Is Capacity

Blocking is a domain relationship, not a collision response.

- A blocker owns capacity.
- An enemy owns a block requirement.
- Establish the relationship only when remaining capacity is sufficient.
- A blocked enemy stops advancing on its authored route.
- Excess enemies continue through.
- Releasing a relationship resumes that enemy's route.
- Flying or special enemies may opt out or consume more capacity only when approved.

Do not implement core blocking with Rigidbody pushing, long-lived Collider overlap, NavMeshObstacle rerouting, or arbitrary Transform proximity.

### 2.4 Target By Path Progress

"Closest to goal" means shortest remaining distance along the authored route, not smallest world-space distance to the goal.

Default ordering:

1. Remove dead, leaked, invalid, untargetable, and out-of-range candidates.
2. Prefer enemies blocked by the attacker where that unit rule applies.
3. Apply an approved unit-specific priority.
4. Compare remaining route distance.
5. Break ties with a stable spawn or entity sequence.

Never depend on `Vector3.Distance(target, goal)`, `FindObjectsOfType` order, dictionary enumeration, sibling index, Instance ID, or another unstable Unity ordering.

### 2.5 Timing Resources And Deployment Order

Deployment resources, costs, caps, refunds, and cooldowns are long-term tools for timing decisions. Stable deployment order can later support threat selection.

These concepts are not standing authorization. Implement CP, retreat, redeployment, enemy attacks, or aggro only when the active increment explicitly includes them.

### 2.6 Waves Teach

Prefer fixed, reproducible waves over random spawns for the portfolio slice.

A useful teaching rhythm is:

1. Telegraph the route.
2. Establish expectations with a few standard enemies.
3. Introduce one new pressure: speed, count, defense, route, or block demand.
4. Provide a recovery window.
5. Combine learned pressures.
6. End with a bounded exam such as an elite or concurrent route.

Potential authored wave data includes spawn tick, route ID, enemy type, quantity, interval, trigger, telegraph need, and pre-spawn waiting. Add only fields needed by current content.

### 2.7 Information Fairness

Warn before punishment. New routes need telegraphing; entry and goal need strong identities; ground and flying routes need distinct languages; high-threat enemies need readable silhouettes; deployment legality, facing, and range should be visible before confirmation.

## 3. Combat Simulation

### 3.1 Domain Truth Is Independent From Animation

An attack may be presented as `Search -> Lock -> Windup -> Fire -> Hit -> Recovery`, but the domain resolves hit and damage. It emits presentation results; views play feedback afterward.

Never let an Animator Event subtract HP. Frame loss, speed changes, headless tests, replay, or prefab edits must not change combat outcomes.

Preserve the one-way boundary:

`BattleRules -> BattleSession -> BattleState -> BattlePresentationResult -> Unity Views`

### 3.2 Fixed Tick And Variable Rendering

The domain advances at a fixed 30 Hz and owns waves, movement budget, waits, blocks, targeting, cooldowns, damage, death, leaks, and terminal outcomes.

Rendering owns Transform display, interpolation, animation, flashes, recoil, particles, audio, HUD, and input projection. Presentation timing may use unscaled time when readability should stay constant across battle speed, but it cannot alter domain timing.

### 3.3 Persistent State And One-Shot Results

Read persistent facts such as life, wave progress, deployment, enemy position, and outcome from `BattleState`. Consume one-shot facts such as damage, death, leak, or battle end from `BattlePresentationResult`.

Do not infer events by comparing view-side HP snapshots. Do not store flashes or recoil in permanent domain state.

### 3.4 Settlement Order Is Explicit

Define the same-tick order for hit, zero HP, death, movement, leak, and battle end.

Required invariants:

- Damage can emit a resolved-hit presentation result.
- Zero-HP enemies settle as dead before further movement.
- Only living enemies move or leak.
- Dead and leaked are mutually exclusive.
- Each enemy increments settled count once.
- No domain advancement occurs after the terminal tick.
- Presentation completion never delays death or changes settlement order.

## 4. Units, Enemies, And Levels

### 4.1 One Unit, One Tactical Question

Different units should create different decisions, not merely different numbers. The research proposes original Bastion directions such as Pathfinder, Reclaimer, Bulwark, Skywatch, Arcweaver, and Lifeline. These are directions, not authorization to build all six or to mirror original-game classes.

### 4.2 One Enemy, One Pressure

Enemy value comes from the tactical problem it creates. Original directions include Drifter, Rusher, Ironhide, Wasp, Bombardier, and Siegebreaker. Add a type only when its pressure is taught, readable, and required by current content.

### 4.3 Layer Mechanics Across Levels

Long-term progression may move from establishing a defense, to damage-role differentiation, to deployment-order pressure. Complete the first playable loop before scaffolding later levels or systems.

## 5. Presentation And HUD

### 5.1 Information Before Spectacle

Every feedback element should answer a player question: who attacked, who was hit, who is blocked, whether a skill is ready, where a route goes, whether deployment is legal, why an enemy leaked, or why the battle ended.

Prefer silhouette, facing, range, route, block, hit, death, leak, and outcome clarity over particles, bloom, shake, and decorative motion.

### 5.2 Original Bastion Visual Language

Use charcoal and cool gray as a base, warm orange for primary interaction, cyan for energy or valid range, teal for healing, red-orange for ground danger, and yellow-white for flying routes.

This palette is a direction, not a requirement to make every screen monochromatic. Preserve hierarchy and contrast. Do not copy Arknights UI layout, icons, fonts, panel shapes, or brand color relationships.

When asked to make UI "like Arknights," translate the request into information density, tactical hierarchy, legibility, and restrained motion. The user's selected layout and current approved spec remain authoritative.

### 5.3 Visual Roots Stay Visual

If a view refreshes its logical root position from domain state, visual recoil, strike, squash, or hit motion must affect a dedicated child visual root only. It must not compete with logical-root synchronization.

## 6. Authoring And Debugging

### 6.1 Add Configuration When It Becomes Real

Possible long-term definitions include agents, enemies, skills, levels, paths, waves, and spawn groups. Do not create fleets of ScriptableObjects for one fixed case. Extract configuration when a second real authored use proves the need.

### 6.2 Builders And Validators Own Authored Contracts

Prefer idempotent builders and focused validators for required roots, installer references, prefabs, paths, deployment nodes, Canvas, EventSystem, and empty runtime roots in EditMode.

Do not turn the builder into a general transaction framework. Validate contracts needed by the current playable scene.

### 6.3 Debug Domain Facts

Debug overlays may show tick, life, CP, wave, remaining path, blocks, target, targeting order, range, damage, and skill state. Read those facts from domain state, never reverse-engineer them from the rendered scene.

## 7. Performance And Determinism

Protect movement, block matching, targeting, wave scheduling, combat, and view refresh hot paths.

- Advance domain roles through one battle runner, not one MonoBehaviour `Update` per entity.
- Avoid repeated scene searches and unstable collection order.
- Avoid closure-heavy LINQ and eager log-string construction in hot paths.
- Use stable sequence IDs for ties.
- Never let presentation animation modify logical position.
- Add pooling or spatial indexing only after measured scale requires it.

A tiny current enemy count does not justify a large pooling, ECS, or spatial-query framework.

## 8. Scope And Decision Checklist

Before using an inspired mechanic, ask:

1. Which player decision does it improve?
2. Does the current playable loop require it?
3. Is it domain truth, static configuration, or Unity presentation?
4. What smaller implementation validates the same value?
5. Can it remain deterministic, testable, and replayable?
6. Does any view begin controlling combat results?
7. Is this copying content instead of extracting a principle?
8. Does it exceed the current timebox or approved non-goals?

If it neither improves the current player path nor creates verified portfolio evidence, defer it.

The durable summary is:

> Reference Arknights' decision structure around space, timing, capacity, and information, while ensuring that all content, visuals, and implementation belong to Project Bastion.
