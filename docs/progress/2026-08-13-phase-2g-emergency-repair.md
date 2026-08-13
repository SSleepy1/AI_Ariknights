# Phase 2G Emergency Repair Progress

## Status

- Implementation status: `Persistent battlefield feedback implemented and verified; pending progressive owner review`.
- Progressive review status: `Pending Sol review`.
- Round 1 - behavior and principles: `Pending Sol review`.
- Round 2 - Bastion implementation and key code: `Pending Sol review`.
- Round 3 - real bugs, evidence, and trade-offs: `Pending Sol review`.
- Round 4 - teach-back and career evidence: `Pending Sol review`.
- Final consolidated owner-facing review: `Pending Sol review`.
- Question budget: `0 / 2`.
- Vocabulary topics: `Not taught`.

## Player-Visible Result

Pathfinder has one manual emergency repair skill in the lower-left detail panel.
It charges at battle ticks, can be submitted only while deployed, ready, alive, and
injured, then heals on the following battle tick. The panel uses Chinese text and
state-driven charge, ready, pending, active, and defeated states. A skill activation
routes one short teal repair feedback effect through `VisualRoot`; a same-tick hit
overrides that model flash. While the skill remains `Active`, an independent teal
double ring and three rising plus markers remain around Pathfinder. The persistent
effect freezes while paused, follows Tactical/Normal/Fast battle speed, and disappears
on skill end, defeat, retreat, disable, rebind, or retry.

## Commits

- `a1d2cf4 feat: add emergency repair skill state`
- `c834196 feat: resolve emergency repair in battle ticks`
- `dfd9382 feat: expose and author emergency repair skill strip`
- `7148ec9 feat: present emergency repair feedback`
- `959b3c3 test: verify emergency repair vertical slice`
- `1dbda68 docs: design persistent emergency repair feedback`
- `2a61779 docs: plan persistent emergency repair feedback`
- `e3ae528 test: strengthen emergency repair lifecycle coverage`
- `2f7b311 feat: add persistent emergency repair feedback`
- `15bd463 feat: synchronize repair feedback with battle time`
- `8a02eb7 feat: author pathfinder repair effect prefab`
- `5bdd719 test: require complete repair effect authoring`

The Task 3 HUD code and Task 5 Builder-authored scene were intentionally committed
together because strict HUD configuration depends on the Builder serializing the four
skill-strip references.

## TDD And Defects

1. Stale authored scene references.
   - Symptom: `MinimalCombatPlayModeTests` ran `24/28` in job `e315b2ab`.
   - Cause: the old `BattlePrototype` did not serialize the four newly mandatory HUD
     skill references, while `BattleHudPresenter.IsConfigured` correctly remained strict.
   - Fix: Builder RED evidence (`bbbe1b55`, `15/18`; `ea201efa`, `16/18`) was followed
     by Builder population/idempotence GREEN (`227b313c`, `1/1`), two menu rebuilds,
     and generated-scene validation. The final Builder run was `18/18` in job
     `3cfb746c`; the original authored-scene suite became `28/28` in job `abfbf471`.

2. Repair flash is not guaranteed to remain visible during a live battle tick.
   - Symptom: the first authored smoke run, job `f7ff50fb`, reached `Active` and
     observed HP growth but did not capture because it additionally required
     `PathfinderView.IsRepairPlaying`.
   - Cause: approved priority is defeat > hit > repair. A same-tick enemy hit restores
     repair feedback before white hit feedback, so the View flag is intentionally not a
     persistent gameplay-success signal.
   - Fix: the short model-color flash remains one-shot, while a separate state-driven
     battlefield effect stays visible for `Active`. The final smoke now requires
     `Active && HitPoints < MaxHitPoints && effect.IsVisible`, plus HP growth,
     fresh-file, and terminal-outcome assertions. Green evidence: `10226e2c` and
     clean-console rerun `84cab0fa`, both `1/1`.

