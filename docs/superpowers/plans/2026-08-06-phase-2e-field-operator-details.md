# Phase 2E Field Operator Detail Selection Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Let the player click the deployed Pathfinder in the 3D battlefield to toggle the existing lower-left operator detail panel, with the exact name `干员：寻路者` and the same pause/outcome protections as the lower-right card.

**Architecture:** The authored battle camera receives one `PhysicsRaycaster`; the runtime `PathfinderView` owns one trigger `BoxCollider` and converts a left pointer click into a callback. `BattlePrototypeInstaller` wires that callback to one guarded `BattleHudPresenter.ToggleOperatorDetail()` method, so field clicks and card clicks share presentation behavior while `BattleSession` and gameplay transforms remain untouched.

**Tech Stack:** Unity 2022.3.57f1c2, C#, UGUI legacy `Text`, Unity EventSystem, 3D physics raycasting, NUnit EditMode/PlayMode tests, Unity Test Runner, UnitySkills 2.2.1 at `http://localhost:8090/`.

---

## Beginner Terms And Invariants

- **RED test（先失败的测试）:** 先写一个当前代码一定过不了的测试，确认测试真的抓住了缺失功能；看到预期失败以后才写修复。否则测试一开始就通过，不能证明它能防回归。
- **Collider（碰撞盒）:** 围住 3D 人物的一块不可见区域。本增量中的 `BoxCollider` 只用于让鼠标容易点中人物，`isTrigger = true`，不会推动物体，也不参与敌人阻挡。
- **PhysicsRaycaster（3D 点击检测器）:** 相机上的 EventSystem 组件。它从鼠标位置向场景发出检测线，找到带 Collider 的 3D 对象，再把点击事件交给该对象。
- **Callback（回调）:** `PathfinderView` 只报告“我被点了”，不知道 HUD 的具体结构；Installer 在创建 View 时把 HUD 方法交给它。
- **Root Transform（人物根节点）:** `BattleSession` 的部署格和朝向每帧同步到这里。点击不得改变根节点；攻击反馈仍然只移动 `VisualRoot` 并恢复原始局部位置。

The following invariants are non-negotiable:

1. Field selection changes only `_detailOpen`; it does not queue a `BattleSession` command.
2. The collider is a trigger and no Rigidbody or force is introduced.
3. Paused, retry-confirmation, victory, and defeat states cannot reopen details.
4. Retreat destroys the old clickable View; redeployment binds a new View.
5. Enemy feedback and indexed `MaterialPropertyBlock` save/restore code are not modified.

## File Map

### Modify

- `Assets/Bastion/Runtime/Battle/BattleHudPresenter.cs`: expose one guarded detail toggle used by card and field selection; render the exact operator-name label.
- `Assets/Bastion/Runtime/Enemies/PathfinderView.cs`: implement pointer-click handling and maintain one trigger selection collider.
- `Assets/Bastion/Runtime/Enemies/BattlePrototypeInstaller.cs`: bind newly spawned Pathfinder Views to the HUD toggle.
- `Assets/Bastion/Editor/Battle/BattlePrototypeBuilder.cs`: author one camera `PhysicsRaycaster` and the exact Chinese detail name.
- `Assets/Bastion/Tests/PlayMode/MinimalCombatPlayModeTests.cs`: cover HUD guards, view clicking, and retreat/redeployment wiring.
- `Assets/Bastion/Tests/EditMode/Battle/BattlePrototypeBuilderTests.cs`: lock the camera and Chinese-label scene contracts, including double rebuild idempotence.
- `Assets/Bastion/Scenes/BattlePrototype.unity`: generated only by `Bastion/Battle/Rebuild Movement Prototype` after Builder changes.
- `docs/progress/2026-08-05-phase-2e-pause-speed-retry.md`: append factual follow-up evidence without creating a second Phase 2E module review.

### Do Not Modify

- `BattleSession`, Tick ordering, deployment/retreat rules, blocking, targeting, movement, damage, enemy feedback, the Pathfinder prefab, asmdefs, packages, project settings, or unrelated dirty files.
- `.superpowers/` is local working state and must never be staged.

## UnitySkills Command Pattern

At the start of execution, read `GET /health`. The current planning observation is UnitySkills 2.2.1, Unity 2022.3.57f1c2, `currentMode: bypass`, no compilation in progress. Read it again during execution because Editor state can change.

