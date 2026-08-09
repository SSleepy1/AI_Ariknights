# Phase 2E Pause, Speed, Retry, And Chinese HUD Review

## Progressive Review Status

- Status: `Complete` - implementation, verification, all four owner-facing rounds, final teach-back, and consolidated review are complete.
- Round 1 - behavior and principles: `Completed`.
- Round 2 - Bastion implementation and key code: `Completed`.
- Round 3 - real bugs, evidence, and trade-offs: `Completed`.
- Round 4 - teach-back and career evidence: `Completed`.
- Final consolidated owner-facing review: `Completed on 2026-08-09`.
- Question budget: `Closed` - ask no more scored questions for this module.
- Review topic for later lifecycle work: distinguish reusing the same persistent Runner object from accidentally retaining its old pause, scale, and Tick state.

### Review Coverage Ledger

| Topic | State | Evidence / next action |
|---|---|---|
| Fixed Tick versus rendered Frame and current 30 Hz enemy-position sampling | `Confirmed` | Owner identified that frames between Ticks read the same position and that enemy motion therefore has 30 Hz position changes. Do not re-explain. |
| Pause closes both the Tick source and normal battle input | `Confirmed` | Owner identified that pause-only Tick freezing would allow queued actions to accumulate. Do not re-quiz. |
| `BattleSession` truth versus Presenter/View display | `Confirmed` | Owner explained that UI-created state would not exist in `BattleSession`; clarification also covered logical settlement versus model destruction. |
| Same-Tick movement, leak settlement, and outcome ordering | `Confirmed` | Owner identified that reaching the endpoint and life loss occur within the same `Tick()` sequence. |
| Builder-authored text versus runtime Presenter ownership | `Confirmed` | Owner correctly chose `BattleHudPresenter.Refresh()` because the label was correct before Play Mode. |
| Fixed-duration wait versus condition-based test completion | `Confirmed` | Owner reported this implementation mistake has recurred at least three times. Persist it as a coding rule: observable completion conditions decide success; timeouts only prevent hangs and provide diagnostics. |
| Validate-before-mutate for `BattleClock.SetScale()` | `Explained` | Do not replay the bug walkthrough; include one concise line in final consolidation. |
| Persistent Runner reset and clean retry lifecycle | `Confirmed` | Owner explained that global initialization and the battle clock persist while battle data is rebuilt. Clarification: retry intentionally reuses the same Runner object after resetting its old state. |
| Interview wording and contribution boundary | `Explained` | Interview wording and the AI-assisted contribution boundary are persisted below; the required core-mechanism teach-back is complete. |

## Player-Visible Result

The authored battle now starts at 1x and exposes compact pause, 1x, and 2x controls in the upper-left. The upper-right life and enemy progress HUD, lower-right Pathfinder card and deployment points, and temporary lower-left operator detail use one Chinese visual language and the bundled Source Han Sans CN font.

The player can open Pathfinder details, begin placement when affordable, pause without advancing combat, resume at the previously selected speed, enter a second confirmation before restarting during battle, and directly retry after victory or defeat. A retry reloads `BattlePrototype` with Tick 0, normal speed, no paused state, and no old Session, View, command, selection, or blocking relationship.

## Principle Walkthrough

- Input data: button clicks select normal/fast speed, pause/resume, retry confirmation, card detail, deployment, or retreat.
- State changes: `BattleClock` owns pause and speed; `BattleControlPresenter` owns which overlay is visible; `BattleSession` remains the combat truth.
- Step-by-step mechanism: controls update the clock or presentation state, normal combat input is disabled while paused, the Runner stops publishing 30 Hz Ticks, and retry validates the scene before resetting the persistent Runner and loading a fresh scene.
- Beginner concepts: a Tick is one deterministic combat update; a frame is one rendered picture; a Presenter reads state and updates UI; persistent means an object survives a scene load.
- Common misconception: `Time.timeScale = 0` is not required to pause this battle. Freezing the combat clock is narrower and keeps UI and unscaled visual feedback responsive.

## Engineering Story

- Architecture boundary: `BattleClock -> BattleRunner -> BattleSession` drives combat, while `BattleHudPresenter`, `BattleControlPresenter`, and deployment View objects only submit commands or present state.
- One meaningful trade-off: Phase 2E keeps UGUI `Text` and one authored operator card instead of introducing TMP, a roster framework, skills, or general multi-operator UI.
- Why this scope fit the internship portfolio goal: it demonstrates deterministic time control, scene lifecycle cleanup, input gating, localized UI authoring, automated regression coverage, and a Windows build without pretending the prototype is already a full Arknights system.

## Key Code Reading