3. Installer-created effects ignored pause and battle speed.
   - Symptom: after the test fixture was corrected to keep the spawned object active,
     RED job `2733dbed` failed because `AnimationTime` changed from `0.03594` to
     `0.04463` while the real `BattleRunner` was paused.
   - Cause: `BattlePrototypeInstaller.SyncPathfinderView()` still called the old
     runner-less `PathfinderView.Bind` overload. The effect therefore used its
     isolated-test Normal/unpaused fallback instead of battle time.
   - Fix: Installer passes its one initialized `BattleRunner` through the compatible
     bind overload. GREEN: `b975ebe9`, `1/1`; full focused suite `e2822f09`,
     `14/14`.

4. Rebuilding visual assets could undo the accepted Drifter facing.
   - Symptom: after the first visual rebuild, Builder contract job `da6feb68` ran
     `17/18`; the only failure reported a 90-degree difference in Drifter
     `VisualRoot` rotation.
   - Cause: `VisualPrototypeBuilder` recreated every visual root at identity rotation,
     while the authored battle contract requires the enemy model to face right without
     rotating its logical root.
   - Fix: visual Builder authors enemy `VisualRoot` rotation, leaving prefab roots
     untouched. GREEN: visual Builder `9d4770ea`, `15/15`, and battle Builder
     `d19b1712`, `18/18`.

5. An incorrectly wired repair hierarchy could pass Battle Builder validation.
   - Symptom: a fixture with an empty direct `RepairEffectRoot` but all rings and
     markers under `VisualRoot` was accepted. RED `b4b2a6e9`, `0/1`, reported that
     the expected configuration exception was not thrown.
   - Cause: the Builder checked only that both named roots existed and that serialized
     references were non-null. It did not prove that the references belonged to the
     independent effect hierarchy.
   - Fix: `PathfinderRepairEffectView.IsConfigured` now verifies the direct-parent
     contract and unique references. `BattlePrototypeBuilder` additionally requires
     exactly eight LineRenderers under the effect root, all using `MAT_RepairCyan`.
     GREEN `ab4fcd83`, `1/1`; focused Builder `f5abe663`, `21/21`.

6. Active-state visibility could wait for an arbitrary Unity Update order.
   - Symptom: after a domain Tick entered `Active`, calling the normal presentation
     refresh still left the effect hidden until a later frame. RED `7316946d`, `0/1`.
   - Cause: `BattleRunner` and `PathfinderRepairEffectView` both used default Update
     ordering, so the effect could read the previous lifecycle state for one frame.
   - Fix: `PathfinderView.Refresh()` now synchronizes effect visibility without
     advancing its animation. GREEN `c77b2121`, `1/1`; focused PlayMode
     `cb522337`, `14/14`.

Task 4 RED was a clean compile failure after adding the desired test API: 15 expected
errors for missing `PresentRepair` / `IsRepairPlaying` at `2026-08-13T05:38:57Z`.
After minimal implementation, PlayMode discovery found five focused tests and jobs
`21b78401` and `2c430c71` passed `5/5`. Existing Pathfinder/Installer regressions
passed `28/28` in `212304e9`.

## Persistent Feedback TDD

- Initial RED compilation at `2026-08-13T07:49:59Z`: two expected errors because
  `PathfinderRepairEffectView` did not exist; 0 warnings.
- Runtime visibility, hit independence, cleanup, scale mapping, and pause freeze:
  `daf517e0`, `13/13`.
- Installer time-source RED/GREEN: `2733dbed`, `0/1`; `b975ebe9`, `1/1`.
- Visual Builder RED/GREEN: `9728f260`, `13/15`, with only missing repair material
  and authoring helper; `bef37b73` and second-rebuild `9d4770ea`, both `15/15`.
- Battle Builder validation RED/GREEN: `0b562b09`, `0/1`; `7164860c` and
  authored rebuild rerun `398f210f`, both `20/20`.
- Final-review hierarchy-contract RED/GREEN: `b4b2a6e9`, `0/1`; `ab4fcd83`,
  `1/1`.
- Final-review same-cycle visibility RED/GREEN: `7316946d`, `0/1`; `c77b2121`,
  `1/1`.

## Verification Evidence

- Latest compilation: success, 0 errors, 0 warnings on 2026-08-13 after the
  final-review fixes.