Use this PowerShell pattern for every named test; Unity Test Runner is serial, so do not start a second job before the first reaches `Completed` or `Failed`:

```powershell
$runBody = @{
    testMode = "PlayMode"
    testName = "Bastion.Tests.PlayMode.MinimalCombatPlayModeTests.PathfinderView_ClickSelectionUsesOneTriggerAndLeftButtonOnly"
} | ConvertTo-Json
$job = Invoke-RestMethod -Method Post `
    -Uri "http://localhost:8090/skill/test_run_by_name" `
    -ContentType "application/json" -Body $runBody

do {
    Start-Sleep -Seconds 2
    $resultBody = @{ jobId = $job.jobId } | ConvertTo-Json
    $result = Invoke-RestMethod -Method Post `
        -Uri "http://localhost:8090/skill/test_get_result" `
        -ContentType "application/json" -Body $resultBody
} while ($result.status -notin @("Completed", "Failed", "Cancelled"))

$result | ConvertTo-Json -Depth 10
```

Before the first call to a mutating skill in a new session, run it once with `?mode=dryRun` and require `valid: true`. If `/health` temporarily disappears immediately after a script edit, treat it as a normal Domain Reload, wait for the service to return, and then inspect `GET /compile/status`.

## Preflight

- [ ] Run `git status --short --branch` and confirm the branch is `codex/phase-2e-battle-controls`, HEAD includes design commit `3f61c7c`, and no file is staged.
- [ ] Record the existing user-owned dirty files. Preserve them and stage only the explicit paths listed in each commit step.
- [ ] Read `http://localhost:8090/health`, then `http://localhost:8090/compile/status`; require a responsive Ariknights Editor and zero baseline compilation errors.
- [ ] Run the existing focused fixtures `BattlePrototypeBuilderTests` and `MinimalCombatPlayModeTests` once and record their baseline job IDs and counts.

### Task 1: One Guarded HUD Detail Entry

**Files:**
- Modify: `Assets/Bastion/Tests/PlayMode/MinimalCombatPlayModeTests.cs`
- Modify: `Assets/Bastion/Runtime/Battle/BattleHudPresenter.cs`

- [ ] **Step 1: Add a focused RED test for the shared public entry and its guards**

Add this PlayMode test beside the current HUD tests. Use the existing `CreateButton`, `CreateText`, `ConfigureHud`, and `CreateSession` helpers:

```csharp
[Test]
public void Hud_ToggleOperatorDetailSharesCardBehaviorAndHonorsGuards()
{
    BattleSession session = CreateSession();
    GameObject root = new GameObject("FieldSelectionHud");
    root.SetActive(false);
    BattleHudPresenter hud = root.AddComponent<BattleHudPresenter>();
    DeploymentInputController controller = root.AddComponent<DeploymentInputController>();
    controller.enabled = false;
    Button card = CreateButton("FieldSelectionCard");
    Button retreat = CreateButton("FieldSelectionRetreat");
    Button close = CreateButton("FieldSelectionClose");
    Button dismiss = CreateButton("FieldSelectionDismiss");
    GameObject detail = new GameObject("FieldSelectionDetail");
    GameObject selection = new GameObject("FieldSelectionCardMark");
    Text detailName = CreateText("FieldSelectionName");

    ConfigureHud(hud, card, retreat, close, dismiss,
        CreateText("FieldSelectionLife"), CreateText("FieldSelectionProgress"),
        CreateText("FieldSelectionPoints"), CreateText("FieldSelectionCost"),
        CreateText("FieldSelectionStatus"), detail, selection, detailName,
        CreateText("FieldSelectionDetailStatus"), CreateText("FieldSelectionDetailCost"));

    try
    {
        root.SetActive(true);
        hud.Bind(session, controller);

        hud.ToggleOperatorDetail();
        Assert.That(detail.activeSelf, Is.True);
        Assert.That(detailName.text, Is.EqualTo("干员：寻路者"));

        card.onClick.Invoke();
        Assert.That(detail.activeSelf, Is.False,
            "The card and field entry must toggle the same detail state.");

        hud.SetInteractionEnabled(false);
        hud.ToggleOperatorDetail();
        Assert.That(detail.activeSelf, Is.False,
            "Paused or retry-confirmation interaction must reject field selection.");

        hud.SetInteractionEnabled(true);
        for (int index = 0; index < session.Rules.InitialLife; index++)
        {
            session.SpawnEnemyForTests();
            session.LeakForTests(index);
        }
        session.Tick();
        Assert.That(session.State.Outcome, Is.EqualTo(BattleOutcome.Defeat));

        hud.ToggleOperatorDetail();
        Assert.That(detail.activeSelf, Is.False,
            "A terminal battle must reject field selection.");
    }
    finally
    {
        Object.DestroyImmediate(root);
        foreach (GameObject created in Object.FindObjectsOfType<GameObject>())
            if (created.name.StartsWith("FieldSelection", StringComparison.Ordinal))
                Object.DestroyImmediate(created);
    }
}
```

