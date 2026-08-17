# Phase 2M Rusher Spawn Groups Implementation Plan

> **For V4Pro Harness:** REQUIRED SKILLS: use `executing-plans`,
> `bastion-harness-collaboration-skill`, `bastion-vertical-slice-priorities-skill`,
> `bastion-arknights-design-reference-skill`, `unity-skills`, and `claude-vision-skill` for the
> explicitly authorized final screenshots. Execute Tasks 1-6 in order. Task 7 belongs to Sol.

**Goal:** Let the owner author several ordered Drifter/Rusher groups inside one wave, then play a
saved level where a Rusher visibly accelerates and deals one deterministic speed-scaled impact on a
new block relationship before returning to the existing normal attack loop.

**Architecture:** `LevelDefinitionAsset` keeps serialized wave/group records and migrates legacy
count/interval waves to one Drifter group when read. Validation gates persistence and compilation.
`BattleRules` owns immutable pure-C# enemy and spawn-group definitions. `BattleSession` remains the
fixed 30 Hz authority for group scheduling, Rusher charge, blocking, impact damage, Pathfinder
defeat, movement, and outcome. Unity selects the prefab from `BattleEnemy.EnemyKind` and renders
charge/impact from domain state and one-shot presentation results. Neither Transform, Collider,
Animator Event, nor frame rate determines combat.

**Tech stack:** Unity 2022.3 LTS, C#, pure Gameplay assembly, Unity `ScriptableObject`, UI Toolkit
`EditorWindow`, deterministic 30 Hz battle Tick, NUnit EditMode/PlayMode tests, UnitySkills at
`http://localhost:8090/`, and Harness visual review through `claude-vision-skill`.

---

## Execution, Cost, And Ownership Contract

- Approved specification:
  `docs/superpowers/specs/2026-08-17-phase-2m-rusher-spawn-groups-design.md` at design commit
  `46ef327`, plus the approval-state update in the commit containing this plan.
- Branch: `codex/phase-2m-rusher-spawn-groups`. The design base is `c57bb38`; the separately
  approved enemy-facing baseline is `2f1cf72`. Harness must start from the exact commit containing
  this plan and report that hash before editing.
- Default Phase 2M cap: RMB 80. Start cumulative amount: owner-reported RMB 241. Remaining project
  trial budget before this module: RMB 415.19. Codex has no live billing access. At owner-reported
  Phase 2M spend RMB 56, freeze optional polish, extra variants, and non-blocking test expansion. At
  RMB 80, add no new behavior and return the smallest runnable truthful handoff unless the owner
  raises the cap.
- This increment crosses authoring, scheduling, combat, prefab, and presentation and is expected to
  exceed one hour. V4Pro Harness owns Tasks 1-6. Sol owns the approved Tick-order interpretation,
  architecture conflicts, final diff review, native visual acceptance, owner manual play acceptance,
  four beginner review rounds, consolidated review, and cost settlement.
- Do not push. Make focused local commits. Stage only explicit Phase 2M paths.
- Run Unity Test Runner jobs serially. Wait for terminal job or gameplay conditions. Realtime
  deadlines only guard against hangs and must print Tick, wave/group index, phase, spawned/settled
  counts, Rusher charge/speed/pending impact, Pathfinder HP, outcome, scene, or job state as relevant.
- Before editing, read the approved spec and only the relevant sections of
  `.agents/skills/bastion-harness-collaboration-skill/references/bastion-execution-lessons.md`:
  Domain And Tick; Movement, Blocking, And Spatial; Unity Lifecycle And Scene; Presentation,
  Materials, And Visual; Test And Evidence; Git And Handoff. Name the lessons that constrain the
  Rusher logic root, EditorWindow real-input coverage, and dirty-scene protection.
- Sol and Harness must not edit the allowed implementation files concurrently. After this packet is
  handed off, Sol stops changing them until Harness returns.

## Initial Dirty-Worktree Exclusions

Harness must save a fresh `git status --short` and hashes for excluded non-screenshot files before
editing. Preserve the owner's current dirt exactly. Do not restore, delete, stage, reserialize, or
overwrite these paths:

- Root/local configuration: `.gitattributes`, `.gitignore`, `README.md`, `.agents/`,
  `.deepseekharness/`, `.superpowers/`, `docs/templates/`, `docs/workflows/`, and `tools/`.
