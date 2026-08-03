# Battle HUD And Facing Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Replace the loose battle counters with the approved top-right tactical status bar and turn Entry, Goal, and Drifter visuals one quarter-turn right without changing combat behavior.

**Architecture:** Keep battle data and update timing unchanged. `BattleHudPresenter` formats only the two changing values; `BattlePrototypeBuilder` authors the Canvas hierarchy and static route-marker rotations; the Drifter prefab owns the model-facing rotation on its child `VisualRoot`, leaving the outer enemy object responsible only for the true battle position.

**Tech Stack:** Unity 2022.3 LTS, UGUI, legacy `Text`, C# Editor Builder, prefab authoring, NUnit EditMode/PlayMode tests, UnitySkills REST API.

---

## Scope Lock

**Player-visible outcome:** LIFE and enemy settlement progress appear in a compact charcoal bar at the top-right. Entry, Goal, and spawned Drifter models face right. Enemy movement, blocking, targeting, damage, hit feedback, and victory/defeat remain unchanged.

**Acceptance checks:**

1. The `308 x 64` status bar is anchored `24 px` from the top-right at the `1920 x 1080` reference resolution.
2. LIFE and ENEMIES have separate static labels, large values, cyan/orange accent strips, and no clipping or overlap.
3. The Pathfinder card stays at the same rendered screen position and the outcome stays centered.
4. Entry and Goal preserve their upright `-90 degrees` X pitch and face world Y `+90 degrees` after one or repeated Builder runs; both marker planes remain perpendicular to the ground.
5. The Drifter prefab's `VisualRoot` ends at local Y `+90 degrees`; damage recoil restores position and preserves rotation.
6. Focused tests, full EditMode/PlayMode suites, and one authored runtime smoke complete without unexpected errors.

**Non-goals:** TMP or font migration, new icons, pause/speed controls, new domain events, HUD refresh refactoring, CP/retreat, combat-rule changes, new content, or a general UI framework.

**Highest reachable risks:** stretching the HUD root moves the Pathfinder card; rotating the outer enemy object mixes presentation with the true battle position.

## File Map

- Modify `Assets/Bastion/Runtime/Battle/BattleHudPresenter.cs`: write value-only strings into the dynamic Text fields.
- Modify `Assets/Bastion/Editor/Battle/BattlePrototypeBuilder.cs`: configure Canvas scaling, build the status hierarchy, preserve existing controls, and assign Entry/Goal rotations.
- Modify `Assets/Bastion/Tests/EditMode/Battle/BattlePrototypeBuilderTests.cs`: lock the authored HUD, marker, prefab, and idempotence contracts.
- Modify `Assets/Bastion/Art/Prefabs/Prototype/PFB_Enemy_Drifter.prefab`: author `VisualRoot` at local Y `+90 degrees` through Unity prefab tooling.
- Modify `Assets/Bastion/Tests/PlayMode/MinimalCombatPlayModeTests.cs`: update value-format expectations and verify damage feedback preserves authored rotation.
- Modify generated `Assets/Bastion/Scenes/BattlePrototype.unity`: rebuild through the existing Builder after code and prefab changes.
- Create `Assets/Screenshots/battle-hud-and-facing.png` and its `.meta`: retain runtime visual evidence.
- Create `docs/progress/2026-08-02-battle-hud-and-facing.md`: record verification and internship-oriented explanation.

Do not modify combat-domain classes, `EnemyView`, `BattlePrototypeInstaller`, `PathfinderView`, asmdefs, packages, or unrelated dirty files unless a verified blocker contradicts this map.

### Task 1: Separate Static Labels From Dynamic Values

**Files:**
- Modify: `Assets/Bastion/Tests/PlayMode/MinimalCombatPlayModeTests.cs:82-83,127,140,191-192`
- Modify: `Assets/Bastion/Runtime/Battle/BattleHudPresenter.cs:43-44`

- [ ] **Step 1: Change the focused HUD expectations first**

Update the existing deployment and defeat HUD tests so the serialized `lifeLabel` and `progressLabel` represent values only:

```csharp
Assert.That(life.text, Is.EqualTo("3"));
Assert.That(progress.text, Is.EqualTo("0 / 5"));
// After all enemies settle:
Assert.That(progress.text, Is.EqualTo("5 / 5"));
// Defeat path:
Assert.That(life.text, Is.EqualTo("0"));
Assert.That(progress.text, Is.EqualTo("3 / 5"));
```

- [ ] **Step 2: Run the two tests and verify RED**

Run `CardTileAndWestButtons_DeployPathfinderOnNextTick` and `Hud_ShowsSettledProgressAndDefeat` through UnitySkills `test_run_by_name` in PlayMode.

