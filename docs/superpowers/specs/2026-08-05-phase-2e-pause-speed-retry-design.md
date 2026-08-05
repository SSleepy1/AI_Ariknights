# Phase 2E Pause, Speed, Retry, And Chinese HUD Design

日期：2026-08-05

状态：用户已批准交互与视觉方向，等待书面规格审阅

## 1. 目标

把当前战斗补成一条更完整、适合作品集演示的操作闭环：玩家可以在 1 倍和 2 倍之间切换，可以暂停后继续战斗，可以在战斗中经过二次确认重新挑战，也可以在胜利或失败后直接再次挑战。

本增量同时统一现有三块 HUD（战斗画面上持续显示的状态与操作界面）：

- 左上角：暂停、1 倍、2 倍。
- 右上角：中文生命与敌人进度。
- 右下角：紧凑的寻路者卡和共享部署点。

点击寻路者卡后，左侧临时展开简版当前干员详情。所有玩家可见文字改为中文，并使用随项目发布的中文字体，避免编辑器或 Windows 构建中出现方框或缺字。

本设计只借鉴《明日方舟》“紧凑卡栏、当前干员详情和战斗信息分区”的信息结构，不复制其颜色、字体、图标、面板轮廓、角色、术语、数值或具体屏幕布局。Bastion 继续使用原创的深炭色工业指挥界面、青色能源信息和暖橙色主要操作强调。

## 2. 初学者词汇

- **Tick（战斗逻辑步）**：Bastion 每秒固定执行 30 次战斗计算；每一次都会按既定顺序处理命令、敌人、攻击、移动和结算。
- **HUD（战斗信息界面）**：玩家在战斗画面上持续看到的生命、敌人、部署点、干员卡和控制按钮。
- **领域状态（domain state）**：真正决定战斗结果的数据，例如敌人的位置、生命、是否被阻挡、部署点和胜负；不能从画面上的文字或模型反推。
- **表现状态（presentation state）**：只影响玩家当前看到哪个面板或按钮是否高亮的数据，例如左侧详情是否打开、暂停确认框显示在哪一层。
- **unscaled time（不受战斗倍速影响的现实时间）**：Unity 每帧真实经过的时间。当前受击动画使用它，因此在暂停或 2 倍时仍能以可读的速度播放，但动画不能修改战斗结果。

## 3. 玩家可见结果

### 3.1 正常战斗

战斗默认以 1 倍开始。左上角显示暂停图标、`1倍` 和 `2倍`，当前倍速使用暖橙色实底。点击 `2倍` 后，战斗每秒处理约两倍数量的固定 Tick；UI 和受击反馈仍保持正常响应。

右上角显示中文 `生命` 和 `敌人`。右下角显示寻路者紧凑卡、下次费用和共享 `部署点`。卡片只占一张固定小卡的宽度；将来增加真实的第二名干员时可以向左扩展，但本阶段不实现多干员列表或通用卡牌系统。

点击寻路者卡会打开左侧简版详情：

- 名称：`寻路者`。
- 当前状态：`可部署`、`部署点不足` 或 `已部署`。
- `下次费用`。
- 关闭图标。
- 已部署时显示 `撤退` 命令。

卡片在战斗运行且普通输入启用时始终可以打开详情，即使当前部署点不足或寻路者已经部署；“不能部署”和“不能查看详情”是两件不同的事。未部署且费用足够时，点击卡片同时进入现有的地格与朝向选择；详情保持打开。点击同一张卡、关闭图标或战场空白区域会关闭详情，并取消尚未提交的部署选择。若部署命令已经提交给下一个 Tick，关闭详情不能撤销该命令。

### 3.2 暂停与继续

点击暂停图标后：

- 战斗 Tick 停止，敌人不移动、不会攻击或漏怪，寻路者不攻击，部署点不恢复，胜负不结算。
- 已经开始的受击闪白和模型后坐可以使用 unscaled time 自然恢复，因为它们只是画面反馈。
- 左侧干员详情自动关闭。
- 部署、撤退、地格、朝向和范围预览全部关闭并禁止输入。
- 全屏克制暗色遮罩拦截下层点击，中央只显示 `继续战斗` 和 `重新挑战`。

