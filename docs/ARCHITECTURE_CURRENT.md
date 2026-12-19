# 现有代码架构审计

2026-12-19 · 基线 `ab451e30` 及本地工作区（含未提交的 MainMenu 场景和 GDD），R5 后更新了程序集边界、文件/引用计数、剧情/战斗边界与测试数。这是源码快照，不是运行验收或目标架构。[D-003](GDD.md#decisions) 是后续计划。

**结论：R5 已把 11 个运行时程序集落地，业务边界可被结构测试锁定。** 编译边界仍需留意 xLua asmref 的编入关系；运行行为上最需要掌握的是每次切换 Mod、进主菜单和读档时，哪些状态会被重建，哪些会保留。

## 1. 编译边界与依赖范围

- 运行时按 [目标架构 §3](ARCHITECTURE.md#3-目标程序集划分) 拆为 11 个 asmdef，共 220 个 `.cs`，依赖方向由 [AssemblyLayeringTests](../Assets/Tests/EditMode/AssemblyLayeringTests.cs) 锁定：

| 程序集 | asmdef | `.cs` | 直接引用 |
| --- | --- | ---: | --- |
| `Game.Runtime` | [Infrastructure/Game.Runtime.asmdef](../Assets/Scripts/Runtime/Infrastructure/Game.Runtime.asmdef) | 8 | UnityEngine.UI、Game.Tweening、Unity.InputSystem |
| `Game.Data` | [Data/Game.Data.asmdef](../Assets/Scripts/Runtime/Data/Game.Data.asmdef) | 91 | Game.Runtime |
| `Game.Mod.Abstraction` | [Mod/Abstraction/Game.Mod.Abstraction.asmdef](../Assets/Scripts/Runtime/Mod/Abstraction/Game.Mod.Abstraction.asmdef) | 8 | Game.Runtime、Game.Data |
| `Game.Save` | [Save/Game.Save.asmdef](../Assets/Scripts/Runtime/Save/Game.Save.asmdef) | 10 | Game.Runtime、Game.Data |
| `Game.Resource` | [Resource/Game.Resource.asmdef](../Assets/Scripts/Runtime/Resource/Game.Resource.asmdef) | 13 | Game.Runtime、Game.Data、Game.Save、Game.Mod.Abstraction |
| `Game.Combat` | [Combat/Game.Combat.asmdef](../Assets/Scripts/Runtime/Combat/Game.Combat.asmdef) | 13 | Game.Runtime、Game.Data、Game.Resource、Game.Mod.Abstraction、UnityEngine.UI、Game.Tweening |
| `Game.Gameplay` | [Gameplay/Game.Gameplay.asmdef](../Assets/Scripts/Runtime/Gameplay/Game.Gameplay.asmdef) | 6 | Game.Runtime、Game.Data、Game.Save、Game.Resource、Game.Mod.Abstraction |
| `Game.Story` | [Story/Game.Story.asmdef](../Assets/Scripts/Runtime/Story/Game.Story.asmdef) | 2 | Game.Runtime、Game.Data、Game.Gameplay、Game.Resource、Game.Mod.Abstraction |
| `Game.Mod.Loader` | [Mod/Loader/Game.Mod.Loader.asmdef](../Assets/Scripts/Runtime/Mod/Loader/Game.Mod.Loader.asmdef) | 2 | Game.Runtime、Game.Data、Game.Save、Game.Resource、Game.Mod.Abstraction |
| `Game.UI` | [UI/Game.UI.asmdef](../Assets/Scripts/Runtime/UI/Game.UI.asmdef) | 66 | Game.Runtime、Game.Data、Game.Save、Game.Resource、Game.Combat、Game.Gameplay、Game.Story、Game.Mod.Abstraction、Game.Mod.Loader、UnityEngine.UI、Game.Tweening、Unity.InputSystem |
| `Game.Bootstrap` | [Bootstrap/Game.Bootstrap.asmdef](../Assets/Scripts/Runtime/Bootstrap/Game.Bootstrap.asmdef) | 1 | 上述全部下层程序集 + Game.Tweening |

- [XLua 根 asmref](../Assets/XLua/Game.Runtime.asmref) 现在指向 `Game.UI`，把受它管辖的 100 个源码文件编入 `Game.UI`（不计入上表 66 个 UI 目录 `.cs`）；其余 4 个 Editor asmref 进 `Game.Editor`。
- [Game.Editor.asmdef](../Assets/Scripts/Editor/Game.Editor.asmdef) 引用 `Game.Runtime` 与 `Game.UI`；[Game.EditModeTests.asmdef](../Assets/Tests/EditMode/Game.EditModeTests.asmdef) 引用全部运行时程序集。现有 [LuaSmokeTests](../Assets/Tests/EditMode/LuaSmokeTests.cs#L14) 断言了 `LuaManager` 的程序集名称（`Game.Data`），[AssemblyLayeringTests](../Assets/Tests/EditMode/AssemblyLayeringTests.cs) 断言 11 个代表类型所属程序集和禁止的反向依赖。
- 其中 `Game.UI` 的 66 个 `.cs` 含 `UI/Scripting/` 下 4 个 xLua 封装文件；`Game.Gameplay` 的 6 个含 `RuntimeData`/`IGameSession`/`BonusLogic`/`ZhenlongqijuLogic`/`DefaultStoryExtension`/`ResourceChecker`；`Game.Story` 的 2 个为 `StoryFlow` 与 `TriggerLogic`。

按上述目录中包含指定文本的不同 `.cs` 文件计数，不含 `Assets/XLua` 等外部目录。可能含注释、长名称或声明，不表示调用次数或完整依赖图。

| 文本 | 全部 | 其中 UI | 迁移时要确认 |
| --- | ---: | ---: | --- |
| `RuntimeData.Instance` | 28 | 25 | 哪些状态属于本局，哪些是场景对象（R5 后 `RuntimeData` 经 `IGameSession`/`IMapScene` 访问引擎与地图）|
| `ResourceManager.` | 24 | 13 | 初始化顺序、资源来源和缓存清理 |
| `LuaManager.` | 10 | 4 | 业务回调、环境重载转发（R4 后配置读取移至 `GameConfig`，封装在 `UI/Scripting/`）|
| `using XLua` | 3 | 3 | R5 后仅 `Game.UI` 的 `UI/Scripting/` 运行时封装层触碰 xLua 类型，原 5 个文件已收敛 |

## 2. 一局游戏如何运行

| 阶段 | 实际入口与状态交接 |
| --- | --- |
| 选择内容 | [构建列表首场景](../ProjectSettings/EditorBuildSettings.asset#L9) 是 ModSelect，不是 MainMenu。[原版入口](../Assets/Scripts/Runtime/UI/ModSelectUI.cs#L83) 传入 null，[Mod 入口](../Assets/Scripts/Runtime/UI/ModItemUI.cs#L91) 传入所选对象，随后都经 Loading 进入主菜单。 |
| 加载 | [SetCurrentMod](../Assets/Scripts/Runtime/Mod/Loader/ModManager.cs#L29) 重置资源初始化标记，切换 `GlobalData.CurrentMod`，加载 ModData 并强制初始化 Lua。[LoadingUI](../Assets/Scripts/Runtime/UI/LoadingUI.cs#L78) 在资源包未初始化时预读提示和资源表，再调用 `Init2`；已初始化时走另一条路径。 |
| 菜单与创角 | [MainMenu.Start](../Assets/Scripts/Runtime/UI/MainMenu.cs#L96) 重载 Lua，按需初始化运行状态；[新游戏](../Assets/Scripts/Runtime/UI/MainMenu.cs#L44) 再初始化并进入 RollRole。[创角流程](../Assets/Scripts/Runtime/UI/RollRoleUI.cs#L131) 非 Mod 走 C# [RollRoleService](../Assets/Scripts/Runtime/UI/RollRoleService.cs#L12)（`MOD_MODE` 保留旧 Lua 路径），[创角完成](../Assets/Scripts/Runtime/UI/RollRoleUI.cs#L229) 后，常规 [NewGame](../Assets/Scripts/Runtime/Bootstrap/GameEngine.cs#L130) 从 [GameConfig](../Assets/Scripts/Runtime/Data/Core/GameConfig.cs#L15) 取得初始位置和剧情。 |
| 地图与剧情 | [GameEngine](../Assets/Scripts/Runtime/Bootstrap/GameEngine.cs#L149) 按字符串分派场景，能直接调用 `IMapScene`，也能请求加载 Map。[MapUI](../Assets/Scripts/Runtime/UI/MapUI.cs#L283) 通过 [StoryFlow](../Assets/Scripts/Runtime/Story/StoryFlow.cs#L10) 推进剧情游标/结果并逐条执行动作，再调用引擎切换场景。 |
| 战斗 | [常规战斗分支](../Assets/Scripts/Runtime/Bootstrap/GameEngine.cs#L218) 设置结果回调并进入选人。[RoleSelectMenu](../Assets/Scripts/Runtime/UI/RoleSelectMenu.cs#L317) 把战斗写入 `IGameSession`；[LoadingUI](../Assets/Scripts/Runtime/UI/LoadingUI.cs#L70) 预载资源，[BattleField](../Assets/Scripts/Runtime/Combat/BattleField.cs#L330) 读取同一对象（经 `DataHooks.GeneratedBattle` provider/Session 转发）。直接打开 Battle 时若对象为空会取测试战斗，不能替代正常流程验收。 |
| 存读档 | [SavePanelUI](../Assets/Scripts/Runtime/UI/SavePanelUI.cs#L82) 协调读写，[SaveManager](../Assets/Scripts/Runtime/Save/SaveManager.cs#L11) 按当前 Mod 的 key 区分存档目录。[RuntimeData.Load](../Assets/Scripts/Runtime/Gameplay/RuntimeData.cs#L1088) 重载 Lua、解析存档并清理重建队伍和物品等状态；面板随后请求回到地图。 |

## 3. 拆分后仍需看清的依赖

**会话数据与界面通过接口解耦（R5）。** [RuntimeData](../Assets/Scripts/Runtime/Gameplay/RuntimeData.cs#L17) 持有 `IGameSession gameEngine` 与 `IMapScene mapUI` 接口而非具体 UI 类型，[初始化](../Assets/Scripts/Runtime/Gameplay/RuntimeData.cs#L493) 通过 `SessionFactory` 创建会话（`GameEngine` 以 `[RuntimeInitializeOnLoadMethod]` 注册工厂并保留反射兜底）；`GameEngine` 实现 `IGameSession`，`MapUI` 实现 `IMapScene` 并在 `Start` 中显式注册到 `RuntimeData.mapUI`。`RuntimeData` 不再持有 `roleSelectUI`/`battleFieldUI`。剩余的耦合是 `MapUI.ExecuteAction` 的 40+ action `switch` 仍留在 `Game.UI` 并直接操作各 UI 面板（问题 #16），剧情游标/条件判定/结果匹配已移入 `Game.Story`。

**战斗规则与表现部分解耦。** [AttackLogic.Attack](../Assets/Scripts/Runtime/Combat/AttackLogic.cs#L25) 仍接受战场和角色对象，过程中[播放技能动画](../Assets/Scripts/Runtime/Combat/AttackLogic.cs#L128)并[调用天赋扩展](../Assets/Scripts/Runtime/Combat/AttackLogic.cs#L1056)，但攻击核心公式已抽到纯函数 [BattleSimulation](../Assets/Scripts/Runtime/Combat/BattleSimulation.cs) 并由 [BattleSimulationTests](../Assets/Tests/EditMode/BattleSimulationTests.cs) 锁定。[战斗 AI](../Assets/Scripts/Runtime/Combat/BattleAI.cs#L182)、[剧情条件](../Assets/Scripts/Runtime/Story/TriggerLogic.cs#L78) 走扩展接口；[创角](../Assets/Scripts/Runtime/UI/RollRoleService.cs#L163) 非 Mod 走纯 C#（`MOD_MODE` 仍回退 Lua）。迁移清单要记录返回值和对传入对象的修改，不能只罗列脚本文件。

**资源与脚本有各自的加载规则。** [XML 加载器](../Assets/Scripts/Runtime/Resource/ResourceManager.cs#L203) 依次判断安全资源、Mod、编辑器直读、资源包分支，再按类型和主键建表；同类型重复键记错且保留先前条目。[Lua 加载器](../Assets/Scripts/Runtime/UI/Scripting/LuaScriptRuntime.cs#L46) 对 Mod 下的 `jygame/` 模块走 Mod 文件路径，其他请求查询内置文本（业务入口 `LuaManager` 转发至此）。现有入口以单个 `CurrentMod` 为上下文，不能把它当作多 Mod 合并规则。xLua 类型只出现在 `UI/Scripting/` 的 3 个文件（[LuaScriptRuntime](../Assets/Scripts/Runtime/UI/Scripting/LuaScriptRuntime.cs#L21)、[LuaTool](../Assets/Scripts/Runtime/UI/Scripting/LuaTool.cs#L13)、[LuaItemResultView](../Assets/Scripts/Runtime/UI/Scripting/LuaItemResultView.cs)），业务程序集不引用 xLua。

## 4. 优先验证的行为

以下是从代码推导的验证项，不是已复现的故障。使用隔离的测试存档和资源副本。

1. **原版 → Mod → 原版，不退出进程。** [LoadingUI.IsResourceLoaded](../Assets/Scripts/Runtime/UI/LoadingUI.cs#L84) 控制提示表预读，但 [SetCurrentMod](../Assets/Scripts/Runtime/Mod/Loader/ModManager.cs#L29) 并不重置它。对比每次冷启动与切换后的提示、主菜单配置、角色数据和可见存档，确认是否一致。
2. **资源加载失败与重试。** [LoadResource](../Assets/Scripts/Runtime/Resource/ResourceManager.cs#L203) 在解析前登记 URI，[异常分支](../Assets/Scripts/Runtime/Resource/ResourceManager.cs#L258) 只记录错误。用缺表样例检查同一轮重试与清空缓存后重试的差异；不要仅凭初始化结束就判定目录完整。
3. **完整主流程。** 从 ModSelect 新建角色，进入剧情、选人、打完一场战斗并返回地图。记录队伍、背包、位置和剧情标记，存入测试槽，重启后读取并比较。编辑器直读和资源包构建分别验证，不能相互代替。

[现有 EditMode 测试](../Assets/Tests/EditMode/) 共 **63 个用例**，涉及输入绑定与场景输入模块、Lua 加载、扩展接口注册表/适配器、运行时封装层与物品数据容器、配置表默认值与 Mod 覆盖、创角服务（含 Lua-vs-C# 差分断言）、内置资源目录、战斗数值纯函数（`BattleSimulationTests` 8）、剧情游标/结果条件（`StoryFlowTests` 5）与程序集分层（`AssemblyLayeringTests` 2）（R1–R5 已执行并通过，Play Mode 主流程回归见 [GAMEPLAY_REGRESSION.md](GAMEPLAY_REGRESSION.md)）。下一步进入 R6：核对 HybridCLR 文档并处理 xLua 移除与旧 Mod 兼容。