Expected: both fail because the current presenter returns `LIFE 3` and `ENEMIES 0 / 5`.

- [ ] **Step 3: Apply the minimal presenter formatting change**

Replace only the two assignments in `Refresh()`:

```csharp
lifeLabel.text = state.Life.ToString();
progressLabel.text = state.SettledEnemyCount + " / " + _session.Rules.EnemyCount;
```

Do not change `Update()`, binding, card behavior, outcome formatting, or data sources.

- [ ] **Step 4: Re-run the focused PlayMode tests**

Expected: both pass, including `3`, `0 / 5`, `5 / 5`, `0`, and `3 / 5` states.

- [ ] **Step 5: Commit the value-format slice**

```bash
git add -- Assets/Bastion/Runtime/Battle/BattleHudPresenter.cs Assets/Bastion/Tests/PlayMode/MinimalCombatPlayModeTests.cs
git commit -m "feat: separate battle HUD labels and values"
```

### Task 2: Build The Top-Right Tactical Status Bar

**Files:**
- Modify: `Assets/Bastion/Tests/EditMode/Battle/BattlePrototypeBuilderTests.cs:93-151`
- Modify: `Assets/Bastion/Editor/Battle/BattlePrototypeBuilder.cs:244-257,350-401`
- Modify: `Assets/Bastion/Scenes/BattlePrototype.unity`

- [ ] **Step 1: Write the authored-scene HUD contract**

Replace the old `HUD/Life` and `HUD/Progress` assumptions with the approved hierarchy and layout checks:

```csharp
CanvasScaler scaler = canvas.GetComponent<CanvasScaler>();
Assert.That(scaler.uiScaleMode, Is.EqualTo(CanvasScaler.ScaleMode.ScaleWithScreenSize));
Assert.That(scaler.referenceResolution, Is.EqualTo(new Vector2(1920f, 1080f)));
Assert.That(scaler.matchWidthOrHeight, Is.EqualTo(0.5f));

RectTransform hudRect = canvas.transform.Find("HUD").GetComponent<RectTransform>();
Assert.That(hudRect.anchorMin, Is.EqualTo(Vector2.zero));
Assert.That(hudRect.anchorMax, Is.EqualTo(Vector2.one));
Assert.That(hudRect.offsetMin, Is.EqualTo(Vector2.zero));
Assert.That(hudRect.offsetMax, Is.EqualTo(Vector2.zero));

RectTransform status = canvas.transform.Find("HUD/StatusBar").GetComponent<RectTransform>();
Assert.That(status.anchorMin, Is.EqualTo(Vector2.one));
Assert.That(status.anchorMax, Is.EqualTo(Vector2.one));
Assert.That(status.pivot, Is.EqualTo(Vector2.one));
Assert.That(status.anchoredPosition, Is.EqualTo(new Vector2(-24f, -24f)));
Assert.That(status.sizeDelta, Is.EqualTo(new Vector2(308f, 64f)));

Text lifeValue = canvas.transform.Find("HUD/StatusBar/Life/Value").GetComponent<Text>();
Text enemyValue = canvas.transform.Find("HUD/StatusBar/Enemies/Value").GetComponent<Text>();
Assert.That(lifeValue.text, Is.EqualTo("3"));
Assert.That(enemyValue.text, Is.EqualTo("0 / 5"));
Assert.That(lifeValue.fontSize, Is.EqualTo(28));
Assert.That(enemyValue.fontSize, Is.EqualTo(28));
```

Add a test helper that compares the rendered rectangles in Canvas-local coordinates:

```csharp
private static Rect GetCanvasRect(RectTransform element, RectTransform canvasRect)
{
    var corners = new Vector3[4];
    element.GetWorldCorners(corners);
    Vector3 minimum = canvasRect.InverseTransformPoint(corners[0]);
    Vector3 maximum = canvasRect.InverseTransformPoint(corners[2]);
    return Rect.MinMaxRect(minimum.x, minimum.y, maximum.x, maximum.y);
}
```

Assert that StatusBar, Card, and Outcome pairwise do not overlap. Also lock the preserved Card transform to center anchor, top-left pivot, and `anchoredPosition = (350, 0)`; this is the full-Canvas equivalent of its old rendered location.

- [ ] **Step 2: Run the scene contract and verify RED**

Run `BattlePrototypeScene_HasCompleteAuthoredCombatContract` through EditMode `test_run_by_name`.

Expected: fail because the current Canvas uses constant pixel size, HUD is a small centered rectangle, and `StatusBar` does not exist.

