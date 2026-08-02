# Project Bastion

Project Bastion 是一款原创 3D 网格塔防垂直切片，战略结构参考《明日方舟》。这是一个以 Unity 客户端工程能力为核心的作品集项目，不复刻《明日方舟》的具体内容或美术表现。

## 当前状态

阶段 2B 已完成：当前可从 Bootstrap 自动进入一个最小可玩战斗闭环。玩家可以选择 Pathfinder 卡牌、唯一部署格和四向朝向；Pathfinder 按 30 Hz 领域 Tick 阻挡并攻击五名 Drifter，及时向西部署可获胜，不部署则在第三次漏怪时失败。当前仍没有 CP、撤退、敌人攻击、技能、多 Agent 或生产级内容管线。

## 项目目标

- Unity `2022.3.57f1c2`
- Universal Render Pipeline `14.0.11`
- Windows PC，16:9，目标 60 FPS
- 开发周期 8-10 周，每周投入 15-20 小时

## 计划亮点

- 30 Hz 固定步长战斗模拟
- 网格部署、四向攻击范围与容量式阻挡
- 稳定的多级索敌与分层伤害结算
- 6 名原创作战单位、6 类敌人与 3 个关卡
- 数据驱动的关卡、路径和波次创作流程
- 使用 UI Toolkit 开发关卡编辑器和配置预检工具
- EditMode 与 PlayMode 自动化测试
- 受限 Lua 技能脚本层与开发环境本地重载
- 本地命令回放，以及可选的轻量 REST 回放分享
- 基于 URP 的低模工业视觉表现

## 文档

- [已批准的完整设计规格](docs/superpowers/specs/2026-07-24-project-bastion-design.md)
- [阶段 1 基础进度记录](docs/progress/2026-07-24-phase-1-foundation.md)
- [阶段 1.5 视觉原型记录](docs/progress/2026-07-24-phase-1-5-visual-prototype.md)
- [阶段 2A 单敌人移动记录](docs/progress/2026-07-28-phase-2a-enemy-movement.md)
- [阶段 2B 最小可玩战斗记录](docs/progress/2026-07-30-phase-2b-minimal-combat.md)

## 进度管理

项目会在通过验证的里程碑创建本地 Git 提交。默认不自动推送；需要同步到 GitHub 时，先通知项目负责人，待确认代理已开启后再推送。Unity 生成目录、本地缓存、构建产物、密钥和本地数据库不会进入版本控制。

## 合法性说明

本项目不使用《明日方舟》的角色、名称、美术、音频、UI 资产、地图或剧情内容。所有第三方资产都必须具有明确的再分发和商业使用许可。