暂停不会改掉玩家之前选择的倍速。若暂停前是 2 倍，点击 `继续战斗` 后仍是 2 倍。进入暂停时清空尚未组成完整 Tick 的累计时间，恢复后不会补算暂停期间或暂停前剩余的一小段时间。

### 3.3 战斗中重新挑战

从暂停菜单点击 `重新挑战` 后不立即执行，而是进入二次确认：

- 标题：`确认重新挑战？`
- 说明：`本次战斗进度将不会保留`
- 次要按钮：`返回`
- 明确按钮：`确认重新挑战`

点击 `返回` 只回到暂停菜单，战斗继续保持暂停。点击 `确认重新挑战` 才重载当前 `BattlePrototype` 场景。

### 3.4 胜利或失败后再次挑战

胜利或失败后使用统一结算面板显示 `任务完成` 或 `任务失败`、剩余生命和敌人进度。战斗已经结束，不再增加一次确认；点击 `再次挑战` 直接重载战斗。

进入结算状态时，控制 Presenter 会暂停 Runner，避免终局后的空 Tick 继续增加。这里不会把终局伪装成可恢复的暂停菜单；普通暂停面板保持隐藏，只有结算面板可以操作。

每次重新开始都必须得到全新的战斗：

- `BattleRunner.CurrentTick == 0`。
- 未暂停。
- 1 倍。
- 新的 `BattleSession` 和初始部署点。
- 没有旧敌人、旧寻路者 View、阻挡关系、待处理命令、范围预览、详情选择或确认框。

## 4. 范围锁定

### 4.1 验收检查

1. 所有玩家可见战斗文字为中文；项目内置中文字体在 Unity Editor 和目标 Windows 构建中均无方框、缺字、裁切或重叠。
2. 新战斗默认 1 倍；1 倍和 2 倍只改变 `BattleRunner` 驱动固定 Tick 的速度，不修改全局 `Time.timeScale`，当前倍速高亮与真实值一致。
3. 暂停期间 `BattleRunner.CurrentTick` 和 `BattleSession.State.CurrentTick` 均不前进；敌人、攻击、部署点和胜负不变，UI 仍能响应，恢复时保留暂停前倍速且不补算暂停时间。
4. 暂停会关闭寻路者详情、部署地格、四向按钮和范围预览；暂停遮罩下不能部署、撤退或选择朝向。
5. 战斗中重新挑战必须经过 `返回 / 确认重新挑战` 二次确认；确认后重开为 Tick 0、未暂停、1 倍且无旧战斗对象或关系。
6. 胜利与失败后的 `再次挑战` 都直接重开，并得到与第 5 条相同的干净初始状态。
7. 左上、右上、右下和左侧详情使用同一视觉语言，在 1920 x 1080 与 1280 x 720 下无互相遮挡；现有部署、撤退、阻挡、攻击、死亡、漏怪、胜负和反馈流程保持成立。

### 4.2 明确不做

- 0.5 倍按钮；现有 `BattleTimeScale.Tactical` 保留为底层能力，但不暴露给玩家。
- 音量、设置、退出关卡、主菜单或关卡选择。
- 键盘快捷键、手柄导航、长按确认或暂停动画。
- 多干员、动态卡牌列表、编队、头像资源或通用干员资料系统。
- 生命、攻击、防御、阻挡数、攻击范围详情、技能图标或技能说明；不显示假数据。
- 新的战斗规则、敌人、关卡、路线、波次或数值平衡。
- TextMeshPro 迁移、通用 UI 框架、对象池或新的场景管理框架。
- 复制《明日方舟》的素材、配色关系、图标、字体、面板或界面构图。

### 4.3 时间盒与冻结点

工程时间盒为 6 小时。完成中文字体与 HUD、暂停/倍速、两条重开路径、最小回归测试、一次 authored runtime smoke 和 Windows 中文显示检查后立即冻结功能。

若接近时间盒，先削减额外过渡动画、悬停效果、非验收分辨率适配和视觉微调，不削减输入隔离、重开清理、中文字体、核心自动化检查或完整玩家路径。若核心闭环到点仍未跑通，保留最后一个可运行状态并缩小实现方式，不能把未验证的重开生命周期标记为完成。

