# Phase 2M Rusher Spawn Groups — Harness Progress

## Status
- Tasks 1–6 and Sol's final visual/code review are complete locally; cost settlement remains pending.
- This handoff includes a bounded visual repair pass for the Rusher and one stale PlayMode assertion fix.

## Branch / commits
- Branch: `codex/phase-2m-rusher-spawn-groups`
- Plan base: `6511d36380f0c657288af3f2bab086a8dc7533d9`
- Commits:
  - `4d2506a` feat: define rusher spawn groups
  - `b4b800d` feat: schedule ordered spawn groups
  - `1e6be25` feat: resolve rusher charge impacts
  - `beadb2b` feat: present rusher combat pressure
  - `9983c33` fix: enforce rusher impact presentation contract
  - `deb6aca` feat: author enemy spawn groups
  - `64057e5` fix: secure phase 2m editor evidence
- Push authorized by the owner on 2026-08-18.

The review-pass changes are recorded in local commit `ada1201` and are limited to the Rusher presentation, its
regression coverage, the saved-asset Installer smoke fixture, and the stale multi-group PlayMode assertion.
Unrelated worktree changes remain untouched.

## Focused verification
- Compile: 0 errors / 0 warnings after the final test-script reimport.
- Full EditMode: 601/601 passed (job `92a9964a`).
- Full PlayMode: 122/128 passed, 6 skipped, 0 failed (job `e821e432`).
- EditMode green:
  - SpawnGroupAuthoringDataTests 17/17
  - WaveAuthoringDataTests 15/15
  - LevelDefinitionAssetTests 9/9
  - LevelDefinitionValidatorTests 27/27
  - LevelDefinitionCompilerTests 9/9
  - SpawnGroupScheduleTests 16/16
  - WaveRhythmTests 17/17
  - BattleSessionTests 27/27
  - EnemyMovementTests 46/46
  - RusherCombatTests 30/30
  - BattlePrototypeBuilderTests 29/29
  - BastionLevelEditorWindowTests 43/43 after the final screenshot/localization repair (job `7aca0fa4`)
  - Phase2MRusherScreenshotTests 2/2 (job `f385eb70`)
- PlayMode green:
  - RusherPresentationPlayModeTests 9/9
  - SpawnGroupAuthoringPlayModeTests 2/2
  - OverlappingWavePresentationPlayModeTests 8/8
  - EnemyMovementPlayModeTests 4/4
  - MinimalCombatPlayModeTests 28/29 passed, 1 skipped, 0 failed
  - LevelEditorSmallMapPlayModeTests 1/2 passed, 1 skipped, 0 failed (job `f3c6db59`)
- Phase 2M real Installer smoke: `SavedPhase2MAsset_RealInstallerRunsRusherImpactVerticalSlice` 1/1 (job `d6292e62`).

## Saved-asset chain
- `Assets/Bastion/Tests/Fixtures/Levels/Level_Phase2M_RusherGroups.asset`
- Test loads disk asset -> `ToData` -> `Validate` -> `CompileRules` and asserts ordered Drifter/Rusher groups.

## Scene safety
- `Assets/Bastion/Scenes/BattlePrototype.unity` SHA256 remains
  `C0D11DF53804378683D6C90D6B8E0F28C70DC87B0DFCA3A653062FCD429EF129`.
- No successful shared-scene Builder run.

## Visual review evidence
- `Assets/Screenshots/phase-2m-rusher-charge.png` and `phase-2m-rusher-impact.png` were recaptured through
  `Bastion/Capture Phase 2M Rusher Visual Review` and inspected natively at 1920x1080.
- The Rusher now uses a dark red armor accent distinct from the orange Pathfinder; the charge trail is a thin warm
  orange speed streak; the impact frame keeps both actors in view and shows a readable burst.
- `Assets/Screenshots/phase-2m-spawn-group-editor.png` was recaptured at 1920x1080 and inspected natively. It shows
  the real 8x4 Phase 2M asset in wave mode, with wave 2 / spawn group 2 selected, Rusher type, count 1, 1.0-second
  (30 Tick) interval and 1.0-second (30 Tick) group delay. Chinese text is complete, the empty issue state reads
  `暂无问题`, and no desktop or unrelated application content is present. Final SHA256:
  `9CE196A16321EC20CAB2904B26FD73EDC2833477872505FED23940B229FAD3BD`.

