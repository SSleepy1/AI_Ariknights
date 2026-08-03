# Phase 2B Minimal Combat

## Player-Visible Result

玩家现在可以点击 Pathfinder 卡牌、选择唯一部署格并确认四向朝向。及时向西部署后，Pathfinder 会阻挡最多两名 Drifter，攻击自身格与前方一格，并在五名敌人全部死亡后获胜；不部署时，第三名敌人漏过终点后生命归零并失败。HUD 显示生命、已结算敌人数和胜负结果。

## Engineering Story

- **Architecture boundary:** `BattleRules -> BattleSession -> BattleState` 保存战斗真值，Unity Installer、输入、HUD 和 Views 只提交命令或读取状态。
- **One meaningful trade-off:** 使用组合而不是 `BattleSessionBase`。当前只有一个最小战斗流程，组合减少继承契约和未来扩展点，同时保留纯 C# 领域测试边界。
- **Why this scope fit the internship portfolio goal:** 一个启动后可操作、可胜可败的五敌人闭环，比继续扩展基础设施更直接展示 Unity 客户端状态管理、生命周期和自动化验证能力。

## Key Code Reading

`BattleSession.ResolveDeaths` 让领域层独占死亡结算，并保证死亡与漏怪只发生一次：

```csharp
private void ResolveDeaths()
{
    for (int index = 0; index < State.Enemies.Count; index++)
    {
        BattleEnemy enemy = State.Enemies[index];
        if (!enemy.IsAlive || enemy.HP > 0)
        {
            continue;
        }

        enemy.Settlement = EnemySettlementState.Dead;
        enemy.IsBlocked = false;
        State.SettledEnemyCount++;
        _tickResults.Add(BattlePresentationResult.EnemyDied(enemy.Sequence));
    }
}
```

View 删除或 HUD 更新都消费结算结果，不反向决定敌人是否死亡。

## Bug Judgment

- **Question:** 同一 Tick 内敌人 HP 降到 0 且已接近终点时，应同时产生死亡和漏怪吗？
- **Answer:** 不应。伤害与死亡结算先完成，后续移动只处理 `IsAlive` 的敌人。
- **Reason:** `Settlement` 是 `Alive / Dead / Leaked` 的唯一状态，先结算死亡可避免重复增加已结算数、重复扣生命或同时播放两种结果。

## 30-60 Second Interview Version

Phase 2B 把原来的单敌人移动原型扩展成一个最小可玩塔防闭环。战斗规则、波次、阻挡、索敌、伤害和胜负都在纯 C# `BattleSession` 中，以 30 Hz Tick 推进；Unity 层只负责卡牌与朝向输入、Prefab View 和 HUD。Pathfinder 最多阻挡两名敌人，优先攻击被阻挡目标，五名敌人最终互斥地死亡或漏怪。选择组合而不是基类，是因为当前只有一个会话实现，避免为未出现的模式增加抽象。最终全量 EditMode 317 项、PlayMode 31 项通过，运行时 capture 12.005 秒且 0 errors。

## Owner Contribution Boundary

- **AI-assisted implementation or tooling:** C# 功能实现、Editor Builder、自动化测试编写与执行、验证证据整理和复盘初稿。
- **Owner decisions and verification:** 批准 Phase 2B 范围与玩家可见结果，在 Unity 中验收战斗原型，并参与 `BattleSession` 关键代码阅读与 Bug 推理。
- **Honest interview boundary:** 可以说明自己参与了需求判断、效果验收和关键规则验证，并能够解释当前数据流与结算顺序；不能声称在没有 AI 辅助的情况下独立编写了全部实现。

## Resume Material

- 参与 Unity 塔防原型基础战斗模块的需求设计与验证，使用纯 C# `BattleSession` 按 30 Hz 固定顺序处理部署、阻挡、攻击、死亡、漏怪与胜负，并以 317 项 EditMode、31 项 PlayMode 测试验证最小可玩闭环。

## Learning Review Record

- **Status:** 2026-08-03 开始复盘，尚未完成。
- **Sequence:** Phase 2A 前置原理复盘已于 2026-08-03 完成；下一步从第 1 轮恢复本模块，系统讲部署、阻挡、索敌、伤害和胜负。
- **Understood:** 能正确根据 `ResolveDeaths -> AdvanceAliveUnblockedEnemies -> ResolveLeaks` 的顺序判断，同一敌人被击杀后不会在同一 Tick 再次漏怪。
- **Review topic:** 尚不能独立解释为什么死亡判断不应放在 `EnemyView` 或模型碰撞中。
- **Repeatable conclusion:** `BattleSession` 是修改战斗真值的裁判；`EnemyView` 可能被隐藏、销毁或播放动画，只负责显示结果，不能决定死亡。这样可以避免画面状态改坏规则，并让核心战斗脱离 Unity 场景进行测试。

## Verification Evidence

- **Commit range:** `f9a8615..9e3611c`，包含阶段 2B 设计提交 `2f4c9ee` 至场景装配提交 `9e3611c`。
- **Compilation:** Unity `2022.3.57f1c2`，fresh check 为 0 errors / 0 warnings。
- **Standalone Windows build:** Not required。本增量未修改构建、包或平台行为，完整 Editor runtime smoke 足以覆盖当前小增量风险。
- **EditMode:** job `9256de0f`，`317/317` passed，0 failed。
- **PlayMode and end-to-end smoke:** job `b5af4cc3`，`31/31` passed，0 failed；其中 authored-scene 测试先从 clean Bootstrap 验证及时向西部署胜利，再 fresh 加载 Bootstrap 验证不部署时生命归零并失败。
- **Supplementary runtime capture:** job `a144a8ec`，从当前启动场景观察 12.005 秒，healthy，0 errors，未提前停止，结束后 Editor 返回非 PlayMode。该 capture 不作为两局胜败断言的替代证据。
- **Visible artifact retained:** `Assets/Screenshots/phase-2b-minimal-combat.png`。该文件由 runtime capture 生成；当前代理无法视觉读取图片，因此未对具体画面内容作额外声明。
- **Builder idempotence:** 菜单 `Bastion/Battle/Rebuild Movement Prototype` 连续执行两次，最终 Builder 契约 `16/16` passed。
- **Repository check:** `git diff --check` passed。

## Intentional Limits

本阶段没有 CP、撤退、敌人攻击、Pathfinder HP、技能、多 Agent、关卡内容变化或生产级内容管线。伤害飘字与完整攻击动画也未加入。测试聚焦批准的正常胜败路径、关键结算不变量和可达生命周期风险，没有扩展数值极限、故障注入或 unsupported scale 矩阵。

## Deferred Risks

本增量没有产生需要新增到 [technical risks](../backlog/technical-risks.md) 的具体非阻塞 finding。现有 scope limits 不是已承诺功能的缺陷。

## Next Smallest Playable Increment

增加 Pathfinder 攻击挥击与 Drifter 受击反馈，让现有战斗结果在不改变领域规则的前提下更易读、更适合录制作品集视频。
