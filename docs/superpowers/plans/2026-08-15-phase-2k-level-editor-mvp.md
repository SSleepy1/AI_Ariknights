# Phase 2K Level Editor MVP Implementation Plan

> **For V4Pro Harness:** REQUIRED SKILLS: use `executing-plans`,
> `bastion-harness-collaboration-skill`, `bastion-vertical-slice-priorities-skill`, and
> `bastion-arknights-design-reference-skill`. Execute Tasks 1-6 in order. Task 7 belongs to Sol.

**Goal:** Let the owner create, validate, save, build, and play one-route Bastion levels from a Unity UI Toolkit editor window while the existing deterministic combat loop runs correctly on 4x4, 8x6, and 16x12 maps.

**Architecture:** A serializable `LevelDefinitionAsset` is an authoring draft and may contain validation errors. It converts to pure C# `LevelDefinitionData`; `LevelDefinitionValidator` reports Errors and Warnings; only a zero-Error draft compiles to an immutable `BattleMapDefinition`. That compiled map owns the per-session `BattleGridGeometry`, terrain, ordered route, midpoint waits, runtime `BattlePath`, and route-cell blocking-node mappings. `BattleRules`, `BattleSession`, input, views, telegraph, and Builder all consume that same authority. The Builder transaction writes the selected asset reference and generated presentation into the shared `BattlePrototype`; Phase 2K does not add runtime level selection or dynamic scene generation.

**Tech Stack:** Unity 2022.3 LTS, C#, pure Gameplay assembly, Unity `ScriptableObject`, UI Toolkit `EditorWindow`, existing transactional `BattlePrototypeBuilder`, deterministic 30 Hz battle Tick, NUnit EditMode/PlayMode tests, UnitySkills through `tools/Verify-Bastion.ps1`, and screenshot review through `claude-vision-skill` when Harness cannot inspect images natively.

---

## Execution, Cost, And Ownership Contract

- Approved specification: `docs/superpowers/specs/2026-08-15-phase-2k-level-editor-mvp-design.md` at `31fc1d7`.
- Branch: `codex/phase-2k-level-editor-mvp`. Harness must start from the commit containing this plan and report that exact base before editing.
- Default Phase 2K cap: `RMB 80`. The last owner-reported cumulative bill is `RMB 201`, leaving `RMB 455.19` in the trial. Codex has no live billing access. At owner-reported Phase 2K spend `RMB 56`, freeze optional styling, animations, extra test variants, and generalized authoring infrastructure. At `RMB 80`, add no new behavior and return the smallest runnable truthful handoff unless the owner raises the cap.
- This increment is longer than one hour and is mostly approved routine implementation. V4Pro Harness owns Tasks 1-6. Sol owns architecture changes, Tick/lifecycle conflicts, final diff and visual review, owner acceptance, four beginner review rounds, consolidated review, and cost settlement.
- Do not push. Make focused local commits. Stage explicit Phase 2K paths only.
- Preserve the initial dirty-worktree snapshot. In particular, do not modify or stage `.gitattributes`, `.gitignore`, six enemy prefabs, `ArtReview.unity`, old screenshots, Readme/Tutorial deletions, URP assets, `Packages/`, `ProjectSettings/`, `.agents/`, `.deepseekharness/`, `.superpowers/`, baseline screenshots, `Assets/Temp.meta`, workflow/template/tool files, `README.md`, or the existing dirty cost ledger.
- Run Unity Test Runner jobs serially. A job must reach a terminal state before another begins.
- Wait for observable conditions, not guessed time or frame counts. Deadlines only prevent hangs and must report current Tick, outcome, map size, life, wave counts, active scene, and job state as relevant.
- Before implementation, Harness reads only the relevant execution lessons: Domain and Tick; Movement, Blocking, and Spatial; Unity Lifecycle and Scene; Presentation and Visual; Test and Evidence; Git and Handoff.

## Player-Visible Acceptance