## 5. 视觉与布局

### 5.1 统一语言

- 深炭色近不透明面板，1 px 冷灰描边，直角或最多轻微倒角。
- 暖橙色只强调当前倍速、继续、撤退、再次挑战等主要操作。
- 青色只表示生命、部署点等能源或有效信息。
- 红橙色只用于会丢失当前进度的 `确认重新挑战`。
- 白色显示主要数值和名称，冷灰显示标签和说明。
- 不使用渐变、发光、大圆角、装饰卡片堆叠或品牌化图标。

按钮优先使用熟悉的图形：暂停、播放、重载、关闭和四向箭头；中文文字用于需要明确含义的命令。方向按钮由 `N / E / S / W` 改为 `↑ / → / ↓ / ←`，避免玩家必须理解英文缩写。

### 5.2 参考尺寸

继续使用 UGUI `CanvasScaler`、`Scale With Screen Size`、1920 x 1080 参考分辨率和 `0.5` 宽高匹配。

| 区域 | 锚点与参考尺寸 | 内容 |
|---|---|---|
| `BattleControls` | 左上，距左/上 24 px，约 `140 x 42` | 暂停、1 倍、2 倍 |
| `StatusBar` | 右上，距右/上 24 px，约 `396 x 84` | 生命、敌人 |
| `CommandDock` | 右下，距右/下 24 px，约 `264 x 128` | 一张寻路者小卡、共享部署点 |
| `OperatorDetail` | 左下，距左/下 24 px，约 `392 x 336` | 当前干员简版详情 |
| `DetailDismissLayer` | 全屏拉伸，默认隐藏 | 详情打开时接收战场空白点击 |
| `PauseOverlay` | 全屏拉伸 | 暗色遮罩和居中紧凑命令面板 |
| `OutcomePanel` | 居中，约 `480 x 300` | 结果、两个统计值、再次挑战 |

`OperatorDetail` 是临时面板，不与右下卡栏同时堆叠更多卡片。透明的 `DetailDismissLayer` 只在详情打开时启用，层级高于战场但低于详情、卡栏和部署按钮；因此点击空白处可以关闭详情，点击卡片或继续完成部署不会被它挡住。暂停与结算遮罩位于所有普通 HUD 和部署输入之上并接收射线，防止点击穿透。

### 5.3 中文字体

引入 Adobe 思源黑体 CN Medium：

- 字体：`Assets/Bastion/UI/Fonts/SourceHanSansCN-Medium.otf`
- 许可证：`Assets/Bastion/UI/Fonts/OFL.txt`
- 来源：`https://raw.githubusercontent.com/adobe-fonts/source-han-sans/release/SubsetOTF/CN/SourceHanSansCN-Medium.otf`
- 许可：SIL Open Font License 1.1

Builder 从固定项目路径加载 `Font` 并赋给本场景全部玩家可见 `Text`。缺失字体时 Builder 必须明确失败，不能静默回退到不支持中文的 `LegacyRuntime.ttf`。本阶段继续使用 UGUI `Text`，不生成 TMP Font Asset。

## 6. 架构与职责

### 6.1 `BattleClock` 与 `BattleRunner`

`BattleClock` 继续是真正的暂停和战斗倍速来源。它公开只读的暂停状态和当前 `BattleTimeScale`，保留现有行为：

- `Normal` 为 1 倍。
- `Fast` 为 2 倍。
- 暂停时 `Advance()` 返回 0。
- 进入暂停时清空累计时间。

`BattleRunner` 继续使用 `Time.unscaledDeltaTime` 驱动 `BattleClock`，不读取或修改 `Time.timeScale`。它公开只读的 `IsPaused` 和当前倍速，供控制 Presenter 刷新高亮。

`BattleRunner.ResetForNewBattle()` 负责把持久 Runner 恢复为新的战斗时钟：Tick 0、未暂停、Normal。它不能创建第二个 Runner，也不能留下上一次战斗的 Tick 累计。它只服务于健康且已初始化的 Runner，不把本功能扩展成故障恢复系统。

### 6.2 `BattleHudPresenter`