- Existing dirty art: `Assets/Bastion/Art/Materials/Prototype/MAT_Blocked.mat`,
  `Assets/Bastion/Art/Prefabs/Prototype/PFB_Agent_Pathfinder.prefab`,
  `Assets/Bastion/Art/Prefabs/Prototype/PFB_Enemy_Drifter.prefab`, and
  `Assets/Bastion/Scenes/ArtReview.unity`.
- Shared authored scene: **`Assets/Bastion/Scenes/BattlePrototype.unity`**. It contains the owner's
  current generated `test2` scene and must not be rebuilt, restored, staged, or byte-rewritten.
- Existing deletions: `Assets/Readme.asset*` and `Assets/TutorialInfo*`.
- Existing screenshots: Phase 2C/2F/2G/2H/2I/2J/2K screenshots, the handoff baseline, and all current
  route-corner screenshots.
- Settings: dirty URP assets, `Packages/manifest.json`, and `ProjectSettings/*`.
- User level drafts: `Assets/Bastion/Levels/level-1.asset*`, `level-111.asset*`, `test.asset*`, and
  `test2.asset*`.
- Other untracked artifacts: `Assets/Temp.meta` and any test residue already present at startup.

`PFB_Enemy_Rusher.prefab` is intentionally allowed after the isolated facing commit `2f1cf72`.
Bombardier, Ironhide, Siegebreaker, and Wasp Prefabs are clean but outside Phase 2M and must remain
unchanged. Full suites may regenerate old screenshots; do not stage them and disclose each side
effect. If a suite changes an excluded non-screenshot file, stop and report the exact pre/post hash.

Do not run a successful `BattlePrototypeBuilder.RebuildLevel` against the shared scene. Builder
validation and forced-failure byte-preservation tests may run only when they prove the target scene
remains byte-identical. Use an isolated runtime fixture for the saved-level vertical slice.

## Player-Visible Acceptance

1. Wave mode shows compact nested authoring in the center: wave list, selected wave's group list, and
   selected group detail, while the existing left tools and far-right issue panel remain reachable.
2. A group can choose `漂泊者` or `突进者`, count, spawn interval, and (except the first group) delay
   after the prior group. Add/delete/reorder, selection, Undo/Redo, Save/Reopen, issue focus, and small
   window scrolling work through real controls.
3. Existing assets with only legacy wave count/interval open and play as one Drifter group per wave.
   They are not mutated on read; the next explicit editor save writes the new group representation.
4. Groups spawn strictly in authored order. Group delay starts when the prior group's last enemy
   spawns, is not decremented on that Tick, and even zero delay waits until the next Tick. The final
   group finishing still starts the next wave without waiting for map clear.
5. HUD keeps aggregate `正在出怪 X / Y` and global enemy totals. During a group delay it shows only
   `下一批 N.Ns`; it does not reveal the upcoming enemy type or replay route telegraphing.
6. A Rusher starts at speed 1.5, visibly leans and strengthens its trail while moving, reaches speed
   3.0 after 90 actual movement Ticks, resets charge at authored route waits and after impact, and is
   frozen rather than reset by pause.
7. A newly blocked Rusher resolves exactly one 20-40 impact on the next Tick from frozen charge.
   Queued retreat can cancel it, repair applies first, an impact defeat prevents Pathfinder attacking
   that Tick, and normal 20-damage/30-Tick enemy attacks continue afterward.

## Explicit Non-Goals And Feature Freeze

- No third enemy type, enemy plugin/registry framework, armor, flying, ranged attacks, path rerouting,
  dynamic NavMesh, physics blocking, or collision-driven damage.
- No parallel groups, absolute timeline, random/conditional spawns, trigger graph, manual early wave,
  multi-route, multi-entry, branching, crossing, or route-specific groups.
- No sustained Rusher bonus damage, dash teleport, knockback, displacement, stun, warning banner,
  enemy-type preview, spawn-point warning, new route telegraph, camera shake, or audio system.
- No copied Arknights layout, assets, names, values, fonts, icons, colors, or panel silhouettes. Reuse
  only the information hierarchy and one-new-pressure teaching principle.
- No pooling, Addressables, database/network work, package changes, project settings, broad UI rewrite,
  or unrelated cleanup.
- Feature freeze occurs when one saved level completes Editor -> Validate -> Save/Reopen -> Drifter
  group -> group wait -> Rusher group -> visible acceleration -> one impact -> terminal outcome with
  truthful tests and screenshots. After freeze, fix only Phase 2M blockers or regressions.

## Highest Two Reachable Risks

