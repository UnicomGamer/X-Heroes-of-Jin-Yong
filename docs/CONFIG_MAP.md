# 配置键消费者映射

2026-12-19 · R0 交付物，R4 更新。把 [main.lua](../Assets/Resources/textassets/lua/jygame/main.lua.lua) 的 `ROOT_getConfigList` 里 50 个配置键（原文正文误写 47，表格实际 50 行）逐一映射到它们的 C# 消费点。结论：**50 个键全部有消费者，没有死配置。**

R4 起所有键已类型化为 [GameConfig](../Assets/Scripts/Runtime/Data/Core/GameConfig.cs#L15) 的强类型静态属性（字段 + 类型 + 默认值 + 说明），非 Mod 路径不再读取 Lua 配置表；`MOD_MODE` 下 [LuaManager.Init](../Assets/Scripts/Runtime/Data/Core/LuaManager.cs#L55) 在重置默认值后仍会读取 Mod 的 `ROOT_getConfigList` 覆盖同名键（旧键名只在覆盖映射中保留，包括唯一小写键 `randomBattleMusics`）。默认值与内置 `main.lua` 的逐键相等由 [GameConfigTests](../Assets/Tests/EditMode/GameConfigTests.cs) 锁定。

## 1. 读取通路的三类（R0 盘点时分组，R4 已全部改走 `GameConfig`）

| 类别 | R0 时的读取方式 | 键数量 | R4 后 |
| --- | --- | --- | --- |
| A. `CommonSettings` 静态属性代理 | [CommonSettings.cs](../Assets/Scripts/Runtime/Data/Core/CommonSettings.cs) 里一个属性读一个 Lua 键，业务代码用 `CommonSettings.XXX` | 22 | 属性保留，内部改读 `GameConfig.*` |
| B. 场景/引擎直接 `GetConfig` | [GameEngine](../Assets/Scripts/Runtime/Bootstrap/GameEngine.cs) / [MainMenu](../Assets/Scripts/Runtime/UI/MainMenu.cs) 直接按字符串取 | 4（gamestart_story / gamestart_location / MAINMENU_BG / MAINMENU_MUSIC）| 直接读 `GameConfig.*` |
| C. 功能模块直接 `GetConfigXXX` | 战斗/道具/角色/残章等模块各自按字符串取数组或数值 | 24 | 直接读 `GameConfig.*` |

## 2. 完整映射表

| 配置键 | 类型 | `GameConfig` 属性 | 消费者（文件）| 语义 |
| --- | --- | --- | --- | --- |
| MAINMENU_MUSIC | string | `MainMenuMusic` | [MainMenu.cs](../Assets/Scripts/Runtime/UI/MainMenu.cs#L155) | 主菜单音乐 |
| MAINMENU_BG | string | `MainMenuBg` | [MainMenu.cs](../Assets/Scripts/Runtime/UI/MainMenu.cs#L150) | 主菜单背景（`地图.*`，走 AB）|
| gamestart_story | string | `GameStartStory` | [GameEngine.cs](../Assets/Scripts/Runtime/Bootstrap/GameEngine.cs#L136) | 开场剧情（NewGame / NewGameJump 各 1 处）|
| gamestart_location | string | `GameStartLocation` | [GameEngine.cs](../Assets/Scripts/Runtime/Bootstrap/GameEngine.cs#L133) | 开场地点（NewGame / NewGameJump 各 1 处）|
| ZHOUMU_ATTACK_ADD | double | `ZhoumuAttackAdd` | [CommonSettings.cs](../Assets/Scripts/Runtime/Data/Core/CommonSettings.cs#L181) | 周目敌攻比例 |
| ZHOUMU_DEFENCE_ADD | double | `ZhoumuDefenceAdd` | [CommonSettings.cs](../Assets/Scripts/Runtime/Data/Core/CommonSettings.cs#L189) | 周目敌防比例 |
| ZHOUMU_HP_ADD | double | `ZhoumuHpAdd` | [CommonSettings.cs](../Assets/Scripts/Runtime/Data/Core/CommonSettings.cs#L197) | 周目敌血比例 |
| ZHOUMU_MP_ADD | double | `ZhoumuMpAdd` | [CommonSettings.cs](../Assets/Scripts/Runtime/Data/Core/CommonSettings.cs#L205) | 周目敌内比例 |
| PER_MAXLEVEL_ADD_BY_ZHOUMU | int | `PerMaxLevelAddByZhoumu` | [CommonSettings.cs](../Assets/Scripts/Runtime/Data/Core/CommonSettings.cs#L173) | 每几周目武功上限+1 |
| NPC_SKILL_LEVEL_ADD_BY_ZHOUMU | int | `NpcSkillLevelAddByZhoumu` | [Role.cs](../Assets/Scripts/Runtime/Data/Role/Role.cs#L906) | NPC 每几周目全武功+1 |
| DEFAULT_MAX_GAME_SPTIME | int | `DefaultMaxGameSptime` | [CommonSettings.cs](../Assets/Scripts/Runtime/Data/Core/CommonSettings.cs#L165) | 默认战斗上限时间 |
| CONSOLE | bool | `Console` | [CommonSettings.cs](../Assets/Scripts/Runtime/Data/Core/CommonSettings.cs#L118) | 是否开控制台 |
| MAX_INTERNALSKILL_COUNT | int | `MaxInternalSkillCount` | [CommonSettings.cs](../Assets/Scripts/Runtime/Data/Core/CommonSettings.cs#L213) | 最大内功数 |
| MAX_SKILL_COUNT | int | `MaxSkillCount` | [CommonSettings.cs](../Assets/Scripts/Runtime/Data/Core/CommonSettings.cs#L221) | 最大外功数 |
| MAX_ATTRIBUTE | int | `MaxAttribute` | [CommonSettings.cs](../Assets/Scripts/Runtime/Data/Core/CommonSettings.cs#L229) | 最大可分属性 |
| MAX_SKILL_LEVEL | int | `MaxSkillLevel` | [CommonSettings.cs](../Assets/Scripts/Runtime/Data/Core/CommonSettings.cs#L237) | 最大外功等级 |
| MAX_INTERNALSKILL_LEVEL | int | `MaxInternalSkillLevel` | [CommonSettings.cs](../Assets/Scripts/Runtime/Data/Core/CommonSettings.cs#L245) | 最大内功等级 |
| YUANBAO_DROP_RATE | double | `YuanbaoDropRate` | [CommonSettings.cs](../Assets/Scripts/Runtime/Data/Core/CommonSettings.cs#L253) | 战斗元宝掉率 |
| MAX_HPMP | int | `MaxHpMp` | [CommonSettings.cs](../Assets/Scripts/Runtime/Data/Core/CommonSettings.cs#L261)（含 Round 加成）| 血内上限 |
| MAX_HPMP_PER_ROUND | int | `MaxHpMpPerRound` | [CommonSettings.cs](../Assets/Scripts/Runtime/Data/Core/CommonSettings.cs#L261) | 每周目血内上限增量 |
| MAX_LEVEL | int | `MaxLevel` | [CommonSettings.cs](../Assets/Scripts/Runtime/Data/Core/CommonSettings.cs#L269) / [BonusLogic.cs](../Assets/Scripts/Runtime/Gameplay/BonusLogic.cs#L114) | 等级上限 |
| MAX_XIANGZI_ITEM_COUNT | int | `MaxXiangziItemCount`（默认 `8 + Round * 6`，可被旧 Mod 覆盖）| [RuntimeData.cs](../Assets/Scripts/Runtime/Gameplay/RuntimeData.cs#L147) | 箱子物品上限 |
| HARD_MODE_CANZHANG_DROPRATE | double | `HardModeCanzhangDropRate` | [BonusLogic.cs](../Assets/Scripts/Runtime/Gameplay/BonusLogic.cs#L122) | 困难残章掉率 |
| CRAZY_MODE_CANZHANG_DROPRATE | double | `CrazyModeCanzhangDropRate` | [BonusLogic.cs](../Assets/Scripts/Runtime/Gameplay/BonusLogic.cs#L126) | 炼狱+残章基础掉率 |
| CRAZY_MODE_CANZHANG_DROPRATE_PER_ROUND | double | `CrazyModeCanzhangDropRatePerRound` | [BonusLogic.cs](../Assets/Scripts/Runtime/Gameplay/BonusLogic.cs#L126) | 炼狱+残章每周期递增 |
| CANZHANG_MAX_HARD_SKILL | int | `CanzhangMaxHardSkill` | [BonusLogic.cs](../Assets/Scripts/Runtime/Gameplay/BonusLogic.cs#L136) | 外功残章最大难度 |
| CANZHANG_MAX_HARD_INTERNALSKILL | int | `CanzhangMaxHardInternalSkill` | [BonusLogic.cs](../Assets/Scripts/Runtime/Gameplay/BonusLogic.cs#L151) | 内功残章最大难度 |
| CANZHANG_DROP_RATE_INTERNAL_RATE | double | `CanzhangDropRateInternalRate` | [BonusLogic.cs](../Assets/Scripts/Runtime/Gameplay/BonusLogic.cs#L144) | 外功残章为内功倍数 |
| randomBattleMusics | string[] | `RandomBattleMusics` | [CommonSettings.cs](../Assets/Scripts/Runtime/Data/Core/CommonSettings.cs#L277) | 随机战斗音乐（R4 统一 PascalCase；旧全小写键仅在 MOD_MODE 覆盖映射保留）|
| EnemyRandomTalentsList | string[] | `EnemyRandomTalentsList` | [CommonSettings.cs](../Assets/Scripts/Runtime/Data/Core/CommonSettings.cs#L285) | 困难 NPC 随机天赋池 |
| EnemyRandomTalentListCrazy1 | string[] | `EnemyRandomTalentListCrazy1` | [CommonSettings.cs](../Assets/Scripts/Runtime/Data/Core/CommonSettings.cs#L293) | 炼狱/无悔天赋池1 |
| EnemyRandomTalentListCrazy2 | string[] | `EnemyRandomTalentListCrazy2` | [CommonSettings.cs](../Assets/Scripts/Runtime/Data/Core/CommonSettings.cs#L301) | 炼狱/无悔天赋池2 |
| EnemyRandomTalentListCrazy3 | string[] | `EnemyRandomTalentListCrazy3` | [CommonSettings.cs](../Assets/Scripts/Runtime/Data/Core/CommonSettings.cs#L309) | 炼狱/无悔天赋池3 |
| SMALLGAME_MAX_ATTRIBUTE | int | `SmallGameMaxAttribute` | [CommonSettings.cs](../Assets/Scripts/Runtime/Data/Core/CommonSettings.cs#L317) | 同福客栈小游戏属性上限 |
| AOYI_SOUND_FEMALE | string[] | `AoyiSoundFemale` | [BattleField.cs](../Assets/Scripts/Runtime/Combat/BattleField.cs#L1316) | 奥义呐喊女声 |
| AOYI_SOUND_MALE | string[] | `AoyiSoundMale` | [BattleField.cs](../Assets/Scripts/Runtime/Combat/BattleField.cs#L1321) | 奥义呐喊男声 |
| AOYI_EFFECT | string[] | `AoyiEffect` | [BattleField.cs](../Assets/Scripts/Runtime/Combat/BattleField.cs#L1317) | 奥义音效（男女声各 1 处）|
| ZHENLONG_WUQI | string[] | `ZhenlongWuqi` | [ZhenlongqijuLogic.cs](../Assets/Scripts/Runtime/Gameplay/ZhenlongqijuLogic.cs#L15) | 珍珑武器 |
| ZHENLONG_FANGJU | string[] | `ZhenlongFangju` | [ZhenlongqijuLogic.cs](../Assets/Scripts/Runtime/Gameplay/ZhenlongqijuLogic.cs#L17) | 珍珑防具 |
| ZHENLONG_SHIPIN | string[] | `ZhenlongShipin` | [ZhenlongqijuLogic.cs](../Assets/Scripts/Runtime/Gameplay/ZhenlongqijuLogic.cs#L19) | 珍珑饰品 |
| BUFF_LIST | string[] | `BuffList` | [Buff.cs](../Assets/Scripts/Runtime/Data/Combat/Buff.cs#L8) | BUFF 列表 |
| DEBUFF_LIST | string[] | `DebuffList` | [Buff.cs](../Assets/Scripts/Runtime/Data/Combat/Buff.cs#L10) | DEBUFF 列表 |
| BATTLE_SPEEDUP_RATE | double | `BattleSpeedupRate` | [BattleConfigUI.cs](../Assets/Scripts/Runtime/UI/BattleConfigUI.cs#L29) | 战斗加速倍速 |
| BATTLE_MOVEBLOCK_MAX_X | int | `BattleMoveBlockMaxX` | [BattleField.cs](../Assets/Scripts/Runtime/Combat/BattleField.cs#L182) | 战斗格横向数 |
| BATTLE_MOVEBLOCK_MAX_Y | int | `BattleMoveBlockMaxY` | [BattleField.cs](../Assets/Scripts/Runtime/Combat/BattleField.cs#L190) | 战斗格纵向数 |
| BATTLE_MOVEBLOCK_LENGTH | int | `BattleMoveBlockLength` | [BattleField.cs](../Assets/Scripts/Runtime/Combat/BattleField.cs#L567) | 格子长 |
| BATTLE_MOVEBLOCK_WIDTH | int | `BattleMoveBlockWidth` | [BattleField.cs](../Assets/Scripts/Runtime/Combat/BattleField.cs#L572) | 格子宽 |
| BATTLE_MOVEBLOCK_MARGIN_RIGHT | int | `BattleMoveBlockMarginRight` | [BattleField.cs](../Assets/Scripts/Runtime/Combat/BattleField.cs#L567) | 右边距（格数）|
| BATTLE_MOVEBLOCK_MARGIN_TOP | int | `BattleMoveBlockMarginTop` | [BattleField.cs](../Assets/Scripts/Runtime/Combat/BattleField.cs#L572) | 上边距（格数）|
| BATTLE_MOVEBLOCK_SCALE | double | `BattleMoveBlockScale` | [BattleBlock.cs](../Assets/Scripts/Runtime/Combat/BattleBlock.cs#L17) | 格子缩放 |

## 3. 盘点过程中发现的问题（R4 已处理）

以下不是「死配置」，而是配置读取方式上的隐患，已在 R4 类型化时统一消除，记入 [ROADMAP 问题清单](ROADMAP.md#问题清单统一跟踪) #8/#9：

1. **读取机制分散**：R0 时同一批配置被三种方式读（CommonSettings 代理 / 场景直接 GetConfig / 模块直接 GetConfigXXX），类型靠字符串 `GetConfig<T>` 强制转型，无编译期约束。**R4 已收敛**：全部改为 `GameConfig.<属性>`，强类型、编译期检查。
2. **`GetConfig<T>` 缺缺失键报错**：旧实现取不存在的键会静默返回默认值。**R4 已移除 `GetConfig*`**；`MOD_MODE` 覆盖层只按已知旧键映射读取，类型不匹配时 `Debug.LogWarning` 并保留默认值。
3. **`randomBattleMusics` 是唯一的全小写键**：**R4 统一为 `GameConfig.RandomBattleMusics`**，旧全小写键仅存在于 `MOD_MODE` 兼容覆盖映射中。
4. **数组值顺序与元素一致**：**R4 由 [GameConfigTests.DefaultsMatchLegacyMainLuaTable](../Assets/Tests/EditMode/GameConfigTests.cs) 逐键比对内置 `main.lua`**（含 4 个天赋池、3 个珍珑数组、奥义音效数组的顺序与元素）。