`BattleHudPresenter` 继续只读取 `BattleSession` 并提交玩家命令：

- 刷新中文生命、敌人、部署点、下次费用和寻路者状态。
- 管理寻路者卡的选中表现和左侧简版详情。
- 战斗运行且普通输入启用时，卡片保持可查看；部署点不足或已经部署只改变状态样式和是否开始部署，不把详情入口设为不可点击。
- 未部署且费用足够时调用现有 `DeploymentInputController.BeginPlacement()`。
- 撤退按钮只调用 `BattleSession.TryQueueRetreat()`；不直接退款、删除模型或解除阻挡。
- 提供 `SetInteractionEnabled(bool)` 和关闭详情能力，让暂停控制器统一关闭普通战斗输入。

HUD 仍不能直接改生命、敌人、部署点、部署次数、阻挡或胜负。

旧的居中 `Outcome` 单行文字和 `outcomeLabel` 引用由新的结算面板替代，不能与 `OutcomePanel` 同时残留在场景中。

### 6.3 `DeploymentInputController`

增加明确的输入启用状态和公开取消方法：

- 禁用时立即隐藏地格按钮、四向按钮、高亮和范围预览。
- `BeginPlacement()`、方向悬停和方向选择在禁用时直接拒绝。
- 恢复战斗后不会自动重开暂停前的部署选择，玩家需要重新点击卡片。

遮罩负责拦住实际指针，Controller 的状态检查负责阻止代码调用或事件顺序造成的漏输入，两层共同保护暂停不变量。

### 6.4 `BattleControlPresenter`

新增一个职责单一的 Unity 表现组件，专门管理暂停、倍速、确认框和结算操作。它不计算战斗结果，也不拥有敌人或费用数据。

它绑定：

- 当前健康 `BattleRunner`。
- 当前 `BattleSession` 的只读结果。
- `BattleHudPresenter` 与 `DeploymentInputController` 的交互开关。
- 由 Installer 提供的重新挑战请求。

本地表现状态只需要：`Running`、`PauseMenu`、`RetryConfirmation`、`Outcome`。状态变化如下：

```text
Running --暂停--> PauseMenu --继续--> Running
PauseMenu --重新挑战--> RetryConfirmation --返回--> PauseMenu
RetryConfirmation --确认--> 重载 BattlePrototype
Running --领域胜利/失败--> Outcome --再次挑战--> 重载 BattlePrototype
```

从 `Running` 进入暂停或结算时，先禁止普通 HUD 与部署输入，再显示遮罩。恢复时先关闭遮罩，再重新允许输入，并保留 Runner 原来的倍速。

检测到领域胜利或失败时，只执行一次 `SetPaused(true)` 并进入 `Outcome`；之后只刷新结算文字，不重复切换状态或追加 Button listener。

### 6.5 `BattlePrototypeInstaller` 与重开生命周期

`BattlePrototypeInstaller` 仍负责组装本场战斗：创建新的 `BattleSession`，绑定两个 Presenter、输入和 View，并订阅唯一 Runner。

重新挑战由 Installer 接收一次性请求并按以下顺序执行：

1. 确认当前场景是可加载的 `BattlePrototype`，并防止重复请求。
2. 调用当前健康 Runner 的 `ResetForNewBattle()`。
3. 使用 `SceneManager.LoadScene(currentSceneName, LoadSceneMode.Single)` 重载场景。
4. 旧 Installer 在 `OnDisable()` 中解除 Tick、HUD、控制 Presenter 和输入绑定并销毁旧 View。
5. 新场景中的 Installer 创建全新的 `BattleSession` 并绑定同一个持久 Runner；若从 `BattlePrototype` 直接 Play，没有 Bootstrap，则场景内 Runner 随旧场景销毁，新 Installer 创建新的 Tick 0 Runner。

不在旧 Installer 中逐个手动清空并复用旧 Session、敌人字典、Pathfinder View 或阻挡关系。场景重载给出清晰的生命周期边界，减少漏清理状态。

## 7. 数据流

### 7.1 暂停与恢复