## Bugs and deviations found during final verification
- Production visual issue: the Rusher read as a bright orange copy of Pathfinder and its trail looked like a dark
  triangular slab. Fix: authored `MAT_RusherArmor`, restrained trail geometry/color, and a bounded impact camera/effect
  adjustment. Regression coverage is in `RusherPresentationPlayModeTests` and `Phase2MRusherScreenshotTests`.
- Test bug: `LevelEditorSmallMapPlayModeTests` accessed `WaveDefinition.SpawnIntervalTicks` for an authored
  multi-group wave. Fix: compare every saved/runtime spawn-group field instead of using the legacy single-group
  convenience property. The corrected class passes 1/2 with one expected scene-size skip.
- Test fixture cleanup bug: the saved-asset Installer test now parents all temporary runtime objects under its fixture
  roots and destroys both roots in teardown, preventing leaked objects between PlayMode tests.
- Evidence capture bug: the editor screenshot helper used `Graphics.CopyFromScreen` without proving that Unity and
  the target window owned foreground focus, so a background capture could save unrelated desktop pixels. Fix: poll
  the actual focus/application/panel-ready condition, refuse capture on the bounded deadline, and keep the deadline
  only as a failure guard. RED job `74abf938`; focused GREEN `b964c695`; editor class remains green in `7aca0fa4`.
- Localization bug: an empty UI Toolkit `ListView` rendered Unity's built-in English `List is empty`. Fix: hide the
  list when validation has no rows and show the explicit Chinese state `暂无问题`; RED job `8ab46333`, GREEN job
  `eb81bc88`, followed by the 43/43 class regression above.

## Remaining / omitted
- Windows standalone build and a successful shared-scene Builder run were intentionally omitted.
- Static checks after the smoke: active Bootstrap scene 0 errors/0 warnings, missing references 0, missing scripts 0,
  shader errors 0, and Console errors/warnings 0.
- The final editor evidence repair is recorded in local commit `64057e5`. Cost settlement remains pending; branch
  push was explicitly authorized by the owner.

## 渐进复盘台账
- 状态：完成；四轮渐进复盘和最终负责人复述均已完成。
- 第一轮（行为与原理）：已确认。负责人能说明地图资产保存出怪批次，运行时转换为新的 `BattleSession`，并指出 UI 不应依据自己的帧或外部影响生成敌人。
- 第二轮（Bastion 实现）：已确认。已覆盖 `.asset` 创建与 YAML 序列化、`LevelDefinitionAsset -> LevelDefinitionData -> BattleRules -> BattleSession`、UI Toolkit 关卡编辑器、`SerializedObject`/Undo、Prefab 合同和表现组件职责。
- 第三轮（真实 Bug、证据与取舍）：已确认。已覆盖接触 Tick 的 `89 -> 90` 蓄力边界、冲撞/攻击/死亡/移动顺序、真实资产链分层验证、静态 `LineRenderer` 表现及 indexed `MaterialPropertyBlock` 恢复。
- 第四轮（复述与求职证据）：已确认。负责人能从地图资产中的波次/批次 Tick 数据讲到突进者出生、蓄力、冲撞和结算后表现；已纠正为速度与伤害共享同一蓄力比例，而非用速度值直接计算伤害。
- 最终 consolidated owner-facing review：已于本轮发送，不增加新机制或评分题。
- 本模块评分问题：已超过原计划的 2 题上限；后续模块必须读取台账并严格限额，不再为同一机制重复出题。
- 已确认主题：出怪批次与运行时权威边界；资产到规则的转换；编辑器绘制和验证；Rusher 蓄力、冲撞、表现；Tick 内结算顺序；测试分层；Prefab 合同；暂停/倍速下的表现同步。
- 后续复习重点：记住冲撞伤害与移动速度共享 `ChargeTicks` 比例，但伤害不是直接由速度数值相乘得到。

## 实习与作品集复盘

### 玩家可见结果
- 关卡编辑器可以在同一波内配置多个有序出怪批次，并分别设置敌人类型、数量、同批间隔和批次间等待。
- 真实磁盘关卡资产可按 Tick 生成 Drifter 与 Rusher；Rusher 会随持续移动逐渐加速，并在阻挡接触后产生与蓄力相关的冲撞伤害。
- Rusher 使用独立暗红外观、暖橙拖尾、前倾和冲撞闪光；这些表现读取战斗结果，不参与伤害判定。

