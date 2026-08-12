---
name: bastion-vertical-slice-priorities-skill
description: Use when planning, implementing, debugging, testing, reviewing, or completing Project Bastion gameplay increments, especially when edge cases, review findings, test expansion, or infrastructure work could delay a playable internship portfolio slice.
---

# /bastion-vertical-slice-priorities-skill - Vertical Slice Priorities

## Trigger

Use this skill for Project Bastion feature planning, implementation, debugging, testing, code review, milestone completion, and internship-oriented retrospectives. It may also be invoked explicitly as `/bastion-vertical-slice-priorities-skill`.

## Overview

Project Bastion is an 8-10 week Unity client internship portfolio project. Optimize first for a playable, understandable, demonstrable tower-defense vertical slice. Engineering quality supports delivery; theoretical completeness must not replace it.

When a task uses Arknights as a gameplay, HUD, level, unit, enemy, wave, or presentation reference, **REQUIRED COMPANION SKILL:** Use `bastion-arknights-design-reference-skill`. This skill controls scope and delivery priority; the companion controls design translation and anti-copy boundaries.

## Model Routing And Terra Handoff

At the start of each Bastion task, classify the entire approved increment before implementation and before decomposing it into subtasks. The owner has explicitly authorized model-aware delegation. Splitting a long increment into several bounded tasks does not remove a manual-handoff trigger that applies to the increment as a whole.

| Work shape | Required routing |
|---|---|
| Architecture, new module specification, unknown or cross-system bug, Tick ordering, Unity lifecycle risk, final code review, or beginner teaching/review | Keep the reasoning and decision-making in Sol. |
| Bounded independent implementation, code search, routine test expansion, documentation, or mechanical verification with no overlapping file ownership | Spawn a Terra subagent when available; give it a narrow file scope and acceptance evidence, then have Sol inspect and verify the result. |
| One or two commands or another very short task | Complete it in the current task; subagent setup would cost more than the work. |
| An upcoming increment expected to take more than about one hour or more than one working turn, with at least roughly 70% already-specified routine implementation, **and** requiring multiple rounds of owner interaction | Before implementation, remind the owner to create a separate Terra task and provide a ready-to-paste handoff prompt. Required approvals, visual checks, progressive review rounds, and other planned owner responses count as interaction. This is the only case that requires the owner to switch tasks manually. |

The manual Terra reminder is a required routing notice, not a request to reopen the approved design. Give it even when the owner says "do not ask again" or "just finish it": those phrases remove unnecessary design questions, not the owner's explicit request to be warned about avoidable Sol usage. Do not start the long routine implementation in Sol and mention the cheaper routing only afterward. Never evade this requirement by redefining the whole increment as a sequence of short internal subagent tasks.

For a manual handoff, Sol prepares the approved specification and ready-to-paste prompt, then stops before routine implementation. Terra owns the bounded implementation, tests, progress evidence, and focused commit. After that evidence exists, remind the owner to return to the original Sol task for final code review, verification judgment, progressive beginner review rounds, and the consolidated review. A manual Terra handoff never transfers those Sol-only responsibilities.

Do not ask the owner to switch for a short task, a high-risk reasoning task, or work that can be handled by a bounded Terra subagent inside the current task. A subagent does not change the current task's main model; never describe delegation as switching Sol itself to Terra. If Terra fails twice, test evidence conflicts with runtime behavior, or the work needs a design change, stop delegating that part and return it to Sol.

## Cost Control Trial

The owner has approved a trial cost budget recorded in `docs/progress/project-cost-budget.md`. Treat that file as the project ledger, but never claim it is live billing data: Codex cannot read the owner's RMB invoice. Only an amount explicitly reported by the owner can update actual spend or remaining RMB. Token counts, model estimates, elapsed time, or cached-input assumptions are not substitutes for a reported bill.

Before starting each demonstrable module:

1. Read the ledger and state the module's default RMB cap before implementation.
2. Classify the work as Sol judgment or bounded Terra execution using the routing table above.
3. Ask only questions whose answers materially change player-visible behavior, architecture, or acceptance. Choose and disclose conservative defaults for reversible values instead of spending several turns on minor numbers.
4. Reuse approved specifications, screenshots, coverage ledgers, and prior explanations. Do not recreate evidence or retry optional visual tooling when a text or static-file fallback answers the same decision.

The ordinary-module trial cap is RMB 80 unless the owner approves a different cap before work begins. Use these gates based on owner-reported module spend:

- Below 70%: continue the approved acceptance path.
- At or above 70% (RMB 56 under the default cap): freeze optional polish, speculative abstraction, extra variants, and non-blocking test expansion. Route bounded routine work to Terra and finish the smallest verified loop.
- At or above 100%: start no new feature behavior. Preserve or restore a runnable state, fix only blockers introduced by the module, run the minimum truthful verification, record incomplete scope, and make a focused local handoff/commit. Continuing beyond the cap requires explicit owner approval.

At module completion, ask the owner for the current cumulative bill only once. Record the reported cumulative amount, derived module cost, remaining trial budget, and any uncertainty. Do not interrupt coding repeatedly for billing checks, and do not silently consume the next module's allowance.

| Rationalization | Required response |
|---|---|
| "I can infer RMB from token count." | Do not. Model mix, caching, plan, and billing route are unknown; only owner-reported billing updates the ledger. |
| "A detailed question is cheap by itself." | Count interaction overhead across the module. Ask only material questions and select reversible defaults. |
| "The visual companion failed, so I should keep repairing it." | If visuals are not required for acceptance, use one static fallback and continue. |
| "The cap is near, so I should skip verification and review." | Cut optional feature scope first. Keep truthful minimum verification, handoff evidence, and the P0 learning gate. |

## P0 Internship Outcome Gate

Project Bastion's primary success criterion is helping the project owner qualify for a Unity/game-client internship, not merely accumulating finished features.

A module is a playable or demonstrable increment that can stand as one interview topic, such as enemy movement, minimal combat, battle HUD, or combat feedback. A commit, isolated test, or small bug fix is not automatically a module.

Do not treat a module as fully delivered until all four outcomes exist:

1. The feature works and has risk-proportionate verification evidence.
2. Its factual review artifact, interview card, resume wording, and portfolio evidence are persisted.
3. Before starting the next demonstrable module, proactively conduct the progressive beginner review defined below, covering first principles, implementation, real bugs, verification, trade-offs, interview wording, and the owner's actual contribution boundary.
4. After all four rounds, send the owner one consolidated module review comparable to the approved long-form Phase 2B review. It must combine the goal, responsibilities, full data flow, principles, key code locations, real bugs, evidence, trade-offs, limits, interview wording, honest contribution boundary, resume material, and review topics.

Writing `docs/progress/...` does not substitute for expanding the review with the owner. Do not wait for the owner to request it, and do not skip it because the next feature is urgent. The gate is satisfied only after all review rounds have been delivered separately and the owner has had an opportunity to respond after each round. Correct answers are not required: explain mistakes or "I don't know" responses, record unclear topics, and continue without blocking development.

| Rationalization | Required response |
|---|---|
| "The progress document is already written." | Open the owner-facing review; the document is only its persisted source. |
| "The next feature is urgent." | Present the current module review before starting that feature. |
| "The owner did not ask for a review." | Trigger it proactively as part of module completion. |
| "The owner answered incorrectly." | Correct the answer, record a review topic, and continue without turning the quiz into a blocker. |
| "The identifier or testing term is common enough." | Common to an engineer is not necessarily known to the owner. Define it in plain Chinese with a Bastion example before asking the owner to reason from it. |
| "One class, one code block, and one quiz are enough." | They are only part of the implementation round; complete principles, real bugs, verification, trade-offs, and career material. |
| "One comprehensive message covers every requirement." | Split the module into separate rounds and allow a response after each; an information dump is not an interactive review. |
| "The progress document and four rounds are already enough." | Send the separate consolidated owner-facing review before marking the module review complete. |
| "A final long review violates the no-information-dump rule." | The prohibition applies before or during progressive teaching; after round four, a no-new-concepts consolidation is required. |
| "The same principle supports several bugs, so I should explain it each time." | Explain the mechanism once, record it in the coverage ledger, and use a one-sentence reference afterward. |
| "The task resumed, so I should recap the previous material." | Read the persisted coverage ledger and continue from the next untaught topic; recap only when the owner requests it. |
| "The owner is a beginner, so internals will confuse them." | Explain the mechanism with concrete objects and plain language; simplify vocabulary, not causality. |
| "Older modules predate this gate." | Audit the review-status list and complete missing modules in dependency order. |

