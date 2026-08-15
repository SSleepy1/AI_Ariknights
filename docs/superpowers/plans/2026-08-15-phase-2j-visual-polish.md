# Phase 2J Visual Polish Implementation Plan

## Task 1: Lock The Visual Contract With RED Tests

1. Extend `BattlePrototypeBuilderTests` to require two route LineRenderers,
   42 shared-mesh corner hints, a rendered selected highlight, two rendered range
   previews, expected material assets, inactive defaults, and no colliders.
2. Extend `RouteTelegraphPlayModeTests` to configure base/pulse renderers and prove
   the full base plus short moving pulse behavior.
3. Run both focused classes and record the expected failures caused by the old
   one-line route and empty preview objects.

## Task 2: Implement The Route Layers

1. Replace the single serialized renderer with explicit base and pulse renderers.
2. Cache the path once per Preparing/Resting phase.
3. Draw the full base and a fixed-length pulse segment without per-frame arrays.
4. Preserve the approved draw/hold/fade timeline, pause, scale, phase, terminal,
   unbind, and disable cleanup behavior.
5. Run focused route tests to GREEN.

## Task 3: Implement Deployment Visual Hierarchy

1. Add a shared authored corner-bracket mesh and restrained legal-hint material.
2. Build 42 MeshRenderer hints at legal cells.
3. Build one selected-cell fill plus outline and two range-fill objects.
4. Keep the existing controller lifecycle and serialized reference boundary.
5. Run focused input and Builder tests to GREEN.

## Task 4: Rebuild And Verify The Authored Scene

1. Compile and invoke `Bastion/Battle/Rebuild Movement Prototype` through the
   UnitySkills server on port 8090.
2. Run focused Builder, route, multi-cell input, and authored smoke tests.
3. Run full EditMode and PlayMode suites serially.
4. Validate scene, references, scripts, shaders, and cleared Console.
5. Capture and manually inspect the fresh Phase 2J screenshot.

All asynchronous waits use observable completion conditions with diagnostic
deadlines. Elapsed time alone never proves compilation, scene readiness, test
completion, animation state, or battle outcome.

## Task 5: Review And Local Commit

1. Review the complete Phase 2J visual diff and run `git diff --check`.
2. Update the Phase 2J progress evidence with the reported visual bugs, repair,
   new job IDs, screenshot result, and remaining beginner-review status.
3. Stage only the visual-polish files, generated scene/assets, tests, screenshot,
   and progress record. Preserve all pre-existing dirty files.
4. Create focused local commits. Do not push.
