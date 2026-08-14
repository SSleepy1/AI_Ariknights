# Phase 2I Redeployment Status Layout Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Keep every operator-card state, including `再部署中 12.0s`, fully visible in a stable bottom-centered row without covering the deployment-point cell or deployment cost.

**Architecture:** The battle domain and `BattleHudPresenter` remain unchanged. `BattlePrototypeBuilder` defines bounded RectTransforms and alignment for the existing `Card/Status` and `Card/Cost` Text components, while `BattlePrototype.unity` mirrors that authored contract for direct scene play. EditMode tests verify exact authoring plus geometric containment/non-overlap; the existing authored Phase 2I smoke verifies the real cooldown frame.

**Tech Stack:** Unity 2022.3 LTS, C#, UGUI `RectTransform`/`Text`, NUnit EditMode and PlayMode tests, UnitySkills REST at `http://127.0.0.1:8090/`.

---

## Scope And Safety

- Approved specification: `docs/superpowers/specs/2026-08-14-phase-2i-redeployment-status-layout-design.md` at commit `1671ad0`.
- Branch: `codex/phase-2i-redeployment-cooldown`.
- Do not run `Bastion/Battle/Rebuild Movement Prototype`: it copies the already-dirty `ArtReview.unity` and would expand this repair.
- Do not edit `BattleSession`, `BattleState`, `BattleHudPresenter`, cooldown values, input rules, detail-panel text, or unrelated HUD elements.
- Preserve every pre-existing dirty file. Stage only files named by this plan. Do not stage `.superpowers/`. Do not push.
- This is a short, bounded presentation repair; complete it inline unless the owner explicitly selects subagent-driven execution.

## File Map

- Modify `Assets/Bastion/Tests/EditMode/Battle/BattlePrototypeBuilderTests.cs`: add the reusable operator-card footer contract and apply it to Builder output and the authored scene.
- Modify `Assets/Bastion/Editor/Battle/BattlePrototypeBuilder.cs`: author the approved status and cost rectangles.
- Modify `Assets/Bastion/Scenes/BattlePrototype.unity`: mirror the Builder values through Unity Editor component properties.
- Regenerate `Assets/Screenshots/phase-2i-redeployment-cooldown.png`: retain visual proof of the real cooldown state.
- Modify `docs/progress/2026-08-14-phase-2i-redeployment-cooldown.md`: record symptom, cause, fix, RED/GREEN jobs, screenshot, and verification.

## Task 1: Capture The Layout Defect With A Failing Test

**Files:**
- Modify: `Assets/Bastion/Tests/EditMode/Battle/BattlePrototypeBuilderTests.cs`
- Test: `Assets/Bastion/Tests/EditMode/Battle/BattlePrototypeBuilderTests.cs`

- [ ] **Step 1: Add a reusable footer-layout assertion**

Add this helper beside `AssertTopLeftRect`:

```csharp
private static void AssertOperatorCardFooterLayout(
    RectTransform card,
    RectTransform points,
    Text status,
    Text cost)
{
    Assert.That(card, Is.Not.Null, "CommandDock/Card");
    Assert.That(points, Is.Not.Null, "CommandDock/Points");
    Assert.That(status, Is.Not.Null, "CommandDock/Card/Status");
    Assert.That(cost, Is.Not.Null, "CommandDock/Card/Cost");

    AssertTopLeftRect(status.rectTransform, new Vector2(8f, -92f),
        new Vector2(142f, 28f));
    Assert.That(status.alignment, Is.EqualTo(TextAnchor.MiddleCenter));
    AssertTopLeftRect(cost.rectTransform, new Vector2(118f, -58f),
        new Vector2(30f, 30f));
    Assert.That(cost.alignment, Is.EqualTo(TextAnchor.MiddleRight));

    string originalStatus = status.text;
    try
    {
        status.text = "再部署中 12.0s";
        Canvas.ForceUpdateCanvases();
        Assert.That(status.preferredWidth,
            Is.LessThanOrEqualTo(status.rectTransform.rect.width),
            "The longest current card status must fit on one line.");
        Assert.That(status.preferredHeight,
            Is.LessThanOrEqualTo(status.rectTransform.rect.height),
            "The longest current card status must fit vertically.");

        Rect cardBounds = GetWorldRect(card);
        Rect statusBounds = GetWorldRect(status.rectTransform);
        Assert.That(statusBounds.xMin, Is.GreaterThanOrEqualTo(cardBounds.xMin));
        Assert.That(statusBounds.xMax, Is.LessThanOrEqualTo(cardBounds.xMax));
        Assert.That(statusBounds.yMin, Is.GreaterThanOrEqualTo(cardBounds.yMin));
        Assert.That(statusBounds.yMax, Is.LessThanOrEqualTo(cardBounds.yMax));
        Assert.That(statusBounds.Overlaps(GetWorldRect(points)), Is.False,
            "Card status must not enter the deployment-point cell.");
        Assert.That(statusBounds.Overlaps(GetWorldRect(cost.rectTransform)), Is.False,
            "Card status must not cover the deployment cost.");
    }
    finally
    {
        status.text = originalStatus;
    }
}
```

