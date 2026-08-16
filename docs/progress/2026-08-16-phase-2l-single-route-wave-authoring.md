# Phase 2L：单路线波次编排 — 实施与验证记录

日期：2026-08-16
状态：Tasks 1-6 完成；Task 7 代码、测试与当前共享场景视觉验收完成，四轮复盘和成本结算待 Sol。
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
- `ea18c6c` fix: adapt phase 2l authored ui（Task 7 UI 验收修复）
- `094c3cf` fix: preserve authored scene test state（Task 7 场景保护与测试隔离）
- `23404f4` fix: keep large level entries reachable（Task 7 大地图双向滚动）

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

## Task 7 验收修复与最新验证（2026-08-17）

- 波次指示条不再假设固定三波：2 波各 200px，3 波保持各 132px，4 波各 98px；超过三个波次时按需生成额外段，`Unbind` 时清理。
- 关卡编辑器左侧工具区改为纵向 `ScrollView`，小窗口下仍可滚动到“生成并试玩”。
- 地图网格 `GridScroll` 改为横向、纵向双向滚动；窄窗口打开 16x12 地图时，出生点所在列不再因只能纵向滚动而无法找回。
- `BattlePrototypeBuilder` 的失败回滚改为按字节恢复 `.unity` 文件并同步导入，避免为了回滚而重新序列化用户场景。
- authored 场景合同从场景绑定的 `LevelDefinitionAsset` 计算合法部署格数量，不再写死 42。
- 三个默认三波专用 PlayMode 测试先检查关卡 ID；当前共享场景为 `test2` 时先清理自身 Installer，再明确跳过，不污染后续测试。
- 编译：0 errors / 0 warnings。
- 编辑器左栏聚焦：31/31，job `0f695485`。
- 大地图滚动 RED：1 项失败，实际模式 `Vertical`，job `16b47858`；GREEN：1/1，job `60313638`；关卡编辑器完整类 32/32，job `cb290fe0`。
- 波次 HUD 聚焦：8/8，job `0765c14e`；修复测试隔离后再次 8/8，job `2adb659a`。
- Builder 全类：29/29，job `6ec56f78`；字节恢复专项 1/1，job `268bbe81`。
- 完整 EditMode：524/524，job `539ae661`。
- 完整 PlayMode：111/117，6 skipped，0 failed，job `037fdfb5`。6 个 skip 均为 authored 场景前置资产不匹配；当前共享场景绑定双波 `test2`，默认三波和其他专用资产 smoke 不应运行。
- Static 验证通过：场景 0/0、missing references 0、missing scripts 0、shader errors 0、Console errors/warnings 0；报告 `Logs/BastionVerification/verification-20260817-014150.json`。
- 完整 PlayMode 前后 `BattlePrototype.unity` SHA256 均为 `6E2FF05A7AC13EC13AFF39305A5A4719A6B7FD781D50D40FDFF0FFF3D63F008E`。
- `MAT_RepairCyan.mat` 使用已批准备份按字节恢复并显式 reimport；一次 Bootstrap PlayMode 往返和完整 PlayMode 后 SHA256 均保持 `5DD19C47FBE00BD1D34ACA79820BF7500D50DA527B84D9B375626BE22A9B2FA4`。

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
4. `phase-2l-two-wave-hud-fix.png`（1920×1080，Sol 原生看图）：当前 `test2` 实机显示 `波次 1 / 2`，两段指示条等宽填满原有总宽度；顶部 HUD 无裁切、无重叠。四波状态由真实 HUD 几何测试覆盖，未额外改写共享场景制作四波截图。

Sol 已完成当前双波 `test2` 的最终视觉接受；四波未改写共享场景，仅保留自动化几何证据。

## Real-input editor tests and real-window click smoke

- 编辑器测试通过 `Button.clickable.SimulateSingleClick` 与真实 `TextField.value` 变更事件，覆盖模式切换、增删排序、秒→Tick、Undo/Redo、错误门控、旧资产迁移、问题定位、真实格子点击。
- 断言 WaitOverlay `PickingMode.Ignore`、Cell button `PickingMode.Position`。
- 真实 EditorWindow 截图状态由实际窗口渲染生成，不是合成图。

## Production bugs