```text
暂停按钮
  -> BattleControlPresenter
  -> BattleRunner.SetPaused(true)
  -> BattleHudPresenter / DeploymentInputController 禁止输入
  -> 显示 PauseOverlay

继续战斗
  -> BattleRunner.SetPaused(false)
  -> 保留原 BattleTimeScale
  -> 关闭 PauseOverlay
  -> 恢复普通输入
```

### 7.2 倍速

```text
1倍或2倍按钮
  -> BattleControlPresenter
  -> BattleRunner.SetScale(Normal / Fast)
  -> BattleClock 按倍率累计 unscaledDeltaTime
  -> 仍以固定 30 Hz Tick 逐步调用 BattleSession.Tick()
```

倍速不会让一次 Tick 移动更远或造成更高伤害，只会让同样的 Tick 更快发生，因此同一组输入在不同倍速下得到相同的领域结果。

### 7.3 重新挑战

```text
暂停菜单确认重开 / 结算后再次挑战
  -> BattleControlPresenter 发出一次请求
  -> BattlePrototypeInstaller 验证并重置 Runner
  -> Single 模式重载 BattlePrototype
  -> 旧绑定清理
  -> 新 BattleSession + 新 Views + 新 HUD 初始状态
```

## 8. 错误处理与不变量

- 未绑定、未初始化或已 faulted 的 Runner 不执行控制或重开；沿用清晰的错误日志并禁用相应控制。
- 重开目标场景无法加载时，不重置当前 Runner；保留暂停/结算面板并记录错误。
- 第一次重开请求被接受后立即关闭按钮交互，快速连点不能触发两次场景加载。
- Presenter `OnDisable()` 必须移除全部 Button listener；Installer `OnDisable()` 必须解除 Runner Tick 和 Presenter 绑定。
- 暂停状态、倍速和确认框都不进入 `BattleState`；它们不能改变领域结算顺序。
- 暂停遮罩显示时，普通 HUD 与部署输入必须同时禁用；只依赖遮罩或只依赖按钮灰化都不够。
- 结算后普通战斗输入保持禁用，`再次挑战` 是唯一在本增量内提供的结算命令。
- Builder 连续执行两次必须产生同一套 UI 层级、字体引用、锚点和序列化绑定。
- `EnemyView` 受击动画仍只移动 `VisualRoot`；暂停、倍速和重开不改变敌人逻辑根节点的位置职责。
- indexed `MaterialPropertyBlock` 的保存与恢复规则保持不变；HUD 工作不得改动该反馈实现。

## 9. Builder 契约

`BattlePrototypeBuilder` 仍是生成战斗场景的唯一编辑器来源。重建后必须：

- 创建且只创建一个 `BattleControls`、`StatusBar`、`CommandDock`、`OperatorDetail`、`DetailDismissLayer`、`PauseOverlay` 和 `OutcomePanel`，并移除旧的居中 `Outcome` 单行文字。
- 创建一个 `BattleHudPresenter` 和一个 `BattleControlPresenter`，并填满所有必需的序列化引用。
- 把所有玩家可见 `Text` 指向项目内的思源黑体。
- 使用中文标签和箭头方向图形。
- 初始隐藏 `OperatorDetail`、`DetailDismissLayer`、部署选择、暂停遮罩、确认框和结算面板。
- 保持 `EventSystem` 唯一。
- 保持场景重建幂等：连续执行两次不会增加重复 Listener、对象或旧版 HUD 残留。

## 10. 测试与验证

### 10.1 EditMode

- `BattleClock` 的 1 倍、2 倍、暂停不累计和恢复不补算继续成立，并验证公开状态与真实值一致。
- Runner 重开重置后为 Tick 0、未暂停、Normal，不保留旧累计时间。
- Builder 契约验证完整 UI 层级、唯一组件、序列化引用、中文字体、中文标签和初始激活状态。
- 1920 x 1080 与 1280 x 720 的参考矩形检查左上、右上、右下、详情、居中面板之间不重叠且不越出屏幕。

### 10.2 PlayMode

