# Phase 2L：单路线波次编排 — 实施与验证记录

日期：2026-08-16
状态：Tasks 1-6 完成；Task 7（Sol 最终审查、共享场景验收、四轮复盘、成本结算）待 Sol。
分支：`codex/phase-2l-single-route-wave-authoring`
基线：`ec7d3feb12e473ef6cfba4874cf136bb83220a9a`

## 本地提交（按任务）

- `3b9f999` feat: persist authored level waves（Task 1）
- `e414d27` feat: resolve overlapping authored waves（Task 2）
- `c2124ac` feat: present authored wave rhythm（Task 3）
- `f3ebe2a` feat: author waves in bastion level editor（Task 4）
- `8184081` test: verify phase 2l saved wave vertical slice（Task 5）
- `fix: fit phase 2l editor issue panel`（Task 6 视觉修正，见下）
- `test: finalize phase 2l wave authoring verification`（Task 6 截图）
- `docs: record phase 2l verification evidence`（Task 6 文档）

未 push。

## 按行为分组的改动

### 数据/验证/编译（Task 1-2）
- `LevelWaveData`：整数 Tick 波次记录、30 Hz 秒/Tick 换算、默认一波、默认三波工厂。
- `LevelDefinitionData` / `LevelDefinitionAsset` / `LevelDefinitionAssetFactory`：波次列表往返、新关卡默认一波、三个已保存 Level 资产显式写入 90/45、90/36、90/27。
- `LevelDefinitionValidator` / `LevelValidation`：EmptyWaves、负等待、非正数量/间隔、总敌数溢出等 Error；第一波 0 等待与作品集尺度 Warning；问题携带 WaveIndex/WaveField。
- `LevelDefinitionCompiler`：`CompileRules`，从同一份验证后的数据同时编译地图与波次。

### 调度器（Task 2）
- `WaveDefinition` 增加 `StartDelayTicks`；`BattleRules` 从 LevelWaveData 编译，`EnemyCount` 做溢出校验。
- `BattleState` 增加逐波 `BattleWaveRecord`；`BattleSession` 改为“最后一敌出生即切换下一波等待”，同 Tick 不递减新倒计时，0 延迟下一 Tick 出生；结算按 `BattleEnemy.WaveIndex` 记回原波；胜利要求全局全部生成且全部结算。
- Tick 阶段顺序保持不变。

### 运行时表现（Task 3）
- `BattlePrototypeInstaller` 读取一次 `ToData()`、验证一次、`CompileRules` 一次，移除 authored 场景的 `CreatePrototype` 回退。
- `BattleHudPresenter` 新文案：`波次 N / M`、`下一波 N.Ns`、`正在出怪 X / Y`、`清理剩余敌人`；段指示按已出完波着色并隐藏多余段。
- `RouteTelegraphView` 只播放第一波 Preparing，0 延迟第一波直接隐藏。

### 编辑器 UI（Task 4）
- 三栏编辑器新增地图/波次模式；波次列表支持添加/删除/上移/下移；详情三个字段以秒输入、Tick 保存；旧空波次资产提供“填入默认三波”；波次 Error 禁用保存和生成，地图 Error 仍允许草稿保存。
- 所有操作走 `Undo.RecordObject` + `SerializedObject`；真实按钮/值变更事件测试覆盖；WaitOverlay `PickingMode.Ignore`。
- Task 6 视觉修正：右栏加宽至 380、中心列 `min-width:0`、问题行 `overflow:visible` 且 `flexShrink=1`，修复右栏问题文字裁切与右栏被推出可视区。

### 测试与证据（Task 5-6）
- `OverlappingWaveScheduleTests`、`OverlappingWavePresentationPlayModeTests`、`WaveAuthoringPlayModeTests`。
- 新保存资产 `Level_RedeploymentRecovery.asset`（两波，第二波延迟 400 Tick，覆盖 360 Tick 再部署恢复窗口）。
- `RedeploymentCooldownPlayModeTests` 迁移：默认三波重叠下只断言序列到达终态且 Runner 不 fault；撤退/冷却/再部署/胜利合同迁移到专用恢复资产。
- 三张 1920×1080 截图。

