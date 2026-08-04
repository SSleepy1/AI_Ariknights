# Battle HUD And Facing

## Progressive Review Status

- Status: `Complete` - 四轮渐进互动复盘于 2026-08-05 完成。
- Round 1 - behavior and principles: `Complete`。理解 HUD 右上锚点会让状态栏稳定跟随屏幕边缘；理解 Entry / Goal 必须同时保留“直立”和“朝右”两个旋转，敌人只旋转 `VisualRoot`。
- Round 2 - Bastion implementation and key code: `Complete`。理解 `BattlePrototypeBuilder` 在编辑阶段生成并连接场景，`BattleState` 保存真实生命值，`BattleHudPresenter` 只读取状态并更新 Text。
- Round 3 - real bugs, evidence, and trade-offs: `Complete`。复盘了路线标记因覆盖 X pitch 而平躺，以及测试用固定时长猜测动画完成而偶发失败；用户正确说明等待真实完成状态比增加固定等待更准确、也更节省时间。
- Round 4 - teach-back and career evidence: `Complete`。用户能够复述 Builder、BattleState 和 BattleHudPresenter 的主要职责；已校准 Builder 不会记录当前 Inspector 数值，也不在游戏初始化时临时搭场景，而是按代码和源资产生成并保存场景。
- Final consolidated owner-facing review: `Complete` - 2026-08-05 在四轮互动之后单独交付。
- Topics to revisit: HUD 与广义 UI 的区别；Builder 生成结果与 Inspector 临时调整的区别；Prefab authoring 与硬编码布局的适用边界；旋转组合；基于状态并带超时的异步测试等待。

## Player-Visible Result

战斗画面的生命值与敌人进度现在集中在右上角战术状态条中：`LIFE` 显示剩余生命，`ENEMIES` 显示已结算敌人数与总数。Pathfinder 卡牌保留原来的屏幕位置，胜负文字仍居中。Entry、Goal 和 Drifter 可见模型朝右，同时敌人仍沿原路径移动，受击时会后坐并闪白，最终可以正常到达 `VICTORY` 或 `DEFEAT`。

## Principle Walkthrough

- Input data: `BattleState.Life` 保存真实剩余生命，`BattleState.SettledEnemyCount` 与 `BattleRules.EnemyCount` 定义敌人进度；Builder 代码和源 Prefab / ArtReview 场景定义静态布局与朝向。
- State changes: 战斗域修改生命、敌人结算和胜负；HUD 不修改这些状态，只把它们显示为 Text。
- Step-by-step mechanism: Builder 在编辑阶段生成场景并序列化引用；运行时 Installer 绑定 BattleSession；`BattleHudPresenter` 读取 BattleState 并刷新 LIFE / ENEMIES；Entry / Goal 使用直立加右转的组合旋转，敌人的 `VisualRoot` 保存可见朝向。
- Beginner concepts: HUD 是游戏进行中持续叠加在屏幕上的关键信息界面；Anchor 是 UI 偏移量所参照的父级位置；Builder 是生成场景的编辑器工具，不是游戏打包器或场景录制器。
- Common misconception: 在生成后的 `BattlePrototype` 中手工摆好 UI 再点击 Rebuild，不会让 Builder 自动记住数值；Rebuild 会按照 Builder 和源资产重新生成其管理的对象。

## Engineering Story

- Architecture boundary: `BattleHudPresenter` 只读取既有 `BattleState` / `BattleRules` 并更新旧版 UGUI `Text`；Builder 负责可重复生成场景布局；战斗规则、伤害、移动、阻挡和结算没有改动。
- One meaningful trade-off: `HUD` 从居中的小矩形改为铺满 Canvas 后，旧坐标系发生变化。`StatusBar` 独立锚定右上角，而 Card 改用 Canvas 中心锚点并重新计算 offset，换取稳定的边缘布局，同时保留 Card 的实际屏幕位置。
- Why this scope fit the internship portfolio goal: 玩家一眼能读懂战斗状态，代码又展示了 UI authoring、序列化引用、运行时展示与纯战斗域之间的清晰边界，范围足够小，能完整验证和讲清楚。

