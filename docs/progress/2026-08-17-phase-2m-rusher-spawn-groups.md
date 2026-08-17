# Phase 2M Rusher Spawn Groups — Harness Progress

## Status
- Tasks 1–6 implemented locally; final review remains with Sol.
- This handoff includes a bounded visual repair pass for the Rusher and one stale PlayMode assertion fix.

## Branch / commits
- Branch: `codex/phase-2m-rusher-spawn-groups`
- Plan base: `6511d36380f0c657288af3f2bab086a8dc7533d9`
- Commits:
  - `4d2506a` feat: define rusher spawn groups
  - `b4b800d` feat: schedule ordered spawn groups
  - `1e6be25` feat: resolve rusher charge impacts
  - `beadb2b` feat: present rusher combat pressure
  - `9983c33` fix: enforce rusher impact presentation contract
  - `deb6aca` feat: author enemy spawn groups
- No push.

The review-pass changes are recorded in local commit `ada1201` and are limited to the Rusher presentation, its
regression coverage, the saved-asset Installer smoke fixture, and the stale multi-group PlayMode assertion.
Unrelated worktree changes remain untouched.

## Focused verification
- Compile: 0 errors / 0 warnings after the final test-script reimport.
- Full EditMode: 601/601 passed (job `92a9964a`).
- Full PlayMode: 122/128 passed, 6 skipped, 0 failed (job `e821e432`).
- EditMode green:
  - SpawnGroupAuthoringDataTests 17/17
  - WaveAuthoringDataTests 15/15
  - LevelDefinitionAssetTests 9/9
  - LevelDefinitionValidatorTests 27/27
  - LevelDefinitionCompilerTests 9/9
  - SpawnGroupScheduleTests 16/16
  - WaveRhythmTests 17/17
  - BattleSessionTests 27/27
  - EnemyMovementTests 46/46
  - RusherCombatTests 30/30
  - BattlePrototypeBuilderTests 29/29
  - BastionLevelEditorWindowTests 41/41
  - Phase2MRusherScreenshotTests 2/2 (job `f385eb70`)
- PlayMode green:
  - RusherPresentationPlayModeTests 9/9
  - SpawnGroupAuthoringPlayModeTests 2/2
  - OverlappingWavePresentationPlayModeTests 8/8
  - EnemyMovementPlayModeTests 4/4
  - MinimalCombatPlayModeTests 28/29 passed, 1 skipped, 0 failed
  - LevelEditorSmallMapPlayModeTests 1/2 passed, 1 skipped, 0 failed (job `f3c6db59`)
- Phase 2M real Installer smoke: `SavedPhase2MAsset_RealInstallerRunsRusherImpactVerticalSlice` 1/1 (job `d6292e62`).

## Saved-asset chain
- `Assets/Bastion/Tests/Fixtures/Levels/Level_Phase2M_RusherGroups.asset`
- Test loads disk asset -> `ToData` -> `Validate` -> `CompileRules` and asserts ordered Drifter/Rusher groups.

## Scene safety
- `Assets/Bastion/Scenes/BattlePrototype.unity` SHA256 remains
  `C0D11DF53804378683D6C90D6B8E0F28C70DC87B0DFCA3A653062FCD429EF129`.
- No successful shared-scene Builder run.

## Visual review evidence
- `Assets/Screenshots/phase-2m-rusher-charge.png` and `phase-2m-rusher-impact.png` were recaptured through
  `Bastion/Capture Phase 2M Rusher Visual Review` and inspected natively at 1920x1080.
- The Rusher now uses a dark red armor accent distinct from the orange Pathfinder; the charge trail is a thin warm
  orange speed streak; the impact frame keeps both actors in view and shows a readable burst.
- `phase-2m-spawn-group-editor.png` still contains the older 4x4 editor capture. The Phase 2M asset is 8x4, but the
  asynchronous editor screenshot command did not produce a new file during this pass. This is explicitly incomplete
  visual evidence, not a claim that the old image represents the current editor.

## Bugs and deviations found during final verification
- Production visual issue: the Rusher read as a bright orange copy of Pathfinder and its trail looked like a dark
  triangular slab. Fix: authored `MAT_RusherArmor`, restrained trail geometry/color, and a bounded impact camera/effect
  adjustment. Regression coverage is in `RusherPresentationPlayModeTests` and `Phase2MRusherScreenshotTests`.
- Test bug: `LevelEditorSmallMapPlayModeTests` accessed `WaveDefinition.SpawnIntervalTicks` for an authored
  multi-group wave. Fix: compare every saved/runtime spawn-group field instead of using the legacy single-group
  convenience property. The corrected class passes 1/2 with one expected scene-size skip.
- Test fixture cleanup bug: the saved-asset Installer test now parents all temporary runtime objects under its fixture
  roots and destroys both roots in teardown, preventing leaked objects between PlayMode tests.

## Remaining / omitted
- Editor screenshot refresh and final authored-editor visual acceptance remain pending.
- Windows standalone build and a successful shared-scene Builder run were intentionally omitted.
- Static checks after the smoke: active Bootstrap scene 0 errors/0 warnings, missing references 0, missing scripts 0,
  shader errors 0, and Console errors/warnings 0.
- Four-round beginner review, internship evidence, cost settlement, and local commit are pending Sol review.
