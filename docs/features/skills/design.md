# 技能 (Skills)

**Status:** implemented · **Updated:** 2026-12-06 · [GDD](../../GDD.md)

玩家收集并装备武学,按拳/剑/刀/奇门/内功五系分类,另有"绝技"(外功进阶)、"奥义"(终极强力技)、"特殊技能"(功能技)。每个技能是纯数据 + 触发器,决定威力、覆盖形状、施法范围、冷却与附带 Buff,是"武学收集与自由搭配"支柱的载体。

## Rules

1. 技能以 `Skill`(XML 资源)定义,实例化为 `SkillInstance`(外功)、`InternalSkillInstance`(内功,可装备)、`SpecialSkillInstance`(特殊)、`UniqueSkillInstance`(外功/内功附属绝技)。
2. 外功可学至 `MAX_SKILL_COUNT`(默认 10)个,内功可学至 `MAX_INTERNALSKILL_COUNT`(默认 5)个;内功同时只能装备 1 个(`equipped=1`)。
3. 技能等级上限 `MAX_SKILL_LEVEL`(默认 20),内功等级上限 `MAX_INTERNALSKILL_LEVEL`(默认 20)。
4. 技能威力 `Power` 随等级线性增长:`BasePower + (level−1) × Step`,除非 XML 显式定义 `SkillLevelInfo`。
5. 覆盖/施法范围随等级成长:超过 10 级按 10 级计算(见 `GetCoverSize/GetCastSize`)。
6. 伤害适性(`Suit`)决定技能阴阳属性,与角色当前装备内功的阴/阳相乘;`Tiaohe` 调和型取 `max(Yin,Yang)`。
7. 技能升级消耗经验 `GetLevelupExp`:当前需 `等级/4 × (Hard+1)/4 × 15 × 8`。
8. 战斗中命中后,当前技能与已装备内功各获得 `15 + 悟性/2` 经验,角色获得 3 经验(BattleField.CastSkill)。

## Numbers

| Name | Value | Unit | What to watch in playtests |
|---|---|---|---|
| 技能类型 | 拳/剑/刀/奇门/内功 | 系 | 类型码 0–4 |
| 最大外功数 | 10 | 个 | `MAX_SKILL_COUNT` |
| 最大内功数 | 5 | 个 | `MAX_INTERNALSKILL_COUNT` |
| 外功等级上限 | 20 | 级 | `MAX_SKILL_LEVEL` |
| 内功等级上限 | 20 | 级 | `MAX_INTERNALSKILL_LEVEL` |
| 技能升级经验 | 等级/4 × (Hard+1)/4 × 15 × 8 | 经验 | `GetLevelupExp` |
| 命中技能经验 | 15 + wuxing/2 | 经验 | 命中后 `TryAddExp` |
| 命中角色经验 | 3 | 经验 | `AddExp(3)` |
| 覆盖类型 | 单点/直线/前方/十字 | 形状 | 按类型映射(见 CommonSettings.GetDefaultCoverType) |

## Edge cases

- **装备内功切换**:`SetEquippedInternalSkill` 将其他内功 `equipped=0`,一次只能装备一个。
- **绝技解锁**:`UniqueSkillInstance` 需 `skill.level >= UniqueSkill.RequireLevel` 才可用。
- **技能封印**:对应系封印 Buff 使 `SkillStatus.Seal`,无法施放(见 SkillBox.Status)。
- **冷却**:`CastCd` 后 `CurrentCd += Cd`,每 50 帧 −1;每回合技能冷却由 `MiusSkillCd` 处理。
- **经验超限**:技能满级后不再加经验,`TryAddExp` 返回 false。
- **物品学武**:装备带 `ItemSkill` 的装备可在获得经验时自动学习/升级对应技能(见 `Role.AddExp`)。

## Open questions

- [ASSUMPTION] 技能威力随等级线性增长为默认规则,若 XML 含 `SkillLevelInfo` 覆盖则以数据表为准。
- [ASSUMPTION] 覆盖/施法范围等级取整细节以 `SkillCoverTypeHelper` 为准,文档未逐格复算。

## History

- 2026-12-06: 自 `Skill.cs`、`SkillBox.cs`、`SkillType.cs` 盘点编写。