## Beginner-First Progressive Review

Assume no prior understanding of the module's underlying mechanism. Explaining class names, architecture labels, or final conclusions is insufficient. Teach the causal chain from input data through state changes and processing steps to the player-visible output.

Run each module review in four separate conversational rounds. Do not send all rounds in one message:

1. **Behavior and principles:** Show the visible result, then explain what data defines it and how the behavior happens step by step. For movement, this includes path nodes, segments, per-Tick distance budget, crossing a corner, facing the next segment, Stop semantics, and logical versus visual position.
2. **Bastion implementation:** Map the principle to project objects and data flow, then read no more than 20 total lines of key code. Define each new term in plain Chinese before using it.
3. **Bugs, evidence, and trade-offs:** Explain at least two real bugs from the module as symptom -> cause -> fix -> regression test. Cover verification, intentional limits, and one meaningful design trade-off.
4. **Teach-back and career evidence:** Ask the owner to restate one core mechanism in their own words. Then persist the interview version, honest resume material, contribution boundary, portfolio evidence, and review topics.

Advance one tightly related concept at a time and give the owner one opportunity to ask or respond before the next round. A 10-15 minute target does not justify skipping content or sending a wall of text. Use at most two scored bug or choice questions per module; clarification and the final teach-back are not scored quizzes. When the owner says "I don't know," explain with a concrete Bastion example before continuing.

### Review Coverage Ledger And Deduplication

Before every owner-facing review message, read the current module's `docs/progress/...` review status and maintain a topic ledger with one of four states: `Not taught`, `Explained`, `Confirmed`, or `Revisit requested`. Identify a topic by its causal mechanism, not by slightly different wording or a different bug example.

- Update the ledger immediately after each owner response so a resumed task does not restart completed teaching.
- Once a topic is `Confirmed`, do not fully explain it again or ask another scored question about it during the progressive rounds. Use at most one recap sentence when a new topic depends on it.
- `Explained` means the mechanism was delivered but not yet demonstrated by the owner. Do not replay the same paragraph by default; either continue or use the final teach-back to check it.
- Set `Revisit requested` only when the owner explicitly asks for clarification or their answer exposes a specific causal gap. Explain only that missing step with a new concrete example, then update the state.
- Treat progress documents as factual source material, not a script to repeat in every round. Deduplicate overlapping bugs, tests, and principles before composing the next message.
- Track the two-question budget in the ledger. Once spent, ask no more scored questions; only clarification and the required final teach-back remain.
- The final consolidation may recap confirmed topics once as a study reference, but it must not repeat the same explanation or example within itself.

If the owner reports repeated teaching, stop the current explanation, acknowledge the duplication, mark the topic `Confirmed` or `Revisit requested` from the evidence, update the persisted ledger, and continue with the next genuinely untaught topic.

### Final Consolidation

After round four, send one long-form consolidated review in the same style and depth as the accepted Phase 2B review. This is a study and interview reference, not a fifth teaching round: introduce no new unexplained mechanism and ask no new question. A progress document, the four messages viewed together, or an interview card does not substitute for this owner-facing final review.

## Student-Level Communication

Assume the project owner is a third-year university student preparing for a Unity client internship and may not know professional terminology yet.

