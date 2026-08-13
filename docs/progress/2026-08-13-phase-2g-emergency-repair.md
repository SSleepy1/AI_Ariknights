# Phase 2G Emergency Repair Progress

## Status

- Implementation status: `Persistent battlefield feedback implemented, verified, and reviewed`.
- Progressive review status: `Complete`.
- Round 1 - behavior and principles: `Confirmed; pause preserves state and resumes from the prior progress`.
- Round 2 - Bastion implementation and key code: `Confirmed; pausing only presentation would let healing and skill time advance behind a frozen effect`.
- Round 3 - real bugs, evidence, and trade-offs: `Completed; prefab contract received targeted clarification`.
- Round 4 - teach-back and career evidence: `Complete; causal chain confirmed with two terminology corrections recorded below`.
- Final consolidated owner-facing review: `Complete; persisted below and delivered in the module close-out`.
- Question budget: `2 / 2`; no more scored questions in this module.
- Vocabulary topics: `Active lifecycle, Tick, state-driven visibility, pause-by-no-advance, domain state, and presentation refresh: Confirmed; RED evidence and regression test: Explained; prefab contract: Clarified with hierarchy and Inspector examples`.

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
- `57d08cc test: verify persistent emergency repair feedback`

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
the persistent battlefield effect, pause behavior, and the retained review gate. The
owner also read the state/data flow, identified that pause must preserve progress, and
completed the causal-chain teach-back. It would not be accurate to claim unaided or sole
implementation; it is accurate to describe the work as an AI-assisted feature whose
behavior, trade-offs, review, and acceptance were directed and understood by the owner.

## Round 4 Teach-Back

Owner restatement:

> 点击技能后，下一帧开始回血，BattleSession 保存技能状态、生命值和剩余时间；
> 特效根据技能时间是否结束来判断是否隐藏；暂停时 Tick 会暂停，动画速度归零。

The causal chain is correct. Two terms need tightening for code reading and interviews:

1. Healing starts on the next **battle Tick**, not necessarily the next rendered frame.
   A frame is one picture Unity draws; a Tick is one fixed combat-logic step. Several
   frames can occur before one Tick, or several Ticks can be caught up in one frame.
2. The effect does not independently count down and decide that time has ended. The
   session changes the skill from `Active` back to `Charging` when the remaining active
   Tick count reaches zero; the effect only reads whether the lifecycle is still
   `Active`. This keeps combat truth in one place.

Calibrated version:

> 点击技能后，HUD 只把激活请求放进 BattleSession 的待处理区；下一个战斗 Tick
> 再检查是否合法，并把技能切换为 Active。BattleSession 在后续 Tick 中保存和更新
> 技能状态、干员生命、剩余持续 Tick 和整数治疗余数。HUD 与战场特效只读取这些
> 状态：Active 时显示，离开 Active 时隐藏。暂停会让 BattleRunner 不再发布 Tick，
> 所以治疗和剩余时间都不变；特效的动画增量也单独变为 0，恢复后从原进度继续。

Topics to revisit later: the difference between a rendered frame and a battle Tick;
state-driven visibility (`Active`) rather than effect-owned countdown timing.

## Key Code Reading

The central invariant can be read in these 16 lines from
`BattleSession.ApplySkillActivation()` and `AdvancePathfinderSkill()`:

```csharp
if (!_pendingSkillActivation)
    return;
_pendingSkillActivation = false;
if (State.Pathfinder.IsDefeated ||
    State.Pathfinder.Skill.Lifecycle != SkillLifecycleState.Ready)
    return;
State.Pathfinder.Skill.Activate(Rules.PathfinderSkill);

SkillRuntimeState skill = State.Pathfinder.Skill;
if (skill.Lifecycle != SkillLifecycleState.Active)
    return;
int healing = EmergencyRepairEffect.CalculateTickHealing(
    Rules.PathfinderSkill, skill.HealingRemainder, out int nextRemainder);
State.Pathfinder.Heal(healing);
skill.CompleteActiveTick(Rules.PathfinderSkill, nextRemainder);
```

The first half turns a queued UI request into domain state only during a Tick. The
second half heals only while that state is `Active`, then reduces its remaining duration.
`PathfinderRepairEffectView` has no authority to heal or finish the skill; it only shows
the result.

## 30-60 Second Interview Version