1. **Group scheduling breaks Phase 2L overlap semantics.** A partial migration can start a later group
   on the wrong Tick, complete the wave after the first group, lose wave provenance, or delay the next
   wave until map clear. Exact boundary tests and aggregate counters are release gates.
2. **Impact crosses T -> T+1 and causes duplicate damage or a defeated Pathfinder action.** The
   pending impact must belong to one new domain block relationship, be cancelled when that relation
   is invalid, resolve in stable enemy sequence order, and defeat/release before Pathfinder attacks.
   Collider callbacks, Animator Events, and View state must never create or repeat it.

## Release-Gate Invariants

1. One-way truth remains `Level asset -> validation/compiler -> BattleRules -> BattleSession ->
   BattleState/results -> Unity views`.
2. Legacy empty `groups` plus valid old count/interval means exactly one Drifter group. Unknown enum
   values fail validation/Installer; no Drifter fallback hides bad authored data.
3. A wave's enemy count and the battle total are checked sums of groups using a wider intermediate.
4. Group scheduling is sequential; newly initialized waits do not decrement in the same Tick; zero
   waits still do not spawn two group boundaries in one Tick.
5. Charge is integer domain state. It increases at most once per Tick and only after positive domain
   displacement. Pause has no Tick; fast mode only produces the same Ticks sooner.
6. The approved insertion is exact: commands/repair -> relationship cleanup/block establishment ->
   due Rusher impacts -> immediate Pathfinder defeat -> Pathfinder attack -> enemy death -> normal
   enemy attack -> immediate defeat -> unblocked movement/leak/outcome. Any other phase reorder must
   stop and return to Sol.
7. `EnemyView.LateUpdate()` may refresh only the enemy logical root from domain position. Tilt, trails,
   hit motion, attack motion, and impact flash affect `VisualRoot` or dedicated effect nodes only and
   restore authored local state on disable/unbind/retry.
8. Any temporary renderer property uses indexed `MaterialPropertyBlock` capture/restore. Do not use
   `renderer.material(s)` or Renderer-wide clearing.
9. Installer must select an explicitly serialized Drifter or Rusher Prefab by `EnemyKind` and fail
   closed for missing/unknown contracts.
10. Real editor evidence uses actual button/value-change controls. Decorative overlays use
    `PickingMode.Ignore`; list/detail scroll containers keep controls reachable.
11. The dirty shared scene remains byte-identical throughout Harness execution.

---

## Task 1: Persist, Migrate, And Validate Ordered Spawn Groups

**Create:**

- `Assets/Bastion/Gameplay/Enemies/EnemyKind.cs` and `.meta`
- `Assets/Bastion/Gameplay/Levels/LevelSpawnGroupData.cs` and `.meta`
- `Assets/Bastion/Tests/EditMode/Levels/SpawnGroupAuthoringDataTests.cs` and `.meta`

**Modify:**

- `Assets/Bastion/Gameplay/Levels/LevelWaveData.cs`
- `Assets/Bastion/Gameplay/Levels/LevelDefinitionData.cs`
- `Assets/Bastion/Gameplay/Levels/LevelValidation.cs`
- `Assets/Bastion/Gameplay/Levels/LevelDefinitionValidator.cs`
- `Assets/Bastion/Runtime/Levels/LevelDefinitionAsset.cs`
- `Assets/Bastion/Editor/Levels/LevelDefinitionAssetFactory.cs`
- `Assets/Bastion/Tests/EditMode/Levels/LevelDefinitionAssetTests.cs`
- `Assets/Bastion/Tests/EditMode/Levels/LevelDefinitionValidatorTests.cs`
- `Assets/Bastion/Tests/EditMode/Levels/WaveAuthoringDataTests.cs`
- Directly broken Level data fixtures only

- [ ] **Step 1: Capture RED data, migration, and validation tests.**

Cover immutable ordered groups, new asset defaults, new-record round-trip, groups-authoritative
behavior, non-mutating legacy read, legacy Drifter migration on explicit save, unknown kind, empty
groups, non-positive count/interval, negative delay, first-group nonzero delay, per-wave/global checked
sum overflow, and issue wave/group/field location. Keep one tracked old-format asset unchanged as real
migration evidence.

- [ ] **Step 2: Add the smallest stable data contract.**

Add fixed `EnemyKind.Drifter = 0` and `EnemyKind.Rusher = 1`. Add immutable
`LevelSpawnGroupData(EnemyKind, EnemyCount, SpawnIntervalTicks,
DelayAfterPreviousGroupTicks)`. `LevelWaveData` owns a defensive read-only copy of groups and derives
`EnemyCount` with checked/wide summation. Retain a compatibility constructor or named factory for old
single-Drifter test call sites; do not retain duplicated runtime scheduling truth.

