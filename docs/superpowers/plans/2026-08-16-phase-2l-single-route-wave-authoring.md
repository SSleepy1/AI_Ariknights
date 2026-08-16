# Phase 2L Single-Route Wave Authoring Implementation Plan

> **For V4Pro Harness:** REQUIRED SKILLS: use `executing-plans`,
> `bastion-harness-collaboration-skill`, `bastion-vertical-slice-priorities-skill`,
> `bastion-arknights-design-reference-skill`, `unity-skills`, and `claude-vision-skill` for the
> explicitly authorized final screenshots. Execute Tasks 1-6 in order. Task 7 belongs to Sol.

**Goal:** Let the owner author, validate, save, reopen, and play an ordered list of overlapping
single-route Drifter waves from the existing Bastion Level Editor.

**Architecture:** `LevelDefinitionAsset` owns the serialized ordered wave list. It converts to pure
C# `LevelDefinitionData`; validation gates wave persistence and runtime compilation. `BattleRules`
receives immutable per-wave delay/count/interval values. `BattleSession` remains the fixed 30 Hz
authority and advances to the next wave when the current wave finishes spawning, not when it clears.
Per-wave runtime counters retain enemy provenance during overlap. HUD and route telegraph only read
that state. The existing Builder keeps serializing the selected level asset into the Installer; no
scene GameObject represents a wave.

**Tech stack:** Unity 2022.3 LTS, C#, pure Gameplay assembly, Unity `ScriptableObject`, UI Toolkit
`EditorWindow`, deterministic 30 Hz battle Tick, NUnit EditMode/PlayMode tests, UnitySkills at
`http://localhost:8090/`, and Harness visual review through `claude-vision-skill`.

---

## Execution, Cost, And Ownership Contract

- Approved specification: `docs/superpowers/specs/2026-08-16-phase-2l-single-route-wave-authoring-design.md`
  at specification commit `6428a0d`, plus the approval-state update in the commit containing this plan.
- Branch: `codex/phase-2l-single-route-wave-authoring`. Harness must start from the exact commit
  containing this plan and report that hash before editing.
- Default Phase 2L cap: RMB 80. Start cumulative amount: owner-reported RMB 216. Remaining trial
  budget: RMB 440.19. Codex has no live billing access. At owner-reported Phase 2L spend RMB 56,
  freeze optional polish, extra variants, and non-blocking test expansion. At RMB 80, add no new
  behavior and return the smallest runnable truthful handoff unless the owner raises the cap.
- This is a multi-system increment expected to exceed one hour. V4Pro Harness owns Tasks 1-6. Sol
  owns architecture/Tick conflicts, final diff review, final native visual acceptance, owner manual
  acceptance, four beginner review rounds, consolidated review, and cost settlement.
- Do not push. Make focused local commits. Stage explicit Phase 2L paths only.
- Run Unity Test Runner jobs serially. Wait for terminal job/state conditions. Realtime deadlines only
  guard against hangs and must report Tick, wave index, phase, spawned/settled counts, life, outcome,
  active scene, or job state as applicable.
- Before editing, Harness reads the approved spec and only these execution-lesson sections: Domain
  And Tick; Unity Lifecycle And Scene; Presentation, Materials, And Visual; Test And Evidence; Git
  And Handoff. In its acknowledgment, name the real-input coverage plan and one lesson expected to
  prevent a repeated Phase 2K editor bug.
- The owner explicitly authorizes Harness to send
  `docs/design-assets/phase-2l-wave-authoring-reference.png` to the configured
  `claude-vision-skill` once as the approved layout reference. This does not authorize other existing
  images or user attachments. Final generated Phase 2L screenshots have the separate Task 6 scope.
- Sol and Harness must not edit concurrently. When this packet is handed off, Sol stops changing the
  allowed implementation files until Harness returns.

## Initial Dirty-Worktree Exclusions

Harness must save a fresh `git status --short` before editing and preserve it. The following current
paths are user-owned or pre-existing dirt and must not be restored, deleted, staged, or overwritten:

- Root/local configuration: `.gitattributes`, `.gitignore`, `README.md`, `.agents/`,
  `.deepseekharness/`, `.superpowers/`, `docs/templates/`, `docs/workflows/`, `tools/`.
- Existing art: `MAT_Blocked.mat`, `MAT_RepairCyan.mat`, `PFB_Agent_Pathfinder.prefab`, all six
  enemy Prefabs, `ArtReview.unity`, and **`BattlePrototype.unity`**.
