# Phase 2J Visual Polish: Route And Deployment Readability

## Status

- Option A approved by the owner on 2026-08-15.
- This is a presentation repair inside Phase 2J. It does not change map legality,
  path nodes, combat rules, wave timing, or input commands.

## Problem

The authored route preview is one uniformly thick growing red line. It reads like
debug geometry rather than a path warning. The 42 deployment hints are equally
weighted full-cell outlines, so distant hints disappear into tile seams while
near hints create visual noise. The authored `Highlight` and two `RangePreview`
objects also contain no renderers, leaving no clear hierarchy after cell selection.

## Approved Player-Visible Result

### Route preview

- A wide, dark-red translucent base shows the complete authored route during
  Preparing and Resting.
- A short, bright orange pulse travels from entry to goal over the existing
  `0.00-0.70` progress interval.
- The completed preview holds over `0.70-0.85`; both layers fade over
  `0.85-1.00` and hide immediately in Active or a terminal outcome.
- Pause freezes the pulse. Tactical, normal, and fast scales retain their current
  wall-clock behavior. The view never writes battle state.

### Deployment presentation

- Every legal cell uses four restrained cyan corner brackets instead of a full
  outline. The 42 hints remain visible only while placement mode is active.
- The selected cell uses one brighter cyan translucent fill and a complete edge.
- The two attack-range cells use a lower-alpha blue fill.
- Entry, goal, high ground, characters, direction controls, and the orange route
  pulse remain visually distinct.

## Scene Contract

`[Battle]/RouteTelegraph` must contain two separate LineRenderers:

- `RouteBase`: wide dark-red base, full cached path, no shadows.
- `RoutePulse`: narrow bright-orange moving segment, no shadows.

`[Deployment]` must contain:

- `LegalHints`: exactly 42 hint roots, each with a MeshFilter and MeshRenderer
  using one shared corner-bracket mesh and the legal-hint material.
- `Highlight`: one movable root with a visible fill and complete outline.
- `RangePreview0` and `RangePreview1`: two movable roots with visible fills.

All preview renderers are authored by `BattlePrototypeBuilder`, begin inactive,
have no colliders, and are wired through the existing controller references.

## Performance Boundary

- Keep one `RouteTelegraphView` update loop.
- Cache route geometry when the phase changes and reuse working point lists.
- Share one corner-bracket mesh and one legal-hint material across all 42 cells.
- Do not create per-cell Update methods, screen-space Buttons, particles, or
  runtime material instances.

## Acceptance Checks

1. Builder tests prove the two route layers and all deployment preview renderers,
   materials, counts, shared mesh, inactive defaults, and missing-collider rules.
2. Route tests prove full base visibility, moving short pulse, entry-to-goal order,
   hold/fade, pause, scale, Active cleanup, terminal cleanup, and no domain mutation.
3. Input tests prove legal hints, selected highlight, range fills, and cleanup still
   follow the existing placement lifecycle.
4. The authored scene compiles with zero errors/warnings and passes focused plus
   full EditMode and PlayMode suites.
5. A fresh 1920x1080 screenshot is manually inspected for route direction,
   deployment hierarchy, illegal-cell distinction, and HUD/playfield non-overlap.

## Explicit Non-Goals

- No pathing, blocking, deployment-cost, skill, wave, or enemy changes.
- No copied Arknights assets or exact branded visual language.
- No particles, audio, camera shake, post-processing, new operator, or Rusher.