- [ ] **Step 3: Add tolerant serialized migration.**

Add `LevelSpawnGroupRecord` and `LevelWaveRecord.groups`, while retaining old `enemyCount` and
`spawnIntervalTicks`. Non-empty groups are authoritative. Empty groups with valid legacy fields read
as one Drifter group without mutating the asset. `CreateFromData`, new-level defaults, and explicit
editor writes persist groups. Do not bulk rewrite owner drafts or unrelated tracked levels.

- [ ] **Step 4: Extend precise validation.**

Add stable issue codes and `SpawnGroupIndex`/group-field location. Messages shown to the owner use
Chinese type names. Wave/group Errors block Save/Build; Warnings remain non-blocking. Preserve Phase
2K map draft behavior and Phase 2L first-wave route-preview Warning.

- [ ] **Step 5: Run focused GREEN and commit.**

Compile, then run serially: `SpawnGroupAuthoringDataTests`, `WaveAuthoringDataTests`,
`LevelDefinitionAssetTests`, `LevelDefinitionValidatorTests`, and compiler preconditions. Commit only
Task 1 files:

`feat: define rusher spawn groups`

## Task 2: Compile And Schedule Sequential Groups At Exact Ticks

**Create:**

- `Assets/Bastion/Gameplay/Battle/SpawnGroupDefinition.cs` and `.meta`
- `Assets/Bastion/Tests/EditMode/Battle/SpawnGroupScheduleTests.cs` and `.meta`

**Modify:**

- `Assets/Bastion/Gameplay/Battle/WaveDefinition.cs`
- `Assets/Bastion/Gameplay/Battle/BattleRules.cs`
- `Assets/Bastion/Gameplay/Battle/BattleState.cs`
- `Assets/Bastion/Gameplay/Battle/BattleSession.cs`
- `Assets/Bastion/Gameplay/Levels/LevelDefinitionCompiler.cs`
- `Assets/Bastion/Tests/EditMode/Battle/WaveRhythmTests.cs`
- `Assets/Bastion/Tests/EditMode/Battle/OverlappingWaveScheduleTests.cs`
- `Assets/Bastion/Tests/EditMode/Battle/BattleSessionTests.cs`
- `Assets/Bastion/Tests/EditMode/Levels/LevelDefinitionCompilerTests.cs`
- Directly broken neighboring constructors/fixtures only

- [ ] **Step 1: Write RED group-boundary scheduler tests.**

Use small pure-C# maps and explicit rules. Cover wave preparation -> first group, same-group interval,
positive group delay, delay not decrementing on the final-spawn Tick, zero delay -> next Tick, final
group -> next-wave wait in that same Tick, earlier-wave enemies remaining during later groups/waves,
aggregate per-wave/global counts, final cleanup, defeat, and one-shot Victory. Assert exact Tick/index
values; do not widen ranges around off-by-one failures.

- [ ] **Step 2: Compile immutable group rules.**

`SpawnGroupDefinition` contains kind/count/interval/delay. `WaveDefinition` owns a defensive read-only
ordered list and checked derived total. `BattleRules.CreateFromLevel` compiles validated groups. Keep a
single-Drifter compatibility constructor for focused old tests if useful, but production authored
execution must consume groups.

- [ ] **Step 3: Add explicit runtime group state.**

Add current group index, current group spawned count, and remaining group-delay Tick state. Keep
existing aggregate wave/global counters and enemy `WaveIndex`. Replace ambiguous spawn timing fields
only when all call sites and tests migrate together; never run both old and new schedulers.

- [ ] **Step 4: Change only approved scheduler transitions.**

Last spawn in a non-final group initializes the next group's delay without decrementing it. Delay 0
still schedules the next group's first enemy for the next Tick. Only the last group completes wave
spawning and begins the next wave. Map clear is not a transition condition. Do not yet add Rusher
charge or impact behavior in this task.

- [ ] **Step 5: Run focused GREEN and commit.**

Compile, then run `SpawnGroupScheduleTests`, `OverlappingWaveScheduleTests`, `WaveRhythmTests`,
`BattleSessionTests`, and compiler tests serially. Commit:

`feat: schedule ordered spawn groups`

## Task 3: Resolve Rusher Charge, Speed, And Next-Tick Impact

**Create:**

- `Assets/Bastion/Gameplay/Battle/EnemyDefinition.cs` and `.meta`
- `Assets/Bastion/Tests/EditMode/Battle/RusherCombatTests.cs` and `.meta`