```csharp
private void Pause()
{
    if (_viewState != ViewState.Running || !IsBattleRunning())
        return;

    _runner.SetPaused(true);
    _setBattleInteraction(false);
    _viewState = ViewState.PauseMenu;
    Refresh();
}
```

The invariant is that pause changes the battle clock and disables normal commands before showing the pause presentation. The overlay blocks pointer input, while the HUD and deployment controllers also reject calls in code; neither layer is treated as sufficient by itself.

## Real Bugs And Judgment

- Real bug 1: `BattleClock.SetScale()` published the requested enum before validating it. An invalid enum threw as expected but left `Scale` corrupted while the multiplier stayed valid, so UI state could disagree with actual timing. RED job `e34ee74a` reproduced `Expected Fast, But was 2147483647`. Commit `a166198` validates the switch first and publishes only a valid scale; `BattleClockTests` then passed 18/18.
- Real bug 2: the Builder authored `生命` and `敌人` labels in the outcome panel, but `BattleControlPresenter.Refresh()` replaced each whole string with an unlabeled number at runtime. RED job `29a04c0c` reproduced `Expected "生命  0", But was "0"`. Commit `72c3de9` preserves the Chinese captions; the presenter fixture then passed 4/4.
- Verification issue, not a product bug: the Unity Test Runner advanced the authored end-to-end battle much more slowly than the player runtime. The old 12-second observation window intermittently expired while Runner and Session were still progressing. Commit `35e1fea` names a 45-second test-only ceiling, exits early on outcome, and adds Tick/life/spawn/settled diagnostics. Full PlayMode passed 46/46.

## 30-60 Second Interview Version

I directed and reviewed an AI-assisted Unity battle-control increment that added 1x/2x deterministic speed, pause-safe input isolation, clean scene retry, and a localized UGUI HUD. Combat pause is implemented in a pure C# `BattleClock`, not global `Time.timeScale`, so the UI remains responsive and the same fixed Tick rules still decide combat. Retry resets the persistent Runner before loading a fresh battle scene. We verified the current result with 333 EditMode tests, 48 PlayMode tests, a clean runtime capture, a manual field-selection smoke, and a Windows build using an embedded Chinese font.

## Owner Contribution Boundary

- AI-assisted implementation or tooling: Terra implemented the planned code, Builder, tests, font integration, scene rebuilds, and initial evidence; Sol reviewed the diff, reproduced and fixed two regressions, reran complete verification, built and launched the Windows player, and drafted this record.
- Owner decisions, code reading, debugging judgment, and verification: the owner chose the Arknights-inspired information structure, Chinese UI, compact card direction, pause/speed/retry scope, visual style adjustments, and the requirement for beginner-oriented module reviews. The owner completed the module teach-back, including Tick versus Frame behavior, Session/View ownership, same-Tick leak settlement, runtime Presenter ownership, and persistent Runner versus rebuilt battle data.
- Claims the owner can honestly make in an interview: after completing the four review rounds, the owner can describe and defend the product decisions, architecture boundary, two real bugs, and verification evidence. This remains AI-assisted work rather than a claim of sole implementation.

## Resume Material

- Directed and reviewed an AI-assisted Unity battle-control increment with deterministic pause/1x/2x timing, pause-safe deployment input, clean retry lifecycle, embedded Chinese HUD fonts, and regression evidence across 333 EditMode and 46 PlayMode tests plus a Windows build.

## Verification Evidence

- Branch and commits: `codex/phase-2e-battle-controls`; implementation commits `27c703c`, `19aaa95`, `cdcd054`, `ad0a05a`, `3e1a14f`, `00148b7`, `50ba826`, `cd3af79`; Sol review commits `a166198`, `72c3de9`, `35e1fea`. No push was performed.
- Compilation: forced compile finished `2026-08-05T16:45:27.4335025Z` with 0 errors and 0 warnings.
- Scene validation: `BattlePrototype` reported 0 errors, 0 warnings, 0 missing references, and five non-blocking duplicate-name Info entries for generic authored UI/grid names.
- EditMode: full job `3ceca03c` passed 333/333; failed, skipped, inconclusive, and other were all 0.
- PlayMode: full job `a0cd3162` passed 46/46; failed, skipped, inconclusive, and other were all 0.
- Runtime smoke: `editor_play_capture` job `7340e6ce` ran the authored scene for 10.001 seconds, exited Play Mode normally, captured the Game View, and reported 0 errors and 0 unique errors.
- Standalone Windows build: job `11562111` succeeded for `StandaloneWindows64` in 32.157 seconds with 0 errors, 0 warnings, total size 89,192,870 bytes, build GUID `73e01e74621c470fb26bc8be41022b24`, and both Bootstrap and BattlePrototype scenes.
- Windows launch: the fresh `ProjectBastion.exe` was launched at 1280x720. A DPI-aware capture confirmed readable `生命`, `敌人`, `寻路者`, `可部署`, `部署点`, `1倍`, and `2倍` without tofu boxes or missing glyphs. The Player log contained normal initialization only and no exception/error.
- Visible artifacts retained: `Assets/Screenshots/phase-2e-battle-controls.png`, its `.meta`, and `Builds/Phase2E/ProjectBastion.exe` with player data. The screenshot is 1920x1080 and shows the unified Chinese running HUD without overlap.