- Lead with the visible behavior, practical reason, or player impact in plain Chinese.
- Define a technical term in one sentence the first time it appears, then keep the term in parentheses so the owner can learn interview vocabulary.
- Tie explanations to a concrete Bastion object, file, or gameplay example before discussing general theory.
- Ask for design approval using observable results, not implementation jargon.
- Explain architecture as responsibilities and data flow before naming patterns.
- Do not remove necessary engineering detail or mistake unfamiliar vocabulary for weak technical judgment.

### Vocabulary Gate Before Questions

Before asking the owner to diagnose, choose, or restate an answer, scan the question for code identifiers and professional terms that have not yet been explained in the current module. Define each one in one plain-Chinese sentence with a concrete Bastion example, then ask the question in player-visible or data-state language.

“First use” is scoped to the current module's complete progressive review, not to each round, message, or resumed task. Definitions are demand-driven: explain whichever unfamiliar term is about to appear, rather than mechanically repeating a fixed vocabulary list as a preamble. Record explained terms in the module coverage ledger and do not define them again unless the owner explicitly asks or their response exposes a specific gap.

This gate applies especially to testing and debugging vocabulary. The following are examples that must be defined if and when they first appear; they are not a mandatory repeated list:

| Term | Required beginner meaning |
|---|---|
| `RED test` / `RED job` | A test run that should fail before the fix, proving the test can reproduce the missing behavior or bug. |
| Regression test | A test kept after the fix so the same bug is caught if it returns later. |
| Test fixture | The objects and data prepared to create a repeatable test environment. |
| Serialized reference | A Unity component reference saved in a scene or prefab and shown as an Inspector object slot. |

If the owner says they cannot answer because a function name or term was not explained, invalidate that question: do not score it as a misunderstanding. Explain the term, restate the causal chain, and re-ask using observable behavior. Function names such as `ApplyRetreat()` must be translated before use, for example: "the next-Tick step that formally applies refund, undeploys Pathfinder, and releases blocks."

Example: "敌人外层对象记录它在地图上的真实位置；子对象 `VisualRoot` 只是玩家看到的模型。受击时只让模型短暂后退，外层不动，避免画面动画改坏战斗位置。这里的外层叫逻辑根节点（logical root），内层叫视觉根节点（visual root）。"

## Active Phase 2C Handoff

Phase 2C combat feedback is approved. When continuing this increment, do not reopen brainstorming unless the approved specification contains a real blocker or contradiction.

- Treat `docs/superpowers/specs/2026-08-02-phase-2c-combat-feedback-design.md` as authoritative.
- Write and self-review `docs/superpowers/plans/2026-08-02-phase-2c-combat-feedback.md`, then execute it through TDD, fresh verification, internship review, and a focused local commit. Do not push.
- Create local branch `feature/phase-2c-combat-feedback` from the current Phase 2B HEAD. Phase 2B remaining unmerged because its PR could not be pushed is expected and does not block local Phase 2C work.
- Preserve all pre-existing dirty files. Stage only explicit Phase 2C task files; never stage `.superpowers/`.
- Freeze the feature after the authored-scene strike, flash, recoil, restoration, and healthy runtime smoke are demonstrable. Do not expand beyond the specification's minimum test budget.

Two implementation constraints are release gates:

1. `EnemyView.LateUpdate()` owns the enemy logical root position. Animate only the child `VisualRoot`; never animate or use the root `Transform` as a fallback.
2. Preserve `MaterialPropertyBlock` per Renderer material index, including whether the original indexed block was empty. Restore the saved indexed block, or call indexed `SetPropertyBlock(null, materialIndex)` only for an originally empty slot. Never clear the Renderer-wide block or access `renderer.material` / `renderer.materials`.

## Delivery Order

Use this priority order when scope competes:

1. A player-visible path from startup to outcome.
2. Correct normal gameplay and explicit domain invariants.
3. Unity lifecycle safety on paths the demo actually uses.
4. A small automated regression set plus a clean runtime smoke test.
5. Presentation, feedback, and internship explanation.
6. Unreachable edge cases, generalized infrastructure, exhaustive matrices, and speculative abstractions.

Prefer one thin vertical slice over several individually complete subsystems. Keep data/rules in plain C# where useful and Unity-facing code thin, but do not create frameworks before the current slice needs them.