**Modify:**

- `Assets/Bastion/Gameplay/Battle/BattleRules.cs`
- `Assets/Bastion/Gameplay/Battle/BattleState.cs`
- `Assets/Bastion/Gameplay/Battle/BattleSession.cs`
- `Assets/Bastion/Gameplay/Battle/BattlePresentationResult.cs`
- `Assets/Bastion/Gameplay/Enemies/EnemyMovementSystem.cs`
- `Assets/Bastion/Gameplay/Enemies/EnemyRuntimeState.cs` only if required for an explicit domain-speed entry
- `Assets/Bastion/Tests/EditMode/Gameplay/EnemyMovementTests.cs`
- `Assets/Bastion/Tests/EditMode/Battle/BattleSessionTests.cs`
- `Assets/Bastion/Tests/EditMode/Battle/WaveRhythmTests.cs`
- Directly broken test factories only

- [ ] **Step 1: Capture RED Drifter invariants and Rusher boundaries.**

First pin Drifter HP 180, speed 1.5, normal attack 20/30, movement, block, death, and leak behavior.
Then cover Rusher HP 120; charge/speed at 0/1/89/90; maximum 3.0; at most one charge per Tick; no
charge without positive domain displacement; authored wait entry/stay reset; pause-equivalent no-Tick
state; and equal state after the same domain Tick count regardless of runner speed.

- [ ] **Step 2: Make enemy definitions and movement speed explicit.**

Store pure-C# Drifter/Rusher definitions in `BattleRules` and resolve by `EnemyKind`. Spawn each enemy
with its definition and kind. Allow `EnemyMovementSystem` to receive the finite positive speed for
that enemy/Tick while keeping old Drifter calls compatible. Do not derive speed from Transform or
frame displacement.

For a moving unblocked Rusher, compute `candidateCharge = min(previous + 1, 90)` and its candidate
speed, advance with that domain speed, then commit the candidate only when the pure domain position
actually changed. If the step enters or remains at an authored wait, reset charge/speed to base. A
single Tick crossing multiple move nodes still commits at most one charge.

- [ ] **Step 3: Capture RED impact ordering tests.**

Cover damage formula 20 at charge 0, 39 at 89, 40 at 90; block at Tick T -> impact at T+1; no same-Tick
impact; one impact per relationship; charge reset at block; full-capacity pass-through; leak without
impact; queued retreat cancellation; repair before impact; impact defeat prevents Pathfinder attack;
normal attack still starts at T+30; release/reblock creates one new impact; and simultaneous due
impacts resolve by stable enemy sequence until defeat invalidates later targets.

- [ ] **Step 4: Insert the one approved impact phase exactly.**

When `BattleSession` establishes a new Rusher block, freeze impact damage from domain charge, set
resolve Tick T+1, and reset charge. After commands/skill and relationship cleanup/blocking, resolve
only due impacts whose block relationship remains valid, emit one `RusherImpactResolved` result, and
immediately resolve Pathfinder defeat before Pathfinder attacks. Keep the existing post-normal-attack
defeat check. Clear pending impact whenever the owning relationship is released or invalidated.

- [ ] **Step 5: Run focused GREEN and commit.**

Compile, then run `RusherCombatTests`, `EnemyMovementTests`, `BattleSessionTests`,
`SpawnGroupScheduleTests`, and `WaveRhythmTests` serially. Commit:

`feat: resolve rusher charge impacts`

## Task 4: Select Rusher Prefabs And Present Charge/Impact Feedback

**Create as the smallest focused implementation requires:**

- `Assets/Bastion/Runtime/Enemies/RusherEffectView.cs` and `.meta`
- `Assets/Bastion/Art/Materials/Prototype/MAT_RusherTrail.mat` and `.meta`
- `Assets/Bastion/Art/Materials/Prototype/MAT_RusherImpact.mat` and `.meta`
- `Assets/Bastion/Tests/PlayMode/RusherPresentationPlayModeTests.cs` and `.meta`

**Modify:**

