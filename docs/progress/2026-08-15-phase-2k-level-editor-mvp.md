# Phase 2K：关卡编辑器 MVP — 实施与验证记录

日期：2026-08-16
状态：Tasks 1-6 + Task 7 用户问题修复完成；四轮初学者复盘/成本结算待 Sol，未 push。
分支：`codex/phase-2k-level-editor-mvp`
基线：`0b7c775`（计划所在提交）

## 本地提交（按任务）

- `d9c317c` feat: define variable level maps（Task 1）
- `d32fb16` feat: author level definition assets（Task 2）
- `ffd905d` feat: run combat from authored level maps（Task 3）
- `8e6d98a` test: cover fresh sessions from saved level assets（Task 3 补漏）
- `fe645aa` feat: build variable battlefields（Task 4）
- `bda8246` feat: add bastion level editor（Task 5）
- 待提交：test: verify phase 2k level editor vertical slice + docs 记录（Task 6）
- 待提交：fix: repair phase 2k editor acceptance issues（Task 7）

## 按行为分组的改动

### 数据/验证/编译（Task 1-2）
- `Gameplay/Levels/`：BattleGridGeometry（可变地图几何）、LevelDefinitionData、
  LevelValidation（稳定错误码+中文消息+定位）、LevelDefinitionValidator、
  BattleMapDefinition（不可变运行时权威）、LevelDefinitionCompiler
  （外部端点推导、中点等待、精确 Tick 元数据、精确阻挡索引）。
- `Pathing/PathNode.cs`：新增 `WaitTicks` 与 `Stop(position, int)` 工厂（30 Hz 精确计数）。
- `Enemies/EnemyMovementSystem.cs`：等待点按作者化 Tick 计数（Tick 率匹配时），否则秒级回退。
- `Runtime/Levels/LevelDefinitionAsset.cs`：可序列化资产 + ToData() + CreateFromData()。
- `Editor/Levels/LevelDefinitionAssetFactory.cs`：幂等工厂 + 三个标准配置。
- 资产：`Levels/Level_BattlePrototype.asset`、`Tests/Fixtures/Levels/Level_Phase2K_{Small,Large}.asset`。

### 运行时迁移（Task 3）
- 删除静态 `BattleGrid`/`PrototypeBattleMap`；`BattleRules` 显式持有编译地图；
  `BattleSession`、`DeploymentInputController`、`PathfinderView`、`BattlePrototypeInstaller`
  （新增序列化 `levelDefinition` 引用，OnEnable 验证/编译一次，无效则单条精确报错并禁用）全部改用会话地图。
- 旧单格兼容路径不再硬编码 (3,2)，改为按部署瓦片位置经会话地图投影。

### Builder/场景/相机（Task 4）
- `Editor/Battle/BattleCameraFraming.cs`：保持旋转/FOV，沿安全视口中心射线确定性搜索距离，
  使 4×4/8×6/16×12 的加边角全部落入安全视口 x=[0.225,0.775] y=[0.155,0.89]，纯数学投影（不依赖像素尺寸）。
- `BattlePrototypeBuilder`：RebuildLevel(asset) 事务化构建（验证/编译先于事务；失败回滚场景/Bootstrap/Build Settings/资产引用；
  内部 ForcedFailureAfterTransactionStart 测试钩子）；菜单仍为 Bastion/Battle/Rebuild Movement Prototype。
- 新增 `MAT_Blocked.mat`（不可通行格视觉区分）；重构建了 `BattlePrototype.unity`。

### 编辑器 UI（Task 5）
- `Editor/Levels/BastionLevelEditorWindow.*`（UXML/USS/代码）三栏 UI Toolkit 编辑器：
  新建（默认 8×6、范围 4-16×4-12）、打开、地形画笔、路线绘制/撤回、等待标记（默认 30 Tick、秒数显示）、
  验证（错误可点击查看首个阻塞项、警告不阻止）、问题定位、脏状态、保存草稿、生成并试玩（调用 Builder → 打开 Bootstrap → Play）。