敌人可以通俗地理解为两层：outer enemy root 是地图上的“定位钉”，持续记录敌人在路径上的真实位置；`VisualRoot` 是挂在定位钉里的可见模型。朝向、后坐和白闪只作用于 `VisualRoot`，所以视觉反馈不会把真实路径位置推走，恢复时也不会丢失已批准的朝向。

## Key Code Reading

```csharp
if (_visualRoot != null)
{
    _visualRoot.localPosition = _damageElapsed <= halfDuration
        ? Vector3.Lerp(_damageStartLocalPosition, _damagePeakLocalPosition,
            _damageElapsed / halfDuration)
        : Vector3.Lerp(_damagePeakLocalPosition, _authoredVisualLocalPosition,
            (_damageElapsed - halfDuration) / halfDuration);
}

for (int index = 0; index < _rendererSlots.Count; index++)
{
    RendererSlotState slot = _rendererSlots[index];
    Color color = _damageElapsed <= halfDuration
        ? Color.Lerp(slot.RestartColor, Color.white, _damageElapsed / halfDuration)
        : Color.Lerp(Color.white, slot.OriginalColor,
            (_damageElapsed - halfDuration) / halfDuration);
    slot.ApplyColor(color);
}
```

这里的约束是：受击只移动 `_visualRoot.localPosition` 并修改 Renderer 的显示颜色，不写 outer root。`EnemyView.LateUpdate()` 仍只用领域坐标刷新 outer root，因此逻辑位置和视觉反馈不会争抢同一个 Transform。

## Real Bugs And Judgment

- Real bug 1: Entry / Goal 只被设置为 Y 轴右转 90 度，覆盖了让标记垂直于地面的 X pitch，玩家看到的结果是方向改变但模型平躺。修复改为绝对写入“右转 yaw x 直立 pitch”的组合旋转；EditMode 同时断言精确 rotation、垂直姿态以及重复生成两次后不累积旋转。
- Real bug 2: fresh full PlayMode 在材质属性块恢复断言上偶发失败，但同一测试三个 isolated job `adfb3727`、`cfbeff52`、`767df817` 均为 1/1 通过。原因不是生产 `EnemyView`，而是测试用固定 `0.14` 秒猜测 `MonoBehaviour.Update()` 已完成。修复改为等待 `view.IsDamagePlaying == false`，同时设置 realtime deadline；focused job `985a7ec1` 和随后 full PlayMode 均通过。
- Scored question: 为什么等待真实结束状态比把 `0.14` 秒增加到 `0.2` 秒更可靠？用户正确回答固定时长以后仍可能不足，而状态判断更准确，并能在提前完成时减少无效等待；最大超时负责防止真实故障造成测试挂死。

## 30-60 Second Interview Version

这次增量解决两个可读性问题：状态信息散在画面中间，且路线标记和敌人朝向不一致。我保留现有 UGUI 和战斗域，只让 Builder 生成右上角的两格状态条，并把 Card 换算到铺满 Canvas 后的等效位置。朝向方面，Entry/Goal 保留直立所需的 X pitch 再绝对设置右转 yaw；敌人只旋转 `VisualRoot`，outer root 继续表示真实路径坐标。权衡是继续使用小型、明确的 authored layout，而不引入 TMP 或通用 UI 框架。fresh 编译为 0 error，318 个 EditMode 和 35 个 PlayMode 全部通过；实机事件链部署 West 后观察到受击后坐并最终 `VICTORY`，控制台为 0 error。

## Owner Contribution Boundary