Also change the existing `CardTileAndWestButtons_DeployPathfinderOnNextTick` assertion to:

```csharp
Assert.That(detailName.text, Is.EqualTo("干员：寻路者"));
```

- [ ] **Step 2: Run the named HUD test and verify RED**

Run `Bastion.Tests.PlayMode.MinimalCombatPlayModeTests.Hud_ToggleOperatorDetailSharesCardBehaviorAndHonorsGuards`.

Expected RED: compilation fails because `BattleHudPresenter.ToggleOperatorDetail()` is not public or does not exist. Do not change production code until this exact failure is recorded.

- [ ] **Step 3: Rename and expose the single guarded method**

In `BattleHudPresenter`, replace both listener references and the method name:

```csharp
private void OnEnable()
{
    if (IsConfigured)
    {
        cardButton.onClick.AddListener(ToggleOperatorDetail);
        retreatButton.onClick.AddListener(Retreat);
        closeDetailButton.onClick.AddListener(CloseDetail);
        dismissDetailButton.onClick.AddListener(CloseDetail);
    }
}

private void OnDisable()
{
    if (IsConfigured)
    {
        cardButton.onClick.RemoveListener(ToggleOperatorDetail);
        retreatButton.onClick.RemoveListener(Retreat);
        closeDetailButton.onClick.RemoveListener(CloseDetail);
        dismissDetailButton.onClick.RemoveListener(CloseDetail);
    }
}

public void ToggleOperatorDetail()
{
    if (!_interactionEnabled || _session == null ||
        _session.State.Outcome != BattleOutcome.Running)
        return;

    if (_detailOpen)
    {
        CloseDetail();
        return;
    }

    _detailOpen = true;
    RefreshDetailVisibility();
    BattleState state = _session.State;
    if (!state.Pathfinder.IsDeployed &&
        state.CommandPoints >= state.Pathfinder.NextDeploymentCost)
        _deploymentInput.BeginPlacement();
}
```

Keep the existing `SetInteractionEnabled(false)` behavior that closes details. In `Refresh()`, change only the name assignment:

```csharp
detailNameLabel.text = "干员：寻路者";
```

- [ ] **Step 4: Run focused HUD regression tests**

Run the new HUD test and `CardTileAndWestButtons_DeployPathfinderOnNextTick` serially.

Expected: both pass; field-style invocation and card invocation share state, and disabled/terminal states remain closed.

- [ ] **Step 5: Commit the HUD entry slice**

```powershell
git add -- Assets/Bastion/Runtime/Battle/BattleHudPresenter.cs Assets/Bastion/Tests/PlayMode/MinimalCombatPlayModeTests.cs
git diff --cached --check
git commit -m "feat: expose guarded operator details"
```

### Task 2: Clickable Pathfinder View Without Gameplay Physics

**Files:**
- Modify: `Assets/Bastion/Tests/PlayMode/MinimalCombatPlayModeTests.cs`
- Modify: `Assets/Bastion/Runtime/Enemies/PathfinderView.cs`

- [ ] **Step 1: Add the RED view selection test**

Add this test beside the existing `PathfinderView` tests:

```csharp
[Test]
public void PathfinderView_ClickSelectionUsesOneTriggerAndLeftButtonOnly()
{
    var state = new PathfinderRuntimeState(8);
    state.Deploy(new GridCoord(3, 2), GridDirection.West, 0, 8, 12);
    GameObject root = new GameObject("ClickablePathfinderView");
    new GameObject("VisualRoot").transform.SetParent(root.transform, false);
    PathfinderView view = root.AddComponent<PathfinderView>();
    EventSystem eventSystem = new GameObject("PathfinderClickEventSystem")
        .AddComponent<EventSystem>();
    int selectedCount = 0;

    try
    {
        view.Bind(state, 0.2f, () => selectedCount++);
        view.Bind(state, 0.2f, () => selectedCount++);

        BoxCollider[] colliders = root.GetComponents<BoxCollider>();
        Assert.That(colliders, Has.Length.EqualTo(1));
        Assert.That(colliders[0].isTrigger, Is.True);
        Assert.That(colliders[0].center, Is.EqualTo(new Vector3(0f, 0.75f, 0f)));
        Assert.That(colliders[0].size, Is.EqualTo(new Vector3(1.1f, 1.5f, 1.1f)));

        view.OnPointerClick(new PointerEventData(eventSystem)
            { button = PointerEventData.InputButton.Right });
        Assert.That(selectedCount, Is.Zero);

        view.OnPointerClick(new PointerEventData(eventSystem)
            { button = PointerEventData.InputButton.Left });
        Assert.That(selectedCount, Is.EqualTo(1));

        view.Bind(state, 0.2f);
        Assert.DoesNotThrow(() => view.OnPointerClick(new PointerEventData(eventSystem)
            { button = PointerEventData.InputButton.Left }));
        Assert.That(selectedCount, Is.EqualTo(1),
            "An unbound View click must be a safe no-op.");
    }
    finally
    {
        Object.DestroyImmediate(root);
        Object.DestroyImmediate(eventSystem.gameObject);
    }
}
```

- [ ] **Step 2: Run the view test and verify RED**

Run `Bastion.Tests.PlayMode.MinimalCombatPlayModeTests.PathfinderView_ClickSelectionUsesOneTriggerAndLeftButtonOnly`.

Expected RED: compilation fails because the three-argument `Bind` overload and `OnPointerClick` do not exist. This proves the test is exercising the missing click contract rather than an already-working path.

- [ ] **Step 3: Implement pointer handling and the trigger selection area**

Add `using UnityEngine.EventSystems;`, implement `IPointerClickHandler`, and add these members to `PathfinderView`:

```csharp
public sealed class PathfinderView : MonoBehaviour, IPointerClickHandler
{
    private static readonly Vector3 SelectionCenter = new Vector3(0f, 0.75f, 0f);
    private static readonly Vector3 SelectionSize = new Vector3(1.1f, 1.5f, 1.1f);

    private Action _onSelected;
    private BoxCollider _selectionCollider;
```

Replace the current `Bind` signature and add the two focused methods:

```csharp
public void Bind(PathfinderRuntimeState state, float worldY, Action onSelected = null)
{
    _state = state ?? throw new ArgumentNullException(nameof(state));
    if (float.IsNaN(worldY) || float.IsInfinity(worldY))
        throw new ArgumentOutOfRangeException(nameof(worldY));

    RestoreAuthoredPose();
    _worldY = worldY;
    _onSelected = onSelected;
    EnsureSelectionCollider();
    _visualRoot = transform.Find("VisualRoot");
    if (_visualRoot != null)
        _authoredVisualLocalPosition = _visualRoot.localPosition;
    Refresh();
}

public void OnPointerClick(PointerEventData eventData)
{
    if (eventData == null || eventData.button != PointerEventData.InputButton.Left)
        return;

    _onSelected?.Invoke();
}

private void EnsureSelectionCollider()
{
    if (_selectionCollider == null)
        _selectionCollider = GetComponent<BoxCollider>();
    if (_selectionCollider == null)
        _selectionCollider = gameObject.AddComponent<BoxCollider>();

    _selectionCollider.isTrigger = true;
    _selectionCollider.center = SelectionCenter;
    _selectionCollider.size = SelectionSize;
}
```

Do not add a Rigidbody, do not use `OnMouseDown`, and do not move any Transform in the click method. Keep `Refresh`, `PlayAttack`, `Update`, `LateUpdate`, and `RestoreAuthoredPose` behavior unchanged.

- [ ] **Step 4: Run view and visual-feedback regression tests**

Run:

- `PathfinderView_ClickSelectionUsesOneTriggerAndLeftButtonOnly`
- `PathfinderView_RefreshesGridCenterAndCardinalRotation`
- `PathfinderView_PlayAttackMovesVisualRootAndRestoresAuthoredPose`

Expected: all pass; repeated binding leaves one trigger, cardinal root synchronization is unchanged, and attack feedback still moves only `VisualRoot`.

- [ ] **Step 5: Commit the View slice**