- `Assets/Bastion/Runtime/Enemies/BattlePrototypeInstaller.cs`
- `Assets/Bastion/Runtime/Enemies/EnemyView.cs`
- `Assets/Bastion/Runtime/Battle/BattleHudPresenter.cs`
- `Assets/Bastion/Editor/Battle/BattlePrototypeBuilder.cs`
- `Assets/Bastion/Art/Prefabs/Prototype/PFB_Enemy_Rusher.prefab`
- `Assets/Bastion/Tests/EditMode/Battle/BattlePrototypeBuilderTests.cs`
- `Assets/Bastion/Tests/PlayMode/MinimalCombatPlayModeTests.cs`
- `Assets/Bastion/Tests/PlayMode/OverlappingWavePresentationPlayModeTests.cs`
- `Assets/Bastion/Tests/PlayMode/EnemyMovementPlayModeTests.cs`
- Directly affected Installer/View fixture helpers only

- [ ] **Step 1: Capture RED prefab, Installer, HUD, and view tests.**

Prove kind selects the correct Prefab, missing/unknown configuration fails closed, and the Rusher
contract contains root `EnemyView`, direct `VisualRoot`, and dedicated `RushEffectRoot`. Test HUD
`下一批 N.Ns` without type text. Test tilt/trail from charge, one impact flash from the one-shot result,
pause freeze, fast presentation scaling, authored state restoration, retry/disable cleanup, and no
logical-root offset/rotation mutation.

- [ ] **Step 2: Author and validate the Rusher prefab contract.**

Add an explicit serialized `rusherPrefab` to Installer and Builder. Select Prefabs by
`BattleEnemy.EnemyKind`; name instances factually. Builder validates both enemy Prefabs and Rusher
effect nodes/materials idempotently. Do not silently add missing runtime components or fall back to
Drifter in production. Do not run a successful shared-scene rebuild.

- [ ] **Step 3: Present readable acceleration without changing combat.**

Read charge ratio from the bound `BattleEnemy`. Layer forward tilt onto the authored
`VisualRoot.localRotation`; keep existing attack/hit local-position layering. Strengthen a restrained
trail as charge rises. Trigger a short orange-white impact flash only from
`RusherImpactResolved`. Bind presentation timing to `BattleRunner`: pause freezes and current scale
controls advancement. Restore authored position, rotation, renderer blocks, trail, and flash on
disable/unbind/retry.

- [ ] **Step 4: Present group wait in existing HUD hierarchy.**

When the active wave is between groups, display only `下一批 N.Ns`. Preserve aggregate wave/global
counts and current dynamic wave segments. Do not show Rusher/Drifter names, replay the route line, add
a central banner, or rearrange unrelated HUD panels.

- [ ] **Step 5: Run focused GREEN and commit.**

Compile, then run Builder contract tests, `RusherPresentationPlayModeTests`,
`OverlappingWavePresentationPlayModeTests`, `EnemyMovementPlayModeTests`, and relevant Minimal Combat
fixtures serially. Confirm shared-scene hash is unchanged. Commit:

`feat: present rusher combat pressure`

## Task 5: Add Three-Column Spawn-Group Authoring

**Modify:**

- `Assets/Bastion/Editor/Levels/BastionLevelEditorWindow.cs`
- `Assets/Bastion/Editor/Levels/BastionLevelEditorWindow.uxml`
- `Assets/Bastion/Editor/Levels/BastionLevelEditorWindow.uss`
- `Assets/Bastion/Tests/EditMode/Levels/BastionLevelEditorWindowTests.cs`

**Create only if it removes real window complexity rather than introducing a framework:**

- `Assets/Bastion/Editor/Levels/BastionSpawnGroupEditorPanel.cs` and `.meta`
- `Assets/Bastion/Tests/EditMode/Levels/BastionSpawnGroupEditorPanelTests.cs` and `.meta`

- [ ] **Step 1: Write RED tests through real UI Toolkit controls.**

Query stable UXML names and activate real list selections, buttons, dropdown/value changes. Cover
wave -> group selection, add after current, delete disabled for last group, up/down boundaries,
Drifter/Rusher choice, count/interval/delay Tick conversion, hidden/fixed first-group delay, selection
after reorder/delete, Undo/Redo, dirty state, Save/Reopen migration, group Error Save/Build gating,
issue focus to exact group/field, and list/detail scrolling in a small window.

- [ ] **Step 2: Build the approved nested three-column center.**

Within existing wave mode use `wave list | selected wave group list | selected group detail` and keep
the far-right issue panel. Rows show compact useful summaries without turning into cards. Detail uses
a Chinese dropdown (`漂泊者`/`突进者`) and numeric/seconds fields. Group list and detail scroll
independently. Preserve current charcoal/cool-gray hierarchy, orange selection, readable Chinese
font, and existing left tool scroll. Do not copy another game's panel shapes or add explanatory prose.

- [ ] **Step 3: Connect one serialized source with Undo/Redo.**