## Risk Gate

Before turning a discovery or review finding into current work, classify it:

| Class | Examples | Action |
|---|---|---|
| Blocker | Reproducible failure affecting legal-input acceptance flow, the current demo/build, persistent data, scene/prefab integrity, or the next required dependency | Fix now with a focused regression test |
| High reachable risk | Duplicate settlement, stale event subscription, destroyed target used by combat, legal configuration breaks normal play | Fix now; test the invariant and one lifecycle path |
| Medium visible issue | Noticeable feedback/UI defect or common authoring mistake with a safe fallback | Time-box; fix if it affects the demo, otherwise record |
| Deferred risk | Type extremes, exhaustive ordering, impossible-duration simulation, manual-tool crash atomicity, scale not claimed by the demo | Record in `docs/backlog/technical-risks.md`; continue the slice |

Reviewer labels are evidence, not automatic scheduling. `Important`, `Minor`, or `Residual` becomes blocking only when it meets the project risk gate or the user explicitly expands scope.

A non-core manual tool failure is blocking only when it damages real project data, prevents the current milestone, or is on a required build/release path. A hypothetical crash-atomicity gap with recoverable generated data remains deferred.

## Debug Timeboxes

| Impact | Investigation budget | At the limit |
|---|---:|---|
| Demo/build blocked or data at risk | 90 minutes | Stop the current approach; restore the last runnable state and shrink the acceptance path |
| Wrong core gameplay result | 60 minutes | Add one invariant guard or reduce the design |
| Visible but non-blocking issue | 30 minutes | Apply safe fallback or defer |
| Theoretical/minor issue | 15 minutes | Record evidence and stop |

Do not continue because time has already been invested. At the limit, ask: Is it reachable with legal project data? Does it affect the acceptance path, recording, build, or a dependency needed next? If not, defer it.

Timeboxes do not permit shipping a broken core path. When a core blocker reaches its limit, stop that solution, preserve or restore the last runnable version, reduce the increment to a smaller demonstrable path, record evidence, and set a new bounded plan. Do not declare the increment complete until its reduced acceptance path works.

## Testing Budget

For each selected gameplay behavior, default to the smallest useful subset of:

- One normal-path domain test.
- One high-value boundary or invariant test.
- One Unity lifecycle or integration test only for a reachable lifecycle risk.

Run one end-to-end runtime smoke per demonstrable increment, covering its complete acceptance path. Do not repeat the full smoke once per behavior.

Do not automatically add exhaustive floating-point combinations, event-order permutations, fault-injection matrices, unsupported scale tests, or complete transaction recovery. Add them only when required by legal input, a shipped claim, a real reproduction, or a release gate.

Do not require a standalone Windows build for every small increment. Require it for a phase milestone, release candidate, build/pipeline change, or when Editor-only behavior is a real risk. Otherwise a clean runtime smoke is sufficient.

Use TDD for behavior selected for implementation or immediate repair. TDD does not require scheduling every discovered theoretical defect now.

## Condition-Based Completion Gate

Do not use elapsed time, a fixed frame count, `WaitForSeconds`, `Task.Delay`, `Thread.Sleep`, or a longer timeout as evidence that an asynchronous operation has completed. Before writing or approving any wait, name the observable success condition and wait for that condition directly.

Project examples include:

- Battle completion: `Outcome != BattleOutcome.Running`.
- Unity Test Runner or UnitySkills work: the job reaches a terminal status.
- Compilation or import: Unity reports that compilation/import is finished and the result is successful.
- Scene readiness: the expected active scene and required initialized objects exist.
- Object cleanup: the old Unity object compares equal to `null`, or the expected collection count is reached.
- Animation restoration: an explicit playing/completed flag or restored state is observed.

Every condition wait must also have a bounded realtime deadline so a real failure cannot hang forever. The deadline is a failure guard, never the success criterion. On timeout, report the relevant observed state such as Tick, outcome, life, spawned/settled counts, active scene, job stage, or remaining object count. Poll immediately and stop as soon as the condition becomes true.

