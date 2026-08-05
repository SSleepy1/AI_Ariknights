# Phase 2E Field Operator Detail Selection Design

## 1. Goal

Extend the approved Phase 2E Chinese HUD so the deployed Pathfinder can be selected directly from the battlefield. Clicking the field character opens the same lower-left detail panel as the lower-right operator card. Clicking the character again closes the panel.

The detail panel must explicitly display the operator name as `干员：寻路者`.

## 2. Beginner Terms

- **Collider（碰撞盒）**：一个看不见的 3D 范围，用来判断鼠标是否点中了人物。本功能的碰撞盒只负责选择，不负责敌人阻挡或物理碰撞。
- **PhysicsRaycaster（3D 点击检测器）**：挂在战场相机上的 Unity 组件。它从鼠标位置向场景发出一条检测线，找到被点击的 3D 物体。
- **Pointer click（指针点击）**：Unity EventSystem 整理后的点击事件。它会遵守 UI 层级，避免暂停遮罩下面的人物仍然收到点击。
- **Callback（回调）**：人物 View 不直接控制 HUD，而是通知 Installer 提供的方法“我被点击了”。

## 3. Player Behavior

1. Pathfinder 未部署时，战场中没有可点击的 Pathfinder 对象。
2. Pathfinder 部署后，鼠标左键点击它会打开现有左下 `OperatorDetail`。
3. 详情框显示 `干员：寻路者`、当前部署状态和下次部署费用。
4. 再次点击 Pathfinder、点击右下同一张卡、点击关闭按钮或点击战场空白区域都会关闭详情。
5. 暂停、重开确认、胜利或失败结算期间，点击 Pathfinder 不会重新打开详情。
6. 撤退后 Pathfinder View 被销毁，因此原来的点击目标也随之消失；再次部署后新 View 获得新的点击目标。

## 4. Chosen Approach

Use the existing Unity EventSystem instead of `OnMouseDown()` or a screen-space button that follows the character.

- `BattlePrototypeBuilder` adds one `PhysicsRaycaster` to the authored battle camera.
- `PathfinderView` implements `IPointerClickHandler` and stores a selection callback supplied at runtime.
- `PathfinderView` ensures its root has one trigger `BoxCollider` sized as a forgiving prototype selection area around the visible character.
- `BattlePrototypeInstaller` binds the View click callback to the existing HUD detail toggle when it creates the Pathfinder View.
- `BattleHudPresenter` exposes one guarded `ToggleOperatorDetail()` entry used by both the card button and field selection.

This approach respects the pause/detail UI raycast order, keeps the existing lower-left panel as the single detail source, and avoids a second panel or a per-frame screen-position tracker.

## 5. Data And Control Flow

```text
Player click
  -> battle camera PhysicsRaycaster
  -> PathfinderView.OnPointerClick()
  -> Installer-bound callback
  -> BattleHudPresenter.ToggleOperatorDetail()
  -> existing OperatorDetail visibility and text refresh
```

The click does not enter `BattleSession` and does not queue a combat command. It changes only presentation state: whether the detail panel is open.

`BattleHudPresenter` remains the final guard. If normal battle interaction is disabled or the outcome is no longer Running, the callback returns without opening the panel. The raycast layer and the HUD state check therefore provide two independent protections against click-through.

## 6. Transform And Combat Safety

- The selection collider belongs to the Pathfinder root only as a hit target.
- It is a trigger and does not apply forces, move enemies, establish blocks, or feed coordinates into combat rules.
- Clicking never changes the Pathfinder root Transform.
- Attack feedback continues to move only `VisualRoot` and restores its authored local position.
- Enemy movement and damage feedback rules, including indexed `MaterialPropertyBlock` restoration, are unchanged.

## 7. UI Details

- Reuse the existing lower-left `OperatorDetail`; do not create a floating tooltip beside the character.
- Keep the approved panel dimensions, anchors, colors, font, close button, retreat button, and dismiss layer.
- Change the prominent name text to the exact Chinese value `干员：寻路者`.
- The card and field character share the same toggle method, so neither route can drift into different detail behavior.

## 8. Error And Lifecycle Handling

- Ignore non-left-button pointer clicks.
- If a View has no selection callback, clicking is a safe no-op.
- Ensure only one selection collider exists even if the View is rebound in a test or future lifecycle.
- Destroying or retreating the View removes the collider and callback with the GameObject.
- A missing authored `PhysicsRaycaster` is a Builder contract failure, not a silent runtime fallback.

## 9. Test Strategy

### EditMode

- Builder contract: the active battle camera has exactly one `PhysicsRaycaster` after two rebuilds.
- Builder contract: the detail name starts as `干员：寻路者` and still uses the bundled Chinese font.

### PlayMode

- `PathfinderView` creates one trigger selection collider and invokes its callback once for a left click.
- Right click and an unbound callback do nothing.
- Card click and field click use the same HUD toggle behavior: first click opens, second click closes.
- Disabled interaction and terminal outcomes reject field selection.
- Installer-created Pathfinder View receives the selection callback; retreat removes the clickable View and redeployment creates a new clickable View.

### Runtime Smoke

1. Load `Bootstrap`, deploy Pathfinder, and click the visible field character.
2. Confirm the lower-left panel opens and visibly reads `干员：寻路者`.
3. Click the character again and confirm the panel closes.
4. Pause and confirm clicking the character does not reopen the panel.
5. Confirm the Console contains no error, exception, or assert.

## 10. Intentional Limits

- No enemy selection, multiple-operator selection manager, hover outline, portrait replacement, real combat attributes, skills, floating world-space panel, keyboard selection, or controller navigation.
- No generalized selectable-unit interface until a second real selectable unit exists.
- No change to battle Tick order, deployment commands, blocking, attack targeting, movement, retreat, retry, or outcome rules.

## 11. Acceptance Checks

1. A deployed Pathfinder is reliably clickable at its visible body.
2. Field click and card click toggle the same lower-left detail panel.
3. The panel clearly shows `干员：寻路者`.
4. Pause and terminal states prevent field click from opening the panel.
5. Selection does not change combat state or any gameplay Transform.
6. Retreat and redeployment replace the clickable View cleanly.
7. Builder remains idempotent, affected automated suites pass, and a direct runtime click smoke produces no Console errors.