- Existing deletions: `Assets/Readme.asset*` and `Assets/TutorialInfo*`.
- Existing screenshots: Phase 2C/2F/2G/2H/2I/2J/2K screenshots, baseline screenshot, and all current
  route-corner screenshots.
- Settings: all current dirty URP assets, `Packages/manifest.json`, and `ProjectSettings/*`.
- User level drafts: `Assets/Bastion/Levels/level-1.asset*`, `level-111.asset*`, and `test.asset*`.
- Other untracked artifacts: `Assets/Bastion/Tests/Fixtures/Levels/TempRoundTrip.meta` and
  `Assets/Temp.meta`.

`Assets/Bastion/Scenes/BattlePrototype.unity` is a 9,463-line user-owned reserialization diff. Do not
run a successful Builder operation that rewrites it. Invalid-input and forced-rollback Builder tests
may run only if they prove the target bytes remain exactly unchanged. If an acceptance check truly
requires overwriting this scene, stop and return to Sol rather than backing up/restoring it silently.

Full suites may regenerate old screenshots. Do not stage them; disclose each side effect. If a suite
modifies any excluded non-screenshot file, stop and report the exact pre/post path and evidence.

## Player-Visible Acceptance

1. The Level Editor has clear `地图编辑 / 波次编辑` modes. Wave mode uses the approved left list +
   right detail layout and retains the existing far-right issue panel.
2. A new level starts with one editable wave. The owner can add, delete, move up/down, and edit
   per-wave start delay, enemy count, and spawn interval. Undo/Redo, selection, and dirty state work
   through the real controls.
3. Wave Errors are readable and block Save plus Build And Play; existing map Errors still allow the
   Phase 2K draft-save behavior. Old no-wave assets are not mutated until `填入默认三波` is clicked.
4. Saved wave order and exact integer Tick values survive close/reopen. The authored level asset is
   the production source; Installer cannot silently use hard-coded prototype waves.
5. Next-wave delay starts on the Tick where the prior wave's final enemy spawns and begins decrementing
   on the next Tick. Zero delay spawns the next wave on that next Tick. Prior-wave enemies may remain.
6. Cross-wave deaths/leaks settle against the enemy's original wave. Final-wave spawn completion does
   not win early; HUD shows `清理剩余敌人` until all enemies settle.
7. HUD shows next-wave countdown, active spawn progress, and final cleanup. Route telegraph plays for
   first-wave preparation only. Final Chinese editor/runtime screenshots are readable and coherent.

## Explicit Non-Goals And Feature Freeze

- No second enemy type, enemy editor, multiple Entry/Goal, multiple routes, branching, crossing,
  spawn groups, random/conditional spawns, absolute timeline, or manual early-wave activation.
- No drag sorting, timeline widget, runtime level picker, separate wave asset, pooling, Addressables,
  enemy balance pass, or route-telegraph speed redesign.
- No copied Arknights layout, assets, names, values, fonts, icons, or colors. Reuse only its
  information-before-pressure principle.
- No Package/ProjectSettings changes, unrelated cleanup, or existing screenshot regeneration in a
  commit.
- Feature freeze occurs when one saved level completes Wave Edit -> Validate -> Save -> Reopen ->
  runtime overlapping spawn -> final settlement, with the accepted HUD/telegraph states and truthful
  evidence. After freeze, fix only Phase 2L acceptance blockers/regressions.

## Highest Two Reachable Risks

1. **Old clear-before-next-wave assumptions:** existing state fields, HUD, telegraph, and many tests
   treat wave settlement as the transition gate. A partial migration can lose late settlements, mark
   prior waves complete incorrectly, or win early. The per-wave provenance and exact Tick tests below
   are release gates, not optional coverage.
2. **Correct asset data but unsafe shared-scene proof:** the production scene already references the
   canonical asset, but `BattlePrototype.unity` contains a large user-owned dirty diff. Harness must
   prove saved-asset runtime behavior with the real Installer fixture and safe Bootstrap evidence,
   while leaving successful shared-scene rebuild acceptance to Sol instead of overwriting that file.

## Release-Gate Invariants

1. **One wave authority:** production authored play reads waves from `LevelDefinitionAsset`. Empty
   lists fail validation; no runtime fallback calls `CreatePrototype()` to hide missing data.