- Task 7 修复：入口/终点画笔一次放置后自动退出，路线到达终点后自动退出；画笔/路线按钮有明确选中态；重复 Level ID 停留在新建表单并显示原因；打开资产立即重算验证；无效关卡的生成按钮可点击并定位首个错误；构建进度/异常显示在窗口，测试替身在每次测试后恢复；问题列表改为动态行高；网格尺寸加大并居中；新增可见“新建关卡”按钮和手动截图菜单。
- 所有改动经 SerializedObject + Undo.RecordObject；`Editor/Properties/AssemblyInfo.cs` 提供测试可见性。

### 测试与证据（Task 6）
- `Tests/PlayMode/LevelEditorPlayModeTests.cs`：三尺寸 authored 集成测试（场景引用、边缘部署、
  中点等待、越界运动、暂停冻结 Tick、胜利结算、诊断截止信息）。
- 四个旧 AuthoredBootstrap 冒烟测试移除旧截图写入（不重新生成旧阶段截图）。
- 安装器 fixture 测试补充 levelDefinition（CreateRuntimeAsset 工厂）。
- 四张 1920×1080 截图（编辑器 + 4×4/8×6/16×12）经 claude-vision-skill 检查。

## RED/GREEN 证据（摘要）

| 任务 | RED | GREEN |
|---|---|---|
| 1 | 19 个编译错误（缺失 LevelIssueCode/LevelDefinitionData/命名空间） | Geometry 20/20、Validator 27/27、Compiler 9/9、BattlePath 14/14、EnemyMovement 44/44 |
| 2 | CS0234 Bastion.Runtime.Levels 缺失 | Asset 8/8（首个运行生成三个标准资产） |
| 3 | 43 个编译错误（PrototypeBattleMap 无 Grid、BattleMapDefinition 无法转 BattlePath） | 7 类 EditMode 全绿 + 12 个 fixture PlayMode 全绿；rg 残留=0 |
| 4 | 编译错误（RebuildLevel/相机取景缺失成员） | Builder 26/26（含三尺寸取景与回滚） |
| 5 | CS0246 BastionLevelEditorWindow 缺失 | 编辑器窗口 11/11 |
| 6 | —（新增覆盖直接实现后验证） | Small/Large/Default 集成各 1/1 |
| 7 | 18 条编辑器测试中 7 条失败；补充无效生成、打开资产重算后共 21 条 RED | 编辑器专项 21/21（job 294f9c09）；全量 EditMode 486/486（job 168ec90a）；Builder 26/26（job a7cc6753） |

## 最新验证（2026-08-16）

- 编译：0 错误 / 0 警告。
- 完整 EditMode：**486/486**（job 168ec90a）。
- 完整 PlayMode：**102 通过 / 2 跳过（三尺寸测试在统一套件中因场景为标准配置而 Ignore；聚焦运行已有证据）**（job 759b610f）。
  - 小地图：d0b308b0；大地图：b9d4ab41；默认：007713cc。
- 编辑器专项：**21/21**（job 294f9c09）。
- Builder 专项：**26/26**（job a7cc6753）。
- 清空控制台后静态校验：编译 0/0、场景 0/0、缺失引用/脚本/Shader/Console 均为 0。
- 真实 Play 冒烟：`editor_play_capture` job 063252e2，进入 Play 10 秒、0 运行时错误、成功退出，并生成临时 runtime smoke 截图。
- PlayMode Test Runner 聚焦重跑两次均被 UnitySkills 自身的域重载恢复器终止（jobs 79b495c5、a95d3d69，0 tests）；不是生产断言失败，需重启 UnitySkills/Unity 后再补跑统一 PlayMode 证据。
- 场景校验 0/0、缺失引用 0、缺失脚本 0、Shader 错误 0。
- Full 验证脚本报告的 9 条控制台错误为测试故意触发的负路径日志
  （未配置 Installer、重试失败、Runner 故障注入），清屏+冒烟后为 0，非生产缺陷。
