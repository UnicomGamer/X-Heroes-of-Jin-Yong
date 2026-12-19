# 配置键消费者映射

2026-12-19 · R0 交付物。把 [main.lua](../Assets/Resources/textassets/lua/jygame/main.lua.lua) 的 `ROOT_getConfigList` 里 47 个配置键，逐一映射到它们的 C# 消费点。结论：**47 个键全部有消费者，没有死配置。**

这是 [R4「配置类型化」](ROADMAP.md#r4--真逻辑与配置回-c) 的前置。读法：每个键 → 谁读 → 什么类型 → 语义。迁移时以此表为基准，逐键转成 `GameConfig` 字段。

## 1. 读取通路的三类（迁移顺序按此分组）

| 类别 | 说明 | 键数量 |
| --- | --- | --- |
| A. `CommonSettings` 静态属性代理 | [CommonSettings.cs](../Assets/Scripts/Runtime/Core/CommonSettings.cs) 里一个属性读一个 Lua 键，业务代码用 `CommonSettings.XXX` | 约 22 |
| B. 场景/引擎直接 `GetConfig` | [GameEngine](../Assets/Scripts/Runtime/Core/GameEngine.cs) / [MainMenu](../Assets/Scripts/Runtime/UI/MainMenu.cs) 直接按字符串取 | 4（gamestart_story / gamestart_location / MAINMENU_BG / MAINMENU_MUSIC）|
| C. 功能模块直接 `GetConfigXXX` | 战斗/道具/角色/残章等模块各自按字符串取数组或数值 | 约 21 |

## 2. 完整映射表

| 配置键 | 类型 | 消费者（文件）| 语义 |
| --- | --- | --- | --- |
| MAINMENU_MUSIC | string | [MainMenu.cs](../Assets/Scripts/Runtime/UI/MainMenu.cs#L155) | 主菜单音乐 |
| MAINMENU_BG | string | [MainMenu.cs](../Assets/Scripts/Runtime/UI/MainMenu.cs#L150) | 主菜单背景（`地图.*`，走 AB）|
| gamestart_story | string | [GameEngine.cs](../Assets/Scripts/Runtime/Core/GameEngine.cs#L128) | 开场剧情 |
| gamestart_location | string | [GameEngine.cs](../Assets/Scripts/Runtime/Core/GameEngine.cs#L125) | 开场地点 |
| ZHOUMU_ATTACK_ADD | double | CommonSettings | 周目敌攻比例 |
| ZHOUMU_DEFENCE_ADD | double | CommonSettings | 周目敌防比例 |
| ZHOUMU_HP_ADD | double | CommonSettings | 周目敌血比例 |
| ZHOUMU_MP_ADD | double | CommonSettings | 周目敌内比例 |
| PER_MAXLEVEL_ADD_BY_ZHOUMU | int | CommonSettings | 每几周目武功上限+1 |
| NPC_SKILL_LEVEL_ADD_BY_ZHOUMU | int | [Role.cs](../Assets/Scripts/Runtime/Role/Role.cs#L898) | NPC 每几周目全武功+1 |
| DEFAULT_MAX_GAME_SPTIME | int | CommonSettings | 默认战斗上限时间 |
| CONSOLE | bool | CommonSettings | 是否开控制台 |
| MAX_INTERNALSKILL_COUNT | int | CommonSettings | 最大内功数 |
| MAX_SKILL_COUNT | int | CommonSettings | 最大外功数 |
| MAX_ATTRIBUTE | int | CommonSettings | 最大可分属性 |
| MAX_SKILL_LEVEL | int | CommonSettings | 最大外功等级 |
| MAX_INTERNALSKILL_LEVEL | int | CommonSettings | 最大内功等级 |
| YUANBAO_DROP_RATE | double | CommonSettings | 战斗元宝掉率 |
| MAX_HPMP | int | CommonSettings（含 Round 加成）| 血内上限 |
| MAX_HPMP_PER_ROUND | int | CommonSettings | 每周目血内上限增量 |
| MAX_LEVEL | int | CommonSettings | 等级上限 |
| MAX_XIANGZI_ITEM_COUNT | int | [RuntimeData.cs](../Assets/Scripts/Runtime/Core/RuntimeData.cs#L148) | 箱子物品上限 |
| HARD_MODE_CANZHANG_DROPRATE | double | [BonusLogic.cs](../Assets/Scripts/Runtime/Role/BonusLogic.cs) | 困难残章掉率 |
| CRAZY_MODE_CANZHANG_DROPRATE | double | BonusLogic | 炼狱+残章基础掉率 |
| CRAZY_MODE_CANZHANG_DROPRATE_PER_ROUND | double | BonusLogic | 炼狱+残章每周期递增 |
| CANZHANG_MAX_HARD_SKILL | int | BonusLogic | 外功残章最大难度 |
| CANZHANG_MAX_HARD_INTERNALSKILL | int | BonusLogic | 内功残章最大难度 |
| CANZHANG_DROP_RATE_INTERNAL_RATE | double | BonusLogic | 外功残章为内功倍数 |
| randomBattleMusics | string[] | CommonSettings | 随机战斗音乐（注：全小写，区别于其余大写键）|
| EnemyRandomTalentsList | string[] | CommonSettings | 困难 NPC 随机天赋池 |
| EnemyRandomTalentListCrazy1 | string[] | CommonSettings | 炼狱/无悔天赋池1 |
| EnemyRandomTalentListCrazy2 | string[] | CommonSettings | 炼狱/无悔天赋池2 |
| EnemyRandomTalentListCrazy3 | string[] | CommonSettings | 炼狱/无悔天赋池3 |
| SMALLGAME_MAX_ATTRIBUTE | int | CommonSettings | 同福客栈小游戏属性上限 |
| AOYI_SOUND_FEMALE | string[] | [BattleField.cs](../Assets/Scripts/Runtime/Combat/BattleField.cs) | 奥义呐喊女声 |
| AOYI_SOUND_MALE | string[] | BattleField | 奥义呐喊男声 |
| AOYI_EFFECT | string[] | BattleField | 奥义音效 |
| ZHENLONG_WUQI | string[] | [ZhenlongqijuLogic.cs](../Assets/Scripts/Runtime/Minigame/ZhenlongqijuLogic.cs#L15) | 珍珑武器 |
| ZHENLONG_FANGJU | string[] | ZhenlongqijuLogic | 珍珑防具 |
| ZHENLONG_SHIPIN | string[] | ZhenlongqijuLogic | 珍珑饰品 |
| BUFF_LIST | string[] | [Buff.cs](../Assets/Scripts/Runtime/Combat/Buff.cs#L8) | BUFF 列表 |
| DEBUFF_LIST | string[] | Buff | DEBUFF 列表 |
| BATTLE_SPEEDUP_RATE | double | [BattleConfigUI.cs](../Assets/Scripts/Runtime/UI/BattleConfigUI.cs#L29) | 战斗加速倍速 |
| BATTLE_MOVEBLOCK_MAX_X | int | [BattleField.cs](../Assets/Scripts/Runtime/Combat/BattleField.cs#L183) | 战斗格横向数 |
| BATTLE_MOVEBLOCK_MAX_Y | int | BattleField | 战斗格纵向数 |
| BATTLE_MOVEBLOCK_LENGTH | int | BattleField | 格子长 |
| BATTLE_MOVEBLOCK_WIDTH | int | BattleField | 格子宽 |
| BATTLE_MOVEBLOCK_MARGIN_RIGHT | int | BattleField | 右边距（格数）|
| BATTLE_MOVEBLOCK_MARGIN_TOP | int | BattleField | 上边距（格数）|
| BATTLE_MOVEBLOCK_SCALE | double | [BattleBlock.cs](../Assets/Scripts/Runtime/Combat/BattleBlock.cs#L17) | 格子缩放 |

## 3. 盘点过程中发现的问题

以下不是「死配置」，而是配置读取方式上的隐患，记入 [ROADMAP 问题清单](ROADMAP.md#问题清单统一跟踪)：

1. **读取机制分散**：同一批配置被三种方式读（CommonSettings 代理 / 场景直接 GetConfig / 模块直接 GetConfigXXX），类型靠字符串 `GetConfig<T>` 强制转型，无编译期约束，键名拼错只会在运行时返回默认值或抛异常。
2. **`GetConfig<T>` 无缺失键报错**：取一个不存在的键会返回默认值（如 `string` null / `int` 0），不会告警。迁移成强类型 `GameConfig` 时要补「键缺失即报错」的语义，否则静默吞错。
3. **`randomBattleMusics` 是唯一的全小写键**，与其余 46 个大写键风格不一致，易漏。
4. **数组值靠 `LuaTool.MakeStringArray` 在 Lua 侧构造**，迁移 C# 时要保持数组顺序和元素一致（尤其 4 个天赋池、3 个珍珑数组、奥义音效数组）。