2. **Tick order is unchanged:** keep the current order beginning with wave scheduling, then commands,
   combat, movement, leaks, and outcome. Change only wave-scheduler state transitions. Any need to
   reorder phases returns to Sol with an exact before/after Tick timeline.
3. **Exact boundary:** a final spawn at Tick 100 plus a 60-Tick next-wave delay produces the next first
   spawn at Tick 160. A 0-Tick delay produces it at Tick 101. The new countdown is never decremented
   on the same Tick that created it.
4. **Enemy provenance:** each enemy's existing `WaveIndex` determines which per-wave settlement count
   changes. Current scheduling index never guesses ownership.
5. **Outcome:** Defeat remains immediate at zero life. Victory requires all authored enemies spawned
   and all globally settled, and emits one terminal result.
6. **Fresh session:** retry creates a new `BattleSession` from the same saved level asset and preserves
   one valid global `BattleRunner`.
7. **Real editor input:** button/field tests activate real UI Toolkit controls. Every full-size overlay
   uses `PickingMode.Ignore` unless that exact element is intentionally interactive.
8. **Dirty scene protection:** no task may write or stage the existing dirty `BattlePrototype.unity`.

---

## Task 1: Persist And Validate Ordered Wave Data

**Modify:**

- `Assets/Bastion/Gameplay/Levels/LevelDefinitionData.cs`
- `Assets/Bastion/Gameplay/Levels/LevelDefinitionValidator.cs`
- `Assets/Bastion/Runtime/Levels/LevelDefinitionAsset.cs`
- `Assets/Bastion/Editor/Levels/LevelDefinitionAssetFactory.cs`
- `Assets/Bastion/Tests/EditMode/Levels/LevelDefinitionAssetTests.cs`
- `Assets/Bastion/Tests/EditMode/Levels/LevelDefinitionValidatorTests.cs`
- `Assets/Bastion/Tests/EditMode/Levels/LevelDefinitionCompilerTests.cs` only for compile preconditions
- `Assets/Bastion/Levels/Level_BattlePrototype.asset`
- `Assets/Bastion/Tests/Fixtures/Levels/Level_Phase2K_Small.asset`
- `Assets/Bastion/Tests/Fixtures/Levels/Level_Phase2K_Large.asset`

**Create if a focused type file matches the current style:**

- `Assets/Bastion/Gameplay/Levels/LevelWaveData.cs` and `.meta`
- `Assets/Bastion/Tests/EditMode/Levels/WaveAuthoringDataTests.cs` and `.meta`

- [ ] **Step 1: Capture RED data and validation tests.**

Cover ordered asset round-trip, exact Tick preservation, one-wave new-level default, empty legacy
list, negative delay, zero/non-positive interval, non-positive count, total-count overflow, and first
wave zero-delay Warning. Prove `CreateFromData`, `ToData`, factory default, and fixture assets all carry
the same order. Do not touch the untracked user level drafts.

- [ ] **Step 2: Add the smallest data contract.**

Add immutable/tolerant pure C# `LevelWaveData` with `StartDelayTicks`, `EnemyCount`, and
`SpawnIntervalTicks`; `LevelDefinitionData` copies the ordered list. Add serialized
`LevelWaveRecord` records to `LevelDefinitionAsset`. Authoring records may be invalid so the validator,
not deserialization, reports field-level errors.

New asset initialization writes one `90 / 2 / 45` wave. Add a named factory/helper for the approved
prototype three-wave list `90/2/45`, `90/2/36`, `90/3/27`; do not use it as a runtime fallback.

- [ ] **Step 3: Extend wave validation without changing map-draft semantics.**

Add stable issue codes and wave-index/field location data. Wave Errors are distinguishable from map
Errors so Task 4 can block Save only for wave Errors. Warnings remain non-blocking. Preserve all Phase
2K map validation behavior.

- [ ] **Step 4: Author canonical and tracked fixture assets.**

Write explicit approved three-wave data to the canonical default, small, and large tracked assets.
Do not modify or auto-upgrade user-created assets.

- [ ] **Step 5: Run focused GREEN and commit.**

Run compile plus asset/validator/compiler focused tests serially. Commit explicit Task 1 files only:

`feat: persist authored level waves`

## Task 2: Compile And Resolve Overlapping Waves At Exact Ticks

**Modify:**

