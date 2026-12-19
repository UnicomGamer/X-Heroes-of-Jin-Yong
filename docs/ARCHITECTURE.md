# 目标架构

2026-12-19 · 这是「目标」，不是「现状」。现状见 [ARCHITECTURE_CURRENT.md](ARCHITECTURE_CURRENT.md)，脚本层盘点见 [SCRIPT_AND_MOD_INVENTORY.md](SCRIPT_AND_MOD_INVENTORY.md)，回归基线见 [GAMEPLAY_REGRESSION.md](GAMEPLAY_REGRESSION.md)。R2（扩展接口收敛）、R3（运行时解耦）、R4（rollrole 移植 + 类型化配置）、R5（11 程序集分层）已完成；剩余目标项（HybridCLR/xLua 移除、多 Mod 合并）见 [ROADMAP.md](ROADMAP.md)。

**一句话目标：HybridCLR 取代 xLua，业务逻辑全部回到 C#，Mod 得到比「Lua 覆写」更强的扩展能力——同时不破坏原版数值与剧情保真。**

## 1. 从现状到目标的主线

盘点已经证明「这版不是业务逻辑 + 配置两桶，而是一套配置 + 扩展回调模板」。所以迁移主线不是「把 Lua 搬成 C#」，而是三条并行的拆解：

