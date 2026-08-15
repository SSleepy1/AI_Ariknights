# Project Bastion Technical Risks

This backlog holds known, non-blocking engineering risks that should not delay the current playable vertical slice. Promote an item into active work when its revisit trigger is met, new evidence changes reachability or impact, or the user explicitly changes scope or priority.

## Entry Template

### Risk title

- **Trigger:** What conditions expose the risk.
- **Current reachability:** Whether legal project data and normal play can reach it.
- **Impact:** Player, authoring, build, or data consequences.
- **Mitigation:** Current guard, fallback, manual recovery, or scope limit.
- **Why deferred:** Why current portfolio delivery has higher value.
- **Revisit when:** Concrete event that raises priority.
- **Future verification:** Smallest test or measurement that should start the work.

## Deferred Items

### Legacy deployment input can satisfy the generic configuration check

- **Trigger:** A manually authored or stale scene gives `DeploymentInputController` only the old single-tile
  references, then binds it through `BattlePrototypeInstaller` instead of rebuilding the current prototype scene.
- **Current reachability:** The Builder-authored `BattlePrototype.unity` is not affected; it has the full input
  surface, 42 hints, selection root, direction controls, and range previews. Normal player input cannot switch the
  current scene back to the legacy path. Old isolated PlayMode fixtures still use that compatibility path.
- **Impact:** A future stale or mixed scene could initialize without the Phase 2J multi-cell interaction contract
  and silently expose the old fixed `(3,2)` behavior.
- **Mitigation:** The current Builder and Builder tests require and serialize every new reference, and the authored
  smoke verifies the generated scene. `DeploymentInputController.IsNewInputConfigured()` remains the actual new
  contract even though the public compatibility check also accepts legacy fixtures.
- **Why deferred:** Removing the compatibility branch now would require migrating several older installer/UI test
  fixtures without changing the current playable scene or player behavior.
- **Revisit when:** A second authored battle scene is added, an old scene is migrated manually, or the legacy input
  fixtures are consolidated.
- **Future verification:** Make the Installer require the new-input contract, migrate the remaining legacy fixtures,
  and retain one negative PlayMode test proving a legacy-only Installer disables itself.

### Route telegraph pulse slows down when preparation time grows

- **Trigger:** A later level increases `InitialPreparationTicks` or `InterWaveRestTicks` well beyond the current
  90 Tick duration.
- **Current reachability:** The authored prototype uses a short fixed 90 Tick phase, so the current three-second
  presentation remains readable. Longer phase values are valid configuration but are not authored yet.
- **Impact:** Because pulse progress is proportional to the whole phase, a long preparation period produces an
  unnecessarily slow route pulse and asks the player to watch the same hint for too long.
- **Mitigation:** Current content keeps both preparation and rest at 90 Tick; combat truth and enemy movement do
  not depend on the route presentation.
- **Why deferred:** The owner explicitly chose to keep the current Phase 2J behavior and revisit presentation
  timing when longer preparation phases become real content.
- **Revisit when:** A level introduces a longer preparation/rest duration or route telegraph timing receives a
  dedicated polish pass.
- **Future verification:** Give the pulse a fixed traversal speed or duration independent of phase length, define
  its post-traversal hold/hide behavior and battle-speed interaction, then test equal traversal timing with at
  least two different phase durations plus pause behavior.