- `Assets/Bastion/Gameplay/Battle/WaveDefinition.cs`
- `Assets/Bastion/Gameplay/Battle/BattleRules.cs`
- `Assets/Bastion/Gameplay/Battle/BattleState.cs`
- `Assets/Bastion/Gameplay/Battle/BattleSession.cs`
- `Assets/Bastion/Gameplay/Levels/LevelDefinitionCompiler.cs`
- `Assets/Bastion/Tests/EditMode/Battle/WaveRhythmTests.cs`
- `Assets/Bastion/Tests/EditMode/Battle/BattleSessionTests.cs`
- `Assets/Bastion/Tests/EditMode/Levels/LevelDefinitionCompilerTests.cs`
- Directly broken neighboring EditMode fixtures whose constructor calls must compile

**Create:**

- `Assets/Bastion/Tests/EditMode/Battle/OverlappingWaveScheduleTests.cs` and `.meta`

- [ ] **Step 1: Write RED scheduler tests before production changes.**

Use small pure C# maps and explicit rules. Cover first-wave delay, interval, final spawn transition,
Tick 100 -> 160, zero delay -> next Tick, previous enemies alive during next-wave spawn, settlements
arriving after scheduling index advances, final cleanup, defeat, and one-shot Victory. Include one test
where a wave-1 enemy settles after wave 2 has begun.

- [ ] **Step 2: Compile authored waves into immutable rules.**

`WaveDefinition` gains per-wave start delay. The compiler creates runtime waves from the validated
level list. Remove production reliance on universal initial/rest durations; any compatibility property
retained for isolated old tests must not drive authored gameplay. `Rules.EnemyCount` is the checked sum.

- [ ] **Step 3: Add per-wave runtime records.**

Expose read-only per-wave spawned/settled counts from `BattleState`. Mutation remains internal to
`BattleSession`. Keep each `BattleEnemy.WaveIndex`. Define `CurrentWaveIndex` as the wave currently
waiting/spawning, and keep the final index while clearing the last wave.

- [ ] **Step 4: Change only scheduler transitions.**

Keep `Tick()` phase order unchanged. When a wave's final enemy spawns, initialize the next wave delay
without decrementing it that Tick. During overlap, death/leak uses the enemy's own WaveIndex. Final
outcome uses global authored totals. Pause/speed remain runner responsibilities.

- [ ] **Step 5: Migrate old expectations intentionally.**

Classify each changed WaveRhythm assertion as an approved old-rule replacement or a still-valid
regression. Do not broaden ranges to hide off-by-one errors. Record any test/fixture bug separately.

- [ ] **Step 6: Run focused GREEN and commit.**

Run compile, `OverlappingWaveScheduleTests`, `WaveRhythmTests`, `BattleSessionTests`, and compiler tests
serially. Commit:

`feat: resolve overlapping authored waves`

## Task 3: Bind Authored Rules And Present Wave State

**Modify:**

- `Assets/Bastion/Runtime/Enemies/BattlePrototypeInstaller.cs`
- `Assets/Bastion/Runtime/Battle/BattleHudPresenter.cs`
- `Assets/Bastion/Runtime/Battle/RouteTelegraphView.cs`
- `Assets/Bastion/Tests/PlayMode/WaveRhythmPlayModeTests.cs`
- `Assets/Bastion/Tests/PlayMode/RouteTelegraphPlayModeTests.cs`
- `Assets/Bastion/Tests/PlayMode/MinimalCombatPlayModeTests.cs`
- Directly affected HUD/Installer fixture helpers only

**Create:**

- `Assets/Bastion/Tests/PlayMode/OverlappingWavePresentationPlayModeTests.cs` and `.meta`

- [ ] **Step 1: Capture RED Installer and presentation paths.**

Use a real saved two-wave fixture asset in an isolated Installer fixture. Assert the resulting session
uses its exact total and delays rather than prototype values. Add HUD tests for countdown, spawn
progress, and final cleanup; add route tests proving only first-wave preparation plays the line.

- [ ] **Step 2: Make authored data the production source.**

Installer reads `ToData()` once, validates once, compiles map plus waves into one `BattleRules`, then
creates the fresh session. Empty data disables Installer with a factual error. Never call
`CreatePrototype(map)` on the authored production path.

- [ ] **Step 3: Refresh HUD from authoritative state.**