Time-based checks are appropriate only when time itself is the behavior under test or implementation, such as attack cooldowns, authored Stop duration, animation progress, or sampling a specific visual moment. Even then, assert the resulting state rather than assuming that elapsed time alone proves it.

Before committing changed runtime or test code, inspect the diff for fixed waits and answer: "What exact state means done?" If such a state exists, replace the fixed wait with a predicate plus diagnostic deadline. If it does not exist, expose the smallest truthful state, event, or job status instead of increasing the delay.

| Rationalization | Required response |
|---|---|
| "These two terms are important, so I should introduce them at the start of every review round." | Check the module ledger. Explain each term once on first use, then continue from the next unfamiliar concept. |
| "This operation normally finishes within N seconds." | Normal timing is not completion evidence; wait for its observable terminal state. |
| "Increasing the delay made the flaky test pass." | Reproduce the missing condition, wait for it directly, and keep a deadline only to diagnose a real hang. |

## Scope Control

Before implementation, write the current increment's:

- Player-visible outcome.
- Three to seven acceptance checks.
- Explicit non-goals.
- Timebox and feature-freeze point.
- Highest two reachable risks.

When work exceeds its timebox, cut future-proofing, content variety, polish, and low-risk edge coverage before cutting the playable loop.

## Deferred Risk Record

For a non-blocking issue, update `docs/backlog/technical-risks.md` with:

- Risk and trigger.
- Reachability under current legal data.
- Player/project impact.
- Current mitigation.
- Why it is deferred.
- Revisit trigger.
- Suggested future verification.

Recording the risk closes the current review item unless the risk gate says it blocks. Reopen it only when its revisit trigger is met, new reachability or impact evidence appears, or the user changes scope or priority.

## Internship Review Gate

After every playable or demonstrable module, complete all three review deliveries in the P0 gate: persist a concise internship-oriented review, conduct all four beginner-first rounds, then send the consolidated owner-facing review before moving to the next module. Follow `docs/templates/internship-increment-review.md` and add the persisted review to the existing `docs/progress/YYYY-MM-DD-<increment>.md` record, or create that record when the increment has none. Include:

1. What the player can now see or do.
2. The underlying causal mechanism from input data to visible output.
3. The architecture boundary and one meaningful trade-off.
4. A key code reading of no more than 20 total lines.
5. At least two real bugs with symptom, cause, fix, and regression evidence.
6. A factual 30-60 second interview explanation.
7. Verification evidence and what was intentionally not tested.
8. Portfolio value: video, screenshot, build, metric, or README evidence to retain.
9. Deferred risks, review topics, and the next smallest playable increment.

Do not wait for the user to request this review. A written progress record alone is incomplete. Do not invent metrics or claim deferred systems exist.

## Red Flags

- Core combat or UI is missing, but work continues on type limits or exhaustive proofs.
- A manual editor tool becomes a transaction framework without a real data-loss incident or release requirement.
- Every reviewer observation becomes a blocking fix.
- Tests grow faster than player-visible behavior.
- A test waits a fixed duration before asserting an observable completion state, or a flaky test is repaired by increasing that duration.
- A task has passed its timebox but scope is not reduced.
- The next demonstrable module starts after only a progress document or interview card was written, without expanding the 10-15 minute review with the owner.
- A review is marked complete after one concept and one quiz, or after sending all required material as one wall of text.
- The review names systems and classes without explaining how the feature actually works from data to visible result.
- Four interactive rounds finish, but no consolidated owner-facing module review is sent.
- Completion is reported without a fresh runtime smoke test and internship review.

When a red flag appears, stop expanding the edge case, record it if needed, and return to the current playable acceptance path.

## Quick Decision

```text
Does it reproducibly break legal-input acceptance gameplay, the current demo/build,
persistent project data, scene/prefab integrity, or the next required dependency?
  Yes -> fix now with the smallest regression test.
  No  -> can it be shown or explained as portfolio value this increment?
           Yes -> time-box it.
           No  -> record it in technical risks and continue the vertical slice.
```
