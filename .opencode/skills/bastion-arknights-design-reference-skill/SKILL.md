---
name: bastion-arknights-design-reference-skill
description: Use when planning or reviewing Project Bastion gameplay, combat architecture, HUD, levels, units, enemies, waves, targeting, blocking, deployment, or presentation with Arknights as a design reference.
---

# Bastion Arknights Design Reference

## Overview

Use Arknights only as a research source for decision structure. Preserve this rule: reference its **space, timing, capacity, and information** decisions, while every piece of content, visual language, data, terminology, and implementation remains original to Project Bastion.

## Authority And Scope

Resolve conflicts in this order:

1. The user's current explicit request and latest approved increment specification.
2. Current acceptance checks, non-goals, and implementation plan.
3. `bastion-vertical-slice-priorities-skill` for delivery scope and risk.
4. This design reference for durable product and architecture principles.
5. External inspiration.

This reference never expands an increment. Do not revive a feature from an older design document, bundle adjacent work, or infer, discuss, or recommend a next phase, even as a "candidate," unless the user asks. A HUD layout task does not authorize TMP migration, event-flow refactoring, CP, retreat, or performance work unless the current specification says so.

## Decision Check

Before proposing or implementing a referenced feature:

1. Name the player decision it improves.
2. Confirm it belongs to the current playable loop.
3. Classify it as domain truth, authored configuration, or Unity presentation.
4. Choose the smallest original implementation that proves the value.
5. Preserve deterministic tests and one-way domain-to-view flow.
6. Reject copied layouts, names, values, assets, icons, fonts, colors, or terminology.

## Quick Reference

| Principle | Bastion interpretation |
|---|---|
| Space | Fixed authored paths, grid deployment, locked four-way facing, discrete rotated ranges |
| Timing | Deployment resources, order, wave windows, and redeployment only when approved |
| Capacity | Blocking is a domain relationship, never physics or dynamic pathfinding |
| Information | Telegraph routes and legality; make attack, block, leak, death, and outcome readable |

## Architecture Gates

- Keep combat truth in deterministic pure C# state at a fixed 30 Hz tick.
- Keep `BattleRules -> BattleSession -> BattleState -> BattlePresentationResult -> Unity Views` one-way.
- Target by remaining authored-path distance with stable sequence tie-breakers, never Euclidean goal distance or Unity enumeration order.
- Let views render state and presentation results; animation events never apply damage or decide outcomes.
- Animate child visual roots only when a logical root is refreshed by domain position.
- Prefer current builders and validators over untracked manual scene edits.
- Add data assets, pooling, policies, or frameworks only after a second real use or measured need.

## Detailed Reference

Read [references/arknights-design-reference.md](references/arknights-design-reference.md) before making gameplay, combat, level, HUD, wave, unit, enemy, targeting, blocking, deployment, or presentation decisions. Read only the relevant sections, and verify any phase-status statement against the current repository.

## Red Flags

- Copying an Arknights screen composition because the request says "like Arknights."
- Treating a long-term idea as current authorization.
- Listing an unsolicited later-phase candidate from a backlog or progress note.
- Adding adjacent architecture or optimization to a visual task.
- Letting Transform, Collider, Animator, or frame rate determine combat truth.
- Creating abstractions for units, routes, damage types, or scale that do not exist yet.
