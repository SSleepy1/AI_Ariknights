# 阶段 1：基础工程进度记录

日期：2026-07-24

## 完成范围

阶段 1 已完成程序集边界、30 Hz 固定战斗时钟、网格坐标、四向方向、攻击范围、路径值对象、运行时 BattleRunner 和 Bootstrap 场景契约。BattleRunner 仅在 Tick 回调全部成功后提交已发布 Tick；`6131e07` 定义了多订阅者异常后的永久 fail-stop 行为，`0d481f5` 以 fault latch 实现该行为，使失败 Tick 不计入 CurrentTick，且外部重新启用组件也不能继续推进或发布。Bootstrap 可在 Domain Reload 清空静态和非序列化状态后重新登记持久根对象并恢复 BattleRunner 初始化。阶段提交从 `ee38cf2`（建立 Bastion 程序集边界）到 `0d481f5`（永久停止故障 BattleRunner），包含两端；阶段记录提交为 `00613b4`，提交范围说明更新为 `fa6008c`。

## 自动化验证

- Unity health：`2022.3.57f1c2`，UnitySkills 服务状态 `ok`。
- 编译状态：`success = true`，错误 `0`，警告 `0`。
- EditMode 全量测试：通过 `237/237`，失败 `0`。
- PlayMode 全量测试：通过 `12/12`，失败 `0`。
- BattleRunner PlayMode 相关测试：提交修复后重新运行，通过 `11/11`，失败 `0`。
- Bootstrap 运行捕获：持续 `5` 秒，`healthy = true`，运行错误 `0`，捕获结束后已退出 Play Mode。
- 场景确认：活动场景为 `Bootstrap`，路径为 `Assets/Bastion/Scenes/Bootstrap.unity`，场景未修改。
- 程序集边界：Core 与 Gameplay 未引用 `UnityEngine`，Core、Gameplay 和 EditMode Tests 未反向引用 `Bastion.Runtime`；asmdef 依赖保持 Core <- Gameplay <- Runtime，PlayMode Tests 可引用 Runtime。

## 已知限制

- 尚无敌人移动、部署和战斗表现。
- BattleRunner 当前只负责发出 Tick。
- 路径当前仅为数据模型，尚未驱动运行时移动。

## 下一阶段

下一阶段为阶段 1.5：投入 4-6 小时完成第一天低模视觉原型，用于尽早验证项目的 3D 网格塔防视觉方向；本记录不包含阶段 1.5 的实现。

## 实习复盘关闭记录

- **状态：**关闭。项目负责人（owner）于 2026-08-05 确认此前已完成复习，因此不重复进行四轮互动复盘；本节只持久化事实记录。
- **玩家/评审可见结果：**从 `Bootstrap` 进入时，项目有一个可运行的 30 Hz 战斗时钟和已定义的网格、方向、攻击范围及路径数据边界；这仍是基础工程，不包含敌人移动或战斗表现。
- **职责与数据流：**Core 与 Gameplay 是不依赖 `UnityEngine` 的规则和数据层；Runtime 是把这些规则接到 Unity 场景的层。Tick 是 `BattleRunner` 按 30 Hz 发出的一次固定推进，Tick 回调是 Runner 调用已登记步骤的动作，订阅者就是登记了该步骤的对象。全部订阅者成功后才写入 `CurrentTick`；`Bootstrap` 在 Domain Reload（Unity 重新载入脚本域，会清空静态和非序列化状态）后重新登记持久根并恢复 Runner 初始化。
- **关键取舍：**故障时选择永久 fail-stop（发现异常后停止该 Tick 并永久停止后续 Tick），而不是重新启用组件后继续；代价是必须重新建立运行环境，收益是后续逻辑不会在已知失败后继续推进，但异常前已执行订阅者造成的状态改变不会回滚。
- **真实问题/风险及处理：**多订阅者回调异常时，异常前的订阅者已经执行且其状态不会回滚；风险是仍写入 `CurrentTick` 或继续执行异常后的订阅者。`6131e07` 的测试定义该边界，`0d481f5` 用 fault latch（记录已故障、此后一直拒绝 Tick 的标记）保证失败 Tick 不写入 `CurrentTick`、异常后订阅者不再执行，并永久阻止后续 Tick。Domain Reload 会清空静态与非序列化状态，Bootstrap 因而重新登记持久根并恢复初始化；两项均由本记录的完成范围和对应提交说明留证。
- **30-60 秒面试说法：**“我参与了 Unity 塔防原型的基础运行边界梳理：把网格、路径等规则与 Unity Runtime 分开，使用 30 Hz Tick 作为战斗推进入口。Runner 只有在所有订阅者成功后才写入 Tick；若中途异常，先前已执行步骤不会回滚，但当前 Tick 不写入、后续订阅者不再执行，且 Runner 会永久停止后续 Tick。Bootstrap 还处理 Domain Reload 后的持久根恢复。这个阶段验证了工程和时钟基础，但没有把敌人移动或战斗功能说成已完成。”
- **AI/owner 真实贡献边界：**AI 辅助实现 Runner、Bootstrap、测试与记录初稿；项目负责人（owner）可事实性地说明其参与范围确认、Unity 验收和对 Tick、失败停止及运行时恢复边界的复习，不应声称未借助 AI 独立完成全部实现。
- **简历候选：**参与 Unity 塔防原型基础运行架构的范围确认与验收，梳理 30 Hz Tick、领域数据与 Runtime 边界，并验证异常时钟的 fail-stop 规则和 Bootstrap 恢复行为。
- **验证证据：**这是历史验证而非本次重新验证：本记录保存 Unity `2022.3.57f1c2`、编译 0 error/0 warning、EditMode `237/237`、PlayMode `12/12`、BattleRunner 相关 `11/11`，以及 5 秒 Bootstrap healthy 运行捕获和程序集边界检查。
- **限制和待复习点：**尚无敌人移动、部署或战斗表现；路径仍只是数据模型。待复习“Tick 只在全部回调成功后提交”与“Domain Reload 后静态状态为何需要恢复”。上方“下一阶段”仅为当时的历史计划；后续功能是否已另行实现，不构成本文对新模块的授权。