> 我在一个 Unity 3D 塔防原型里参与设计并验证了干员主动治疗技能。UI 点击不会
> 直接改血量，而是先向 BattleSession 提交命令，在下一个 30 Hz 固定 Tick 重新
> 校验并进入 Active。之后每个 Tick 由纯 C# 战斗状态计算治疗、保存整数余数并
> 减少剩余持续 Tick；HUD 和 Unity 特效只读取这个状态。为了保证暂停一致性，
> BattleRunner 暂停时不发布 Tick，特效动画增量也归零；倍速则同时影响 Tick 推进
> 和动画速度。实现中修复过 Installer 没传 BattleRunner 导致特效暂停仍移动、
> 以及 Active 后可能晚一帧显示的问题。最终通过 356 个 EditMode、68 个 PlayMode、
> 专项测试和真实场景 smoke 验证。这个取舍让战斗真值不依赖模型或帧率，但目前
> 只实现了一个干员和一个技能，没有抽象成通用技能框架。

## Resume Candidate

> 参与设计与验证 Unity 塔防干员主动治疗技能，以 30 Hz 固定 Tick 统一技能状态、
> 整数治疗结算、暂停与倍速表现；将领域逻辑、HUD 和持续特效解耦，并以专项、
> 完整 EditMode/PlayMode 及真实场景 smoke 测试覆盖生命周期回归。

Use "参与设计与验证" rather than "独立开发" unless the owner later rewrites and
can independently explain the relevant implementation.

## Portfolio Evidence

- Keep `Assets/Screenshots/phase-2g-emergency-repair.png` as the still image: it proves
  the Chinese HUD, injured HP, active duration, double ring, and rising plus markers.
- Record a short clip that includes injury, activation, visible healing, pause freeze,
  resume, Fast speed, and effect cleanup. One continuous clip demonstrates the causal
  chain better than several isolated screenshots.
- In the portfolio README, include a compact diagram:
  `HUD request -> BattleSession next Tick -> HP/lifecycle -> HUD and VFX read state`.
- Retain the focused counts (`13/13` domain and `14/14` PlayMode), full regression counts
  (`356/356`, `68/68`), and smoke job ID. Do not present test count alone as design quality;
  pair it with the two real regressions above.

## Final Consolidated Review

Phase 2G adds one complete, demonstrable active-skill loop. After deployment, Emergency
Repair charges for five combat seconds. When ready and injured, clicking the skill does
not immediately modify HP: it queues one command and disables repeat input. The next
combat Tick validates the current state, enters `Active`, then distributes up to 150 HP
over 90 Ticks. `BattleSession` owns HP, lifecycle, remaining active Ticks, and the integer
remainder used to avoid losing healing through rounding. The HUD reads those values for
charge/status text, while `PathfinderView` presents the short activation flash and
`PathfinderRepairEffectView` keeps the independent double ring and plus markers visible
only while the lifecycle is `Active`.

The boundary is deliberate: `BattleSession` decides what happened; `BattleRunner`
decides when combat Ticks occur; HUD and Views display the latest result. Pausing stops
Tick publication, so healing and duration remain unchanged. The persistent effect also
uses a zero animation delta while paused; Tactical, Normal, and Fast map its animation to
0.5x, 1x, and 2x. The effect is a sibling `RepairEffectRoot`, so hit recoil on
`VisualRoot` cannot move the foot ring or corrupt the logical unit position.

The most useful defects were architectural rather than cosmetic. An Installer overload
failed to pass the real runner, so the effect advanced during pause; a focused RED/GREEN
test locked the runner binding. Separately, Unity Update order could leave an already
Active skill hidden for one frame; `PathfinderView.Refresh()` now synchronizes visibility
in the same presentation cycle without advancing animation. Builder validation was also
strengthened after a wrongly parented effect hierarchy passed its old reference-only
checks. These fixes show why runtime state, prefab authoring contracts, and presentation
ordering all need explicit verification.

The verified result is compilation with zero errors/warnings, `13/13` focused domain,
`14/14` focused PlayMode, `356/356` full EditMode, `68/68` full PlayMode, Builder suites,
and a clean real-scene smoke. A Windows build was intentionally not run because this
small increment did not change the platform pipeline. The feature remains intentionally
narrow: one operator, one skill, original placeholder art, no generic buff framework,
audio, particles, or pooling. That scope is appropriate for an internship vertical slice
because it yields a visible interaction and a defensible engineering story without
claiming systems that do not exist.

## Next Smallest Playable Increment

Not selected by this record. After Phase 2G cost settlement, choose one player-visible
increment among wave progression, redeployment cooldown, a second operator, or a second
skill; do not begin infrastructure work before that behavior is approved.