- 点击 2 倍后 Runner 为 Fast；暂停期间 Runner 和 Session Tick 均冻结；继续后仍为 Fast。
- 暂停会关闭详情、地格、四向按钮和范围预览，且卡片、撤退和方向输入无法提交命令。
- 战斗中点击重开先显示确认；返回不重开且保持暂停；确认只触发一次重开请求。
- 场景重载后只有一个健康 Runner、一个 Installer 和一个 Session 驱动链，初始为 Tick 0、未暂停、1 倍。
- 胜利与失败都显示中文结算面板，普通输入禁用，`再次挑战` 不经过确认并触发同一重开路径。
- 寻路者卡、左侧详情、部署、撤退、阻挡、攻击、伤害反馈和结果刷新保持工作。

### 10.3 Authored runtime smoke

从 `Bootstrap.unity` 启动一次完整验证：

1. 确认所有 HUD 中文清晰且初始为 1 倍。
2. 切到 2 倍，打开寻路者详情和部署选择。
3. 暂停并确认详情、地格、方向和范围全部关闭，敌人、攻击和部署点停止。
4. 打开重新挑战确认，点击返回，确认仍暂停；继续战斗并确认仍是 2 倍。
5. 再次暂停并确认重新挑战，确认新战斗回到 Tick 0、未暂停、1 倍且没有旧对象。
6. 完成一次合法部署、阻挡、攻击、撤退和最终胜负。
7. 在结算面板点击 `再次挑战`，确认又得到干净的 Tick 0、1 倍战斗。

全过程 Console 不得出现 error、exception 或 assert。保留一张 16:9 截图或一段短视频，能够看到统一中文 HUD、暂停面板和结算再战入口。

### 10.4 Windows 字体检查

制作并启动目标 Windows 构建，至少检查：`生命`、`敌人`、`部署点`、`寻路者`、`战斗暂停`、`确认重新挑战`、`任务完成`、`任务失败` 和四向箭头。不得依赖开发电脑已安装的系统字体。

## 11. 最高风险与取舍

### 11.1 风险一：持久 Runner 带着旧时钟进入新场景

`GameBootstrap` 使用 `DontDestroyOnLoad` 保留 `BattleRunner`。如果只重载 `BattlePrototype`，Runner 的 Tick、暂停和倍速会继续存在，新 Session 会从旧 Runner 的时间线上运行。解决办法是在加载前走唯一 `ResetForNewBattle()`，并用 PlayMode 生命周期测试锁定 Tick 0、单 Runner 和单订阅链。

### 11.2 风险二：暂停遮罩下面仍能提交战斗命令

只让按钮变暗或只盖一层图片，都可能被代码调用、残留方向按钮或点击穿透绕过。解决办法是同时使用全屏射线遮罩、HUD 交互开关和 `DeploymentInputController` 内部拒绝，测试暂停期间部署与撤退状态不变。

### 11.3 主要取舍

重开选择完整场景重载，而不是在旧 Installer 内逐项清空并复用战斗对象。场景重载会有一次短暂加载，但当前原型场景很小；它换来更明确的 Session、View、阻挡、UI 和事件订阅生命周期，风险低于维护一份容易漏项的手动重置清单。

新增独立 `BattleControlPresenter`，而不是继续把所有逻辑塞进 `BattleHudPresenter`。这不是建立通用 UI 框架，而是把“读战斗状态的 HUD”和“暂停/倍速/重开的表现状态机”分开，便于用少量 PlayMode 测试覆盖最危险的生命周期。

## 12. 作品集与学习交付

模块完成后，按项目 P0 门禁完成四轮初学者复盘和一份完整汇总，至少覆盖：

- 为什么暂停的是 BattleClock/Tick，而不是 `Time.timeScale` 或整个 Unity。
- 为什么 2 倍改变 Tick 发生频率，却不改变单 Tick 伤害和移动距离。
- 为什么 HUD 只能读状态和提交命令，不能直接决定扣费、阻挡或胜负。
- 为什么持久 Runner 重开时必须显式复位，而新的 BattleSession 由场景生命周期创建。
- 至少两个真实 Bug 的现象、原因、修复和回归测试。
- 一段 30-60 秒面试说明、诚实参与边界、自动化证据、Windows 中文截图和短视频素材。

进度记录写入 `docs/progress/2026-08-05-phase-2e-pause-speed-retry.md`。书面记录不能代替与用户逐轮进行的原理讲解和最终完整模块复盘。
