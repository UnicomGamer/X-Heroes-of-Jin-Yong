# 属性 (Attributes)

**Status:** implemented · **Updated:** 2026-12-06 · [GDD](../../GDD.md)

角色拥有 14 项基础属性,决定战斗与养成的一切:生命/内力、六大成长属性(根骨/臂力/福缘/身法/定力/悟性)、四大武学系数(拳/剑/刀/奇门)、武学常识。成长由"成长模板"驱动,升级时按模板自动加点,玩家用潜力点手动补强。

## Rules

1. 每项六大成长属性(gengu/bili/fuyuan/shenfa/dingli/wuxing)与四大武学系数升级时按 `GrowTemplate.Attributes[name]` 累加,并受 `MAX_ATTRIBUTE` 上限钳制。
2. 升级时 `leftpoint += 2`(每级 2 点潜力点),`maxhp/maxmp` 按模板 `hp/mp` 增长,上限 `MAX_HPMP`。
3. 所有成长属性超 300 会被硬钳制回 300(见 `Role.AddExp` 内一堆 `if (x > 300) x = 300`)。
4. 角色基础属性定义在 XML 资源(`Role` 的 `[XmlAttribute]`),通过 `ResourceManager.Get<Role>(key)` 载入;`InitBind` 时 `hp=maxhp, mp=maxmp` 满血满内。
5. 天赋(`Talents`)通过 `#` 分隔字符串序列化,可由装备、武学触发器、内功提供(`HasTalent` 聚合三者)。
6. 物品 `Equipment` 分类型(`ItemType`)挂装,提供属性/触发器加成;`GetAdditionAttribute` 汇总 "attribute" 触发器,天赋"武学奇才"令其 ×2。

## Numbers

| Name | Value | Unit | What to watch in playtests |
|---|---|---|---|
| 属性数量 | 14 | 项 | hp/maxhp/mp/maxmp + 6 成长 + 4 武学 + wuxue |
| 武学常识 (wuxue) | 20 + level × 成长模板["wuxue"] | 值 | 决定天赋学习预算 |
| 每级潜力点 | +2 | 点 | `leftpoint` |
| 属性硬上限 | 300 | 值 | 与 `MAX_ATTRIBUTE=200` 可分配上限不同,300 是绝对钳制 |
| 最大 HP/MP 配置 | 10000 | 值 | `MAX_HPMP`,每周目 +1000 |
| 默认升级经验公式 | level×20 + 1.1×LevelupExp(level−1) | 经验 | 见 progression |
| 默认角色初始 | 开局加 10 名队友+主角,金钱 100,大还丹×10 | — | `RuntimeData.Init()` |

关键派生属性(来自 `Role.cs`):

- **攻击** `Role.Attack`:`(4 + bili/120) × (2 + 最大武学系数/200) × (1 + 内功攻击加成 + 攻击触发器/35) × (1 + 暴击概率×(1.5 + 暴击触发器/100)) × 最大技能威力`。
- **防御** `Role.Defence`:`150 + (10 + dingli/40 + gengu/70) × 8 × (1 + 内功防御加成)`,再按 `maxhp/(1−减伤)/30` 归一。
- **集气速度** `SpAddSpeed`:`shenfa/100 + gengu/130`,夹在 [1.0, 2.2](鬼魅 3.5)。
- **移动力** `MoveAbility`:基础 2,身法 >100/180/250 各 +1,上限 5。

## Edge cases

- **男女/动物判定**:`Female`(=1)、`Animal`(`female` 属性 = −1)。影响"好色"等天赋触发条件。
- **潜力点与上限冲突**:加点时 `Attributes[name] < MAX_ATTRIBUTE` 才允许;绝对钳制 300 高于可分配上限 200。
- **经验满级**:`Level >= MAX_LEVEL` 时经验归零不再累积。
- **装备/天赋来源重复**:`EquipmentTalents` 与 `Talents` 去重合并,`HasTalent` 三者取并。

## Open questions

- [ASSUMPTION] `MAX_ATTRIBUTE=200` 是"可分点"上限,300 是绝对成长钳制,两者并存;若理解有误请以 XML/实际表现为准。

## History

- 2026-12-06: 自 `Role.cs`、`CommonSettings.cs`、`RuntimeData.cs` 盘点编写。