Edit the asset through `SerializedObject` plus `Undo.RecordObject`; do not keep a second mutable draft.
New group defaults to Drifter/count 1/interval 30 Tick/delay 30 Tick, except first-group delay 0. Every
reorder normalizes the first group to delay 0 while preserving subsequent authored delays. Explicit
Save of a selected legacy asset materializes groups; merely opening it does not.

- [ ] **Step 4: Preserve interaction and validation behavior.**

Wave add creates one valid default group. A wave always retains at least one group in normal UI.
Errors select exact wave/group/field. Decorative containers do not intercept clicks. Return to map
mode and paint a cell after group edits to prove no stale overlay remains. Use the injected
`BuildExecutor`; do not invoke the successful shared-scene Builder.

- [ ] **Step 5: Run editor GREEN, real-window smoke, and commit.**

Run `BastionLevelEditorWindowTests` plus new panel tests serially. Open the real window, add/reorder/edit
two groups, Undo/Redo, return to map and click a cell, then reopen the asset. Commit:

`feat: author enemy spawn groups`

## Task 6: Saved-Level Vertical Slice, Full Verification, And Evidence

**Create:**

- `Assets/Bastion/Tests/Fixtures/Levels/Level_Phase2M_RusherGroups.asset` and `.meta`
- `Assets/Bastion/Tests/PlayMode/SpawnGroupAuthoringPlayModeTests.cs` and `.meta`
- `Assets/Screenshots/phase-2m-spawn-group-editor.png` and `.meta`
- `Assets/Screenshots/phase-2m-rusher-charge.png` and `.meta`
- `Assets/Screenshots/phase-2m-rusher-impact.png` and `.meta`
- `docs/progress/2026-08-17-phase-2m-rusher-spawn-groups.md`

**Modify only when directly required by truthful integration:**

- `Assets/Bastion/Tests/PlayMode/WaveAuthoringPlayModeTests.cs`
- `Assets/Bastion/Tests/PlayMode/LevelEditorPlayModeTests.cs`
- `Assets/Bastion/Tests/EditMode/Battle/BattlePrototypeBuilderTests.cs`
- Directly broken neighboring test fixtures

- [ ] **Step 1: Author one real saved Phase 2M level asset.**

Use the approved single route and at least: wave 1 Drifter group; wave 2 Drifter group -> visible group
wait -> Rusher group. Choose deterministic counts/timing that let an isolated real Installer fixture
observe charge, one impact, and terminal settlement without a long guessed wait. Do not modify user
level drafts or the shared scene.

- [ ] **Step 2: Prove the complete saved-asset chain.**

Load the disk asset, run `ToData -> Validate -> CompileRules -> real Installer -> fresh BattleSession`,
and use real presenter/prefab references. Observe exact kinds/order, group delay, charge growth, one
impact, Pathfinder HP change, normal follow-up behavior, and Victory/Defeat according to authored
play. The test must not inject production `BattleRules` directly. Editor build handoff captures the
exact selected asset through injected `BuildExecutor` without running the shared Builder.

- [ ] **Step 3: Run neighboring and full regressions safely.**

After the last production edit, run compile and all directly affected focused classes. Then run full
EditMode and PlayMode serially because core `BattleState`/`BattleSession` changed. Snapshot excluded
status/hashes before and after. If any excluded non-screenshot changes, stop rather than restore.
Report freshest job IDs/counts and any expected skips. Run safe isolated authored smoke plus missing
references, missing scripts, shader errors, and clean-Console checks. Windows standalone build is not
required.

- [ ] **Step 4: Capture and inspect three 1920x1080 final states.**

1. Editor wave mode: at least two waves, wave 2 selected, at least two groups, Rusher group selected,
   all three nested columns and the right issue panel readable.
2. Real battle: wait on the authoritative condition `ChargeTicks >= 75`, then capture the Rusher with
   clearly visible forward lean and strengthened trail; HUD remains readable and unobstructed.
3. Rusher newly impacting a blocked Pathfinder: wait for the one-shot impact result/effect-active
   condition, pause to freeze that presentation state, then capture the orange-white contact flash,
   visible Pathfinder, and absence of model/root displacement or HUD overlap.

Harness has standing permission to send only these newly generated Phase 2M screenshots under
`Assets/Screenshots/` to `claude-vision-skill`. Ask about hierarchy, density, Chinese text, scrolling
affordance, type selection clarity, trail/tilt readability, impact ownership, color residue, occlusion,
and consistency with Bastion. Make at most one bounded correction, recapture affected images, and
inspect the finals again. If vision fails, return paths and mark visual inspection incomplete.