1. `Bastion > Level Editor` opens an independent three-column window. New level asks for ID, Chinese/display name, width `4-16`, and height `4-12`, defaulting to `8x6`; saved size is read-only afterward.
2. The owner can paint Ground, High Ground, Blocked, Entry, and Goal terrain, then draw one ordered orthogonal route from the single Entry to the single Goal. Route order, arrows, selected cell/segment, and midpoint wait markers remain readable.
3. A route segment can receive a default 30-Tick wait and an integer Tick duration can be edited in the right inspector while seconds are shown for readability. The generated enemy stops at that segment midpoint for the exact authored Tick boundary.
4. Invalid drafts can be saved. Error/Warning rows select their related cell or route segment. Errors disable `Build And Play`; Warnings remain visible but do not block it. Fixing the final Error re-enables the action.
5. Building a valid selected asset transactionally regenerates the shared `BattlePrototype`. Tiles, Entry/Goal, path, deployment hints, click projection, blocking nodes, route telegraph, and serialized Installer reference all come from that asset; rollback preserves the previous playable scene on failure.
6. The existing Pathfinder, Drifter, three waves, HUD, pause, speed, retry, retreat, repair, blocking, attacks, redeployment, and outcomes work on saved small/default/large configurations. The camera keeps the authored angle and FOV while fitting the full map inside the battlefield area not occupied by persistent HUD.
7. Final screenshots show the editor plus 4x4, 8x6, and 16x12 authored battlefields at 1920x1080. Harness must inspect each generated screenshot through `claude-vision-skill`; automated bounds and PNG metadata are not aesthetic evidence. Sol performs final visual acceptance.

## Non-Goals And Feature Freeze

- No runtime level picker, arbitrary runtime asset loading, runtime camera pan/zoom, wave editor, enemy editor, second operator, new enemy, high-ground operator deployment, multi-route, branching, crossing, multiple Entry/Goal, NavMesh, physics blocking, Addressables, pooling, or generalized commercial tool framework.
- Do not copy Arknights maps, layout, icons, fonts, colors, terms, assets, or exact editor presentation. Use only its information-first route, legality, and tactical hierarchy lessons.
- Feature freeze occurs when one valid asset can complete Create -> Paint -> Route -> Wait -> Validate -> Save -> Build -> Bootstrap Play and the three approved map sizes pass framing and gameplay verification. After freeze, fix only acceptance blockers and regressions introduced by Phase 2K.

## Release-Gate Invariants

1. **One map authority:** no production runtime path may use fixed `8x6`, `(-6,-4.5)`, or static `BattleGrid` conversion after Task 3. Search for all old calls before committing. Test-only fixture helpers must also construct an explicit map.
2. **Tick ownership:** authoring stores `waitTicks` as a positive integer. The compiled `PathNode` keeps its existing seconds `Duration` for compatibility/display and also carries exact authored Tick metadata. `EnemyMovementSystem` uses that metadata only when its Tick rate matches, so `1`, `30`, and `359` authored Ticks cannot be rounded into a neighboring Tick. Do not change Tick phase order.
3. **Route/block mapping:** each deployable interior route cell maps to the exact compiled Move-node index even when midpoint Move/Stop nodes shift later indices. Never infer blocking from Transform distance, collider overlap, or a fixed node number.
4. **Draft versus runtime:** invalid authoring data can be serialized, but `BattleMapDefinition` is created only from zero-Error validation. Runtime never receives a partially valid map.
5. **Builder order:** strict Installer configuration and authored-scene smoke are not required until Task 4 writes the `LevelDefinitionAsset` reference into the generated scene. Do not weaken `IsConfigured` to hide a task-order problem.
6. **Scene transaction:** validate and compile the selected asset before changing any scene; after transaction start, any failure restores `BattlePrototype`, `Bootstrap`, and Build Settings exactly as the current Builder does.
7. **View boundary:** `BattleSession` remains combat truth. Views use the session map to render/project coordinates and never decide route legality, blocking, waits, leaks, or outcome.

## Approved Data Contract

Use these responsibilities even if exact filenames are adjusted within the listed subsystem:

```text
LevelDefinitionAsset (Unity serialized, invalid drafts allowed)
    -> ToData()
LevelDefinitionData (pure C#, tolerant authoring records)
    -> LevelDefinitionValidator.Validate(data, duplicate-id context)
LevelValidationResult (Errors + Warnings + cell/segment locations)
    -> LevelDefinitionCompiler.Compile only when Error count is zero
BattleMapDefinition (immutable runtime authority)
    |- BattleGridGeometry
    |- terrain lookup
    |- ordered route + waits
    |- BattlePath with external endpoints and midpoint Stop nodes
    `- route cell -> exact Move-node lookup