Display `下一波 N.Ns`, `正在出怪 X / Y`, or `清理剩余敌人` from exact session facts. Treat past
wave indicators as spawned, not cleared. Keep existing global enemy/life/UI hierarchy and Chinese font.

- [ ] **Step 4: Limit same-route telegraph repetition.**

Play the current route animation only during wave 1 preparation. A zero-delay first wave may skip it
and relies on the editor Warning. Do not redesign pulse speed or materials.

- [ ] **Step 5: Verify pause, speed, retry, and runtime health.**

Use condition/Tick waits. Retry must destroy the old Installer/session, bind one fresh session to the
same saved asset, and start from its authored first-wave delay. Run affected PlayMode tests serially.

- [ ] **Step 6: Commit.**

`feat: present authored wave rhythm`

## Task 4: Add Wave Authoring To The Level Editor

**Modify:**

- `Assets/Bastion/Editor/Levels/BastionLevelEditorWindow.cs`
- `Assets/Bastion/Editor/Levels/BastionLevelEditorWindow.uxml`
- `Assets/Bastion/Editor/Levels/BastionLevelEditorWindow.uss`
- `Assets/Bastion/Tests/EditMode/Levels/BastionLevelEditorWindowTests.cs`

**Create only if it gives one clear responsibility rather than a framework:**

- `Assets/Bastion/Editor/Levels/BastionWaveEditorPanel.cs` and `.meta`
- `Assets/Bastion/Tests/EditMode/Levels/BastionWaveEditorPanelTests.cs` and `.meta`

- [ ] **Step 1: Write RED tests through real controls.**

Query stable UXML names and activate actual buttons/value-change events. Cover map/wave mode switch,
selected row, add, delete, only-wave delete disabled, up/down boundaries, seconds input to exact Tick,
Undo/Redo, dirty state, close/reopen round-trip, wave Error Save/Build gating, unchanged map-Error draft
save, issue focus, and the legacy default-three-wave button.

Assert every full-size decorative/overlay element uses `PickingMode.Ignore`; dispatch one real grid
click after visiting wave mode to prove the map brush remains clickable. Direct calls to internal
handlers do not count as interaction evidence.

- [ ] **Step 2: Build the approved mode and list/detail layout.**

Left tools expose `地图编辑` and `波次编辑`. Wave mode replaces the center grid with a left wave list
and right selected-wave detail. The far-right issue panel stays visible. Use compact rows, restrained
Bastion colors, Chinese labels, visible selection, and scroll containers for long lists. Do not copy a
game HUD or introduce a timeline.

The selected local visual references are:

- `.superpowers/brainstorm/298-1786864131/content/phase2l-wave-editor-integration.html`
- `.superpowers/brainstorm/298-1786864131/content/phase2l-wave-editor-layout.html`
- `docs/design-assets/phase-2l-wave-authoring-reference.png` (committed fixed reference)

These HTML files are non-authoritative aids. The specification and acceptance text remain authority.
Before Task 4 implementation, Harness must inspect the committed PNG through `claude-vision-skill`
with a focused question about the three-column integration, list/detail hierarchy, density, and Chinese
labels; report the concrete observations in its acknowledgment.

- [ ] **Step 3: Connect serialized editing and Undo/Redo.**

Use the existing asset and `SerializedObject`; do not create a second wave draft that can diverge.
Keep selection valid after add/delete/reorder. Seconds fields use 0.1-step display and exact 30Hz Tick
conversion. Validation runs after each edit without auto-saving.

- [ ] **Step 4: Implement legacy migration and precise button states.**

An empty old asset displays the blocking issue and one `填入默认三波` command. Clicking records Undo,
writes the approved three-wave list into the draft, selects wave 1, and remains unsaved. Wave Errors
disable Save and Build; map-only Errors keep Save enabled and Build disabled.

- [ ] **Step 5: Run editor GREEN and a real-window smoke.**

Open the actual EditorWindow, use real controls to add/reorder/edit one wave, return to map mode and
paint a cell, undo/redo, and confirm no overlay intercepts clicks. Do not invoke successful Build And
Play because the shared target scene is excluded; use the existing injected `BuildExecutor` only to
prove the exact selected asset is passed after Save.

- [ ] **Step 6: Commit.**

`feat: author waves in bastion level editor`

## Task 5: Saved-Asset Vertical Slice And Neighboring Regression

**Create:**