- [ ] **Step 3: Configure Canvas, HUD, Card, and Outcome**

In `BuildBattlePrototype`, replace the current loose HUD construction with:

```csharp
CanvasScaler scaler = uiRoot.GetComponent<CanvasScaler>();
scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
scaler.referenceResolution = new Vector2(1920f, 1080f);
scaler.matchWidthOrHeight = 0.5f;

RectTransform hudRoot = CreateUiObject("HUD", uiRoot.transform).GetComponent<RectTransform>();
hudRoot.anchorMin = Vector2.zero;
hudRoot.anchorMax = Vector2.one;
hudRoot.offsetMin = Vector2.zero;
hudRoot.offsetMax = Vector2.zero;

Button card = CreateButton("Card", hudRoot, new Vector2(150f, 56f),
    new Vector2(350f, 0f), "PATHFINDER");
RectTransform cardRect = card.GetComponent<RectTransform>();
cardRect.anchorMin = new Vector2(0.5f, 0.5f);
cardRect.anchorMax = new Vector2(0.5f, 0.5f);

RectTransform statusBar = CreateUiObject("StatusBar", hudRoot).GetComponent<RectTransform>();
statusBar.anchorMin = Vector2.one;
statusBar.anchorMax = Vector2.one;
statusBar.pivot = Vector2.one;
statusBar.anchoredPosition = new Vector2(-24f, -24f);
statusBar.sizeDelta = new Vector2(308f, 64f);

Text life = CreateStatusCell("Life", statusBar, 112f, 0f, "LIFE", "3",
    new Color(0.32f, 0.84f, 0.88f, 1f));
Text progress = CreateStatusCell("Enemies", statusBar, 194f, 114f, "ENEMIES", "0 / 5",
    new Color(1f, 0.62f, 0.11f, 1f));

Text outcome = CreateText("Outcome", hudRoot, string.Empty, Vector2.zero);
outcome.alignment = TextAnchor.MiddleCenter;
outcome.rectTransform.anchorMin = new Vector2(0.5f, 0.5f);
outcome.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
outcome.rectTransform.pivot = new Vector2(0.5f, 0.5f);
outcome.rectTransform.sizeDelta = new Vector2(360f, 80f);
```

- [ ] **Step 4: Add one focused status-cell helper**

Add `CreateStatusCell` beside `CreateText`; do not add a general UI framework:

```csharp
private static Text CreateStatusCell(
    string name,
    Transform parent,
    float width,
    float x,
    string caption,
    string initialValue,
    Color accentColor)
{
    var cell = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
    cell.transform.SetParent(parent, false);
    RectTransform cellRect = cell.GetComponent<RectTransform>();
    cellRect.anchorMin = new Vector2(0f, 1f);
    cellRect.anchorMax = new Vector2(0f, 1f);
    cellRect.pivot = new Vector2(0f, 1f);
    cellRect.anchoredPosition = new Vector2(x, 0f);
    cellRect.sizeDelta = new Vector2(width, 64f);
    cell.GetComponent<Image>().color = new Color(0.067f, 0.078f, 0.09f, 0.9f);

    var accent = new GameObject("Accent", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
    accent.transform.SetParent(cellRect, false);
    RectTransform accentRect = accent.GetComponent<RectTransform>();
    accentRect.anchorMin = new Vector2(0f, 0f);
    accentRect.anchorMax = new Vector2(0f, 1f);
    accentRect.pivot = new Vector2(0f, 0.5f);
    accentRect.anchoredPosition = Vector2.zero;
    accentRect.sizeDelta = new Vector2(3f, 0f);
    accent.GetComponent<Image>().color = accentColor;

    Text label = CreateText("Label", cellRect, caption, new Vector2(12f, -7f));
    label.fontSize = 11;
    label.color = new Color(0.67f, 0.7f, 0.72f, 1f);
    label.rectTransform.sizeDelta = new Vector2(width - 20f, 16f);

    Text value = CreateText("Value", cellRect, initialValue, new Vector2(12f, -23f));
    value.fontSize = 28;
    value.rectTransform.sizeDelta = new Vector2(width - 20f, 36f);
    return value;
}
```

- [ ] **Step 5: Recompile, rebuild through the menu, and rerun the contract**

Use UnitySkills `debug_force_recompile`; after a clean reload execute the menu item `Bastion/Battle/Rebuild Movement Prototype`, then rerun the focused EditMode scene contract.

Expected: PASS; serialized presenter fields point to the two `Value` Text components, all bounds are separate, and repeated menu execution produces the same layout.

- [ ] **Step 6: Commit the HUD layout slice**

