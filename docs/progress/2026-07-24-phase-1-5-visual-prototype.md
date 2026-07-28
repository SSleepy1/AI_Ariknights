# 阶段 1.5：第一天快速视觉原型

日期：2026-07-24

## 完成范围

阶段 1.5 已完成可重复构建的低模工业视觉原型：Blender Python 源生成 6 个环境模块、6 名 Agent 和 6 类敌人，Unity Builder 生成 12 个共享 URP/Lit 材质、12 个具备稳定 `VisualRoot` 与 Effect Socket 层级的 Prefab，并组装 8x6 地图、入口、目标、灯光和固定斜俯视相机的 `ArtReview` 场景。来源清单 `ArtSource/Licenses/asset-sources.json` 将本阶段资产标记为 `Original`。

## 验证证据

- Blender：`5.2.0 LTS`，生成 `18` 个 FBX；最高面数资产为 `CHR_Bulwark` 和 `ENM_Siegebreaker`，均为 `304` triangles。
- Unity 生成资产：`12` 个 Prefab、`12` 个共享材质。
- Unity 编译：成功，错误 `0`，警告 `0`。
- EditMode 全量测试：通过 `247/247`，失败 `0`。
- PlayMode 全量测试：通过 `12/12`，失败 `0`。
- ArtReview 运行捕获：持续 `5` 秒，`healthy = true`，运行错误 `0`，捕获结束后已退出 Play Mode。
- 场景结构：5 个预期根节点、48 个地图格、Entry、Goal、6 名 Agent、6 类敌人和唯一启用的 Main Camera；缺失脚本、Prefab 和对象引用均为 `0`。
- 截图：[Blender 总览](images/phase-1-5-blender-overview.png)、[Unity 游戏视角](images/phase-1-5-unity-game-view.png)。Unity 图由 `Main Camera` 以 `1920x1080` 捕获。

## 本地提交

阶段实现范围从 `de31a7c` 到 `83cdbb3`（包含两端），从视觉原型临时文件规则到最终 ArtReview 场景留存。关键提交包括：

- `d481d42`：实现 Blender 低模资产生成器。
- `5ec09fe`：加入 18 个生成模型和 Blender 总览图。
- `073881d`：建立 Unity 原型美术 Editor 边界。
- `f36a209`：实现可重复构建的 Unity ArtReview Builder。
- `846216c`：组装首个 Unity 视觉原型。
- `95c00c1`：以发光材质重建最终原型场景。
- `dd40810`：完成 Builder 导入器恢复失败处理。
- `83cdbb3`：留存固定 Unity 截图对应的最终 Builder 场景版本。

## 已知限制

- 模型尚未绑定骨架。
- 没有最终动画、UV 和独立贴图。
- ArtReview 只验证视觉，不包含战斗。
- Wasp 悬浮是临时程序表现。

## 下一阶段

实现敌人移动、状态机、基础索敌、攻击和伤害。