1. 两波时指示条只占原三波布局的前两段，四波时只能显示三段。原因是 HUD 只给三个序列化 `Image` 着色/隐藏，没有按真实波次数量重新布局。修复为 Bind 时按 `Rules.Waves.Count` 重建布局并按需生成额外段；2/4 波与 Unbind 回归测试通过。
2. 小窗口下关卡编辑器左栏末尾按钮超出可视区域。原因是固定宽度左栏没有滚动容器。修复为纵向 `ScrollView`，真实 EditorWindow 测试确认“生成并试玩”仍位于滚动内容中。
3. 窄窗口或大地图下，有时看不到位于网格左侧的出生点。原因是 `GridScroll` 使用 Unity 默认的 `Vertical` 模式，只能上下滚动；地图宽度超过视口后，横向被裁掉的格子无法找回。修复为 `VerticalAndHorizontal`，16x12 大地图回归测试与编辑器完整测试通过。

## Test/fixture bugs

1. 两波各 1 敌时第二波首敌出生即 Completed，测试数据改为第二波 count=2。
2. Installer fixture 先在 active GameObject 上 AddComponent 导致 OnEnable 空引用；改为先 `SetActive(false)`。
3. PlayMode 测试不能编译期引用 AssetDatabase；通过反射加载保存资产，成功。
4. 重叠截图首次采样条件要求 wave0 spawned==1，实际已为 2；修正条件后截图成功。
5. 旧撤退胜利测试属于旧产品规则，按 Sol 指示迁移，非测试笔误。
6. Builder 失败回滚原先通过“打开备份场景再另存”恢复，逻辑内容相同但会重新序列化并改写用户场景字节。修复为字节复制 + 强制导入；回归测试用文件尾标记证明精确恢复。
7. 三个默认三波 smoke 在当前双波 `test2` 场景仍断言 7 敌、42 格、`波次 2 / 3`，失败后还会留下 Installer，导致后续测试误报重复 Installer。修复为检查 `levelId == prototype`，不匹配时先清理再 `Assert.Ignore`。

## Plan deviations

- `Level_Phase2L_TwoWave.asset` 在 Task 3 提前创建（Task 3 测试依赖）。
- Sol 指示新增 `Level_RedeploymentRecovery.asset`，并迁移默认三波撤退胜利测试；默认关卡因批准的重叠波语义不再保证撤退策略可胜，再部署机制合同已迁移到稳定专用保存资产。**Phase 2I 历史记录未修改。**
- Task 6 视觉修正产生一次额外生产提交；完整 EditMode/PlayMode 已在修正后重跑。
- `LevelEditorPlayModeTests` 完整类一次运行被 UnitySkills 域重载恢复器中断（0 tests，非断言失败）；新增的 authored 一致性测试随后单独通过。

## Unverified / intentionally omitted

- Windows standalone build（计划明确省略）。
- 当前共享 `test2` 已通过 Bootstrap Play Capture（3 秒采样、0 runtime error）；默认 `prototype` 三波 authored smoke 因共享场景当前绑定 `test2` 而明确跳过，未为了测试覆盖用户场景。
- 四轮初学者复盘、成本结算、push：待 Sol。

## Remaining dirty files not staged

- 除 `Assets/Bastion/Tests/Fixtures/Levels/TempRoundTrip.meta` 外，其余开工时用户拥有的脏文件均保持未暂存、未提交。
- `TempRoundTrip.meta` 是开工时未跟踪的测试残留；本任务串行运行既有 `LevelDefinitionAssetTests` 时，其 TearDown 清理了 `TempRoundTrip` 文件夹，连带删除该 `.meta`。该行为已于交回后获 Sol 批准：不重建该文件，保持缺失。
- `MAT_RepairCyan.mat` 当前 SHA256 `5DD19C47FBE00BD1D34ACA79820BF7500D50DA527B84D9B375626BE22A9B2FA4`，备份位于 `Logs/BastionVerification/MAT_RepairCyan.dirty.mat.backup`，均未暂存、未提交。
- `BattlePrototype.unity` 保留用户通过“生成并试玩”写入的 `test2` 场景，当前 SHA256 `6E2FF05A7AC13EC13AFF39305A5A4719A6B7FD781D50D40FDFF0FFF3D63F008E`，未暂存、未提交。
- Task 3 恢复来源：提交 `8a02eb7`（URP 规范化前版本），git blob `7b8dc7539bc1168ede60a20b7daf1b4a37686f6a`。

## 贡献边界

- Sol/负责人：规格、重叠波次 Tick 语义、默认三波与 360 Tick 不变、视觉/行为冲突裁决、专项恢复关卡决策、最终审查与复盘、成本结算。
- Harness：按计划完成 Tasks 1-6、真实控件测试、三尺寸/两波竖切片、三张截图与视觉检查、本地提交；未 push；未宣称模块完成、视觉最终通过或复盘完成。

## 四轮复盘主题台账

状态：**Pending Sol review**。