```bash
git add -- Assets/Bastion/Editor/Battle/BattlePrototypeBuilder.cs Assets/Bastion/Tests/EditMode/Battle/BattlePrototypeBuilderTests.cs Assets/Bastion/Scenes/BattlePrototype.unity
git commit -m "feat: build top-right battle status bar"
```

### Task 3: Author Right-Facing Markers And Drifter Visuals

**Files:**
- Modify: `Assets/Bastion/Tests/EditMode/Battle/BattlePrototypeBuilderTests.cs`
- Modify: `Assets/Bastion/Tests/PlayMode/MinimalCombatPlayModeTests.cs:394-451`
- Modify: `Assets/Bastion/Editor/Battle/BattlePrototypeBuilder.cs:309-312`
- Modify: `Assets/Bastion/Art/Prefabs/Prototype/PFB_Enemy_Drifter.prefab`
- Modify: `Assets/Bastion/Scenes/BattlePrototype.unity`

- [ ] **Step 1: Add the failing authored-facing assertions**

In the authored-scene contract, load Entry, Goal, and the serialized Drifter prefab and assert the absolute rotations:

```csharp
Quaternion rightFacingUprightMarker =
    Quaternion.Euler(0f, 90f, 0f) * Quaternion.Euler(-90f, 0f, 0f);
Transform entry = scene.GetRootGameObjects().Single(root => root.name == "[Environment]")
    .transform.Find("Entry");
Transform goal = scene.GetRootGameObjects().Single(root => root.name == "[Environment]")
    .transform.Find("Goal");
Assert.That(Quaternion.Angle(entry.rotation, rightFacingUprightMarker), Is.LessThan(0.01f));
Assert.That(Quaternion.Angle(goal.rotation, rightFacingUprightMarker), Is.LessThan(0.01f));
Assert.That(Mathf.Abs(Vector3.Dot(entry.up, Vector3.up)), Is.LessThan(0.01f));
Assert.That(Mathf.Abs(Vector3.Dot(goal.up, Vector3.up)), Is.LessThan(0.01f));

GameObject drifterPrefab = (GameObject)installer.FindProperty("drifterPrefab").objectReferenceValue;
Transform visualRoot = drifterPrefab.transform.Find("VisualRoot");
Assert.That(visualRoot, Is.Not.Null);
Quaternion rightTurn = Quaternion.Euler(0f, 90f, 0f);
Assert.That(Quaternion.Angle(visualRoot.localRotation, rightTurn), Is.LessThan(0.01f));
```

- [ ] **Step 2: Verify the EditMode contract fails for the expected identity rotations**

Run `BattlePrototypeScene_HasCompleteAuthoredCombatContract` with `test_run_by_name`.

Expected: FAIL because the current Entry and Goal scene rotations discarded the authored `-90 degrees` X pitch, producing a `90 degree` mismatch from the upright composite target.

- [ ] **Step 3: Assign absolute Entry and Goal rotation in the Builder**

Keep the existing positions, then assign the final rotation rather than adding to it:

```csharp
Transform entry = RequireSceneObject(scene, "[Environment]/Entry").transform;
entry.position = new Vector3(-6f, 0f, -0.75f);
entry.rotation = RightFacingUprightMarkerRotation;

Transform goal = RequireSceneObject(scene, "[Environment]/Goal").transform;
goal.position = new Vector3(6f, 0f, 0.75f);
goal.rotation = RightFacingUprightMarkerRotation;
```

- [ ] **Step 4: Author the prefab rotation through Unity, not raw YAML**

Using the Unity prefab tools:

1. Open `Assets/Bastion/Art/Prefabs/Prototype/PFB_Enemy_Drifter.prefab` in prefab isolation.
2. Select the direct child `VisualRoot`.
3. Set its local Euler rotation to `(0, 90, 0)` without changing local position or scale.
4. Save the prefab and close prefab isolation.

Expected asset result: `VisualRoot.localRotation == Quaternion.Euler(0f, 90f, 0f)` and the outer prefab root remains identity rotation.

- [ ] **Step 5: Lock rotation preservation into the existing hit test**

In `EnemyView_PresentDamageRecoilsFlashesAndRestoresEmptyIndexedBlock`, author the test visual root with the same facing and assert it survives recoil:

```csharp
Quaternion authoredLocalRotation = Quaternion.Euler(0f, 90f, 0f);
visualRoot.localRotation = authoredLocalRotation;
// Existing damage sampling and restoration assertions remain.
Assert.That(Quaternion.Angle(visualRoot.localRotation, authoredLocalRotation),
    Is.LessThan(0.01f));
```