- 静态报告：`Logs/BastionVerification/verification-20260816-003152.json` 与 `verification-20260816-002716.json`。

## 截图与视觉检查（方法：claude-vision-skill，已授权任务自产截图）

1. `Assets/Screenshots/phase-2k-level-editor.png`（编辑器，2400×1350）：
   三栏齐全、网格居中且格子加大、地形颜色可区分、路线编号 1-9、等待徽章、可见“新建关卡”按钮、
   高台画笔以青色高亮、右侧中文警告按动态行高显示且无重叠。（捕获机制：显式浮动窗口 + System.Drawing 按 DPI 缩放截屏；
   首版窗口高度不足已丢弃并修正。）
2. `phase-2k-small-map.png`（4×4 准备阶段）：地图完整无裁切、HUD 无重叠、部署角标可见、中文完整。
3. `phase-2k-default-map.png`（8×6 战斗阶段）：地图完整居中、HUD（波次/生命/敌人/费用/倍速）边缘无遮挡、
   干员与敌人可见、中文完整。
4. `phase-2k-large-map.png`（16×12 准备阶段）：四边边缘格可见、HUD 无遮挡、路线电传清晰、中文完整；
   观察：单格偏小（16×12 在批准安全视口内的固有权衡，部署角标辅助定位），已交 Sol 作审美判断。

## 生产 Bug（症状 → 原因 → 修复 → 回归证据）

- 入口/终点外部端点校验误判：内部格子朝东时端点落在相邻格边界、floor 回落到入口格。
  → 校验规则改为“端点必须位于地图边界矩形上”。→ LevelDefinitionValidatorTests 27/27（Entry/GoalPointingIntoTheMap）。
- 路线绘制第二节点索引越界（先取 route[Count-2] 后判长度）。
  → 条件顺序修正。→ BastionLevelEditorWindowTests.RouteMode 通过。
- 撤销刷新后验证结果不更新（RefreshFromAsset 只刷 UI）。
  → 补 InvokeValidate。→ 编辑器窗口测试 11/11。
- ListView 绑定顺序导致问题行不渲染。
  → makeItem/bindItem 先于 itemsSource 并 RefreshItems，改用 DynamicHeight + 行内留白。→ 截图 1 可见且不重叠。
- 安装器 fixture 缺 levelDefinition（5 个负路径/生命周期测试）。
  → 新增运行时 CreateFromData + CreateRuntimeAsset fixture。→ 6 个相关测试 6/6。
- 特殊画笔/路线模式在视觉上已退出但内部仍响应后续格子点击。
  → 特殊点放置与路线到达终点后清空工具状态并退出模式；无工具点击只选中格子。→ 编辑器专项 21/21。
- 重复 Level ID 会创建一个永远无法验证通过的第二资产，且原窗口没有返回入口。
  → 创建前全局查重，停留在新建表单并显示原因；打开资产区增加“新建关卡”。→ 编辑器专项 21/21。
- 生成按钮在无效关卡时被禁用，用户点击无反馈；Builder 前置检查异常也可能直接冒泡。
  → 无效时按钮仍可点并定位首个错误；进度/异常显示在窗口；Builder preflight 返回失败结果。→ 编辑器专项/Builder 通过，真实 Play 冒烟 0 错误。
- 测试替身未在 TearDown 恢复，测试后真实“生成并试玩”可能仍调用假 SceneOpener/PlayStarter。
  → 增加 RestoreProductionServices 并在每次测试后调用。→ `TestServices_CanBeRestoredToProductionAfterEditorTests` + 全量 EditMode 486/486。
- 打开已有资产沿用旧验证缓存，合法资产第一次点击生成可能只刷新不执行。
  → OpenAsset 时立即按新资产重算 LevelValidationResult。→ `OpeningValidAsset_RevalidatesAndBuildsOnFirstClick`。

## 测试/夹具 Bug 与计划偏差