- AI-assisted implementation or tooling: AI 协助编写 Builder / HUD / 测试代码，运行 UnitySkills 验证，整理截图、证据和复盘材料。
- Owner decisions, code reading, debugging judgment, and verification: 用户提出 LIFE / ENEMIES 布局和 Entry / Goal 朝向问题，批准右上角战术状态栏与右转方向，参与 Unity 实机观察，并完成 Anchor、Builder、BattleState、Presenter、组合旋转和状态式测试等待的原理复盘。
- Claims the owner can honestly make in an interview: 用户可以说明自己主导可读性目标和验收判断，理解并能讲解生成式场景 authoring、战斗状态到 HUD 的单向数据流、逻辑根与 `VisualRoot` 分离，以及两个真实问题的原因和验证方式；实现过程包含 AI 辅助，不声称全部代码由个人独立编写。

## Resume Material

- 主导并验收 AI 辅助的 Unity 战斗 HUD 与朝向增量，将 LIFE / ENEMIES 整合到稳定锚定的右上状态栏，修复路线标记组合旋转与异步测试等待问题，并通过 318 项 EditMode、35 项 PlayMode 及完整 Victory 运行验证。

## Verification Evidence

- Compilation: `debug_force_recompile` 后 `2026-08-03T08:48:13.4511501Z` 完成，236 ms，0 errors / 0 warnings；`debug_get_errors` 为 0。
- Standalone Windows build: Not required；这是小型 authored UI / facing 增量，没有 build pipeline、package 或 Player 配置变更。
- EditMode: fresh full job `833ce459`，318/318 passed，0 failed / skipped / inconclusive。
- PlayMode: fresh full job `d152f179`，35/35 passed，0 failed / skipped / inconclusive。
- Runtime or standalone smoke test: 从 `Bootstrap.unity` 进入 authored `BattlePrototype`；暂停门控下精确调用 `Card.Button.onClick`、`DeploymentTileButton.Button.onClick`、`West.Button.onClick`，逐步确认 Tile、West 激活并生成 Pathfinder。敌人 `VisualRoot` 的 local Y 为 90 度，实际受击时 local position 从 `(0, 0, 0)` 变为 `(-0.007474621, 0, 0)`，随后恢复并继续沿路径结算；终局为 `VICTORY`、Life `2`、Enemies `5 / 5`。runtime capture 为 0 logs / warnings / errors / exceptions / asserts，退出 PlayMode 后 Console error 仍为 0。
- Visible artifact retained (video/screenshot/build/README): `Assets/Screenshots/battle-hud-and-facing.png`，实际文件 5760 x 3240（16:9，Unity capture 的 3x supersize），711,598 bytes；`Assets/Screenshots/battle-hud-and-facing.png.meta` 已由 Unity 导入生成。本地打开确认 PNG 非空，战场、Pathfinder、敌人和右上 HUD 可读；LIFE / ENEMIES 无裁切，StatusBar、Card 与 Outcome 区域无重叠，Entry / Goal / enemy 朝右，截图保留了敌人受击窗口。
- Authored scene health: `validate_scene` 为 0 errors / 0 warnings（4 条重复命名 Info），0 missing references，0 missing scripts，1 个启用的 EventSystem，1 个 BattleHudPresenter，scene 未 dirty。重复命名来自两格状态条的 Label / Value / Accent 与已有 Tile 名，不是损坏引用。

## Intentional Limits

本增量刻意不做 TMP 迁移、图标、字体、粒子、音频、暂停/倍速、CP、撤退/再部署、通用 HUD 框架、战斗规则重构和分辨率/帧率穷举矩阵。只保留一个 16:9 runtime artifact；小增量不重复做 Standalone build。

## Deferred Risks

None；本轮没有发现需要新增的具体延后风险。现有清单见 `docs/backlog/technical-risks.md`。

## Next Smallest Playable Increment

未选择，需用户另行批准。

## Final Consolidated Review

四轮渐进复盘完成后，于 2026-08-05 单独交付完整 owner-facing 模块复盘；该汇总只整合已讲解的行为、实现、真实问题、证据、取舍和求职材料，不引入新的机制或测验。
