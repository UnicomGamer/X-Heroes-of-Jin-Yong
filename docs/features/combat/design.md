# 战斗 (Combat)

**Status:** implemented · **Updated:** 2026-12-06 · [GDD](../../GDD.md)

玩家在战棋格子战场上,依靠集气(SP)累积行动机会,用外功/内功/绝技/奥义与敌方阵型作战。战斗由大量天赋、阵法与 Buff 即时修正攻击,追求大数字与连击爽感——服务于"战棋式暴力美学"支柱。

## Rules

1. 战斗在 `MOVEBLOCK_MAX_X × MOVEBLOCK_MAX_Y` 的格子棋盘上进行(尺寸经 Lua 配置 `BATTLE_MOVEBLOCK_MAX_X/Y` 读取)。双方以 team 1(我方)与 team 2(敌方)区分。
2. 行动顺序由**集气制**驱动:每帧每个 `BattleSprite` 累积 `Sp += SpAddSpeed`,当 `Sp ≥ 100` 时进入行动队列(`activePersons`),依次行动;行动后 `Sp` 归零。
3. 每个有行动机会的单位轮流:移动 → 施放技能 / 使用物品 / 休息。玩家手动操控我方(team 1),敌方由 `BattleAI` 决策,可切换自动战斗(`Configer.IsAutoBattle`)。
4. 战斗全局有**时间限制** `DEFAULT_MAX_GAME_SPTIME`(默认 3000 帧),超时判负。
5. 胜利条件:敌方全部阵亡;失败条件:我方全部阵亡或超时。胜利后结算金钱/经验/元宝/物品(`BonusLogic`)。
6. 技能施放消耗**怒气**(`CostBall`)与**内力**(`CostMp`),需满足怒气充足、冷却为 0、内力充足、且未被封穴/封印(`SkillStatus.Ok`)。施放后进入冷却 `Cd`。
7. 造成伤害后:命中方累积怒气(受击方与施放方均有怒气结算),技能与角色获得经验(见 progression)。
8. 友方伤害默认关闭(`FriendlyFire=false`),同队攻击无效;除非技能 `HitSelf` 或奥义/天赋 `灵心慧质` 允许。

## Numbers

| Name | Value | Unit | What to watch in playtests |
|---|---|---|---|
| 集气速度基数 | shenfa/100 + gengu/130 | SP/帧 | 速度上限 2.2(鬼魅固定 3.5);整体夹在 [1.0, 2.5] |
| 行动阈值 | 100 | SP | — |
| 怒气上限 | 6 | 点 | `Balls` |
| 受击获得怒气概率 | 0.5 + fuyuan/200 × 0.2 | 概率 | 天赋"暴躁" +0.15,"斗魂"翻倍 |
| 暴击基础倍率 | ×1.5 | 倍 | 基础 `num24=1.5`,可被 "critical" 触发器累加 |
| 防御减免函数 | 0.9 − 0.9^(0.02 × (defence + 50)) | 倍(减伤) | `defenceDescAttack` |
| 伤害公式 | Power × (2 + 主属性/200) × 2.5 × (4 + bili/120) × (1 + 内功适配) | 点 | 详见下 |
| 攻击命中修正 | normal 难度我方 ×2、敌方 ×0.5 | 倍 | 见 progression |
| 移动力 | 2 + (身法>100/180/250 各 +1),上限 5 | 格 | 受定身/缓速/轻身/天赋修正 |
| 技能 CD 刷新周期 | 每 50 帧 −1 | 帧 | `BUFF_RUN_CYCLE` |
| 暴击概率 | fuyuan/50/20 × (1 + 内功暴击) + CriticalProbabilityAdd | 概率 | 上限 1.0 |
| 上下限浮动 | attackLow / attackUp | 点 | 详见下 |

核心攻防两面(来自 `AttackLogic.GetAttackResult`):

- **攻击**(下界 attackLow / 上界 attackUp):
  - `attackLow = Power × (2 + 主属性/200) × 2.5 × (4 + bili/120) × (1 + 内功适配)`
  - `attackUp = attackLow × (1 + 内功攻击加成)`
  - `主属性` = 按技能类型取 quanzhang/jianfa/daofa/qimen/gengu(内功取根骨)。
  - `内功适配` = 调和取 `max(Yin,Yang)/100`,否则按技能 Suit(阳正/阴负)与内功阴/阳相乘。
  - 最终伤害 = `random(attackLow, attackUp) × (暴击? ×num24 : ×1) × (1 − 防御减免)`。
- **防御**(`Role.Defence`):`150 + (10 + dingli/40 + gengu/70) × 8 × (1 + 内功防御加成)`,再经 `defenceDescAttack` 转为减伤比例。
- **终伤修正**:`attackResult.Hp` 最后按 `×(1 − 0.4×min(伤害/目标maxhp, 1))` 缩放。

## Edge cases

- **死亡保护/复活**:天赋"百足之虫"(20% 不死剩 1)、"真气护体"(mp≥2倍伤害时扣内保命)、"无尽斗志"(10% 或"我就是神"满血复活,怒气回 6)。
- **同队伤害**:同队施放技能伤害 ÷4(除奥义/灵心慧质可豁免)。伤害 ≤0 时钳制为 0。
- **致盲**:减少技能覆盖/施法范围;天赋"心眼通明"免疫致盲减益。
- **封穴/封印**:`SkillStatus.Seal` 阻止对应系技能,提示"被封印";"圣战"状态免疫一切减益。
- **超时**:`_battleTimestamp > DEFAULT_MAX_GAME_SPTIME` 直接判负。
- **怒气/内力溢出**:怒气上限 6,内力上限 maxmp;物品/技能回血回内都在 `BattleSprite.Hp/Mp` setter 中钳制。
- **休息回血回内**:见攻击后 `OnSelectRest` 公式,受"重伤"(÷2)与"封穴"(内力归 0)影响。

## Open questions

- [ASSUMPTION] 战棋棋盘尺寸、时间限制等取 Lua 配置默认值;若 XML/资源覆盖则以实际运行配置为准。
- [ASSUMPTION] 天赋数量庞大,文档仅收录有代表性的机制触发概率,未穷举全部天赋(完整列表在 `AttackLogic.cs` 中)。

## History

- 2026-12-06: 自 `BattleField.cs`、`AttackLogic.cs`、`BattleSprite.cs` 盘点编写。
