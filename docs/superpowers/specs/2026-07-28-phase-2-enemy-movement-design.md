# 阶段 2A：单敌人路径移动闭环设计

## 目标

在独立的 `BattlePrototype.unity` 场景中，从 `Bootstrap.unity` 启动并自动进入演示战斗，生成一个 `Drifter`，由 30 Hz 固定步长模拟驱动它沿作者配置路径移动、在 Stop 节点等待、抵达目标后移除。

本阶段只建立敌人移动的最小可见闭环，不实现漏怪扣血、波次、阻挡、索敌、攻击、伤害、对象池或视觉插值。

## 场景职责

项目保持三个清晰的场景职责：

- `Bootstrap.unity`：应用启动、唯一全局服务和场景入口。
- `ArtReview.unity`：静态美术资产与导入验收。
- `BattlePrototype.unity`：敌人移动与后续战斗功能演示。

游戏从 Build Settings 索引 0 的 Bootstrap 启动。`GameBootstrap` 初始化唯一的 `BattleRunner`，将 `[AppRoot]` 设为 `DontDestroyOnLoad`，然后自动加载 `BattlePrototype`。后续前端完成后，启动目标可以改为 `Frontend`。

`BattlePrototype` 不创建第二个 `BattleRunner`。场景包含：

```text
[Environment]
[Battle]
  BattlePrototypeInstaller
[Enemies]
[Camera]
```

`BattlePrototypeInstaller` 负责一次性装配路径、逻辑敌人和 View，并连接已有的 `BattleRunner`。

## 领域与表现分离

敌人的战斗状态与 Unity 表现对象分离，数据只能从领域状态单向流向 View：

```text
BattleRunner Tick
        ↓
EnemyMovementSystem
        ↓
EnemyRuntimeState
        ↓
EnemyView
        ↓
Transform / 模型
```

`EnemyRuntimeState` 是普通 C# 对象，保存路径位置和移动状态。索敌、阻挡、到达目标等后续规则只读取领域状态，不读取 `Transform`。

`EnemyView` 是 `MonoBehaviour`，负责把逻辑二维位置转换为 Unity 世界坐标并显示 Drifter Prefab。第一版直接显示最新逻辑位置，不做插值。后续即使加入插值、悬浮或受击抖动，也不能反向改变领域位置。

## 运行时状态

单个敌人保存以下状态：

- `Position`：当前逻辑二维位置。
- `NextNodeIndex`：正在前往的路径节点。
- `MoveSpeed`：每模拟秒移动的距离。
- `State`：`Moving`、`Waiting` 或 `Reached`。
- `WaitRemaining`：Stop 节点剩余等待秒数。

最小状态转换：

```text
Moving ──到达 Stop──> Waiting
Waiting ──计时结束──> Moving
Moving ──到达终点──> Reached
```

本阶段不加入攻击、阻挡、眩晕、死亡或击退状态。

## 路径与移动规则

演示路径是一条容易观察的折线：

```text
入口 → 直行 → Stop → 转弯 → 直行 → 目标
```

每个 Tick 的可移动距离为：

```text
MoveSpeed * TickDuration
```

移动必须消费完整的 Tick 距离。若一次移动超过当前路径段的剩余距离，敌人先抵达节点，再使用剩余距离继续下一段；不能把多余距离丢弃。

抵达 Stop 节点时进入 `Waiting`，当前 Tick 剩余移动距离不再继续使用。后续 Tick 减少 `WaitRemaining`；等待结束后恢复 `Moving`。抵达最后一个 Move 节点后进入 `Reached`。

Runtime 观察到 `Reached` 后解除 Tick 连接并移除 View。本阶段不扣除关卡生命。

## 装配与生命周期

`BattlePrototypeInstaller` 启动时：

1. 获取已经初始化的唯一 `BattleRunner`。
2. 创建或读取演示 `BattlePath`。
3. 创建一个 Drifter 的 `EnemyRuntimeState`。
4. 实例化 `PFB_Enemy_Drifter` 并连接 `EnemyView`。
5. 将 `EnemyMovementSystem` 连接到 BattleRunner Tick。
6. 在敌人 Reached、Installer 禁用或场景卸载时解除连接并清理 View。

Installer 必须拒绝重复实例。缺失 Runner、Prefab 或非法路径时记录明确错误并停止演示，不允许后续 Tick 持续产生空引用异常。

## 测试

### EditMode

纯 C# 测试覆盖：

- 初始位置是第一个 Move 节点。
- 30 Hz 下移动速度正确。
- 一个 Tick 可以跨越多个短路径段。
- 到达 Stop 后进入 Waiting。
- 等待结束后继续 Moving。
- 到达最后节点后进入 Reached。
- 非法速度和非法依赖被拒绝。

测试直接传入 `TickDuration` 推进，不等待真实时间。

### PlayMode

Unity 接线测试覆盖：

- Bootstrap 自动加载 BattlePrototype。
- 场景中只有一个 BattleRunner。
- Drifter Prefab 成功生成且无 Missing Script。
- 运行后 Transform 发生移动。
- Stop 期间位置保持不变。
- Reached 后 View 被移除。
- 0.5x、1x、2x 的推进速度符合战斗时钟语义。

## 验收

从 Bootstrap 点击 Play 后，玩家应看到：

```text
Drifter 从入口出现
→ 沿折线路径移动
→ 在 Stop 点停留
→ 继续移动并转弯
→ 到达目标
→ 模型被移除
```

阶段完成还要求：

- Unity 编译 0 错误、0 警告。
- 全量 EditMode 与 PlayMode 测试无回归。
- 至少一次覆盖完整路径时长的 Play Mode 捕获无运行时异常。
- 新增一份阶段进度记录和一段 30-60 秒面试讲述。

## 学习重点

本阶段只重点学习：

- 为什么战斗状态与 View 分离。
- `Moving / Waiting / Reached` 状态机如何转换。
- 固定 Tick 如何把速度换算为每步移动距离。
- 为什么跨节点时不能丢弃剩余移动距离。

学习采用项目讲述、关键代码阅读、一道 Bug 判断和运行观察，不要求从零手写完整模块。
