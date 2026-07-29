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