Do not change `EnemyView`: it already animates only local position and material color.

- [ ] **Step 6: Rebuild twice and run focused EditMode plus PlayMode checks**

Execute `Bastion/Battle/Rebuild Movement Prototype` twice, rerun the authored-scene contract, then run `EnemyView_PresentDamageRecoilsFlashesAndRestoresEmptyIndexedBlock`.

Expected: both pass; the second rebuild leaves Entry and Goal at the same upright yaw-times-pitch composite, keeps Drifter `VisualRoot` at local Y `90`, and recoil restores the same position and rotation.

- [ ] **Step 7: Commit the facing slice**

```bash
git add -- Assets/Bastion/Editor/Battle/BattlePrototypeBuilder.cs Assets/Bastion/Tests/EditMode/Battle/BattlePrototypeBuilderTests.cs Assets/Bastion/Tests/PlayMode/MinimalCombatPlayModeTests.cs Assets/Bastion/Art/Prefabs/Prototype/PFB_Enemy_Drifter.prefab Assets/Bastion/Scenes/BattlePrototype.unity
git commit -m "feat: rotate battle markers and enemy visuals"
```

### Task 4: Fresh Verification, Visual Review, And Internship Record

**Files:**
- Create: `Assets/Screenshots/battle-hud-and-facing.png`
- Create: `Assets/Screenshots/battle-hud-and-facing.png.meta`
- Create: `docs/progress/2026-08-02-battle-hud-and-facing.md`

- [ ] **Step 1: Verify compilation and scene health**

Run UnitySkills `debug_force_recompile`, wait for Domain Reload, then run `debug_check_compilation`, `debug_get_errors`, and the project/scene validation checks.

Expected: 0 compilation errors, no missing HUD references, one EventSystem, and a clean authored BattlePrototype scene.

- [ ] **Step 2: Run full regression suites serially**

Run a fresh complete EditMode job, wait for its new job ID to finish, then run a fresh complete PlayMode job.

Expected: every discovered test passes. Do not reuse Phase 2C job results.

- [ ] **Step 3: Run the authored battle and capture visual evidence**

Open `Bootstrap.unity`, enter PlayMode, deploy Pathfinder, and observe through at least one enemy hit and one terminal outcome. Capture `Assets/Screenshots/battle-hud-and-facing.png` at a 16:9 Game view.

Confirm in the image and live scene:

- Status bar is `24 px` from the top/right at reference scale.
- Text fits and the two cells do not overlap each other, Card, or outcome.
- Entry, Goal, and enemies face right.
- Enemy motion and hit recoil remain correct.

Exit PlayMode and confirm the Console has no unexpected errors.

- [ ] **Step 4: Review scope and code quality before documenting**

Check the approved specification line by line. Review for copied UI features, changed battle truth, root-transform animation, cumulative Builder rotation, accidental TMP/event refactors, and unrelated file changes. Fix only specification gaps or blocker/high reachable defects.

- [ ] **Step 5: Write the internship-oriented progress record**

Follow `docs/templates/internship-increment-review.md`. Include the visible HUD/facing result, the difference between the outer enemy object and `VisualRoot`, the HUD-root/card-position trade-off, one code excerpt of at most 20 lines, fresh test counts/job IDs, runtime screenshot, intentional exclusions, and one concise interview explanation.

- [ ] **Step 6: Final repository checks and evidence commit**

Run `git diff --check`, inspect `git status`, and stage only the screenshot/meta and progress record:

```bash
git add -- Assets/Screenshots/battle-hud-and-facing.png Assets/Screenshots/battle-hud-and-facing.png.meta docs/progress/2026-08-02-battle-hud-and-facing.md
git commit -m "docs: verify battle HUD and facing"
```

Do not stage `.superpowers/`, baseline screenshots, package/project settings, tutorial deletions, or other pre-existing dirty files. Do not push unless the user explicitly requests it after verification.

## Self-Review Checklist

- Spec coverage: Tasks 1-4 cover value formatting, top-right layout, preserved Card/outcome placement, absolute Entry/Goal rotation, prefab visual rotation, recoil preservation, full tests, runtime evidence, and internship review.
- Placeholder scan: no `TBD`, `TODO`, generic testing instruction, unspecified error handling, or missing code step remains.
- Type consistency: `BattleHudPresenter` still serializes `Text`; Builder passes the returned `Value` Texts; tests use the same `HUD/StatusBar/Life/Value` and `HUD/StatusBar/Enemies/Value` hierarchy.
- Scope consistency: no combat-domain, Installer, EnemyView, PathfinderView, package, asmdef, TMP, event-flow, or new-feature change is planned.