```powershell
git add -- Assets/Bastion/Runtime/Enemies/PathfinderView.cs Assets/Bastion/Tests/PlayMode/MinimalCombatPlayModeTests.cs
git diff --cached --check
git commit -m "feat: make deployed pathfinder selectable"
```

### Task 3: Installer Wiring Across Retreat And Redeployment

**Files:**
- Modify: `Assets/Bastion/Tests/PlayMode/MinimalCombatPlayModeTests.cs`
- Modify: `Assets/Bastion/Runtime/Enemies/BattlePrototypeInstaller.cs`

- [ ] **Step 1: Extend the lifecycle test to produce a wiring RED**

In `Installer_SyncPathfinderViewMatchesDeploymentLifecycle`, create an EventSystem under `fixtureRoot`:

```csharp
EventSystem eventSystem = new GameObject("InstallerSelectionEventSystem")
    .AddComponent<EventSystem>();
eventSystem.transform.SetParent(fixtureRoot.transform);
```

After the first deployment and `SyncPathfinderView`, add:

```csharp
PathfinderView firstView = agentRoot.GetComponentInChildren<PathfinderView>();
Assert.That(firstView, Is.Not.Null);
var fieldClick = new PointerEventData(eventSystem)
    { button = PointerEventData.InputButton.Left };

firstView.OnPointerClick(fieldClick);
Assert.That(operatorDetail.activeSelf, Is.True,
    "Installer must bind a spawned View to the HUD detail entry.");
firstView.OnPointerClick(fieldClick);
Assert.That(operatorDetail.activeSelf, Is.False);
```

Keep the existing retreat assertions. After the destruction frame, add:

```csharp
Assert.That(firstView == null, Is.True,
    "Retreat must remove the old collider and callback with the old View.");
```

After redeployment and the final child-count assertion, add:

```csharp
PathfinderView secondView = agentRoot.GetComponentInChildren<PathfinderView>();
Assert.That(secondView, Is.Not.Null);
Assert.That(secondView, Is.Not.SameAs(firstView));

secondView.OnPointerClick(fieldClick);
Assert.That(operatorDetail.activeSelf, Is.True,
    "The redeployed View must receive a fresh selection callback.");
```

- [ ] **Step 2: Run the lifecycle test and verify RED**

Run `Bastion.Tests.PlayMode.MinimalCombatPlayModeTests.Installer_SyncPathfinderViewMatchesDeploymentLifecycle`.

Expected RED: the first field click leaves `operatorDetail.activeSelf` false because the Installer currently binds only state and world Y, not the HUD callback.

- [ ] **Step 3: Bind the View directly to the shared HUD method**

Change only the creation branch in `SyncPathfinderView()`:

```csharp
if (_pathfinderView == null)
{
    GameObject pathfinder = Instantiate(pathfinderPrefab, agentRoot);
    _pathfinderView = pathfinder.GetComponent<PathfinderView>() ??
        pathfinder.AddComponent<PathfinderView>();
    _pathfinderView.Bind(
        _session.State.Pathfinder,
        worldY,
        hud.ToggleOperatorDetail);
}
else
{
    _pathfinderView.Refresh();
}
```

Do not cache the callback outside the spawned View and do not add a static selection manager. Destroying the View must remain sufficient cleanup.

- [ ] **Step 4: Run installer lifecycle and disable regressions**

Run:

- `Installer_DoesNotCreatePathfinderViewBeforeDeployment`
- `Installer_SyncPathfinderViewMatchesDeploymentLifecycle`
- `Disable_RemovesUiListenersAndStopsInstallerTicks`

Expected: all pass; no View exists before deployment, both deployed generations are clickable, and disabling the Installer still removes runtime behavior cleanly.

- [ ] **Step 5: Commit Installer wiring**

```powershell
git add -- Assets/Bastion/Runtime/Enemies/BattlePrototypeInstaller.cs Assets/Bastion/Tests/PlayMode/MinimalCombatPlayModeTests.cs
git diff --cached --check
git commit -m "feat: wire field selection to battle hud"
```

### Task 4: Authored Camera And Chinese Label Contracts

**Files:**
- Modify: `Assets/Bastion/Tests/EditMode/Battle/BattlePrototypeBuilderTests.cs`
- Modify: `Assets/Bastion/Editor/Battle/BattlePrototypeBuilder.cs`
- Modify through Builder only: `Assets/Bastion/Scenes/BattlePrototype.unity`

- [ ] **Step 1: Add RED Builder assertions for idempotent 3D raycasting**