- [ ] **Step 2: Apply the assertion to Builder output**

In `PopulateBattlePrototype_Twice_PreservesUniqueBattleHudContract`, immediately after retrieving `card`, `deploymentCost`, and `cardStatus`, add:

```csharp
RectTransform points = hudRoot.Find("CommandDock/Points").GetComponent<RectTransform>();
AssertOperatorCardFooterLayout(
    card.GetComponent<RectTransform>(), points, cardStatus, deploymentCost);
```

- [ ] **Step 3: Apply the assertion to the authored scene**

In `BattlePrototypeScene_UsesApprovedChineseHudAndProjectFont`, immediately after the current deployment-point text-fit assertion, add:

```csharp
RectTransform operatorCard =
    hud.Find("CommandDock/Card").GetComponent<RectTransform>();
RectTransform points =
    hud.Find("CommandDock/Points").GetComponent<RectTransform>();
Text cardStatus = hud.Find("CommandDock/Card/Status").GetComponent<Text>();
Text deploymentCost = hud.Find("CommandDock/Card/Cost").GetComponent<Text>();
AssertOperatorCardFooterLayout(operatorCard, points, cardStatus, deploymentCost);
```

- [ ] **Step 4: Compile and run the focused RED tests serially**

Use UnitySkills `test_run_by_name` and poll each job to a terminal state:

```text
EditMode Bastion.Tests.EditMode.Battle.BattlePrototypeBuilderTests.PopulateBattlePrototype_Twice_PreservesUniqueBattleHudContract
EditMode Bastion.Tests.EditMode.Battle.BattlePrototypeBuilderTests.BattlePrototypeScene_UsesApprovedChineseHudAndProjectFont
```

Expected: both fail because the current status uses `(60, -58)` with a 260 x 30 rectangle and `UpperLeft` alignment. Record both job IDs and failure messages. Do not commit a RED-only state.

## Task 2: Author The Approved Footer And Synchronize The Scene

**Files:**
- Modify: `Assets/Bastion/Editor/Battle/BattlePrototypeBuilder.cs`
- Modify: `Assets/Bastion/Scenes/BattlePrototype.unity`
- Test: `Assets/Bastion/Tests/EditMode/Battle/BattlePrototypeBuilderTests.cs`

- [ ] **Step 1: Implement the minimal Builder layout**

Replace only the `cardStatus` and `deploymentCost` creation block in `CreateCommandDock` with:

```csharp
Text cardStatus = CreateText("Status", card.transform, "可部署",
    new Vector2(8f, -92f));
cardStatus.rectTransform.sizeDelta = new Vector2(142f, 28f);
cardStatus.alignment = TextAnchor.MiddleCenter;
cardStatus.fontSize = 15;
cardStatus.color = new Color(0.67f, 0.7f, 0.72f, 1f);
Text deploymentCost = CreateText("Cost", card.transform, "8",
    new Vector2(118f, -58f));
deploymentCost.rectTransform.sizeDelta = new Vector2(30f, 30f);
deploymentCost.alignment = TextAnchor.MiddleRight;
deploymentCost.fontSize = 24;
deploymentCost.color = new Color(1f, 0.55f, 0.2f, 1f);
```

Do not add a new GameObject, serialized reference, background panel, or runtime branch.

- [ ] **Step 2: Wait for compilation by condition**

Read `GET /compile/status` until `isCompiling == false`, `isUpdating == false`, and the latest compilation is present. Require `success == true`, `errorCount == 0`, and `warningCount == 0`; the bounded deadline is only a hang guard.

- [ ] **Step 3: Update the authored scene through one component batch**

Open `Assets/Bastion/Scenes/BattlePrototype.unity`. Dry-run and then execute `component_set_property_batch` with an `items` JSON string containing exactly these six entries:

```json
[
  {"path":"[UI]/HUD/CommandDock/Card/Status","componentType":"RectTransform","propertyName":"anchoredPosition","value":"{\"x\":8,\"y\":-92}"},
  {"path":"[UI]/HUD/CommandDock/Card/Status","componentType":"RectTransform","propertyName":"sizeDelta","value":"{\"x\":142,\"y\":28}"},
  {"path":"[UI]/HUD/CommandDock/Card/Status","componentType":"Text","propertyName":"alignment","value":"MiddleCenter"},
  {"path":"[UI]/HUD/CommandDock/Card/Cost","componentType":"RectTransform","propertyName":"anchoredPosition","value":"{\"x\":118,\"y\":-58}"},
  {"path":"[UI]/HUD/CommandDock/Card/Cost","componentType":"RectTransform","propertyName":"sizeDelta","value":"{\"x\":30,\"y\":30}"},
  {"path":"[UI]/HUD/CommandDock/Card/Cost","componentType":"Text","propertyName":"alignment","value":"MiddleRight"}
]
```

Save only `Assets/Bastion/Scenes/BattlePrototype.unity` through `scene_save`. Inspect the resulting scene diff. The intended YAML changes are limited to the two RectTransforms and two Text alignment values. If this save newly normalizes unrelated light or material blocks, restore only those newly introduced hunks after confirming the scene was clean at Task 2 start, refresh the AssetDatabase, and rerun the authored-scene test. Never restore another pre-existing dirty file.

- [ ] **Step 4: Run GREEN and the full Builder fixture**

Run serially and record job IDs/counts:

```text
EditMode Bastion.Tests.EditMode.Battle.BattlePrototypeBuilderTests.PopulateBattlePrototype_Twice_PreservesUniqueBattleHudContract  expected 1/1
EditMode Bastion.Tests.EditMode.Battle.BattlePrototypeBuilderTests.BattlePrototypeScene_UsesApprovedChineseHudAndProjectFont       expected 1/1
EditMode Bastion.Tests.EditMode.Battle.BattlePrototypeBuilderTests                                                               expected 21/21
```

- [ ] **Step 5: Commit the layout and regression contract**

```powershell
git add -- Assets/Bastion/Editor/Battle/BattlePrototypeBuilder.cs Assets/Bastion/Scenes/BattlePrototype.unity Assets/Bastion/Tests/EditMode/Battle/BattlePrototypeBuilderTests.cs
git diff --cached --check
git commit -m "fix: center operator redeployment status"
```

## Task 3: Verify The Real Cooldown Frame And Record Evidence

**Files:**
- Regenerate: `Assets/Screenshots/phase-2i-redeployment-cooldown.png`
- Modify: `docs/progress/2026-08-14-phase-2i-redeployment-cooldown.md`

- [ ] **Step 1: Clear Console and run the authored cooldown smoke**

Call `console_clear`, then run and poll:

```text
PlayMode Bastion.Tests.PlayMode.RedeploymentCooldownPlayModeTests.AuthoredBootstrap_RetreatCooldownRedeployAndReachExistingVictory
```

Require `1/1` pass. This existing test waits for authored scene readiness, retreat application, cooldown completion, redeployment, battle outcome, and screenshot creation by observable state with bounded diagnostic deadlines.

- [ ] **Step 2: Inspect the regenerated 1920 x 1080 screenshot**

Open `Assets/Screenshots/phase-2i-redeployment-cooldown.png` and confirm:

- `再部署中 12.0s` appears on one line at the bottom center of the blue operator card;
- the status stays left of the cyan deployment-point cell;
- the orange cost stays above the status and remains visible;
- `部署点` and its numeric value remain visible;
- no text, panel, or shader overlaps appear elsewhere.

- [ ] **Step 3: Verify runtime health and static integrity**

After the cleared authored smoke, require Console `0 errors / 0 warnings`. Confirm compile status remains `0 errors / 0 warnings`, run `git diff --check`, and inspect `git status --short`. Full EditMode/PlayMode suites are not required unless the focused fixture or smoke exposes a shared regression.

- [ ] **Step 4: Update the Phase 2I evidence record**

Append one real presentation defect to `docs/progress/2026-08-14-phase-2i-redeployment-cooldown.md`:

```markdown
- Symptom: the correct redeployment text was clipped by the adjacent deployment-point cell.
- Cause: Card/Status started at x=60 but inherited a 260 px width inside a 158 px card.
- Fix: reserve a 142 x 28 bottom-centered status row and move the bounded cost above it.
- Regression evidence: record focused RED jobs, focused GREEN jobs, full Builder count, authored smoke, clean Console, and visual screenshot inspection.
```

Do not change the progressive-review round status. This repair adds evidence but does not count as the owner's pending Round 1 answer.

- [ ] **Step 5: Commit evidence without unrelated files**

```powershell
git add -- Assets/Screenshots/phase-2i-redeployment-cooldown.png docs/progress/2026-08-14-phase-2i-redeployment-cooldown.md
git diff --cached --check
git commit -m "docs: verify operator status layout"
```

Report the branch, the two implementation/evidence commits, compile result, every job ID/count, Console result, screenshot path, visual verdict, and unchanged pre-existing dirty files. Do not push.