| 现在的样子 | 目标 |
| --- | --- |
| `main.lua` 几十个数值常量当配置用 | 配置数据表 / 类型化 `Config` 对象（R4 ✅ 已内联为 [GameConfig](../Assets/Scripts/Runtime/Data/Core/GameConfig.cs#L15)）|
| `rollrole.lua` 446 行真逻辑 | 移植成 C# `RollRoleService`（R4 ✅ 已移植）|
| 8 个 `_extend` Lua 回调等 Mod 覆写 | 显式 `IExtension` 接口 + 注册表，C# 实现，Mod 通过程序集热更提供实现（R2 ✅）|
| xLua 当脚本运行时 | HybridCLR 当解释器/热更运行时，xLua 最终移除 |
| `RuntimeData` 既是会话数据又是界面持有者 | `Session`（纯数据）+ 明确的 UI 绑定，告别双向引用（R5 ✅ 已用 `IGameSession`/`IMapScene` 解耦）|
| 单 `CurrentMod` 覆盖 | 多 Mod 合并 + 依赖 + 加载顺序 + 存档隔离 |

关键次序（来自盘点）：**先拆 LuaManager 的「运行时封装」和「业务入口」，再建扩展接口，再切 HybridCLR。** 不能在没理清 30 个回调边界之前就换底座。（R2 扩展接口收敛、R3 运行时解耦、R4 真逻辑与配置回 C#、R5 程序集分层已完成，见 [ROADMAP](ROADMAP.md)。）

## 2. 脚本运行时决策（D-003 的落地）

**保留 HybridCLR 一个解释运行时的唯一原因：Mod 需要热更新的代码路径。** 游戏本体不需要热更——本体是编译进 `Game.*` 预编译程序集的 C#。所以 HybridCLR 的定位是：

- **本体的业务逻辑是「预编译 C#」，不是 HybridCLR 解释的 C#。**
- **HybridCLR 解释的是 Mod 提供的补充程序集**，用于替换今天 `jygame/*.lua` 覆写所做的事情。

这条边界在路线图里写死，避免把整个游戏误迁进「全部解释」的处境。

### 2.1 HybridCLR 与 Mod 的关系

| 层 | 编译方式 | 可否热更 | 由谁提供 |
| --- | --- | --- | --- |
| 游戏本体 | 预编译，进 Game.* 程序集 | 只随打包更新 | 我们（本项目）|
| 数据（XML / 新配置表）| 资源 | 触发重载即可 | 我们 / Mod |
| **Mod 扩展** | HybridCLR 解释程序集 | 可热更 | Mod 作者 |
| （可选兼容）Lua 覆写 | xLua | 可热更 | 旧 Mod |

「Mod 扩展」与「Lua 覆写」在过渡期可并列；最终目标是把 Lua 覆写从默认路径降级，数据/资源/存档隔离这层 Mod 能力全部保留。

## 3. 目标程序集划分

R5 已按本方案拆分为 11 个程序集（实际依赖与文件计数见 [ARCHITECTURE_CURRENT §1](ARCHITECTURE_CURRENT.md#1-编译边界与依赖范围)，并由 [AssemblyLayeringTests](../Assets/Tests/EditMode/AssemblyLayeringTests.cs) 锁定方向）。目标按依赖方向分层，层内不互相引用、只向下依赖：

```
Game.Bootstrap ──► Game.UI ──► Game.Gameplay ──► Game.Data
   │                 │             │               │
   │                 │             │               ├─► Game.Save
   │                 │             │               └─► Game.Resource
   │                 │             ├─► Game.Combat ──► Game.Data
   │                 │             ├─► Game.Story
   │                 │             └─► Game.Mod.Abstraction   ◄── 扩展接口（本体引用）
   │                 │                       ▲
   │                 │                       │ 提供实现
   │                 └─► Game.Mod.Loader ─────┘  ◄── HybridCLR 装载 Mod 程序集
   └────────────────► Game.Runtime 基础设施（输入/音频/通用工具）
```

| 程序集 | 内容 | 依赖 | 迁移风险 |
| --- | --- | --- | --- |
| `Game.Bootstrap` | 启动、生命周期、场景流程入口 | 全部下层 + UI | 低（GameEngine 实现 `IGameSession`）|
| `Game.Runtime`（收敛）| 输入、日志、通用工具，不再含业务类型 | Unity UI/Tweening/InputSystem | 中（已去掉对业务类型的反向依赖）|
| `Game.Data` | 领域类型（Role/Item/Skill/Battle 等）+ 序列化 + `DataHooks`/`DataRegistry`/`Contracts` | Game.Runtime | 中（已拆出基础接口）|
| `Game.Save` | 存档格式、版本迁移、加密 | Data | 低 |
| `Game.Resource` | XML/AB/Mod 资源加载，单一「谁赢」合并规则 | Data | 高（多 Mod 合并是新增）|
| `Game.Gameplay` | 会话状态、成长、养成、物品使用 | Runtime / Data / Save / Resource / Mod.Abstraction | 高（`RuntimeData` 经 `IGameSession`/`IMapScene` 访问外部）|
| `Game.Combat` | 战斗规则、AI、Buff、攻击公式、`BattleSimulation` | Runtime / Data / Resource / Mod.Abstraction | 高（纯函数已抽出，见 §6）|
| `Game.Story` | 剧情游标状态机（`StoryFlow`）+ 触发器条件（`TriggerLogic`） | Runtime / Data / Gameplay / Resource / Mod.Abstraction | 中（动作大 switch 仍在 MapUI，问题 #16）|
| `Game.UI` | 各场景界面、MainMenu/RollRole/MapUI/SavePanel + `UI/Scripting/` xLua 封装 | 除 Bootstrap 外全部下层 + Unity UI/Tweening/InputSystem | 中（`MapUI` 仍执行具体剧情动作）|
| `Game.Mod.Abstraction` | `IExtension`、注册表、默认实现、稳定 API 表面 | Runtime / Data | 低 |
| `Game.Mod.Loader` | Mod 发现、依赖、加载顺序、HybridCLR 装载、Lua 适配器 | Runtime / Data / Save / Resource / Abstraction | 中 |

> R5 已按上述布局落地 11 个程序集并通过编译/EditMode/Play Mode 回归；后续新增引用必须遵守依赖方向（由 `AssemblyLayeringTests` 守护）。

### 3.1 拆程序集之前必须钉死的耦合点

- **`RuntimeData` 的界面/引擎引用（R5 已解耦）：** `RuntimeData` 只持有 `IGameSession gameEngine` 与 `IMapScene mapUI` 接口；`GameEngine` 实现 `IGameSession` 并通过 `RuntimeData.SessionFactory` 注册创建函数，`MapUI` 实现 `IMapScene` 并在 `Start` 显式注册到 `RuntimeData.mapUI`；删除 `roleSelectUI`/`battleFieldUI` 字段与反向 new。
- **xLua 边界（R3 已收敛）：** 原 5 个 `using XLua` 文件中 LuaManager 是环境宿主，BattleField/ItemResult/RollRoleUI/LuaTool 传递协议类型。R3 后业务文件零 xLua 引用，只剩 [UI/Scripting/](../Assets/Scripts/Runtime/UI/Scripting/) 三个封装文件：[LuaScriptRuntime](../Assets/Scripts/Runtime/UI/Scripting/LuaScriptRuntime.cs#L21)（环境宿主）、[LuaTool](../Assets/Scripts/Runtime/UI/Scripting/LuaTool.cs#L13) 与 [LuaItemResultView](../Assets/Scripts/Runtime/UI/Scripting/LuaItemResultView.cs)（协议桥接）。
- **asmref 边界。** 5 个 xLua asmref 中只有根 [Game.Runtime.asmref](../Assets/XLua/Game.Runtime.asmref) 进运行时程序集（R5 后指向 `Game.UI`；`Src` 23 环境宿主 + `Gen` 54 数据/协议绑定 + Examples/Tutorial 23 样例噪音）；其余 4 个 Editor asmref 进 `Game.Editor`（代码生成工具/配置）。盘点见 [SCRIPT_AND_MOD_INVENTORY §6](SCRIPT_AND_MOD_INVENTORY.md#6-lua-运行时xlua-集成点)，切 HybridCLR 时要一并处理（问题 #13）。

## 4. 配置系统

R4 前的配置是 `main.lua` 的 `ROOT_getConfigList` + `GetConfig<T>` 惰性缓存。目标：

1. 配置项定义成**类型化 `GameConfig`**（字段 + 类型 + 默认值 + 说明），不再是 `Dictionary<string,object>` 强制转型。**R4 已完成**：50 键内联为强类型属性，[GameConfigTests](../Assets/Tests/EditMode/GameConfigTests.cs) 逐键锁定默认值并与旧 `main.lua` 相等；`MOD_MODE` 下保留旧 Lua 表覆盖层兼容旧 Mod。
2. 数据来源支持「内置默认 → Mod 覆盖 → 特定 Mod 覆盖」的**多源合并**，而不是现在二选一。
3. 迁移时先补 [盘点 §11](SCRIPT_AND_MOD_INVENTORY.md#11-未解决的事) 里缺的「配置键消费者映射」，确认哪些配置是真在用、哪些是死配置。**R0 已完成**（[CONFIG_MAP.md](CONFIG_MAP.md)：50 键全部有消费者）。

## 5. 扩展系统（Mod 的新接口，替代今日 Lua 覆写）

盘点得出：C# 有 30 个字符串名调 Lua 的入口，落在 8 个 `_extend` 回调群（战斗、Buff、技能、AI、物品、剧情动作、触发器、成就面板）。目标把它们收敛成显式接口：

```csharp
// Game.Mod.Abstraction —— 本体引用、Mod 实现
public interface IBattleExtension { /* BATTLE_BeforeRoleAction / ... / BATTLE_Rest */ }
public interface IAttackExtension { /* AttackLogic_extendTalents* */ }
public interface IBuffExtension   { /* BUFF_OnRoundBuff */ }
public interface ISkillExtension  { /* SKILL_getSize / getCastSize */ }
public interface IAIExtension     { /* AI_GetAIResult */ }
public interface IItemExtension   { /* ITEM_On* */ }
public interface IStoryExtension  { /* GameEngine_extendStoryAction / TriggerLogic_judge 等 */ }
```

- 本体 C# 通过**注册表**查这些接口并回调，替代 `LuaManager.Call("...")`。
- 内置默认实现（今天 `_extend` 里的示例天赋/技能/物品）是**默认 `IExtension` 实现**，装进注册表作为 baseline；Mod 的实现注册进来覆盖它。
- Mod 提供这些实现靠 HybridCLR 装载其程序集；过渡期保留一条「Lua 适配器」实现，让旧 Mod 字面量的 `jygame/*.lua` 还能跑。
- 接口即 Artifact。**稳定 API 表面比「用哪种热更」更重要**（直接落实之前备忘的结论）。

## 6. 战斗与表现解耦

R5 已抽出纯函数层 [BattleSimulation](../Assets/Scripts/Runtime/Combat/BattleSimulation.cs)：`AttackLogic` 仍负责表现与 Buff/天赋编排，一边 [播动画](../Assets/Scripts/Runtime/Combat/AttackLogic.cs#L128)、[调天赋扩展](../Assets/Scripts/Runtime/Combat/AttackLogic.cs#L1056)，一边调用 `BattleSimulation.ComputeAttackCore` 计算攻击核心与减伤。目标：

- **纯规则层**：`BattleSimulation` 算出攻击核心/减伤（技能属性、克制、回合倍率、攻防；`AttackResult` 的富规则仍待后续继续沉淀），不碰 GameObject、不碰 Sprite、不碰 Lua。
- **表现层**：`BattlePresentation` 读 `AttackResult` 播动画/音效/飘字（尚未拆出）。
- 战斗公式已可脱离 Unity 跑单测：[BattleSimulationTests](../Assets/Tests/EditMode/BattleSimulationTests.cs) 8 个用例锁定 golden 数值与分支，[GameConfigTests](../Assets/Tests/EditMode/GameConfigTests.cs) 与 [RollRoleServiceTests](../Assets/Tests/EditMode/RollRoleServiceTests.cs) 锁定配置与创角；这是 D-002「不改数值」的保障——迁移前后用同一套断言锁死原版公式。

## 7. 保存 / 迁移 / 兼容

- 存档格式保持 [GameSave → XML](../Assets/Scripts/Runtime/Gameplay/RuntimeData.cs#L1038) 不变，保证旧档可读；每个字段变化都走版本号 + 迁移函数，而不是隐式默认。
- Mod 一律 `modcache/<key>/` 隔离（现状已有，保留并扩展到多 Mod）。
- 多 Mod 并存需要一棵**依赖图 + 加载顺序 + 冲突规则**，这是现状完全没有、目标必须新增的一块。

## 8. 明确不在目标里做的事

- **不重平衡。** D-002 已定：数值保真，只迁移不改数值。
- **不重写剧情数据。** `storys.xml` 里 7000+ 对话和 action 是资产，不是代码；迁移只改执行器不改数据。
- **不做「全部解释执行」。** 本体保持预编译；HybridCLR 只服务 Mod 扩展。
- **一次性大重构。** 每一个程序集拆分、每一个接口收敛，都要能编译、能过回归（用 [GAMEPLAY_REGRESSION.md](GAMEPLAY_REGRESSION.md) 那套流程）。

## 9. 待澄清（导向第 5 步路线图）

1. **HybridCLR 的「Mod 程序集」载体格式**：dll/AB、签名、从 `modcache` 装载、跨平台（尤其 IL2CPP/移动端）——需要一次 HybridCLR 官方文档核对，而不是凭印象。
2. **旧 Mod 兼容的边界**：是「永久保留 Lua 适配器」还是「给一个迁移期」，决定 xLua 能否真正移除、何时移除。
3. **`case "battle"` 的 P0 缺陷**（[回归 §6](GAMEPLAY_REGRESSION.md#6-发现的问题回归基线) 记录的入口空引用）— ✅ R1 已修（定性为死分支，并在 RoleSelectUI 加 null 防护）。
4. **配置键消费者映射**（[盘点 §11](SCRIPT_AND_MOD_INVENTORY.md#11-未解决的事)）— ✅ R0 已补（[CONFIG_MAP.md](CONFIG_MAP.md)），R4 已类型化。