## RED/GREEN 证据（摘要）

| 任务 | RED | GREEN |
|---|---|---|
| 1 | CS0246 LevelWaveData 缺失 | Wave 15/15、Asset 9/9、Validator 27/27、Compiler 9/9 |
| 2 | 35 个编译错误（3 参 WaveDefinition、2 参 BattleRules、WaveRecords） | Overlapping 10/10、WaveRhythm 17/17、BattleSession 27/27 |
| 3 | WaveRhythmPlayMode 0/8（旧 HUD 文案 + 测试工厂空波次） | OverlappingPresentation 5/5、WaveRhythm 8/8、RouteTelegraph 9/9、MinimalCombat 29/29 |
| 4 | 8 个真实控件测试失败（含真实点击未触发路径与无效波次值未落盘） | EditorWindow 29/29 |
| 5 | RedeploymentCooldown authored Victory 在重叠语义下 Defeat | Redeployment 6/6（迁移后）、WaveAuthoring 2/2 |
| 6 | 编辑截图右栏裁切、右栏被推出可视区 | 视觉复检通过；完整 EditMode 522/522、PlayMode 112/114（2 Ignore） |

## 最新验证（2026-08-16）

- 编译：0 errors / 0 warnings。
- 完整 EditMode：**522/522**，最终 job `6732a89d`（最终 UI 修正后）。
- 完整 PlayMode：**112/114，2 skipped，0 failed**，最终 job `fc470c01`。
  - 2 个 skip 为既有 small/large authored 测试在场景仍为默认资产时 `Assert.Ignore`，属预期。
- 安全 authored Bootstrap 默认三波 Victory smoke：`AuthoredBootstrap_ObservesThreeWaveRhythmAndReachesVictory` 1/1，最终 job `4903a484`。
- `Verify-Bastion.ps1 -VerificationProfile Static` 通过：场景 0/0、missingReferences 0、missingScripts 0、shaderErrors 0、consoleErrors 0、consoleWarnings 0；报告 `Logs/BastionVerification/verification-20260816-205024.json`。
- 完整 PlayMode 后的 9 条 Console Error 均为既有负路径测试故意触发（Installer 拒绝日志、Runner 故障注入），清屏 + 安全 smoke 后为 0。

## Saved two-wave asset / Installer vertical-slice

- `WaveAuthoringPlayModeTests` 通过反射加载磁盘资产 `Level_Phase2L_TwoWave.asset`，走真实 `BattlePrototypeInstaller` 链：waves=2、total=2、delay 30/0、interval 15/15，终局 Victory、Spawned=2、Settled=2。
- 编辑器到手交还：真实 EditorWindow 打开该资产，注入 `BuildExecutor` 捕获同一对象引用并返回成功，未调用真实 Builder。
- 专用恢复资产 `Level_RedeploymentRecovery.asset`：真实 Installer 链完成部署 → 撤退 → 360 Tick 冷却归零 → 第二次部署 → Victory；`DeploymentCount == 2`、`Life > 0`、Runner 不 fault。

## Scene / reference / script / shader / Console

- 未调用成功 Builder；`BattlePrototype.unity` 前后 SHA256 保持 `93ECCD...`。
- 完整套件前后全部排除文件 SHA256 无变化（快照：`Logs/BastionVerification/phase-2l-full-suite-excluded-hashes-before.txt`）。
- 共享场景 Build And Play 验收：**pending Sol（预存脏场景排除）**。

## 截图与视觉检查

方法：`claude-vision-skill`，仅检查本任务在 `Assets/Screenshots/` 新生成的三张图。

1. `phase-2l-wave-authoring-editor.png`（1920×1080）：
   第一次视觉检查发现右栏问题文字裁切，执行一次有界修正（右栏 380、中心 min-width 0、问题行 overflow visible），重新截图后通过：三栏齐全；波次列表 4 行、第 2 波选中；三字段可见；右栏“属性与问题”显示红/黄中文问题且完整无裁切；右栏与中间无遮挡。