- 测试夹具相机未朝向地面、预览场景对象不能用 FindObjectsOfType、旧截图写入、
  旧单格部署测试期望硬编码 (3,2)（迁移后按瓦片投影）、强制失败回滚断言由“空引用”改为“与既有引用一致”、
  三尺寸测试在统一 Full 套件中用 Assert.Ignore（聚焦运行已覆盖）。
- 手工回路临时测试（ManualAuthoringLoopSmoke）在一次性取证后已删除；撤销修复路径在批量撤销栈下行为异常，
  回路改用“重新点击”修复，撤销/重做行为由专用编辑器测试覆盖（记录，供 Sol 复评）。
- UnitySkills 控制台偶发自身 HTTP “Fallback response failed” 噪声（基础设施，非项目）。

## 未验证/有意省略

- Windows 独立构建（计划明确省略）。
- 运行时关卡选择、波次编辑、多路线等（非目标）。
- UnitySkills Test Runner 的 PlayMode 域重载恢复需重启桥接后补跑；真实 Play 冒烟已完成。
- 四轮初学者复盘、成本结算、push——仍交回 Sol。

## 剩余未暂存脏文件（保持原样）

.gitattributes/.gitignore、六个敌人 Prefab、ArtReview.unity、旧截图、Readme/Tutorial 删除项、
URP 资产、Packages/、ProjectSettings/、README.md、project-cost-budget.md、.agents/、
.deepseekharness/、.superpowers/、工作流/模板/tools、Assets/Temp.meta、codex-handoff-baseline.png。
本次取证新增但未暂存：`Assets/Screenshots/phase-2k-task7-runtime-smoke.png(.meta)`。

## 贡献边界

本模块的规格、地图尺寸与路线架构、Tick 不变量、证据冲突裁决、最终视觉验收、初学者复盘与成本结算由
Sol/负责人所有。Harness 完成了计划 Tasks 1-6 的批准实现、RED/GREEN 聚焦与回归测试、三尺寸 authored 冒烟、
完整 EditMode/PlayMode 套件、四张截图及真实视觉检查、本地小提交（未 push）。



## 复审补充教训（负责人反馈，2026-08-16）

负责人在实际使用编辑器时连续发现两类“按钮能点、格子没反应”的问题，暴露出 Harness 的一个重复性盲区：

1. `1f43fd6` 修复：网格格子的点击只做了“选中”，没有接上当前地形画笔的绘制——自动测试直接调用内部方法，绕过了真实按钮路径，所以全绿也测不出来。
2. `8549a5f` 修复：网格上方的等待徽章覆盖层（WaitOverlay，position:absolute 100%×100%）默认 pickingMode=Position，把下方所有格子按钮的点击全部拦截——隐形玻璃层。

共性教训（2026-08-16 负责人当面授权 Harness 直接追加进 `.agents/skills/bastion-harness-collaboration-skill/references/bastion-execution-lessons.md` 的 Presentation 章节；该文件按既有规则未暂存、未提交）：

- 新增任何可交互 UI 时：列出每一个新增的覆盖层/绝对定位元素，显式检查其 pickingMode（UI Toolkit）或 raycastTarget（UGUI）；空的覆盖容器默认也能拦截点击。
- 可交互回归测试必须走真实控件路径（真实按钮/事件），不能只直调处理方法；“测试全绿”不证明“鼠标点得动”。
- 项目经验库中已有的运行时教训（全屏 dismiss 层偷点击）必须泛化到编辑器 UI 等新表面，而不是只在新代码里重新踩一遍。

Harness 自查清单（本会话起，凡涉 UI 改动）：① 每个 absolute/full-stretch 覆盖层：默认 Ignore 拾取，只有真正可点的小控件设为 Position；② 每个可点控件：回归测试经由控件本身触发，并断言拾取模式；③ 交付前人工/截图确认一次“真实点击生效”。

## 四轮复盘主题台账

状态：**Pending Sol review**（Task 7 技术验收证据已补，四轮复盘仍由 Sol 开启/确认）。