In `PopulateBattlePrototype_Twice_PreservesUniqueBattleHudContract`, immediately after the second population call, add:

```csharp
Assert.That(cameraObject.GetComponents<PhysicsRaycaster>(), Has.Length.EqualTo(1),
    "Two Builder runs must leave one 3D UI raycaster on the authored battle camera.");
```

In `BattlePrototypeScene_HasCompleteAuthoredCombatContract`, after the EventSystem assertion, add:

```csharp
Camera battleCamera = Object.FindObjectsOfType<Camera>()
    .Single(camera => camera.CompareTag("MainCamera") && camera.isActiveAndEnabled);
Assert.That(battleCamera.GetComponents<PhysicsRaycaster>(), Has.Length.EqualTo(1));
```

In `BattlePrototypeScene_UsesApprovedChineseHudAndProjectFont`, add:

```csharp
Assert.That(hud.Find("OperatorDetail/Body/Name").GetComponent<Text>().text,
    Is.EqualTo("干员：寻路者"));
```

- [ ] **Step 2: Run the Builder fixture and verify RED**

Run `Bastion.Tests.EditMode.Battle.BattlePrototypeBuilderTests`.

Expected RED: the double-population and authored-scene tests report zero `PhysicsRaycaster` components, and the detail name is currently `寻路者`.

- [ ] **Step 3: Author one camera raycaster and the exact name**

After `Camera battleCamera = battleCameras[0];` in `PopulateBattlePrototype`, add:

```csharp
if (battleCamera.GetComponent<PhysicsRaycaster>() == null)
    battleCamera.gameObject.AddComponent<PhysicsRaycaster>();
```

In `CreateOperatorDetail`, change the body name creation to:

```csharp
Text name = CreateText("Name", body, "干员：寻路者", new Vector2(112f, -32f));
name.fontSize = 24;
```

Do not create another EventSystem, GraphicRaycaster, camera, panel, or floating world-space UI.

- [ ] **Step 4: Recompile and rebuild the authored scene twice**

Wait for `GET /compile/status` to report a successful finished compilation. Dry-run `editor_execute_menu` once with:

```json
{"menuPath":"Bastion/Battle/Rebuild Movement Prototype"}
```

Then execute that same menu command twice, waiting for each call and any import work to finish before the next. The Builder is the only authorized writer of `Assets/Bastion/Scenes/BattlePrototype.unity`.

- [ ] **Step 5: Run the full Builder fixture again**

Expected: every Builder test passes; the active MainCamera has exactly one `PhysicsRaycaster`, the scene has one EventSystem, and the name uses the bundled Chinese font with exact text `干员：寻路者`.

- [ ] **Step 6: Commit Builder, contract tests, and generated scene**

```powershell
git add -- Assets/Bastion/Editor/Battle/BattlePrototypeBuilder.cs Assets/Bastion/Tests/EditMode/Battle/BattlePrototypeBuilderTests.cs Assets/Bastion/Scenes/BattlePrototype.unity
git diff --cached --name-only
git diff --cached --check
git commit -m "feat: author battlefield operator selection"
```

The staged-name list must contain exactly those three paths. It must not include `.superpowers/`, project settings, packages, screenshots, tutorial deletions, or any user-owned dirty file.

### Task 5: Full Verification, Runtime Click Smoke, And Phase 2E Evidence

**Files:**
- Modify: `docs/progress/2026-08-05-phase-2e-pause-speed-retry.md`
- Modify a Task 1-4 file only if a reproduced regression requires a focused test and repair

- [ ] **Step 1: Verify compilation and scene health**

Read `GET /compile/status`, then run UnitySkills `debug_check_compilation`, `debug_get_errors`, `scene_validate`, and `project_validate` using dry-run-first parameter validation.

Expected: zero compile errors, exceptions, asserts, missing scripts, and missing serialized references. The battle scene contains one active MainCamera with one `PhysicsRaycaster`, one EventSystem, one Canvas, one Installer, and no pre-deployed Pathfinder View.

- [ ] **Step 2: Run fresh full suites serially**

Run full EditMode with `test_run`, poll `test_get_result` to a terminal state, and only then run full PlayMode and poll it.

Expected: every discovered test passes; failed, skipped, inconclusive, and other counts are all zero. Record both fresh job IDs and all counts for the progress record. Do not reuse the earlier 333/333 and 46/46 Phase 2E evidence.