### 完整数据流
```text
LevelDefinitionAsset
-> LevelDefinitionData / LevelWaveData / LevelSpawnGroupData
-> LevelDefinitionValidator
-> LevelDefinitionCompiler / BattleRules
-> BattleSession 按 Tick 调度、蓄力、阻挡和结算
-> BattlePresentationResult
-> BattlePrototypeInstaller / EnemyView / RusherEffectView
```

### 架构边界与取舍
- 地图资产只保存静态创作数据；每次试玩创建新的 `BattleSession` 保存本局可变状态，避免重试继承旧波次、敌人、阻挡或待结算伤害。
- 阻挡和冲撞使用确定性的地图坐标与 Tick 顺序，不使用物理碰撞器决定战斗结果；代价是表现组件必须严格跟随领域状态，但暂停、倍速和自动测试能得到一致结果。
- Rusher 拖尾使用 Prefab 中预置的本地空间 `LineRenderer`，结构简单、引用可验证；它不是记录历史轨迹的真实 Trail，视觉丰富度有意受当前灰盒范围限制。

### 真实 Bug 与修复判断
1. 同 Tick 接触边界：Rusher 从 89 蓄力移动到阻挡点时，旧顺序可能先阻挡并按 89 计算 39 伤害。修复为先计算并提交本 Tick 的 `candidateCharge=90` 与速度，再建立阻挡，满蓄力伤害稳定为 40；`BlockEstablishedBySameTickMovement_UsesCandidateChargeForImpact` 保留为回归证据。
2. 玩家可见表现：初版 Rusher 像橙色 Pathfinder，拖尾呈深色三角块，敌人身份和速度压力不清晰。修复为暗红护甲、收窄暖橙拖尾并调整冲撞构图；对应 Prefab/表现测试和两张 1920x1080 截图保留证据。
3. 测试错误：旧 PlayMode 断言从多批次波次读取只适用于单批次的 `SpawnIntervalTicks`。修复为逐批比较类型、数量、间隔和等待，避免测试用旧结构误判新资产。

### 30-60 秒面试讲法
> 我参与设计和验收了一个 30 Hz 确定性战斗中的多批次出怪与突进敌人闭环。关卡编辑器把每波的敌人类型、数量、同批间隔和批次等待保存到 ScriptableObject 资产，运行时先验证并编译成 BattleRules，再由全新的 BattleSession 按 Tick 调度。Rusher 只在实际移动时积累 ChargeTicks，速度和冲撞伤害共享同一蓄力比例；接触阻挡时先提交本 Tick 的移动，再把伤害排到下一 Tick，保证撤退、死亡和暂停顺序可预测。模型前倾、拖尾和闪光只消费结算结果，不反向修改战斗数据。该闭环有完整 EditMode、PlayMode 和真实磁盘资产 Installer 测试。

### 负责人贡献边界
- AI/Harness 辅助：规格展开、代码实现、测试编写、Prefab/材质与编辑器 UI 制作、机械验证和证据整理。
- 负责人决策与验收：选择突进者持续加速且伤害随蓄力增长；决定不增加预警；确认批次等待语义；质疑碰撞器职责；发现初版模型和拖尾辨识度不足；逐步复述资产、Tick、结算和表现边界。
- 可诚实声明：能够解释并评审这套数据流、Tick 顺序、边界 Bug 和测试分层；不应声称所有实现代码均由本人独立手写。

### 简历候选表述
- 参与设计并验收 Unity 塔防的 30 Hz 多批次波次调度与蓄力冲撞敌人闭环，建立 ScriptableObject 关卡数据到确定性 BattleSession 的转换，并以 601 项 EditMode、122 项通过的 PlayMode 回归及真实资产链测试验证核心行为。

### 作品集证据
- `Assets/Screenshots/phase-2m-rusher-charge.png`
- `Assets/Screenshots/phase-2m-rusher-impact.png`
- `Assets/Screenshots/phase-2m-spawn-group-editor.png`：8x4 关卡、第 2 波第 2 批突进者的最终中文编辑器证据。

### 下一最小可玩增量
- 尚无已批准的 Phase 2N 规格。建议优先设计第二名可部署干员和多干员运行时底座，让已有多批次敌人产生新的玩家决策；在缺少对应玩家对策前，不继续单独堆叠第三种敌人。