- `Assets/Bastion/Tests/Fixtures/Levels/Level_Phase2L_TwoWave.asset` and `.meta`
- `Assets/Bastion/Tests/PlayMode/WaveAuthoringPlayModeTests.cs` and `.meta`

**Modify:**

- `Assets/Bastion/Tests/PlayMode/LevelEditorPlayModeTests.cs`
- `Assets/Bastion/Tests/EditMode/Battle/BattlePrototypeBuilderTests.cs` only for wave validation or
  byte-preservation evidence
- Directly affected Battle/Level test fixtures required for truthful compilation

- [ ] **Step 1: Author a non-prototype two-wave fixture.**

Use one route and Drifter only. Choose delays/counts that differ clearly from the 2/2/3 prototype so
the test can prove the production session reads the asset. Keep the fixture small enough to settle
within a bounded diagnostic deadline.

- [ ] **Step 2: Prove the complete saved-asset runtime chain.**

Load the real fixture asset, configure the real Installer fixture with real required presenters and
prefab references, then observe authored first delay, overlapping second wave, exact total spawns,
final cleanup, and terminal outcome. Do not inject `BattleRules` directly in this vertical-slice test.

- [ ] **Step 3: Prove editor-to-build handoff without rewriting the dirty scene.**

Drive the real EditorWindow controls, save/reopen the two-wave asset, and use the injected
`BuildExecutor` to capture that exact object reference and return a successful terminal build result.
Separately keep Builder validation tests that reject an empty-wave asset before transaction start and
prove `BattlePrototype.unity`, Bootstrap, and Build Settings bytes/state remain unchanged.

This split evidence is required because the shared `BattlePrototype.unity` is user-owned dirty state.
Do not claim a successful shared-scene rebuild; Sol owns that final manual acceptance after resolving
the dirty scene with the owner.

- [ ] **Step 4: Run neighboring regressions.**

Run serially: Level asset/validator/compiler tests; overlapping scheduler and WaveRhythm tests;
BattleSession tests; EditorWindow tests; Builder tests that do not write the target; Wave Authoring,
Wave Rhythm, Route Telegraph, Level Editor, Minimal Combat, Multi-Cell Deployment, Emergency Repair,
and Redeployment PlayMode tests. Run the existing canonical Bootstrap smoke only if it does not modify
the excluded scene.

- [ ] **Step 5: Commit.**

`test: verify phase 2l saved wave vertical slice`

## Task 6: Full Verification, Screenshots, And Factual Evidence

**Create:**

- `Assets/Screenshots/phase-2l-wave-authoring-editor.png` and `.meta`
- `Assets/Screenshots/phase-2l-overlapping-waves.png` and `.meta`
- `Assets/Screenshots/phase-2l-final-cleanup.png` and `.meta`
- `docs/progress/2026-08-16-phase-2l-single-route-wave-authoring.md`

- [ ] **Step 1: Freeze production and run final compile/focused checks.**

After the last production edit, rerun compile, each directly affected focused class, neighboring
regressions, and the saved-asset vertical slice. Report freshest job IDs/counts. If any edit follows a
suite, rerun the affected coverage and state that the earlier suite predates it.

- [ ] **Step 2: Run full suites when safe.**

Run complete EditMode and PlayMode serially because shared Battle state changed. Before each, capture
the excluded-file status/hash. If the suite would overwrite `BattlePrototype.unity` or another
excluded file, stop that job and report the exact test/path rather than restoring user data. Old
screenshot regeneration is tolerated only as an unstaged, disclosed side effect.

- [ ] **Step 3: Run scene/runtime health checks.**

Against the unchanged current authored scene, run missing references, missing scripts, shader errors,
and clean-Console checks plus a safe Bootstrap smoke if available. Do not call the successful Builder.
Report the shared-scene Build And Play acceptance as intentionally pending Sol if it remains blocked by
the pre-existing dirty scene.

- [ ] **Step 4: Capture and inspect three 1920x1080 states.**

1. Editor wave mode with at least four rows, wave 2 selected, all three fields visible, and a readable
   multi-line wave Error or Warning in the right panel.
2. Real battle during overlap: a prior-wave enemy remains while the HUD counts down or spawns the next
   wave; persistent HUD remains readable.
3. Final wave fully spawned with enemies still present and HUD visibly showing `清理剩余敌人`.