2. `phase-2l-overlapping-waves.png`（1920×1080）：前一波敌人仍在地图，HUD 显示下一波倒计时；中文完整；地图无 HUD 遮挡/裁切。
3. `phase-2l-final-cleanup.png`（1920×1080）：HUD 显示 `波次 3 / 3` 与 `清理剩余敌人`，地图仍有敌人，`敌人 1 / 7`；中文完整；无遮挡。

Sol 仍需做最终视觉接受。

## Real-input editor tests and real-window click smoke

- 编辑器测试通过 `Button.clickable.SimulateSingleClick` 与真实 `TextField.value` 变更事件，覆盖模式切换、增删排序、秒→Tick、Undo/Redo、错误门控、旧资产迁移、问题定位、真实格子点击。
- 断言 WaitOverlay `PickingMode.Ignore`、Cell button `PickingMode.Position`。
- 真实 EditorWindow 截图状态由实际窗口渲染生成，不是合成图。

## Production bugs

- 无（数据、调度、表现、编辑器均按规格）。

## Test/fixture bugs

1. 两波各 1 敌时第二波首敌出生即 Completed，测试数据改为第二波 count=2。
2. Installer fixture 先在 active GameObject 上 AddComponent 导致 OnEnable 空引用；改为先 `SetActive(false)`。
3. PlayMode 测试不能编译期引用 AssetDatabase；通过反射加载保存资产，成功。
4. 重叠截图首次采样条件要求 wave0 spawned==1，实际已为 2；修正条件后截图成功。
5. 旧撤退胜利测试属于旧产品规则，按 Sol 指示迁移，非测试笔误。

## Plan deviations

- `Level_Phase2L_TwoWave.asset` 在 Task 3 提前创建（Task 3 测试依赖）。
- Sol 指示新增 `Level_RedeploymentRecovery.asset`，并迁移默认三波撤退胜利测试；默认关卡因批准的重叠波语义不再保证撤退策略可胜，再部署机制合同已迁移到稳定专用保存资产。**Phase 2I 历史记录未修改。**
- Task 6 视觉修正产生一次额外生产提交；完整 EditMode/PlayMode 已在修正后重跑。
- `LevelEditorPlayModeTests` 完整类一次运行被 UnitySkills 域重载恢复器中断（0 tests，非断言失败）；新增的 authored 一致性测试随后单独通过。

## Unverified / intentionally omitted

- Windows standalone build（计划明确省略）。
- 共享场景真实 Build And Play（脏场景排除，交 Sol）。
- 四轮初学者复盘、成本结算、push：待 Sol。

## Remaining dirty files not staged

- 除 `Assets/Bastion/Tests/Fixtures/Levels/TempRoundTrip.meta` 外，其余开工时用户拥有的脏文件均保持未暂存、未提交。
- `TempRoundTrip.meta` 是开工时未跟踪的测试残留；本任务串行运行既有 `LevelDefinitionAssetTests` 时，其 TearDown 清理了 `TempRoundTrip` 文件夹，连带删除该 `.meta`。该行为已于交回后获 Sol 批准：不重建该文件，保持缺失。
- `MAT_RepairCyan.mat` 当前 SHA256 `5DD19C47FBE00BD1D34ACA79820BF7500D50DA527B84D9B375626BE22A9B2FA4`，备份位于 `Logs/BastionVerification/MAT_RepairCyan.dirty.mat.backup`，均未暂存、未提交。
- Task 3 恢复来源：提交 `8a02eb7`（URP 规范化前版本），git blob `7b8dc7539bc1168ede60a20b7daf1b4a37686f6a`。

## 贡献边界

- Sol/负责人：规格、重叠波次 Tick 语义、默认三波与 360 Tick 不变、视觉/行为冲突裁决、专项恢复关卡决策、最终审查与复盘、成本结算。
- Harness：按计划完成 Tasks 1-6、真实控件测试、三尺寸/两波竖切片、三张截图与视觉检查、本地提交；未 push；未宣称模块完成、视觉最终通过或复盘完成。

## 四轮复盘主题台账

状态：**Pending Sol review**。
