# 进度与难度 (Progression)

**Status:** implemented · **Updated:** 2026-12-06 · [GDD](../../GDD.md)

角色等级、经验、周目(round)与游戏模式(简单/进阶/炼狱/无悔)共同决定成长曲线与敌人强度。周目系统让玩家通关后继承箱中物品与试炼角色,重开面对更强敌人,是长线循环的驱动。

## Rules

1. 角色经验来自战斗命中(每人 +3 每次)与各类奖励,累积至 `LevelupExp` 即升级。
2. 升级循环:每级 +2 潜力点,依成长模板提升 hp/mp 与各大属性,受 `MAX_HPMP` 与 `MAX_ATTRIBUTE`(以及硬钳制 300)限制,直至 `MAX_LEVEL`(默认 30)。
3. 游戏模式由 `GameMode` 决定:`normal`(简单)、`hard`(进阶)、`crazy`(炼狱);另有 `AutoSaveOnly`(无悔,强制仅自动存档)。
4. 难度对战斗的即时影响:normal 难度我方 team 1 攻击 ×2,敌方 ×0.5;hard/crazy 无此固定修正,但敌人获得随机天赋(hard +1 个,crazy +3 个)。
5. 周目(`Round`)缩放:每过一周目,敌人攻击 +10%、防御 +8%、HP +15%、MP +15%;每 2 周目提高"武功等级上限"1 级(`PER_MAXLEVEL_ADD_BY_ZHOUMU`),NPC 每 2 周目全体武功 +1 级(`NPC_SKILL_LEVEL_ADD_BY_ZHOUMU`)。
6. 周目重开(`NextZhoumuClear`)继承箱中物品与试炼角色,清空其余进度,保留 round 计数与 AutoSaveOnly 旗标。

## Numbers

| Name | Value | Unit | What to watch in playtests |
|---|---|---|---|
| 升级经验公式 | level×20 + 1.1×LevelupExp(level−1) | 经验 | `CommonSettings.LevelupExp` |
| 每级潜力点 | +2 | 点 | — |
| 等级上限 | 30 | 级 | `MAX_LEVEL` |
| 每周目敌人攻击加成 | +0.1 / 周目 | 倍 | `ZHOUMU_ATTACK_ADD` |
| 每周目敌人防御加成 | +0.08 / 周目 | 倍 | `ZHOUMU_DEFENCE_ADD` |
| 每周目敌人 HP/MP 加成 | +0.15 / 周目 | 倍 | `ZHOUMU_HP_ADD/MP_ADD` |
| 每周目 HP/MP 上限增长 | +1000 | 值 | `MAX_HPMP_PER_ROUND` |
| 提高武功等级上限周目数 | 2 | 周目 | `PER_MAXLEVEL_ADD_BY_ZHOUMU` |
| NPC 全体武功 +1 周目数 | 2 | 周目 | `NPC_SKILL_LEVEL_ADD_BY_ZHOUMU` |
| 默认最大游戏时长 | 3000 | 帧 | `DEFAULT_MAX_GAME_SPTIME` |
| hard 敌人随机天赋 | +1 | 个 | `Role.addRandomTalent` |
| crazy 敌人随机天赋 | +3 | 个 | `Role.addRandomTalent` |

## Edge cases

- **满级**:`Level >= MAX_LEVEL` 时经验归零。
- **周目继承边界**:`NextZhoumuClear` 保留 Xiangzi(箱子)与 TrialRoles,重置队伍为仅主角、金钱 100。
- **难度耦合**:normal 的 ×2/×0.5 修正叠加在基础攻防公式之上,不含周目缩放;周目缩放仅作用于 team 2。
- **无悔模式**:`GameModeChinese` 优先显示"无悔",实际 `GameMode` 仍可为 normal/hard/crazy。

## Open questions

- [ASSUMPTION] `PER_MAXLEVEL_ADD_BY_ZHOUMU` 与 `NPC_SKILL_LEVEL_ADD_BY_ZHOUMU` 的"每 2 周目"递增逻辑按 `Round / 配置值` 取整(见 `Role.addRoundSkillLevel`)。

## History

- 2026-12-06: 自 `Role.cs`、`RuntimeData.cs`、`main.lua.lua` 盘点编写。