- [ ] **Step 5: Write factual progress evidence.**

Record branch/base/commits, files grouped by behavior, RED/GREEN evidence, exact freshest jobs/counts,
saved-asset/Installer smoke, scene checks, screenshot method/observations, production bugs separately
from test/fixture bugs, specification conflicts, deviations, omitted checks, dirty files, and honest
contribution boundary. Initialize the four-round review ledger as `Pending Sol review`; Harness must
not mark final visual acceptance, shared-scene acceptance, review, cost, or module completion done.

- [ ] **Step 6: Commit evidence and return.**

Use up to two focused commits:

- `test: verify phase 2m rusher spawn groups`
- `docs: record phase 2m verification evidence`

Do not push. Return the required Harness report.

## Task 7: Sol-Only Diff Review, Manual Acceptance, Teaching, And Cost

Harness stops before this task.

- [ ] Review the full diff from the plan base. Classify findings as production bug, test/fixture bug,
  specification conflict, plan deviation, or deferred risk.
- [ ] Verify legacy migration, checked totals, exact group boundaries, Drifter invariants, charge
  commit/reset, pending-impact cancellation, stable impact ordering, and the approved Tick phase.
- [ ] Inspect the final screenshots natively and compare with Harness vision observations. Verify
  logical root position/rotation remain domain-owned and effect state restores after pause/retry.
- [ ] With explicit owner authority for any shared-scene overwrite, manually use the real EditorWindow
  to Save -> Generate And Play the Phase 2M level and observe Drifter group -> wait -> Rusher charge ->
  impact -> terminal result. Otherwise keep shared-scene acceptance pending and do not overwrite it.
- [ ] Run focused/full verification needed after any Sol repair, preserve unrelated dirt, and make
  focused local commits only.
- [ ] Update the progress record and persist interview wording, resume material, portfolio evidence,
  intentional limits, and honest owner/AI contribution boundary.
- [ ] Conduct four separate beginner rounds with one response opportunity after each: behavior and
  principles; Bastion implementation with at most 20 key code lines; real bugs/evidence/trade-offs;
  teach-back and career evidence. Then send one consolidated Phase 2M review with no new concepts.
- [ ] Ask once for the owner-reported cumulative RMB bill, update the ledger, derive Phase 2M cost only
  from that report, and do not push unless the owner separately requests it.

---

## Harness Stop And Return Conditions

Stop immediately and return exact evidence plus one decision question when:

- Any implementation beyond the one approved impact insertion requires Tick phase reordering or a
  change to domain/view ownership.
- Asset, validator/compiler, rules, scheduler, combat state, HUD, Prefab selection, and actual runtime
  disagree about kind, count, delay, speed, impact damage, or outcome.
- A Transform, Collider, Animator Event, renderer state, or frame time appears necessary to decide
  combat truth.
- Tests pass while the real EditorWindow/battle is visibly wrong, or visuals look right while domain
  tests fail.
- One bounded visual correction remains unsatisfactory or the requested visual result is ambiguous.
- A required fix touches excluded `BattlePrototype.unity`, another unapproved dirty path, Packages,
  ProjectSettings, or an out-of-scope enemy Prefab.
- A full suite changes an excluded non-screenshot file or cannot isolate a screenshot side effect.
- The same blocker occurs twice.
- UnitySkills cannot connect. Tell the owner the usual local cause is that the 8090 bridge was not
  opened; do not retry blindly.

## Required Harness Return Report

```text
Branch, plan base, and local commits
Changed files grouped by data/migration, scheduler, combat, runtime presentation, editor UI, tests/evidence
Compile result and freshest serial EditMode/PlayMode job IDs/counts
Saved Phase 2M asset and real Installer vertical-slice result
Safe authored smoke and scene/reference/script/shader/Console results
Explicit shared-scene Build And Play status (pending unless Sol later authorizes overwrite)
Screenshot paths, exact states, authorized scope, inspection method, and concrete observations
Real-input editor tests and real-window interaction smoke performed
Production bugs: symptom -> cause -> fix -> regression evidence
Test/fixture bugs, specification conflicts, and plan deviations listed separately
Unverified or intentionally omitted checks
Remaining dirty files not staged, including pre/post hashes for excluded non-screenshot files
Exact stop condition or question when incomplete
```

Do not claim final visual acceptance, shared-scene acceptance, beginner review completion, cost
settlement, module completion, or push.
