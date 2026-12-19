# 现有代码架构审计

2026-12-19 · 基线 `ab451e30` 及本地工作区（含未提交的 MainMenu 场景和 GDD），R4 后更新了文件/引用计数、创角链路与测试数。这是源码快照，不是运行验收或目标架构。[D-003](GDD.md#decisions) 是后续计划。

**结论：先记录运行行为，再拆程序集。** 当前按目录划分业务，但 UI 也负责剧情执行、资源初始化和战斗交接。更换脚本运行时之前，最需要掌握的是每次切换 Mod、进主菜单和读档时，哪些状态会被重建，哪些会保留。

## 1. 编译边界与依赖范围

- [Game.Runtime](../Assets/Scripts/Runtime/Game.Runtime.asmdef) 引用 UI、Game.Tweening 和输入系统。[XLua 的 asmref](../Assets/XLua/Game.Runtime.asmref) 把该目录下受它管辖的源码编入同一程序集。只检查 Runtime 的引用列表会漏掉这层关系。
- [Game.Editor](../Assets/Scripts/Editor/Game.Editor.asmdef) 和 [Game.EditModeTests](../Assets/Tests/EditMode/Game.EditModeTests.asmdef) 分别引用运行时。现有 [LuaSmokeTests](../Assets/Tests/EditMode/LuaSmokeTests.cs#L14) 还断言了程序集名称，拆分时要区分这类结构断言和玩法行为断言。
- `Assets/Scripts/Runtime` 共 209 个 C# 文件：UI 66、Combat 42、Core 23（含 `Core/Scripting/` 3 个运行时封装文件与 `GameConfig`）、Mod 14、Resource 15、Item 11、Quest 10、Role 和 Save 各 9、Map 和 Minigame 各 5。它们不是 11 个独立程序集。

按上述目录中包含指定文本的不同 `.cs` 文件计数，不含外部目录。可能含注释、长名称或声明，不表示调用次数或完整依赖图。

| 文本 | 全部 | 其中 UI | 迁移时要确认 |
| --- | ---: | ---: | --- |
| `RuntimeData.Instance` | 45 | 26 | 哪些状态属于本局，哪些是场景对象 |
| `ResourceManager.` | 43 | 14 | 初始化顺序、资源来源和缓存清理 |
| `LuaManager.` | 9 | 3 | 业务回调、环境重载转发（R4 后配置读取移至 `GameConfig`，封装在 `Core/Scripting/`）|
| `using XLua` | 3 | 0 | R3 后仅 `Core/Scripting/` 运行时封装层触碰 xLua 类型，原 5 个文件已收敛 |

## 2. 一局游戏如何运行

| 阶段 | 实际入口与状态交接 |
| --- | --- |
| 选择内容 | [构建列表首场景](../ProjectSettings/EditorBuildSettings.asset#L9) 是 ModSelect，不是 MainMenu。[原版入口](../Assets/Scripts/Runtime/UI/ModSelectUI.cs#L83) 传入 null，[Mod 入口](../Assets/Scripts/Runtime/UI/ModItemUI.cs#L91) 传入所选对象，随后都经 Loading 进入主菜单。 |
| 加载 | [SetCurrentMod](../Assets/Scripts/Runtime/Mod/ModManager.cs#L29) 重置资源初始化标记，切换 `GlobalData.CurrentMod`，加载 ModData 并强制初始化 Lua。[LoadingUI](../Assets/Scripts/Runtime/UI/LoadingUI.cs#L78) 在资源包未初始化时预读提示和资源表，再调用 `Init2`；已初始化时走另一条路径。 |
| 菜单与创角 | [MainMenu.Start](../Assets/Scripts/Runtime/UI/MainMenu.cs#L96) 重载 Lua，按需初始化运行状态；[新游戏](../Assets/Scripts/Runtime/UI/MainMenu.cs#L44) 再初始化并进入 RollRole。[创角流程](../Assets/Scripts/Runtime/UI/RollRoleUI.cs#L131) 非 Mod 走 C# [RollRoleService](../Assets/Scripts/Runtime/UI/RollRoleService.cs#L12)（`MOD_MODE` 保留旧 Lua 路径），[创角完成](../Assets/Scripts/Runtime/UI/RollRoleUI.cs#L229) 后，常规 [NewGame](../Assets/Scripts/Runtime/Core/GameEngine.cs#L122) 从 [GameConfig](../Assets/Scripts/Runtime/Core/GameConfig.cs#L15) 取得初始位置和剧情。 |
| 地图与剧情 | [GameEngine](../Assets/Scripts/Runtime/Core/GameEngine.cs#L141) 按字符串分派场景，能直接调用已有 MapUI，也能请求加载 Map。[MapUI](../Assets/Scripts/Runtime/UI/MapUI.cs#L274) 逐条执行剧情动作，并可调用引擎切换场景。 |
| 战斗 | [常规战斗分支](../Assets/Scripts/Runtime/Core/GameEngine.cs#L210) 设置结果回调并进入选人。[RoleSelectMenu](../Assets/Scripts/Runtime/UI/RoleSelectMenu.cs#L317) 把战斗写入 GameEngine；[LoadingUI](../Assets/Scripts/Runtime/UI/LoadingUI.cs#L70) 预载资源，[BattleField](../Assets/Scripts/Runtime/Combat/BattleField.cs#L335) 读取同一对象。直接打开 Battle 时若对象为空会取测试战斗，不能替代正常流程验收。 |
| 存读档 | [SavePanelUI](../Assets/Scripts/Runtime/UI/SavePanelUI.cs#L82) 协调读写，[SaveManager](../Assets/Scripts/Runtime/Save/SaveManager.cs#L11) 按当前 Mod 的 key 区分存档目录。[RuntimeData.Load](../Assets/Scripts/Runtime/Core/RuntimeData.cs#L1028) 重载 Lua、解析存档并清理重建队伍和物品等状态；面板随后请求回到地图。 |

## 3. 拆分前必须看清的依赖

**会话数据与界面互相引用。** [RuntimeData](../Assets/Scripts/Runtime/Core/RuntimeData.cs#L28) 同时持有界面引用和物品集合，[初始化](../Assets/Scripts/Runtime/Core/RuntimeData.cs#L433) 时创建 GameEngine。引擎调用 MapUI，MapUI 又把动作交还引擎。仅移动 UI 文件会保留双向依赖。先记录一个剧情动作从触发到回调的完整顺序，再确定接口。

**战斗规则与表现交织。** [AttackLogic.Attack](../Assets/Scripts/Runtime/Combat/AttackLogic.cs#L24) 接受战场和角色对象，过程中[播放技能动画](../Assets/Scripts/Runtime/Combat/AttackLogic.cs#L127)并[调用天赋扩展](../Assets/Scripts/Runtime/Combat/AttackLogic.cs#L1055)。[战斗 AI](../Assets/Scripts/Runtime/Combat/BattleAI.cs#L182)、[剧情条件](../Assets/Scripts/Runtime/Quest/TriggerLogic.cs#L54) 走扩展接口；[创角](../Assets/Scripts/Runtime/UI/RollRoleService.cs#L163) 非 Mod 走纯 C#（`MOD_MODE` 仍回退 Lua）。迁移清单要记录返回值和对传入对象的修改，不能只罗列脚本文件。

**资源与脚本有各自的加载规则。** [XML 加载器](../Assets/Scripts/Runtime/Resource/ResourceManager.cs#L214) 依次判断安全资源、Mod、编辑器直读、资源包分支，再按类型和主键建表；同类型重复键记错且保留先前条目。[Lua 加载器](../Assets/Scripts/Runtime/Core/Scripting/LuaScriptRuntime.cs#L46) 对 Mod 下的 `jygame/` 模块走 Mod 文件路径，其他请求查询内置文本（业务入口 `LuaManager` 转发至此）。现有入口以单个 `CurrentMod` 为上下文，不能把它当作多 Mod 合并规则。

## 4. 优先验证的行为

以下是从代码推导的验证项，不是已复现的故障。使用隔离的测试存档和资源副本。

1. **原版 → Mod → 原版，不退出进程。** [LoadingUI.IsResourceLoaded](../Assets/Scripts/Runtime/UI/LoadingUI.cs#L84) 控制提示表预读，但 [SetCurrentMod](../Assets/Scripts/Runtime/Mod/ModManager.cs#L29) 并不重置它。对比每次冷启动与切换后的提示、主菜单配置、角色数据和可见存档，确认是否一致。
2. **资源加载失败与重试。** [LoadResource](../Assets/Scripts/Runtime/Resource/ResourceManager.cs#L216) 在解析前登记 URI，[异常分支](../Assets/Scripts/Runtime/Resource/ResourceManager.cs#L275) 只记录错误。用缺表样例检查同一轮重试与清空缓存后重试的差异；不要仅凭初始化结束就判定目录完整。
3. **完整主流程。** 从 ModSelect 新建角色，进入剧情、选人、打完一场战斗并返回地图。记录队伍、背包、位置和剧情标记，存入测试槽，重启后读取并比较。编辑器直读和资源包构建分别验证，不能相互代替。

[现有 EditMode 测试](../Assets/Tests/EditMode/) 共 48 个用例，涉及 Lua 加载、扩展接口注册表/适配器、运行时封装层与物品数据容器、配置表默认值与 Mod 覆盖、创角服务（含 Lua-vs-C# 差分断言）、内置资源目录、输入绑定与场景输入模块（R1–R4 已执行并通过，Play Mode 主流程回归见 [GAMEPLAY_REGRESSION.md](GAMEPLAY_REGRESSION.md)）。下一步按上述路径逐项整理 Lua 调用、XML 来源与 Mod 覆盖行为，再执行回归验证。