- [ ] **Step 3: Perform the authored runtime click smoke**

Open `Bootstrap`, clear the Console, and enter Play Mode. Perform this exact sequence in the Game view:

1. Click the lower-right Pathfinder card, deploy the Pathfinder, and wait until its visible model appears.
2. Close the lower-left detail panel, then click the visible Pathfinder body; confirm the same panel opens and reads `干员：寻路者`.
3. Click the visible Pathfinder again; confirm the panel closes.
4. Open the detail from the field, pause the battle, and confirm the panel closes. Click the Pathfinder while paused and confirm it stays closed.
5. Resume, open the field detail, retreat through the panel, and confirm the old model and click target disappear.
6. Accumulate enough deployment points, redeploy, and confirm the new visible model opens the same detail panel.
7. Reach or force a legal victory/defeat through existing test controls; confirm a terminal battle cannot reopen the detail.

Exit Play Mode and inspect the complete Console history. Expected: no unexpected error, exception, assert, click-through, duplicate EventSystem, or physics warning. Confirm that clicking never changes the deployment cell, root position, facing, enemy movement, or attack feedback.

- [ ] **Step 4: Request a focused code review before claiming completion**

Use `requesting-code-review` against the range `3f61c7c..HEAD`. Review specifically for:

- duplicated listener registration or callbacks surviving destroyed Views;
- non-left clicks or null callbacks causing behavior;
- details reopening while `_interactionEnabled` is false or outcome is terminal;
- duplicate camera raycasters after two Builder runs;
- any Rigidbody/force/root-Transform mutation;
- accidental changes to enemy feedback or indexed `MaterialPropertyBlock` handling.

Reproduce every valid finding with a RED regression test, repair only the affected slice, rerun focused plus full suites, and commit the repair separately.

- [ ] **Step 5: Append factual follow-up evidence to the existing Phase 2E review**

Append one section named `## Field Operator Selection Follow-up` to `docs/progress/2026-08-05-phase-2e-pause-speed-retry.md`. It must state:

- player-visible result: field and card toggle the same lower-left panel with `干员：寻路者`;
- beginner principle: Collider is only an invisible click area, PhysicsRaycaster turns the camera click into an EventSystem event, callback keeps View and HUD decoupled;
- control flow: `PhysicsRaycaster -> PathfinderView.OnPointerClick -> Installer callback -> BattleHudPresenter.ToggleOperatorDetail`;
- safety boundary: this is presentation state, not a `BattleSession` command, and no gameplay Transform moves;
- fresh compile, EditMode, PlayMode, and runtime-smoke evidence with the actual observed job IDs/counts and Console result;
- one honest trade-off: a runtime-created prototype collider is sufficient for one operator; a generalized selection system is intentionally absent until another selectable unit exists;
- owner review status remains part of the single Phase 2E module review rather than opening a duplicate teaching round.

Do not invent bugs, timing numbers, job IDs, interview claims, or owner understanding. Record only observed evidence.

- [ ] **Step 6: Run final repository checks**

```powershell
git diff --check 3f61c7c...HEAD
git diff --stat 3f61c7c...HEAD
git status --short
git log --oneline 3f61c7c..HEAD
```

Inspect all changed code. Search the branch diff for `Rigidbody`, `AddForce`, `transform.position` inside click handling, `SetPropertyBlock(null)`, and edits to `EnemyView`; each must be absent from this increment except pre-existing unchanged context.

- [ ] **Step 7: Commit only the evidence update**

```powershell
git add -- docs/progress/2026-08-05-phase-2e-pause-speed-retry.md
git diff --cached --check
git commit -m "docs: record field selection verification"
```

- [ ] **Step 8: Complete verification discipline and stop locally**

Use `verification-before-completion` before reporting success. Return the branch, ordered commit hashes, fresh compile/test job IDs and counts, runtime click-smoke result, review findings, remaining user-owned dirty files, and the exact progress document section. Do not push, merge, rebase, or start a new gameplay increment.

## Completion Conditions

Implementation is complete only when every approved acceptance check has fresh evidence: visible body clicks toggle the existing detail, exact Chinese name is shown, card and field share one method, pause/retry/terminal states reject selection, retreat and redeployment replace the click target, Builder remains idempotent, gameplay and visual transforms remain unchanged, full suites pass, runtime smoke is clean, and the existing Phase 2E review contains the factual follow-up.