```

`BattleGridGeometry` is an instance, not a global static table. Keep `CellSize = 1.5f` for Phase 2K. Center every supported map around the existing world origin:

```text
minimumX = -(width  * cellSize) / 2
minimumZ = -(height * cellSize) / 2
```

The route asset includes Entry and Goal cells. Runtime path compilation omits their centers as blocking nodes. It derives the Entry endpoint by moving half a cell opposite the first route direction and the Goal endpoint by moving half a cell along the last route direction. Interior route cells become Move nodes. A wait on route segment `i -> i+1` inserts a Move at the exact midpoint followed by an authored-Tick Stop whose seconds `Duration` is `waitTicks / 30f` and whose exact metadata is `(waitTicks, 30 Hz)`. The blocking lookup records generated indices rather than assuming that route index equals path-node index.

---

## Task 1: Pure Variable Map, Validation, And Compilation

**Create:**

- `Assets/Bastion/Gameplay/Levels/BattleGridGeometry.cs` and `.meta`
- `Assets/Bastion/Gameplay/Levels/LevelDefinitionData.cs` and `.meta`
- `Assets/Bastion/Gameplay/Levels/LevelValidation.cs` and `.meta`
- `Assets/Bastion/Gameplay/Levels/LevelDefinitionValidator.cs` and `.meta`
- `Assets/Bastion/Gameplay/Levels/BattleMapDefinition.cs` and `.meta`
- `Assets/Bastion/Gameplay/Levels/LevelDefinitionCompiler.cs` and `.meta`
- `Assets/Bastion/Tests/EditMode/Levels/BattleGridGeometryTests.cs` and `.meta`
- `Assets/Bastion/Tests/EditMode/Levels/LevelDefinitionValidatorTests.cs` and `.meta`
- `Assets/Bastion/Tests/EditMode/Levels/LevelDefinitionCompilerTests.cs` and `.meta`

**Modify:**

- `Assets/Bastion/Gameplay/Pathing/PathNode.cs`
- `Assets/Bastion/Gameplay/Enemies/EnemyMovementSystem.cs`
- `Assets/Bastion/Tests/EditMode/Gameplay/BattlePathTests.cs`
- `Assets/Bastion/Tests/EditMode/Gameplay/EnemyMovementTests.cs`

Do not migrate current runtime consumers or delete `BattleGrid`/`PrototypeBattleMap` in this task.

- [ ] **Step 1: Write RED geometry and validation tests.**

Cover:

- `4x4`, `8x6`, and `16x12` centered minima, maxima, corner centers, `IsValidCell`, `TryGetCell`, and outside rejection without clamping.
- Width below/above `4-16`, height below/above `4-12`, empty ID/name, duplicate ID supplied through a pure validation context, missing/duplicate/out-of-range cell records, and unknown terrain enum.
- Exactly one Entry and Goal; ordered route begins/ends there; route cells are in range, unique, orthogonally adjacent, and do not use High Ground or Blocked terrain.
- Entry/Goal external endpoint derivation must leave the map through a boundary edge. An impossible interior or outward-direction contract is an Error rather than a compiler guess.
- Wait segment indices exist, are unique, and have `waitTicks > 0`.
- No deployable Ground cell is an Error. Too few legal cells, too-short route, unusually long waits, and High Ground without a supported operator are Warnings only.
- Every issue carries a stable code, severity, Chinese-readable message, and optional cell or segment index so the editor can navigate to it.

Run focused EditMode filters for the two new test classes. Expected RED: missing types.

- [ ] **Step 2: Implement the smallest tolerant data model and pure validator.**

Authoring records must be defensive copies/read-only views to callers but may represent invalid drafts. Do not throw merely because a draft is invalid. Reserve constructor exceptions for null/programmer misuse. Keep validation deterministic and independent of Unity APIs or `AssetDatabase`.

- [ ] **Step 3: Write RED compiler tests.**

Cover:

- Valid 8x6 data reproduces current geometry: minimum `(-6,-4.5)`, external start `(-6,-0.75)`, seven interior route cells, midpoint `(-1.5,-0.75)`, and external goal `(6,0.75)`.
- A 30-Tick wait compiles to the existing one-second Stop at the midpoint and completes on the same 30 Hz boundary as the current prototype.
- Representative `1`, `30`, and `359` Tick waits preserve the intended Tick count using exact authored Tick metadata while `PathNode.Duration` still exposes seconds.
- Generated blocking-node lookup remains exact before and after a midpoint wait shifts later path indices.
- Compile rejects any validation Error and accepts Warnings.

- [ ] **Step 4: Implement immutable compiled map and path compiler.**

`BattleMapDefinition` owns `BattleGridGeometry`, terrain lookup, route data, compiled `BattlePath`, and blocking lookup. Do not retain a mutable reference to authoring lists. Keep Entry/Goal non-deployable; Ground is Pathfinder-legal; High Ground and Blocked remain illegal in Phase 2K. Interior route Ground cells remain deployable and block at their exact compiled Move node.

Add an authored-Tick Stop factory/property to `PathNode` without removing `Stop(position, seconds)`. When entering a Stop, `EnemyMovementSystem` uses the exact integer count only if the advancing Tick duration matches the authored rate; otherwise it retains the current seconds fallback. Preserve the rule that reaching a Stop starts waiting and ends that Tick, and that the first wait Tick is the following Tick.

- [ ] **Step 5: Run GREEN and neighboring path/movement tests serially.**

Run the three new Level test classes, then `BattlePathTests` and `EnemyMovementTests`. Record job IDs/counts. No authored scene or full suite yet.

- [ ] **Step 6: Commit explicit Task 1 files.**

Commit: `feat: define variable level maps`

## Task 2: Serializable Level Assets And Canonical Configurations

**Create:**

- `Assets/Bastion/Runtime/Levels/LevelDefinitionAsset.cs` and `.meta`
- `Assets/Bastion/Editor/Levels/LevelDefinitionAssetFactory.cs` and `.meta`
- `Assets/Bastion/Levels/Level_BattlePrototype.asset` and `.meta`
- `Assets/Bastion/Tests/EditMode/Levels/LevelDefinitionAssetTests.cs` and `.meta`
- `Assets/Bastion/Tests/Fixtures/Levels/Level_Phase2K_Small.asset` and `.meta`
- `Assets/Bastion/Tests/Fixtures/Levels/Level_Phase2K_Large.asset` and `.meta`

The two fixture assets are saved 4x4 and 16x12 legal single-route maps used by Builder/framing/authored verification. They are test evidence, not a runtime level selector.

- [ ] **Step 1: Write RED asset round-trip tests.**

Verify that a Unity asset serializes ID, name, immutable creation size, all cell records, ordered route, and waits; reimport returns identical `LevelDefinitionData`; a deliberately invalid draft can be saved/reimported and still reports the same Errors; compiler output never aliases mutable serialized lists.

- [ ] **Step 2: Implement `LevelDefinitionAsset` and idempotent Editor factory.**

Use Unity-serializable record classes containing primitive `x/z` fields because current `GridCoord` is not serialized. Expose a read-only `ToData()` conversion for runtime. Editor mutation goes through `SerializedObject`, `Undo.RecordObject`, `EditorUtility.SetDirty`, and the factory; do not add public runtime gameplay mutators merely to make editor tests convenient.

The factory must create a complete dense Ground draft of the requested fixed size, set stable ID/name, and create a unique `.asset` path. Opening an existing asset never asks for or changes size.

- [ ] **Step 3: Author and verify the three saved configurations.**

- Default 8x6 reproduces the approved Phase 2J terrain, route, and 30-Tick midpoint wait.
- Small 4x4 and large 16x12 each contain one legal non-branching route, at least one legal deployment cell, and no unsupported content.
- Reimport all three, validate zero Errors, compile them, and assert exact dimensions and centered bounds.

- [ ] **Step 4: Run GREEN and asset reimport checks.**

Run `LevelDefinitionAssetTests`, `LevelDefinitionValidatorTests`, and `LevelDefinitionCompilerTests` serially. Run compile status after Unity imports generated `.meta` files.

- [ ] **Step 5: Commit explicit Task 2 files.**

Commit: `feat: author level definition assets`

## Task 3: Migrate Combat, Input, And Views To The Session Map

**Delete after all callers migrate:**

- `Assets/Bastion/Gameplay/Battle/BattleGrid.cs` and `.meta`
- `Assets/Bastion/Gameplay/Battle/PrototypeBattleMap.cs` and `.meta`
- `Assets/Bastion/Tests/EditMode/Battle/PrototypeBattleMapTests.cs` and `.meta` after its still-relevant coverage has moved to the Level tests

**Modify:**

- `Assets/Bastion/Gameplay/Battle/BattleRules.cs`
- `Assets/Bastion/Gameplay/Battle/BattleSession.cs`
- `Assets/Bastion/Runtime/Enemies/BattlePrototypeInstaller.cs`
- `Assets/Bastion/Runtime/Battle/DeploymentInputController.cs`
- `Assets/Bastion/Runtime/Enemies/PathfinderView.cs`
- Any directly affected existing EditMode/PlayMode fixture listed by `rg -l 'BattleGrid|PrototypeBattleMap|CreatePrototype\(' Assets/Bastion/Tests`

Do not modify the authored `BattlePrototype.unity` in this task. Do not run authored-scene tests until Task 4.

- [ ] **Step 1: Write RED per-session runtime tests before migration.**

Add focused cases to existing Level, `BattleSessionTests`, `MultiCellDeploymentTests`, and `MultiCellDeploymentPlayModeTests` proving:

- Two sessions with different map sizes convert the same world position according to their own geometry without shared static state.
- Edge Ground cells on 4x4 and 16x12 accept deployment and click projection; outside points are rejected rather than clamped.
- Attack-range cell lookup, route blocking, passed-node behavior, recoil direction, and Pathfinder rendering use the current session map.
- Creating/retrying a fixture from a saved asset creates a fresh session using that same compiled map.

Expected RED should identify old static calls or missing map injection, not an arbitrary timeout.

- [ ] **Step 2: Make `BattleRules` own an explicit compiled map.**

Replace path-only construction with `BattleRules(BattleMapDefinition map, ...)`; derive `Path` from `map.Path`. `CreatePrototype` accepts a compiled map and only adds the existing fixed three-wave/combat values. It must not create a default 8x6 map internally.

- [ ] **Step 3: Migrate domain calculations.**

In `BattleSession`, use `Rules.Map.Grid` for operator centers, enemy cell projection, bounds, attack range, deployment validation, and blocking lookup. Preserve current Tick order and all combat values. Do not add a compatibility static fallback.

- [ ] **Step 4: Migrate Unity consumers and fixture construction.**

- Installer receives a required serialized `LevelDefinitionAsset`, validates/compiles it once during `OnEnable`, then creates the session. An invalid/missing asset logs one precise Error and disables startup.
- `DeploymentInputController` projects through `_session.Rules.Map.Grid`.
- `PathfinderView` receives the compiled geometry at bind and uses it only for presentation.
- Installer feedback direction uses the current geometry.
- Route telegraph continues to read `Rules.Path`; no new view-owned route copy.
- Test fixtures explicitly create/compile Level data or use one of the saved assets.

The current scene will temporarily be strictly unconfigured because its new serialized asset reference is not authored until Task 4. This is expected only between Task 3 and Task 4. Do not weaken `IsConfigured`, inject a hidden default, or interpret authored-scene failures as a runtime logic bug.

- [ ] **Step 5: Run focused GREEN without authored-scene filters.**

Run compile, Level tests, `BattleSessionTests`, `MultiCellDeploymentTests`, `EnemyMovementTests`, and fixture-only `MultiCellDeploymentPlayModeTests` cases that do not open the saved scene. Then run:

```powershell
rg -n "BattleGrid|PrototypeBattleMap|CreatePrototype\(PrototypeBattleMap" Assets/Bastion
```

Expected: no production static-grid implementation or calls. Any remaining test helper must be migrated in this task, not ignored.

- [ ] **Step 6: Commit explicit Task 3 files.**

Commit: `feat: run combat from authored level maps`

## Task 4: Builder, Scene Contract, Dynamic Presentation, And Camera Fit

**Create:**

- `Assets/Bastion/Editor/Battle/BattleCameraFraming.cs` and `.meta`
- `Assets/Bastion/Art/Materials/Prototype/MAT_Blocked.mat` and `.meta`

**Modify:**

- `Assets/Bastion/Editor/Battle/BattlePrototypeBuilder.cs`
- `Assets/Bastion/Tests/EditMode/Battle/BattlePrototypeBuilderTests.cs`
- `Assets/Bastion/Scenes/BattlePrototype.unity`

- [ ] **Step 1: Write RED Builder and camera tests.**

Cover:

- Builder overload requires a selected zero-Error `LevelDefinitionAsset`; the existing menu explicitly loads `Level_BattlePrototype.asset` rather than reconstructing a map.
- Invalid selected asset fails before transaction start and leaves target scene, Bootstrap, and Build Settings byte/semantic state unchanged.
- A forced post-start failure restores the previous target scene, Bootstrap, Build Settings, and selected asset reference using the existing rollback path.
- 4x4, 8x6, and 16x12 builds create exactly `width * height` tiles, the compiled number of legal hints, one input surface covering the map bounds, one selection hierarchy, route renderers, and one required Installer asset reference.
- Route-ground tiles, High Ground, Blocked, Entry, and Goal are visually distinct using existing Bastion assets plus the new blocked material. Entry/Goal positions and facing are derived from route endpoints while preserving authored upright orientation.
- Camera rotation and FOV are unchanged. All four padded map corners project inside the normalized battlefield-safe viewport `x=[0.225,0.775]`, `y=[0.155,0.89]` at 1920x1080 for all three sizes. The map center projects to that safe viewport center. Edge cell centers remain raycastable.
- Two identical builds are idempotent: no duplicate camera, raycaster, EventSystem, managed root, tile, hint, or serialized reference.

- [ ] **Step 2: Add deterministic camera framing.**

Keep the source camera rotation, perspective/orthographic mode, and FOV/orthographic size contract. For the current perspective camera, use the ray through the safe viewport center and choose a distance so the ground-plane map center projects there; search deterministically along that ray until every padded map corner is inside the safe viewport. Fail with map size and projected bounds if the camera direction cannot intersect the ground or no finite fit exists. Do not hard-code one Transform per size and do not add runtime pan/zoom.

- [ ] **Step 3: Parameterize the existing Builder transaction.**

Validate and compile the asset first. Pass the same compiled `BattleMapDefinition` through tile creation, Entry/Goal placement, deployment hints, input bounds, route presentation, camera framing, and Installer serialization. Keep Bootstrap and Build Settings behavior unchanged. The shared scene stores the selected `LevelDefinitionAsset`; retry therefore recreates the same level without runtime selection.

The default menu command remains `Bastion/Battle/Rebuild Movement Prototype` and builds the canonical default asset. Expose an Editor-assembly method returning a factual build result so the Level Editor can call it in Task 5.

- [ ] **Step 4: Rebuild the canonical default scene before authored tests.**

Use the default asset to rebuild `BattlePrototype.unity`. Verify the new Installer reference exists before running any `MinimalCombatPlayModeTests` or Bootstrap smoke. This ordering is a release gate.

- [ ] **Step 5: Run Builder GREEN and authored default smoke.**

Run compile, `BattlePrototypeBuilderTests`, Level tests, and the existing authored Bootstrap vertical-slice smoke serially. Validate scene, missing references, missing scripts, shader errors, and Console after clearing immediately before the smoke. Record exact jobs/counts.

- [ ] **Step 6: Commit explicit Task 4 files.**

Include the Builder-authored `BattlePrototype.unity` and generated material/meta only. Do not stage dirty `ArtReview.unity`.

Commit: `feat: build variable battlefields`

## Task 5: UI Toolkit Bastion Level Editor

**Create:**

- `Assets/Bastion/Editor/Levels/BastionLevelEditorWindow.cs` and `.meta`
- `Assets/Bastion/Editor/Levels/BastionLevelEditorWindow.uxml` and `.meta`
- `Assets/Bastion/Editor/Levels/BastionLevelEditorWindow.uss` and `.meta`
- `Assets/Bastion/Editor/Properties/AssemblyInfo.cs` and `.meta` only if focused internal test access is required
- `Assets/Bastion/Tests/EditMode/Levels/BastionLevelEditorWindowTests.cs` and `.meta`

Unity-generated `.meta` files for the explicitly listed new `Gameplay/Levels`, `Runtime/Levels`, `Editor/Levels`, `Tests/EditMode/Levels`, `Assets/Bastion/Levels`, and `Tests/Fixtures/Levels` folders are allowed Phase 2K files and must be staged explicitly. No other newly generated asset is implicitly allowed.

Reuse `LevelDefinitionAssetFactory` from Task 2 and the parameterized Builder from Task 4. Do not create a second validator, route model, or scene generator inside the window.

- [ ] **Step 1: Write RED editor interaction tests.**

Create the window in EditMode and query stable UI element names. Cover:

- `Bastion/Level Editor` menu opens one window titled `Bastion Level Editor`.
- New-level overlay defaults to 8x6, clamps/rejects outside `4-16` by `4-12`, creates a unique asset from ID/name, then renders width/height as read-only labels.
- Opening/switching/closing with dirty data offers Save, Discard, or Cancel; no path silently loses changes.
- Terrain brushes update one cell with Undo/Redo and preserve fixed size.
- Route mode starts only at Entry, accepts only the next orthogonal unused cell, reaches Goal, and supports `Undo Last Route Node`.
- Clicking a route segment adds one default `30` Tick midpoint wait; the right inspector edits positive integer Tick count and displays seconds without replacing domain Tick data.
- Validation rows focus their cell/segment. Invalid drafts save. Error count disables Build And Play; Warnings do not.
- Build And Play saves the valid asset, invokes Builder with that exact object reference, opens Bootstrap, and enters play only after the build reaches its successful terminal result.

- [ ] **Step 2: Build the three-column UI Toolkit shell.**

Use restrained original Bastion editor styling, not a copied game HUD:

- Left: New/Open, save, five terrain brushes, route mode, undo last node, validate, Build And Play.
- Center: stable-aspect grid with terrain colors, route order labels/arrows, midpoint wait badges, hover, and one strong selection state.
- Right: selected cell/segment properties, integer Tick field plus seconds text, Error/Warning list with navigation.

Keep control text Chinese where it helps the owner use the tool. Provide tooltips for unfamiliar icon-only controls. Use fixed minimum side-column widths and a scrollable center so 16x12 does not squeeze labels or overflow the window.

- [ ] **Step 3: Connect authoring, Undo/Redo, dirty state, and validation.**

All cell, route, and wait changes use Unity Undo and refresh after `Undo.undoRedoPerformed`. Use `SerializedObject` as the edited asset source. Re-run validation after each edit without auto-saving. The save action persists even with Errors. Size fields are never editable after creation.

- [ ] **Step 4: Connect Build And Play.**

Disable when there is no asset or any Error. On activation, save the current valid asset, call the transactional Builder with that same asset, wait for successful build/import/scene state, then open Bootstrap and start Play Mode. Warnings remain listed and included in the build result. A failed build remains in Edit Mode, shows the factual exception/result, and relies on Builder rollback.

- [ ] **Step 5: Run editor GREEN and one manual authoring loop.**

Run `BastionLevelEditorWindowTests`, all Level tests, and `BattlePrototypeBuilderTests` serially. Then manually create a temporary 4x4 draft, introduce a broken route, save it, verify Build is disabled, repair it with Undo/Redo, build it, and observe Bootstrap start. Delete only the known temporary test asset through `AssetDatabase` after resolving and reporting its exact project path; do not perform broad filesystem cleanup.

- [ ] **Step 6: Commit explicit Task 5 files.**

Commit: `feat: add bastion level editor`

## Task 6: Three-Size Vertical Slice, Full Regression, Screenshots, And Evidence

**Create:**

- `Assets/Bastion/Tests/PlayMode/LevelEditorPlayModeTests.cs` and `.meta`
- `Assets/Screenshots/phase-2k-level-editor.png` and `.meta`
- `Assets/Screenshots/phase-2k-small-map.png` and `.meta`
- `Assets/Screenshots/phase-2k-default-map.png` and `.meta`
- `Assets/Screenshots/phase-2k-large-map.png` and `.meta`
- `docs/progress/2026-08-15-phase-2k-level-editor-mvp.md`

Modify only directly affected existing tests required for truthful final fixture migration. Do not regenerate or stage old Phase screenshots.

- [ ] **Step 1: Write RED authored three-size integration tests.**

Use saved Level assets and the real Builder-generated scene, not temporary in-memory GameObjects alone. Cover:

- Small 4x4: scene reference matches small asset; edge cell can be selected/deployed; enemy follows compiled path, respects wait, and settles.
- Default 8x6: exact current one-second midpoint stop, three-wave loop, repair/retreat/redeployment/pause/speed/retry, and Victory remain unchanged.
- Large 16x12: far edge cell projects/selects correctly; route telegraph uses the full path; enemy movement/blocking/outcome use the large map rather than old bounds.
- Pause advances zero authoritative wait Ticks. Fast mode consumes the same logical Tick count in less wall-clock time. Success waits on state/Tick transitions and uses only a diagnostic realtime deadline.
- Each test reports current level ID, grid size, Tick, phase, life, spawned/settled counts, and outcome on deadline.

Because there is one shared authored scene, build and test sizes serially. After small and large evidence, always rebuild the canonical default asset and rerun the default smoke so the committed scene ends in the approved default state.

- [ ] **Step 2: Reach GREEN and run focused neighboring regressions.**

Run serially:

- all `Levels` EditMode tests;
- `BattleSessionTests`, `MultiCellDeploymentTests`, `EnemyMovementTests`;
- `BattlePrototypeBuilderTests`;
- `LevelEditorPlayModeTests`;
- `MultiCellDeploymentPlayModeTests`, `RouteTelegraphPlayModeTests`, `MinimalCombatPlayModeTests`, `EmergencyRepairPlayModeTests`, `RedeploymentCooldownPlayModeTests`, and `WaveRhythmPlayModeTests`;
- one canonical authored Bootstrap smoke after the final default rebuild.

- [ ] **Step 3: Freeze production and run full verification.**

After the final production edit, run:

```powershell
powershell -ExecutionPolicy Bypass -File .\tools\Verify-Bastion.ps1 -VerificationProfile Full
```

Then run scene, missing-reference, missing-script, shader, and clean-Console checks against the final default authored scene. Report freshest job IDs/counts. If any narrow code edit follows the full suite, rerun its focused coverage and disclose that the prior full suite predates it.

A standalone Windows build is intentionally omitted unless an Editor/runtime assembly leak or build-specific failure appears; Phase 2K acceptance is the Unity authoring-to-authored-scene loop plus full suites.

- [ ] **Step 4: Capture and inspect final screenshots.**

Capture 1920x1080:

1. Editor window with a valid route, selected wait segment, and visible Warning/Error panel without obscuring the grid.
2. Small 4x4 Preparing state with full map, HUD, route telegraph, and edge hints visible.
3. Default 8x6 Active state showing deployed Pathfinder, enemy, HUD, and no old visual regressions.
4. Large 16x12 Preparing state with all edges visible and readable, no HUD occlusion, and no excessively tiny tiles.

Harness has standing authorization only for screenshots it generates for this task under `Assets/Screenshots/`. Send all four through `claude-vision-skill` with focused questions about hierarchy, three-column density, Chinese text fit, terrain/route distinction, edge cropping, HUD occlusion, cell readability, and relative scale. Make at most one bounded correction, recapture affected states, and inspect the final images again. If the helper fails, return paths and mark visual inspection incomplete.

- [ ] **Step 5: Write factual progress evidence.**

Record branch/base/commits, changed files by behavior, RED/GREEN evidence, latest jobs/counts, scene checks, screenshot observations and method, production bugs separately from test/fixture bugs, plan deviations, omissions, dirty files, and exact contribution boundary. Initialize the four-round topic ledger as `Pending Sol review`; Harness must not mark review, final visual acceptance, cost, or module completion as done.

- [ ] **Step 6: Commit verification and evidence.**

Use up to two focused commits if needed:

- `test: verify phase 2k level editor vertical slice`
- `docs: record phase 2k verification evidence`

Do not push. Return the required Harness report.

## Task 7: Sol-Only Review, Owner Acceptance, Beginner Review, And Cost

Harness stops before this task.

- [ ] Review every Phase 2K commit and final diff from the plan base. Classify findings as production bug, test/fixture bug, specification conflict, plan deviation, or deferred risk.
- [ ] Search again for fixed-grid production logic and confirm one map authority reaches validator, Builder, rules/session, input, and views.
- [ ] Inspect all four actual screenshots natively and compare them with Harness vision observations. Sol owns final visual acceptance.
- [ ] Ask the owner to open `Bastion Level Editor`, create or edit a draft, make/fix one Error, build, and play the shared Bootstrap scene. Resolve owner-reported conflicts before closure.
- [ ] Update the Phase 2K progress record with truthful final evidence and actual bugs. Preserve an interview card, resume wording, portfolio screenshot/video targets, intentional limits, and contribution boundary.
- [ ] Conduct four separate beginner rounds with one response opportunity after each: behavior/principles; Bastion implementation with at most 20 lines of code; real bugs/evidence/trade-offs; teach-back/career evidence. Define each unfamiliar term once on first use and maintain the topic ledger. Then send one consolidated Phase 2K review with no new concepts.
- [ ] Ask once for the owner-reported cumulative RMB bill, update `project-cost-budget.md`, and derive Phase 2K cost from the reported number only.
- [ ] Run any focused checks required by Sol fixes, stage only Phase 2K files, create the final local review/cost commit if necessary, and do not push unless the owner separately asks and confirms proxy availability.

---

## Harness Stop And Return Conditions

Stop immediately and return the exact evidence plus one decision question when:

- Any production code still requires static 8x6 logic after the migration, or removing it changes unapproved gameplay semantics.
- Exact authored-Tick waits still change the established 30 Hz enter/leave boundary or appear to require Tick reordering.
- Asset, validator, Builder, runtime, and actual scene disagree about dimensions, terrain, route, or wait location.
- Strict Installer configuration is required before Builder can author the new reference.
- Builder rollback cannot restore the previous playable scene, Bootstrap, and Build Settings.
- Camera safe-area correction still crops a map/edge cell or hides it behind HUD after one bounded adjustment.
- Tests pass while an authored scene is visibly wrong, or the scene looks correct while domain tests fail.
- A required fix overlaps a pre-existing dirty file, touches `Packages/ProjectSettings`, or expands a non-goal.
- The same blocker occurs twice.
- UnitySkills cannot connect. Report that the usual local cause is the owner forgetting to open the 8090 bridge; do not retry blindly.

## Required Harness Return Report

```text
Branch, plan base, and local commits
Changed files grouped by data/validation, runtime, Builder/scene, editor UI, tests/evidence
Compile result and freshest serial test job IDs/counts
Small/default/large authored-scene smoke results
Scene/reference/script/shader/Console results
Screenshot paths, exact states, authorized scope, inspection method, and concrete observations
Production bugs: symptom -> cause -> fix -> regression evidence
Test/fixture bugs, specification conflicts, and plan deviations listed separately
Unverified or intentionally omitted checks
Remaining dirty files not staged
Exact stop condition or question when incomplete
```

Do not claim final visual acceptance, beginner review completion, cost settlement, module completion, or push.
