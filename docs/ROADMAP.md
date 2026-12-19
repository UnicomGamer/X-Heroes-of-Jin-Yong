# 开发路线图

2026-12-19 · 把四份文档收敛成一份执行顺序：[现状](ARCHITECTURE_CURRENT.md) → [脚本盘点](SCRIPT_AND_MOD_INVENTORY.md) → [回归基线](GAMEPLAY_REGRESSION.md) → [目标架构](ARCHITECTURE.md)。待修复项见 [问题清单](#问题清单统一跟踪)。

**原则：每一步都能编译、能过回归，不做大爆炸重构。** 数值保真（D-002）是铁律，迁移前后用同一套断言锁死原版公式。

## 阶段总览

| 阶段 | 目标 | 产出 | 依赖 |
| --- | --- | --- | --- |
| R0 | 补链路 / 立断言 | 战斗数值测试 + 配置消费者映射 | 无（先行）|
| R1 | 修入口缺陷 + 建测试护栏 | `case "battle"` 修复 + 黑屏根因 | R0 |
| R2 | 扩展接口收敛 | `IExtension` + 注册表 + 默认实现 | R1 |
| R3 | 运行时解耦 ✅ | LuaManager 拆「运行时封装 / 业务入口」 | R2 |
| R4 | 真逻辑与配置回 C# ✅ | RollRoleService 移植 + 类型化 Config | R3 |
| R5 | 程序集分层 ✅ | 11 程序集的目标边界 | R4 |
| R6 | 接 HybridCLR、移除 xLua | Mod 程序集热更 | R5 |

## R0 — 补链路，立断言（先行）

在动任何运行时之前，把「看不见的账」先看清。

- [x] **补配置键消费者映射**。产出 [CONFIG_MAP.md](CONFIG_MAP.md)：50 键全部有消费者、无死配置，分「CommonSettings 代理 / 场景直接 GetConfig / 模块直接 GetConfigXXX」三类读取通路，是 R4 类型化 Config 的前置。
- [x] **战斗数值独立测试**。R5 从 [GetAttackResult](../Assets/Scripts/Runtime/Combat/AttackLogic.cs#L1274) 抽出纯函数 [BattleSimulation](../Assets/Scripts/Runtime/Combat/BattleSimulation.cs)（技能属性、属性克制、回合倍率、攻防核心与减伤），`AttackLogic` 调用它并保持原公式表达式不变；新增 [BattleSimulationTests](../Assets/Tests/EditMode/BattleSimulationTests.cs) 8 个用例锁定 golden 数值与团队缩放/珍珑/调和分支，D-002 回归闸门由公式断言接棒（随机源仍为 [Tools](../Assets/Scripts/Runtime/Infrastructure/Core/Tools.cs#L20) 的 `System.Random`，不依赖 UnityEngine.Random）。
- [x] **查 Lua 残留**。`logic/system/common/3rd` 是彻底残留：主入口 `ROOT_getLuaFiles` 只 require 9 个 `jygame/*.lua`，这 9 个脚本无一依赖 logic 栈，LuaManager/LuaTool 也未额外加载——可安全删除（留到 R3 清理）。

## R1 — 修入口缺陷 + 建护栏 ✅

- [x] **修 `case "battle"` 入口空引用**（[回归 §6-1](GAMEPLAY_REGRESSION.md#6-发现的问题回归基线)）：定性更正为无人调用的死分支，正常剧情战斗走 MapUI `case "BATTLE"` 已正确设 key；实际修复为在 [RoleSelectUI.Start](../Assets/Scripts/Runtime/UI/RoleSelectUI.cs#L25) 取不到 Battle 时 `LogError` 并返回。回归「剧情 → 普通战斗 → 选人」通过。
- [x] **定位主菜单背景纯黑**：根因是 `maps` AssetBundle 只在经过 `Loading(MainMenu)` 时加载，直接打开 MainMenu 场景 Play 时 `MapAssets=null`。已在 [MainMenu.Start](../Assets/Scripts/Runtime/UI/MainMenu.cs#L96) 检测 AB 未就绪时协程补加载；实测直接 Play 后 AB 就绪、背景 sprite 加载成功。

## R2 — 扩展接口收敛（最关键的架构步） ✅

盘点结论：30 个 C#→Lua 入口中，23 个是扩展回调（7 组接口），7 个是 `ROLLROLE_*` 真逻辑（留 R4）；`ROOT_getLuaFiles` / `ROOT_getConfigList` 属 Lua 运行时配置加载。这一步只收敛扩展回调，**不切任何运行时**。

- [x] 在 `Game.Mod.Abstraction` 定义 7 组 `IExtension` 接口与注册表：[IExtensions.cs](../Assets/Scripts/Runtime/Mod/Abstraction/IExtensions.cs)、[ExtensionRegistry.cs](../Assets/Scripts/Runtime/Mod/Abstraction/ExtensionRegistry.cs)（7 个槽位 + `Register` 重载 + `Revision`）。
- [x] 8 个 `_extend` Lua 示例的默认值内联为默认实现，放在 [Mod/Abstraction/Defaults/](../Assets/Scripts/Runtime/Mod/Abstraction/Defaults/)（6 个）与 [Gameplay/DefaultStoryExtension.cs](../Assets/Scripts/Runtime/Gameplay/DefaultStoryExtension.cs)（`triggerlogic.lua` + `GameEngine.lua` 归入 Story）：`DefaultBattleExtension`/`DefaultAttackExtension`/`DefaultBuffExtension`/`DefaultSkillExtension`/`DefaultAIExtension`/`DefaultItemExtension`/`DefaultStoryExtension`。
- [x] 23 处扩展调用点改走 `ExtensionRegistry.<Group>.<Method>`；`RollRoleUI` 的 7 处 `ROLLROLE_*` 仍直接调 Lua，留 R4。
- [x] 「Lua 适配器」实现：[LuaExtensionAdapter.cs](../Assets/Scripts/Runtime/Mod/Loader/LuaExtensionAdapter.cs) 原样转发回 7 组旧 Lua 回调。[ModManager.SetCurrentMod](../Assets/Scripts/Runtime/Mod/Loader/ModManager.cs#L29) 调用 `ExtensionRegistry.InstallForEnvironment()`——`MOD_MODE` 下装 Lua 适配器（旧 Mod 的 `jygame/*.lua` 仍生效），非 Mod 用 C# 默认实现。
- [x] 回归：EditMode 30 用例全过（新增 [ExtensionRegistryTests](../Assets/Tests/EditMode/ExtensionRegistryTests.cs) 4 个）；Play Mode 走通 MainMenu→创角→Map→选人→自动战斗 Win，无新报错。默认 Lua 示例的潜在缺陷与缓存问题见问题清单 #10–#12。

## R3 — 运行时解耦 ✅

- [x] 拆 [LuaManager](../Assets/Scripts/Runtime/Data/Core/LuaManager.cs#L12) 成「运行时封装」+「业务入口」：
  - 运行时封装层 [UI/Scripting/](../Assets/Scripts/Runtime/UI/Scripting/)：[LuaScriptRuntime.cs](../Assets/Scripts/Runtime/UI/Scripting/LuaScriptRuntime.cs#L21) 独占 `LuaEnv` 生命周期、[JyGameLuaLoader](../Assets/Scripts/Runtime/UI/Scripting/LuaScriptRuntime.cs#L46) 模块加载器、原始 `Call/Call<T>/CallWithIntReturn`、配置表读取与 Lua 表/回调转换；[LuaTool.cs](../Assets/Scripts/Runtime/UI/Scripting/LuaTool.cs#L13) 作为 Lua 脚本桥接工具；[LuaItemResultView.cs](../Assets/Scripts/Runtime/UI/Scripting/LuaItemResultView.cs) 仅在旧 Mod Lua 回调期间把 ItemResult 展开为可读写视图并同步回 C#。
  - 业务入口 [LuaManager](../Assets/Scripts/Runtime/Data/Core/LuaManager.cs) 只保留 `GetConfig*` 缓存与 `Call` 语义转发，不再引用 xLua 类型；`Init/Reload` 清缓存后委托运行时封装层，[LuaSmokeTests](../Assets/Tests/EditMode/LuaSmokeTests.cs#L14) 的程序集断言改走 `LuaScriptRuntime`。（R4 已把配置读取移入 `GameConfig`，`LuaManager` 仅剩 `Call` 与初始化转发。）
- [x] 5 个 `using XLua` 文件收敛：R3 前为 LuaManager（环境宿主）+ BattleField/ItemResult/RollRoleUI/LuaTool（协议）；现在只有 `UI/Scripting/` 下 3 个文件（`LuaScriptRuntime`、`LuaTool`、`LuaItemResultView`）触碰 xLua 类型。[ItemResult.data](../Assets/Scripts/Runtime/Data/Item/ItemResult.cs#L29) 从 `LuaTable` 换成 [ItemResultData](../Assets/Scripts/Runtime/Data/Item/ItemResultData.cs#L9)（`DefaultItemExtension` 直接读写，Lua 适配器经 `LuaItemResultView` 同步）；[RollRoleUI.LoadSelection](../Assets/Scripts/Runtime/UI/RollRoleUI.cs#L88) 改收 `object` 并在封装层转换；[BattleField.SpritesTable](../Assets/Scripts/Runtime/Combat/BattleField.cs#L206) 返回 object（运行时为真实 Lua 表）。`RollRoleUI` 的 `[LuaCallCSharp]` 标记同步移除，生成包装仍保留（问题 #14）。
- [x] 5 个 xLua asmref 边界摸清（详见 [SCRIPT_AND_MOD_INVENTORY §6](SCRIPT_AND_MOD_INVENTORY.md#6-lua-运行时xlua-集成点)）：根 [Game.Runtime.asmref](../Assets/XLua/Game.Runtime.asmref)（R5 后 asmref 指向 `Game.UI`）编入 100 个 `.cs` = Src 23 环境宿主 + Gen 54 协议/绑定生成（含 18 个样例 wrap）+ Examples 18 + Tutorial 5 样例；其余 4 个 Editor asmref 编入 `Game.Editor` 的 9 个代码生成工具/配置（`Src/Editor` 5、`Editor` 2、`Examples/*/Editor` 2），不进运行时。样例噪音记入问题 #13。
- [x] 回归：EditMode 34 用例全过（新增 [RuntimeDecouplingTests](../Assets/Tests/EditMode/RuntimeDecouplingTests.cs) 4 个）；Play Mode MainMenu→创角（10 问/难度/姓名/头像/欢迎）→Map→测试战斗自动战斗 Win，无新报错。

## R4 — 真逻辑与配置回 C# ✅

- [x] **移植 rollrole.lua 446 行**成 [RollRoleService](../Assets/Scripts/Runtime/UI/RollRoleService.cs#L12)：完整覆盖 10 问、难度选项（周目/AutoSaveOnly）、按答案配平属性/金钱/物品/天赋/动画、随机修正、周目奖励与霹雳堂试炼奖励；[RollRoleUI](../Assets/Scripts/Runtime/UI/RollRoleUI.cs#L131) 非 Mod 路径改走 C# 流程（`MOD_MODE` 下保留旧 `ROLLROLE_*` Lua 覆盖供旧 Mod 使用）。难度/周目/AutoSaveOnly 输入与 [GameEngine.NewGame](../Assets/Scripts/Runtime/Bootstrap/GameEngine.cs#L130) 对齐，新增 [RollRoleServiceTests](../Assets/Tests/EditMode/RollRoleServiceTests.cs)（12 个用例：旧 7 个难度分支等价断言、题目/头像/奖励队友数据、随机修正总和 +40、周目/试炼奖励分段，以及全部 q1–q7 选项与难度矩阵的 Lua-vs-C# 逐分支差分相等）。
- [x] **配置类型化**：`main.lua` 的 `ROOT_getConfigList` 50 键 → [GameConfig](../Assets/Scripts/Runtime/Data/Core/GameConfig.cs#L15)（强类型属性 + 默认值 + 说明），运行时不再使用 `Dictionary<string,object>` 强制转型；[LuaManager](../Assets/Scripts/Runtime/Data/Core/LuaManager.cs#L12) 删除 `GetConfig*`，只保留 `Call` 转发与初始化转发。`MOD_MODE` 下 `Init(true)` 在重置默认值后读取旧 `ROOT_getConfigList`（经 `LuaScriptRuntime`）覆盖同名键以兼容旧 Mod 数值配置；[CommonSettings](../Assets/Scripts/Runtime/Data/Core/CommonSettings.cs) 等 11 个消费者的 55 处读取全部改走 `GameConfig.*`。新增 [GameConfigTests](../Assets/Tests/EditMode/GameConfigTests.cs)（2 个用例：50 个默认值与内置 `main.lua` 逐键相等、Mod 覆盖生效且未覆盖键保持默认）。
- [x] 保留旧 [RollRoleLuaTests](../Assets/Tests/EditMode/RollRoleLuaTests.cs) 等价断言，迁移后仍通过（Lua 参考路径与 C# 实现由差分断言锁死）。
- [x] 回归：EditMode 48 用例全过（原 34 + GameConfigTests 2 + RollRoleServiceTests 12）；Play Mode 非 Mod 路径走通 MainMenu→创角（10 问/难度/姓名/头像/欢迎/重置/确认）→Map→测试战斗自动战斗 Win，无新报错。

## R5 — 程序集分层 ✅

按目标架构 §3 的 11 程序集，分步拆，每步能编译能回归：

- [x] 抽 `Game.Data`（91 个 `.cs`：领域类型/资源数据/序列化 + `DataRegistry`/`DataHooks`/`ILuaRuntime`/`Contracts`）与基础设施 `Game.Runtime`（8 个 `.cs`：日志、输入、工具、协程、通用回调，引用 UI/Tweening/InputSystem），`Game.Legacy` 移除。`Game.Save`（10 个）与 `Game.Resource`（13 个）独立成组；`Game.Mod.Abstraction`（8 个）只依赖 Runtime/Data，`Game.Mod.Loader`（2 个）承载 `ModManager` 与 `LuaExtensionAdapter`。
- [x] 抽 `Game.Combat`（13 个 `.cs`：战斗规则/Buff/AI/`BattleSimulation`），`AttackLogic.GetAttackResult` 改为调用纯函数 [BattleSimulation](../Assets/Scripts/Runtime/Combat/BattleSimulation.cs)，立即补 R0 挂起的 [BattleSimulationTests](../Assets/Tests/EditMode/BattleSimulationTests.cs)（8 个用例：主公式 golden、团队缩放、珍珑、调和/负契合、减伤，锁定 D-002）。UI/Data 反向依赖通过 `DataHooks` 与 `ComponentInterfaces` 接口注入，不再引用 Combat 具体类型。
- [x] 抽 `Game.Story`（2 个 `.cs`）与 `Game.Gameplay`（6 个 `.cs`）：[StoryFlow](../Assets/Scripts/Runtime/Story/StoryFlow.cs) 承接剧情游标/结果/跳对白与结果条件匹配（新增 [StoryFlowTests](../Assets/Tests/EditMode/StoryFlowTests.cs) 5 个用例），[TriggerLogic](../Assets/Scripts/Runtime/Story/TriggerLogic.cs) 归属 `Game.Story`；`RuntimeData`（`Game.Gameplay`）通过 `IGameSession`/`IMapScene` 接口访问引擎与地图，`GameEngine` 实现 `IGameSession` 并由 `RuntimeData.SessionFactory` 注册，`MapUI` 实现 `IMapScene` 并显式注册到 `RuntimeData.mapUI`，删除 `roleSelectUI`/`battleFieldUI` 双向引用与 `mapUI` 反向 new；`RuntimeData` 的 `judgeFinishTask` 改为走 `DataHooks.JudgeCondition`。MapUI 的 `ExecuteAction` 大 switch 因与各 UI 面板深度耦合仍留在 `Game.UI`（记入问题 #16）。
- [x] `Game.UI`/`Game.Bootstrap`/`Game.Mod.*` 收尾：11 个 asmdef 全部落地，`Game.UI`（66 个 `.cs` + `UI/Scripting/` 4 个 xLua 封装文件 + via asmref 的 XLua 100 个 `.cs`）持有全部界面与脚本运行时边界，`Game.Bootstrap`（1 个 `.cs`：`GameEngine`）依赖全部下层；[Game.Editor.asmdef](../Assets/Scripts/Editor/Game.Editor.asmdef) 改引 `Game.UI`，测试程序集新增 [AssemblyLayeringTests](../Assets/Tests/EditMode/AssemblyLayeringTests.cs) 2 个用例锁定 11 个类型所属程序集与依赖方向（禁止 Gameplay→Combat/Story/UI/Bootstrap 等反向引用）。
- [x] 回归：编译 0 错误；EditMode **63/63** 通过（原 48 + BattleSimulationTests 8 + StoryFlowTests 5 + AssemblyLayeringTests 2）；Play Mode 非 Mod 路径走通 MainMenu→创角（10 问/难度/姓名/头像/欢迎/确认）→Map（队伍 1 人、金币 6100）→测试战斗自动战斗 `Acting`→`Win`（存活 5/5），无新增 error；Play Mode 写入的 `gamedata/moddata.xml` 已还原，未触碰真实存档。

## R6 — 接 HybridCLR、移除 xLua

- [ ] **先核 HybridCLR 官方文档**，定 Mod 程序集载体格式（dll/AB/签名/从 modcache 装载/IL2CPP 移动端），不靠印象。
- [ ] 接 HybridCLR，装载一个最小 Mod 扩展程序集跑通 R2 的一个接口。
- [ ] 数据/资源/存档隔离保留为 Mod 基础能力，多 Mod 合并规则（R5 之后单独一项）。
- [ ] 移除 xLua：确认旧 Mod 兼容决策（保留适配器 → 不移除；给迁移期 → 限期移除）。

---

## 问题清单（统一跟踪）

| # | 发现 | 来源 | 状态 | 处理阶段 |
| --- | --- | --- | --- | --- |
| 1 | `case "battle"` 入口空引用，普通战斗进不去选人 | 回归 §6-1 | ✅ 已修（更正定性：`case "battle"` 是无人调用+无数据驱动的死分支，正常剧情战斗走 MapUI `case "BATTLE"` 已正确设 key；本次在 [RoleSelectUI.Start](../Assets/Scripts/Runtime/UI/RoleSelectUI.cs#L25) 加 null 防护+明确报错）| R1 |
| 2 | 主菜单/大地图背景纯黑：`maps` AssetBundle 只在经过 `Loading(MainMenu)` 场景时加载，直接打开 MainMenu 场景 Play 时 `MapAssets=null` | 本轮反馈 + 实测坐实 | ✅ 已修（[MainMenu.Start](../Assets/Scripts/Runtime/UI/MainMenu.cs#L96) 检测 AB 未就绪时协程补加载，实测「直接 Play MainMenu」后 AB 就绪、背景 sprite 加载成功）| R1 |
| 3 | `main.lua` 配置键消费者映射缺失 | 盘点 §11-1 | ✅ 已补（见 [CONFIG_MAP.md](CONFIG_MAP.md)：50 键全部有消费者，无死配置）| R0 |
| 4 | `logic/system/common/3rd` Lua 是否仍被 require | 盘点 §11-2 | ✅ 已查（彻底残留，不被运行时的 9 个 `jygame/*.lua` 引用，可删）| R0 |
| 5 | 多 Mod 合并规则缺失（当前单 `CurrentMod`）| 盘点 §11-4 | 待设计 | R5 后 |
| 6 | HybridCLR Mod 程序集载体格式未定 | 目标架构 §9-1 | 待核 | R6 |
| 7 | 旧 Mod Lua 兼容边界（永久 vs 迁移期）| 目标架构 §9-2 | 待决 | R6 |
| 8 | 配置读取机制分散 + `GetConfig<T>` 缺键静默返回默认值（吞错）| CONFIG_MAP §3 | ✅ 已改（R4 强类型 `GameConfig` 50 属性编译期约束；旧 `GetConfig*` 已移除，MOD_MODE 覆盖仅按已知旧键映射）| R4 |
| 9 | `randomBattleMusics` 是唯一全小写键，风格不一致易漏 | CONFIG_MAP §3 | ✅ 已统一为 `GameConfig.RandomBattleMusics`（PascalCase 属性；旧全小写键仅在 MOD_MODE 覆盖映射中保留）| R4 |
| 10 | 默认 Lua 示例脚本潜在缺陷：`AddBuff(name,level,round)` 三参重载不存在（C# 方法名是 `Addbuff`）；`RuntimeData.Instance.MapUI` 大小写错误（字段是 `mapUI`）| R2 对译时发现 | ✅ 已在 C# 默认实现按意图处理（`Addbuff` / `mapUI`）；示例天赋与指令不在原版数据中，旧 Mod 走 Lua 适配器行为不变 | R2 |
| 11 | 默认 Lua `AttackLogic_extendSpecialSkill` 的 `math.abs(a, b)` 只取首参（注释本意似为双方臂力差），原版数据无「扳手腕」 | R2 对译时发现 | 待确认（C# 默认实现按行为等价只取攻击者臂力并加注释；确认后改一处即可）| 待定 |
| 12 | `TriggerLogic` 的扩展条件名列表首次加载后永不刷新，切换 Mod / 重载 Lua 后失效 | R2 改造时发现 | ✅ 已修（缓存随 `ExtensionRegistry.Revision` 失效）| R2 |
| 13 | xLua 根 asmref 把 Examples 18 + Tutorial 5 + 样例 Gen wrap 18（共 41 个样例相关文件）编进运行时程序集（R5 后为 `Game.UI`）；4 个 Editor asmref 还包含 2 个样例编辑器脚本 | R3 asmref 边界盘点 | 待清理（保留 Src 环境宿主 + 必要 Gen wrap，样例/教程移出编译或删除）| R6 |
| 14 | `RollRoleUI` 的 `[LuaCallCSharp]` 标记在 R3 移除以让业务文件不触碰 xLua；签入的 [Game_UI_RollRoleUIWrap.cs](../Assets/XLua/Gen/Game_UI_RollRoleUIWrap.cs) 仍生效，但重跑 xLua 生成器会丢失该 wrap | R3 改造时发现 | 待处理（R4 已把非 Mod 创角移到 C#；`MOD_MODE` 旧 Lua 路径仍需该 wrap 与 `LoadSelection(object,object)`，R6 移除 Lua 路径时一并处理）| R6 |
| 15 | 非 Mod 路径改用 C# 后，内置 `main.lua`/`rollrole.lua` 与 `GameConfig`/`RollRoleService` 存在双份数据源（漂移风险）| R4 移植时发现 | 已由 [GameConfigTests](../Assets/Tests/EditMode/GameConfigTests.cs) 与 [RollRoleServiceTests](../Assets/Tests/EditMode/RollRoleServiceTests.cs) 逐键/逐分支差分断言锁死；R6 移除 Lua 路径时决定旧脚本去留 | R6 |
| 16 | `MapUI.ExecuteAction` 的 40+ action `switch` 仍留在 `Game.UI`，剧情条件与游标状态机虽已移到 `Game.Story`，具体动作仍直接操作各 UI 面板 | R5 拆分时发现 | 已记录；后续如继续解耦可将动作执行器与 UI 宿主接口分离（不阻塞 R6）| 待定 |

## 下一步

R0–R5 已完成。下一步进入 **R6（接 HybridCLR、移除 xLua）**：先核对 HybridCLR 官方文档确定 Mod 程序集载体格式，接入最小 Mod 扩展程序集，再按旧 Mod 兼容决策处理 xLua 与样例/教程噪音（问题 #6/#7/#11/#13/#14/#15）。