Harness has standing permission to send only these newly generated Phase 2L screenshots under
`Assets/Screenshots/` to `claude-vision-skill`. Ask about hierarchy, list/detail density, Chinese text,
row/field spacing, color residue, HUD occlusion, wave-state clarity, and consistency with the existing
Bastion UI. Make at most one bounded correction, recapture affected images, and inspect the finals
again. If vision fails, return paths and mark visual inspection incomplete.

- [ ] **Step 5: Write factual progress evidence.**

Record branch/base/commits, files grouped by behavior, RED/GREEN evidence, exact freshest jobs/counts,
scene checks, screenshot method and observations, production bugs separately from test/fixture bugs,
plan deviations, omitted checks, dirty files, and contribution boundary. Initialize the four-round
review ledger as `Pending Sol review`; Harness must not mark review, cost, visual acceptance, shared
scene acceptance, or module completion done.

- [ ] **Step 6: Commit evidence and return.**

Use up to two focused commits:

- `test: finalize phase 2l wave authoring verification`
- `docs: record phase 2l verification evidence`

Do not push. Return the required Harness report.

## Task 7: Sol-Only Diff Review, Shared-Scene Acceptance, Teaching, And Cost

Harness stops before this task.

- [ ] Review the full diff from the plan base. Classify findings as production bug, test/fixture bug,
  specification conflict, plan deviation, or deferred risk.
- [ ] Verify no authored production path falls back to hard-coded waves, Tick phase order is unchanged,
  and per-wave provenance handles overlapping settlements.
- [ ] Inspect all final screenshots natively and compare with Harness vision observations.
- [ ] Resolve the pre-existing dirty `BattlePrototype.unity` with the owner before any overwrite. Then
  manually use the real Level Editor to Save -> Generate And Play a non-prototype wave asset, observe
  overlap/final cleanup, and restore the approved final authored scene only with explicit authority.
- [ ] Run any focused/full verification needed after Sol fixes or final scene work; preserve unrelated
  dirt and create focused local commits only.
- [ ] Update the progress record and preserve interview card, resume wording, portfolio evidence,
  intentional limits, and honest contribution boundary.
- [ ] Conduct four separate beginner rounds with one response opportunity after each: behavior and
  principles; Bastion implementation with at most 20 lines of code; real bugs/evidence/trade-offs;
  teach-back and career evidence. Then send one consolidated Phase 2L review with no new concepts.
- [ ] Ask once for the owner-reported cumulative RMB bill, update the cost ledger, derive Phase 2L cost
  only from that report, and do not push unless the owner separately requests it.

---

## Harness Stop And Return Conditions

Stop immediately and return exact evidence plus one decision question when:

- Implementing the approved behavior appears to require Tick phase reordering or changing domain/view
  ownership.
- `LevelDefinitionAsset`, validator/compiler, `BattleRules`, `BattleSession`, HUD, and actual runtime
  disagree about wave count, delay, interval, provenance, or outcome.
- A runtime fallback to hard-coded waves appears necessary for any authored asset.
- Tests pass while the EditorWindow or battle is visibly wrong, or the scene looks right while domain
  tests fail.
- One bounded visual correction remains unsatisfactory or the reference is ambiguous.
- A required fix touches the excluded dirty `BattlePrototype.unity`, another unapproved dirty path,
  `Packages`, or `ProjectSettings`.
- A shared scene or old screenshot changes unexpectedly and cannot be isolated without restoring user
  data.
- The same blocker occurs twice.
- UnitySkills cannot connect. Tell the owner the usual local cause is that the 8090 bridge was not
  opened; do not retry blindly.

## Required Harness Return Report

```text
Branch, plan base, and local commits
Changed files grouped by data/validation, scheduler, runtime presentation, editor UI, tests/evidence
Compile result and freshest serial test job IDs/counts
Saved two-wave asset/Installer vertical-slice result
Safe authored Bootstrap smoke and scene/reference/script/shader/Console results
Explicit shared-scene Build And Play status (completed or pending Sol due dirty exclusion)
Screenshot paths, exact states, authorized scope, inspection method, and concrete observations
Real-input editor tests and real-window click smoke performed
Production bugs: symptom -> cause -> fix -> regression evidence
Test/fixture bugs, specification conflicts, and plan deviations listed separately
Unverified or intentionally omitted checks
Remaining dirty files not staged
Exact stop condition or question when incomplete
```

Do not claim final visual acceptance, shared-scene acceptance, beginner review completion, cost
settlement, module completion, or push.
