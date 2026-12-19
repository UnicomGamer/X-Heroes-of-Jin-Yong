# 金庸群侠传X — Game Design Document

**Version:** 0.2 · **Updated:** 2026-12-19 · [Features](#feature-index) · [Decisions](#decisions) · [Change log](#change-log)

## Summary

玩家扮演一名金庸武侠世界的游侠,在开放大地图上推进剧情、招募队友、养成武功、回合制战斗。核心乐趣来自收集与搭配上百种武学(拳/剑/刀/奇门/内功)、天赋与角色,并在战棋式战斗中打出奥义与阵法配合。游戏以周目(round)为单位循环:通关后继承箱中物品重新开始,敌人随周目变强。

| | |
|---|---|
| Genre and camera | 回合制战棋 RPG / 2D 俯视战棋战斗 + 点选式大地图 |
| Audience | 金庸武侠粉丝、SRPG 与刷宝爱好者,核心向 |
| Platforms and input | PC / 移动端,鼠标点选 + 键盘快捷键(Q/W/E/R),触屏长按 |
| Session | 单周目数十小时;多周目(继承)长线 |
| Engine | Unity 6 LTS (`6000.3.30f1`),C# 主体 + xLua 脚本层（当前）,后续迁移见 D-003 |
| Scope | 逆向工程复原项目(原版 v1.1.0.6),非商业,Mod 支持 |
| References | 原版《金庸群侠传X》v1.1.0.6;战斗类似传统 SRPG(集气行动制) |

## Pillars

1. **武学收集与自由搭配。** 玩家通过剧情与刷宝获得上百种外功/内功/绝技,自由组合到角色上。这决定了"技能即数据 + 触发器"的架构,拒绝硬编码单一流派。
2. **战棋式暴力美学。** 战斗是集气驱动的战棋,奥义、天赋、阵法带来大数字与连击快感。这决定了战斗公式围绕"威力 × 属性 × 内功适配"展开,而非简单的攻防相减。
3. **金庸情怀与还原。** 忠实还原原作角色、剧情、招式,在延续原作 Mod 生态的基础上扩展创作者可定制的内容。

## Core loop

```
探索大地图 / 剧情 → 获得武学/角色/物品 → 养成搭配 → 战棋战斗 → 更强敌人(周目) → 回到探索
```

- **Seconds:** 集气累积、移动、施放技能、打出暴击/奥义/多重攻击([combat](features/combat/design.md))
- **Minutes:** 升级加点、装备内功外功、学习天赋([attributes](features/attributes/design.md) · [skills](features/skills/design.md) · [progression](features/progression/design.md))
- **Session and between sessions:** 推剧情任务链([quest](features/quest/design.md))、存档与周目继承([save](features/save/design.md))

## Feature index

| Feature | Status | Scope | Summary | Docs |
|---|---|---|---|---|
| combat | implemented | full | 集气行动回合制战棋;攻防公式、暴击、奥义、天赋、阵法 | [design](features/combat/design.md) |
| attributes | implemented | full | 14 项角色属性;成长模板、加点、上限钳制 | [design](features/attributes/design.md) |
| skills | implemented | full | 拳/剑/刀/奇门/内功五系武学;等级、威力、覆盖范围、冷却 | [design](features/skills/design.md) |
| progression | implemented | full | 角色等级/经验、周目难度缩放、游戏模式 | [design](features/progression/design.md) |
| quest | implemented | full | 剧情任务链、触发器、世界时间与旗标 | [design](features/quest/design.md) |
| save | implemented | full | 6 槽加密存档、多周目继承、Mod 隔离 | [design](features/save/design.md) |

## Milestones

本项目为逆向工程复原,无新建设排期。原版功能已完整实现,当前里程碑为复原保真度与 Unity 6 迁移验证。

## Decisions

| ID | Date | Decision | Alternatives considered | Why | Affects |
|---|---|---|---|---|---|
| D-001 | 2026-12-06 | 采用 xLua 取代 uLua 作为 Lua 绑定层（后续由 D-003 取代） | 继续 uLua | 跟上热更新运行时代际,适配 Unity 6 | 全局脚本层 |
| D-002 | 2026-12-06 | 战斗核心数值保留原版公式与 Lua 配置默认值,仅做 API 迁移不改数值 | 重新调平衡 | 目标是复原而非重制,保真是首要约束 | combat, attributes, skills |
| D-003 | 2026-12-19 | 后续改用 HybridCLR,移除 xLua 依赖 | 长期保留 xLua | 支持更丰富的 Mod 扩展功能 | 脚本层、Mod 系统 |

## Open questions

- **Assumptions to confirm:** 所有战斗数值均以代码与 `main.lua.lua` 配置注释中的"默认值"为准,未逐一与 XML 数据表核对(见各 feature 文档的 `[ASSUMPTION]`)。
- **Risks:** 逆向工程的权属边界(为学习用途,非商业,CC BY-NC-ND 已声明);部分数值由 XML 资源驱动,代码中的公式系数可能被 XML 覆盖而文档未能捕获。

## Change log

**0.2 (2026-12-19):** 记录后续迁移至 HybridCLR 和扩展 Mod 功能的计划（D-003）。

**0.1 (2026-12-06):** 首版 GDD,自代码与 Lua 配置盘点核心系统并撰写 6 个 feature 设计文档。