- Focused emergency repair domain suite: `4f3dfeb5`, `13/13` passed.
- Focused emergency repair PlayMode suite: `cb522337`, `14/14` passed.
- Full EditMode suite: `0ce79b02`, `356/356` passed, 0 failed/skipped/inconclusive.
- Full PlayMode suite: `e2305e31`, `68/68` passed, 0 failed/skipped/inconclusive.
- Authored Bootstrap smoke with persistent effect visibility: `b664a408`, `1/1`;
  clean-console rerun `2ce11389`, `1/1`.
- Authored retry lifecycle: `b4e84557`, `1/1` passed.
- Visual Builder: `ce202afb`, `15/15`.
- Battle Builder including malformed-hierarchy rejection: `f5abe663`, `21/21`.
- Scene validation for `Assets/Bastion/Scenes/BattlePrototype.unity`: 0 errors,
  0 warnings, 0 missing references, 0 missing scripts (including prefabs), and
  0 shader errors. The validator reports only five existing generic duplicate-name
  information entries: `Tile_3_2`, `Selection`, `Accent`, `Label`, and `Value`.
- Console: after clearing and running the real Bootstrap smoke `2ce11389`, `1/1`,
  direct Console stats reported 7 ordinary UnitySkills logs, 0 warnings, and 0 errors.
- Screenshot: `Assets/Screenshots/phase-2g-emergency-repair.png` with generated meta.
  It is 1920 x 1080 and was captured during
  `Active && HitPoints < MaxHitPoints && effect.IsVisible`.
  Visual inspection found readable Chinese skill text, `修复中 / 3.0s`, HP `341 / 360`,
  an active progress bar, a clear double teal foot ring and restrained rising plus
  markers, no panel overlap, and upright units.
- Windows build: `Not required`. Phase 2G changes no build or platform pipeline;
  the approved implementation plan explicitly exempts this increment from a standalone
  Windows build.

## Scope And Boundaries

- No `Time.timeScale` is used as battle truth; the HUD reads session tick state.
- Repair, hit, and defeat feedback change only `VisualRoot`; the logical root remains
  under `PathfinderRuntimeState` synchronization.
- `RepairEffectRoot` is a sibling of `VisualRoot`. It moves only its three marker
  children and changes pre-authored LineRenderer widths/colors; hit recoil cannot drag
  the foot ring away from the grid cell.
- `IndexedRendererColorState` retains material-indexed capture and restoration; no
  `renderer.material`, `renderer.materials`, or renderer-wide property-block reset was
  added.
- No per-frame GameObject, material, array, list, or string creation was added to the
  effect Update path. All eight LineRenderers share `MAT_RepairCyan`.
- Unity's URP 14 material validation normalizes disabled camera fading to
  `_CameraFadeParams.y = Infinity`, disables transparent depth/shadow passes, and uses
  `_DstBlendAlpha = OneMinusSrcAlpha`. The keyword is disabled, so the Infinity value
  is not read by the shader; the normalized asset is retained to avoid repeated dirty
  imports.
- No second skill, ScriptableObject pipeline, generic buff/stat framework, copied
  Arknights assets, audio, particles, pooling, or build-pipeline work was added.

## Intentional Limits

Only Pathfinder emergency repair is implemented. The Builder uses an original `+`
placeholder icon and compact custom row rather than a copied icon or layout asset.
The user-facing four-round review, teach-back, interview wording, resume material, and
final consolidated review remain Sol-owned and pending. Visual Builder execution also
left generated changes in `ArtReview.unity` and six unused enemy prefabs. They are
deliberately not part of the pending final commit. The reviewed URP-normalized
`MAT_RepairCyan.mat`, feature Pathfinder prefab, and authored Battle scene passed the
required acceptance path.

## Contribution Boundary

This implementation used AI-assisted code editing, UnitySkills test execution, Builder
rebuilds, scene validation, and screenshot inspection. Owner decisions include the
approved skill specification, strict HUD configuration, the Task 3/5 atomic dependency,
and the retained review gate. Sol must independently inspect the final diff, make final
release judgment, and conduct the pending progressive review.