## Acceptance Review

1. Chinese authored HUD and bundled font: covered by Builder contracts, Editor capture, and Windows Player launch.
2. Normal/fast speed reflects the real `BattleClock` without `Time.timeScale`: covered by clock, Runner, presenter, and full suites.
3. Pause freezes Runner and Session Tick while preserving UI response and selected speed: covered by presenter PlayMode tests.
4. Pause closes and rejects detail, deployment, direction, range, and retreat input: covered by HUD/deployment PlayMode tests and the full suite.
5. In-battle retry requires confirmation and reloads a clean Tick-0 normal-speed battle: covered by presenter and installer lifecycle tests.
6. Outcome retry is direct and uses the same clean reload path: covered by victory/defeat presenter tests and authored outcome tests.
7. Existing deployment, retreat, blocking, attack, movement, damage feedback, indexed material restoration, victory, and defeat remain green: covered by full EditMode/PlayMode and runtime smoke evidence.

## Intentional Limits

No multiple-operator roster, real stats/skills panel, TMP migration, keyboard/controller navigation, transition animation, audio, save/resume, generalized localization framework, or menu-level retry flow was added. The detail panel intentionally shows only truthful data available in the current prototype.

## Deferred Risks

No new blocking technical risk was found. Continue to protect the existing rules that enemy feedback moves only `VisualRoot` and indexed `MaterialPropertyBlock` state is saved and restored per material index.

## Next Smallest Playable Increment

Not selected. The Phase 2E review gate is complete; do not infer or start another player-visible system without owner direction.

## Final Consolidated Review

Delivered in the owner conversation on 2026-08-09 after all four progressive rounds. The final teach-back correctly identified that global initialization and the battle clock persist while battle-specific data is rebuilt; the only correction was that retry reuses the same Runner object after resetting its old state rather than loading a different Runner.

## Field Operator Selection Follow-up

The deployed Pathfinder and the lower-right operator card now toggle the same lower-left detail panel. The panel identifies the selected unit as `干员：寻路者`. Pause, retry confirmation, victory, and defeat keep the shared detail entry closed.

For a beginner, the `BoxCollider` is only an invisible click area around the model. The camera's `PhysicsRaycaster` turns a mouse click into an EventSystem event, and the control flow is `PhysicsRaycaster -> PathfinderView.OnPointerClick -> Installer callback -> BattleHudPresenter.ToggleOperatorDetail`. The callback lets `PathfinderView` report that it was selected without depending directly on the HUD class.

This selection changes presentation state only. It does not submit a `BattleSession` command and does not move the Pathfinder root Transform, an enemy root Transform, or `VisualRoot`. Retreat destroys the old View and its callback with it; redeployment creates and binds a new View.

Fresh verification evidence:

- Compilation completed with 0 errors and 0 warnings; `debug_get_errors` also returned 0.
- Full EditMode job `687036c2` passed 333/333; failed, skipped, inconclusive, and other were all 0.
- Full PlayMode job `bf2fc48d` passed 48/48; failed, skipped, inconclusive, and other were all 0.
- Scene validation reported 0 errors, 0 warnings, 0 missing references, and five informational duplicate-name groups. The authored scene has one active Main Camera with one `PhysicsRaycaster`, one EventSystem, one Canvas, one Installer, and no pre-deployed `PathfinderView`.
- Runtime capture job `9b216687` was healthy for 129.297 seconds and ended with 7 logs, 0 warnings, and 0 errors. It directly confirmed retry, card-based detail opening, the exact `干员：寻路者` label, closing, and terminal-state rejection.
- Owner manual acceptance passed on 2026-08-07: clicking the visible Pathfinder body toggled the shared detail panel, pause rejected the field click, retreat removed the old target, and the redeployed Pathfinder remained clickable. After Play Mode exited, the Unity Console contained 7 logs, 0 warnings, and 0 errors. This manual result supplies the real `PhysicsRaycaster` path evidence that UnitySkills could not inject automatically.

The deliberate trade-off is that one runtime-created trigger collider is sufficient for this single-operator prototype. A generalized selection manager is deferred until the project has another genuinely selectable battlefield unit.

This follow-up remains part of the existing Phase 2E module review. It does not start a second teaching round or claim that the pending owner-facing review has been completed.
