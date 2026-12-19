# 脚本层与 Mod 系统盘点

2026-12-19 · 静态源码盘点，只 [GDD 决定的 D-003](GDD.md#decisions) 生效前基线。本文是 D-003 里「未来改用 HybridCLR」和「扩展 Mod 功能」两个计划的唯一事实来源；后续脚本改动须在此更新。

**结论：这版脚本不是「业务逻辑 + 配置」两桶，而是一套「配置 + 扩展回调」模板。** R2–R5 之后，原来的 446 行创角逻辑已由 [RollRoleService](../Assets/Scripts/Runtime/UI/RollRoleService.cs#L12) 承接，50 项配置已由 [GameConfig](../Assets/Scripts/Runtime/Data/Core/GameConfig.cs#L15) 承接；内置 `jygame/*.lua` 仅作为旧 Mod 兼容层（`MOD_MODE`）与相等性测试的参考基准保留。从 xLua 换 HybridCLR 时，核心是收尾扩展回调的 Lua 适配器与旧 Mod 兼容决策。

## 1. 一句话全貌

| 项 | 数量/状态 |
| --- | --- |
| 非 xLua 业务 Lua 文件 | 69 个（含 `resources/` 里的全部 `.lua`） |
| 实际 `require` 进游戏环境的 | 11 个（`main` + `ROOT_getLuaFiles` 里的 9 + `test`） |
| XML 数据表 | 28 张，在 [editor/scripts](../Assets/assetbundlesource/editor/scripts/) 下 |
| 运行时代码库 | 220 个 C# 文件、11 个运行时程序集（R5）、10 个文件含 `LuaManager.` 引用（R4 后配置读取移至 `GameConfig`，`LuaManager` 仅保留调用转发与初始化转发） |

## 2. Lua 结构

[main.lua](../Assets/Resources/textassets/lua/jygame/main.lua.lua) 是入口文件，通过 [ROOT_getLuaFiles](../Assets/Resources/textassets/lua/jygame/main.lua.lua#L14) 返回一个 9 文件列表，由 [LuaScriptRuntime](../Assets/Scripts/Runtime/UI/Scripting/LuaScriptRuntime.cs#L79) 逐个 `require`。其余文件：`logic/ system/ common/ 3rd/` 是引擎/工具脚本（含现成的 class、Vector、sproto/pbc 等），它们不被主入口引用，可能是历史框架或仍在使用的残留。

11 个业务脚本分成两类：

| 角色 | 文件 | 行数 | 说明 |
| --- | --- | ---: | --- |
| **配置** | main.lua | 292 | `ROOT_getLuaFiles`、`ROOT_getConfigList`、`ROOT_onInitedResources`；R4 默认值已内联进 `GameConfig`，`MOD_MODE` 下仍读取 Mod 的覆盖 |
| **真逻辑** | rollrole.lua | 446 | 创角问答、难度分支、按答案配平初始角色；R4 已移植为 [RollRoleService](../Assets/Scripts/Runtime/UI/RollRoleService.cs#L12)，`MOD_MODE` 保留旧 Lua 路径 |
| 扩展钩子 | AttackLogic.lua | 68 | 天赋/特殊技能扩展 |
| 扩展钩子 | battle.lua | 95 | 每回合/死亡/休息的 `HasTalent` 特例 |
| 扩展钩子 | GameEngine.lua | 69 | 控制台、剧情动作、成就面板 |
| 扩展钩子 | triggerlogic.lua、AI.lua、skill.lua、buff.lua、item.lua | 28+19+22+29+44 | 返回默认值，等待覆写 |
| 占位 | test.lua | 8 | `ROOT_getLuaFiles` 未包含，仅 [LuaScriptRuntime 硬编码 require](../Assets/Scripts/Runtime/UI/Scripting/LuaScriptRuntime.cs#L23) |

## 3. 配置层（main.lua → `GameConfig`）

> **R4 更新（2026-12-19）**：配置已类型化。50 个键的默认值逐键内联到 [GameConfig](../Assets/Scripts/Runtime/Data/Core/GameConfig.cs#L15) 的强类型静态属性，消费者直接读 `GameConfig.*`；[LuaManager](../Assets/Scripts/Runtime/Data/Core/LuaManager.cs#L12) 的 `GetConfig*` 与 `_luaConfig` 缓存已删除。`MOD_MODE` 下 `LuaManager.Init(true)` 在恢复默认值后调用 `GameConfig.LoadLegacyLuaOverridesIfNeeded()`，经 [LuaScriptRuntime.ReadGlobalTable](../Assets/Scripts/Runtime/UI/Scripting/LuaScriptRuntime.cs) 读取 Mod 的 `ROOT_getConfigList` 覆盖同名旧键（含唯一全小写键 `randomBattleMusics`）。非 Mod 路径不读取 Lua 配置表。

- 所有平衡参数的映射与消费者见 [CONFIG_MAP.md](CONFIG_MAP.md)（R0 盘点时发现原文误写的 47 键实际为 50 键）。
- 这些参数就是 [GDD 里程碑](GDD.md#milestones) 里「以 Lua 配置默认值为准」的默认值载体；[GameConfigTests](../Assets/Tests/EditMode/GameConfigTests.cs) 逐键断言 `GameConfig` 默认值与内置 `main.lua` 相等，并验证 `MOD_MODE` 覆盖与未覆盖键回退。

## 4. 扩展层（30 个 Lua 入口 → 8 个 `_extend` 文件）

C# 通过字符串名调用 30 个 Lua 函数，按归属文件分布：

| C# 文件 | Lua 入口 | 方向 |
| --- | --- | --- |
| Combat/BattleField.cs | `BATTLE_BeforeRoleAction` `BATTLE_AfterSkillAnimation` `BATTLE_BeforeSkillAnimation` `BATTLE_Die` `BATTLE_Rest` `ITEM_OnItemResultRun` | C# 调 Lua，返回值参与流程 |
| Combat/AttackLogic.cs | `AttackLogic_extendTalents` `AttackLogic_extendTalents2` `AttackLogic_extendTalents3` `AttackLogic_extendSpecialSkill` | 同上 |
| Combat/BattleAI.cs | `AI_GetAIResult` | C# 调 Lua，可返回覆盖 |
| Combat/BuffInstance.cs | `BUFF_OnRoundBuff` | 同上 |
| Data/Combat/SkillBox.cs | `SKILL_getSize` `SKILL_getCastSize` | 同上 |
| Bootstrap/GameEngine.cs | `GameEngine_extendConsole` | 返回 true 表示已消费 |
| Resource/ResourceManager.cs + Game.Resource | `ROOT_onInitedResources` | 回调 |
| Story/TriggerLogic.cs | `TriggerLogic_getExtensionConditions` `TriggerLogic_judge` | 扩展条件表 + 条件判定 |
| UI/MapUI.cs | `GameEngine_extendStoryAction` `ITEM_OnUseUpgradeItem` | 剧情动作扩展 |
| UI/RollRoleUI.cs | `ROLLROLE_start` `ROLLROLE_Reset` `ROLLROLE_getBonusRole` | R4 后非 Mod 走 [RollRoleService](../Assets/Scripts/Runtime/UI/RollRoleService.cs#L12)，仅 `MOD_MODE` 保留旧 Lua 路径 |
| UI/AchievementPanelUI.cs | `GameEngine_jianghuContent` | 拼面板文字 |

这些入口里没有一个是核心公式。核心公式在 C#。

> **R2 更新（2026-12-19，R5 更新路径）**：除 `ROLLROLE_*` 7 处真逻辑外的 23 个扩展入口已改走 [ExtensionRegistry](../Assets/Scripts/Runtime/Mod/Abstraction/ExtensionRegistry.cs)（7 组 `IExtension` 接口 + C# 默认实现，见 [Mod/Abstraction/Defaults/](../Assets/Scripts/Runtime/Mod/Abstraction/Defaults/) 与 [Gameplay/DefaultStoryExtension.cs](../Assets/Scripts/Runtime/Gameplay/DefaultStoryExtension.cs)）；旧 Lua 回调由 [LuaExtensionAdapter](../Assets/Scripts/Runtime/Mod/Loader/LuaExtensionAdapter.cs) 在 `MOD_MODE` 下兼容。上表保留作旧回调名 → C# 文件的历史映射。
>
> **R4 更新（2026-12-19）**：`ROLLROLE_*` 已在非 Mod 路径移植为 C#（[RollRoleService](../Assets/Scripts/Runtime/UI/RollRoleService.cs#L12)），`MOD_MODE` 下 [RollRoleUI](../Assets/Scripts/Runtime/UI/RollRoleUI.cs#L131) 仍调用旧 `ROLLROLE_start/Reset/getBonusRole` 以兼容旧 Mod 对 `rollrole.lua` 的覆盖。

## 5. 原 Lua 业务逻辑：rollrole.lua → `RollRoleService`（R4 已迁移）

[rollrole.lua](../Assets/Resources/textassets/lua/jygame/rollrole.lua.lua) 是原迁移工作的大头。它是一套「开局八问 → 逐项配平初始角色 → 随机修正 → 确认生成」的过程。**R4 已完整移植为 [RollRoleService](../Assets/Scripts/Runtime/UI/RollRoleService.cs#L12)**，非 Mod 路径由 [RollRoleUI](../Assets/Scripts/Runtime/UI/RollRoleUI.cs#L131) 调用 C# 流程；`MOD_MODE` 下保留旧 `ROLLROLE_start`/`ROLLROLE_Reset`/`ROLLROLE_getBonusRole` 调用以兼容 Mod 对 `rollrole.lua` 的覆盖。原脚本主要行为：

- **`ROLLROLE_start`**：播放音乐、决定难度选项（简单/进阶/炼狱/无悔，受周目和 AutoSaveOnly 约束），准备问答 → C# `RollRoleService.Start` + `BuildDifficultyOptions`。
- **`ROLLROLE_MakeBeginningCondition`**：按八个问题的答案，用 `CommonSettings.adjustAttr`、`Item.GetItem`、`Role.Generate` 配平主角属性、初始物品和动画。每种出身/选择都有独立分支 → C# `MakeBeginningCondition`。
- **`ROLLROLE_MakeRandomCondition`**：随机修正再平衡（3 次 +10、10 次 +1 分配到十项属性）→ C# 静态 `MakeRandomCondition`。
- **回调链**：其余入口通过 Lua 闭包把 C# UI 的 `LoadSelection`、`nameInputPanel` 等方法串联起来；C# 侧改为 `ShowQuestion` → `ShowInputName` → `ShowHeadSelect` → `Reset` 的显式流程。

**迁移验证**：

1. 数值配平按原样移植，[RollRoleServiceTests](../Assets/Tests/EditMode/RollRoleServiceTests.cs) 逐一覆盖 q1–q7 所有选项与难度/周目/AutoSaveOnly 矩阵，并加载真实 `rollrole.lua` 做 Lua-vs-C# 逐分支差分相等断言。
2. 难度选项的周目/AutoSaveOnly 分支与 [GameEngine.NewGame](../Assets/Scripts/Runtime/Bootstrap/GameEngine.cs#L130) 的 `Round`/`Rank` 输入对齐。
3. 保留 [RollRoleLuaTests](../Assets/Tests/EditMode/RollRoleLuaTests.cs) 等价断言，迁移后仍全部通过。

## 6. Lua 运行时（xLua 集成点）

> **R3 更新（2026-12-19）**：运行时已拆成「运行时封装 / 业务入口」两层，业务 C# 文件不再引用 xLua 类型。

- **运行时封装层（`UI/Scripting/`，仅此目录触碰 xLua 类型）**
  - [LuaScriptRuntime](../Assets/Scripts/Runtime/UI/Scripting/LuaScriptRuntime.cs#L21)：环境宿主，独占 `LuaEnv` 生命周期、加载器 [JyGameLuaLoader](../Assets/Scripts/Runtime/UI/Scripting/LuaScriptRuntime.cs#L46)、原始 `Call/Call<T>/CallWithIntReturn`、配置表展开及 Lua 表/回调转换。Mod 模式下以 `jygame/` 开头的模块改走 `ModManager.ModBaseUrlPath/lua/` 覆盖；否则 `Resources.Load("textassets/lua/"+path)`。
  - [LuaTool](../Assets/Scripts/Runtime/UI/Scripting/LuaTool.cs#L13)：jygame 脚本通过 `CS.Game.Core.LuaTool` 调用的桥接工具（LuaTable/LuaFunction ↔ C# 委托/数组）。
  - [LuaItemResultView](../Assets/Scripts/Runtime/UI/Scripting/LuaItemResultView.cs)：旧 Mod Lua 适配视图；`ItemResult.data` 已由 `LuaTable` 改为 [ItemResultData](../Assets/Scripts/Runtime/Data/Item/ItemResultData.cs#L9)，适配器回调期间展开字段/data 为真实 Lua 表并在回调结束时同步回 C#。
- **业务入口** [LuaManager](../Assets/Scripts/Runtime/Data/Core/LuaManager.cs#L12)：R4 后只保留 `Call` 语义转发与 `Init/Reload` 生命周期转发（重置 `GameConfig` → 委托封装层 → `MOD_MODE` 覆盖配置表），不再持有 `GetConfig*` 缓存，也不引用 xLua 类型。原 5 个 `using XLua` 文件（LuaManager 环境宿主；BattleField/ItemResult/RollRoleUI/LuaTool 协议）已收敛为 `Game.UI` 中 `UI/Scripting/` 的 3 个文件：`BattleField.SpritesTable` 改为返回 `object`（运行时为真实 Lua 表），`RollRoleUI.LoadSelection` 以 `object` 接收 Lua 表/函数并在封装层转换。

**5 个 xLua asmref 边界（R3 盘点）**

| asmref | 目标程序集 | 覆盖 `.cs` | 内容与性质 |
| --- | --- | ---: | --- |
| [Assets/XLua/Game.Runtime.asmref](../Assets/XLua/Game.Runtime.asmref) | Game.UI（R5 前为 Game.Runtime）| 100 | `Src` 23 = 环境宿主（LuaEnv/ObjectTranslator/LuaDLL/Table/Function）；`Gen` 54 = 数据/协议绑定生成（实际需要的引擎/系统/游戏 wrap 36 + `Tutorial_*`/`XLuaTest_*` 样例 wrap 18）；`Examples` 18 + `Tutorial` 5 = 样例/教程噪音 |
| [Assets/XLua/Editor/Game.Editor.asmref](../Assets/XLua/Editor/Game.Editor.asmref) | Game.Editor | 2 | 编辑器生成配置（ExampleConfig、XLuaUnityDefaultConfig）|
| [Assets/XLua/Src/Editor/Game.Editor.asmref](../Assets/XLua/Src/Editor/Game.Editor.asmref) | Game.Editor | 5 | 编辑器代码生成器（Generator/Hotfix/LinkXmlGen/Report/TemplateRef）|
| [Assets/XLua/Examples/08_Hotfix/Editor/Game.Editor.asmref](../Assets/XLua/Examples/08_Hotfix/Editor/Game.Editor.asmref) | Game.Editor | 1 | 样例编辑器配置 HotfixTestCfg |
| [Assets/XLua/Examples/13_BuildFromCLI/Editor/Game.Editor.asmref](../Assets/XLua/Examples/13_BuildFromCLI/Editor/Game.Editor.asmref) | Game.Editor | 1 | 样例构建脚本 BuildFromCLI |

- 结论：运行时只有根 asmref（R5 后指向 `Game.UI`）进 UI 所在程序集，其中真正的边界是 `Src`（环境宿主）与 `Gen`（数据/协议绑定）；`Examples`/`Tutorial` 与样例 Gen wrap 属可清理噪音（问题 #13）。4 个 Editor asmref 全部进 `Game.Editor` 代码生成工具链，不进运行时。
- `Game.UI.asmdef` 本身不引用 XLua 程序集（没有独立 XLua asmdef），xLua 通过 asmref 编入 `Game.UI`，切 HybridCLR 时要连同这 5 个 asmref 一起处理。

## 7. XML 数据层（28 张表 → ResourceManager 类型字典）

- 数据表在 [editor/scripts](../Assets/assetbundlesource/editor/scripts/) 下：`roles skills internal_skills special_skills aoyis battles storys storysPY storysCG maps items item_triggers globaltrigger towers grow_templates shops menpai newbie animations resource` 等。
- [ResourceManager](../Assets/Scripts/Runtime/Resource/ResourceManager.cs#L75) 的 `Init` 用固定 `LoadResource<T>(uri, nodepath)` 逐张加载，每张映射一个 C# 类型到主键字典。
- 加载顺序按 `resource → battles → skills → internal_skill → special_skill → roles → aoyi → storys × 3 → maps → items → …` 依次建立；同类型重复 key 只记 error 不覆盖。
- **资源来源优先级**（[LoadResource](../Assets/Scripts/Runtime/Resource/ResourceManager.cs#L203)）：`SECURE_XML` 资源直读 → 有 Mod 时 `ModEditorResourceManager` → 编辑器直读 `assetbundlesource/editor/scripts` → 否则 `AssetBundleManager.GetXml`。**这不是多 Mod 合并，是单一口径的二选一。**
- 数据规模：`roles.xml`、`battles.xml`、`storys.xml`、`maps.xml` 是四张大表。`storys.xml` 是剧情核心，包含 7000+ 的 `DIALOG` action。

## 8. 剧情执行边界（C# 为主，Mod 覆写为补充）

[MapUI](../Assets/Scripts/Runtime/UI/MapUI.cs#L317) 的 `switch (action.type)` 是剧情动作执行器，覆盖 40 多种 action（`DIALOG/MUSIC/BACKGROUND/BATTLE/ITEM/SELECT/JOIN/…`），全部在 C#。R5 已把剧情游标、跳对白、结果条件匹配抽到 `Game.Story` 的 [StoryFlow](../Assets/Scripts/Runtime/Story/StoryFlow.cs#L10)，具体动作 switch 因与 UI 面板深度耦合仍留在 `Game.UI`（问题 #16）。剧情 data 里出现的 action 类型与 C# 支持的类型对齐（DIALOG 占绝对多数）。

扩展钩子只有两个：

1. **[GameEngine_extendStoryAction](../Assets/Scripts/Runtime/UI/MapUI.cs#L1470)**：未命中 C# switch 的 action，经 `ExtensionRegistry.Story.HandleStoryAction` 交给扩展（`MOD_MODE` 下转发 Lua），返回 true 表示已消费。
2. **[TriggerLogic](../Assets/Scripts/Runtime/Story/TriggerLogic.cs#L78)**：`judge` 先从 Lua `TriggerLogic_getExtensionConditions` 拉扩展条件名列表，若条件类型在列表里则回调 Lua；否则落回 C# 内置的几十个条件判定（R5 后位于 `Game.Story`，`RuntimeData.judgeFinishTask` 经 `DataHooks.JudgeCondition` 调用）。

## 9. Mod 系统现状

**发现/选择**
- [ModSelectUI](../Assets/Scripts/Runtime/UI/ModSelectUI.cs#L94) 从 `http://www.hanjiasongshu.com/jygamemod/list.xml` 拉在线列表，本地则扫 `modcache/*.xml`；两者都补进 `ModManager.mods`。
- 下载：[ModItemUI](../Assets/Scripts/Runtime/UI/ModItemUI.cs#L107) 用 `UnityWebRequest` 逐项取文件，写入 `modcache/<key>/`，完成后把 ModInfo 序列化到 `modcache/<key>.xml`。
- 切换：[ModManager.SetCurrentMod](../Assets/Scripts/Runtime/Mod/Loader/ModManager.cs#L29) 重置资源初始化与 Lua 初始化，`GlobalData.CurrentMod` 存于 `global.xml`（`current_mod`），`ModData` 存于 `moddata.xml`。**没有多 Mod 并存，加载始终以单个 `CurrentMod` 为上下文。**
- **数据覆盖**：[ModEditorResourceManager.GetXml](../Assets/Scripts/Runtime/Resource/ModEditorResourceManager.cs#L48) 是 Mod 覆盖原版 XML 的入口，支持 `enc` 加密和逐文件哈希校验；贴图/音频走独立的 `sprites/audios` 字典，异步加载。
- **Lua 热覆盖**：[JyGameLuaLoader](../Assets/Scripts/Runtime/UI/Scripting/LuaScriptRuntime.cs#L46) 让 Mod 用自己的 `lua/<name>.lua` 覆盖那个 `jygame/` 模块。
- 存档隔离：`moddata.xml` 和 save 目录按 `CurrentMod.key` 分路径（无 Mod 时用 `gamedata/`）。仅存档隔离，数据表本体不隔离。

**这个 Mod 机制从设计上就是为了「换脚本运行时」而存在的**：Mod 用 Lua 覆写 `jygame/*` 模块来改变游戏行为。HybridCLR 之后，Mod 的「Lua 覆写」要么继续由 Lua 承担，要么改由程序集热更新承担，同时保留数据/资源覆盖和存档隔离——这是 D-003/D-004 里最需要花心思的地方。

## 10. 迁移清单与顺序

按「先抓回调到干净边界，再迁移真逻辑，最后换运行时」的顺序：

| 步骤 | 动作 | 风险 |
| --- | --- | --- |
| 1 | 把 8 个 `_extend` Lua 文件行为 grep 成「回调 → 返回值 + 对传入对象的修改」清单 | 低 |
| 2 | 把 [LuaManager](../Assets/Scripts/Runtime/Data/Core/LuaManager.cs#L12) 拆成「运行时封装」+「业务入口」两层（未来 HybridCLR 只换前者） | 中 — ✅ R3 已完成，封装层见 [UI/Scripting/](../Assets/Scripts/Runtime/UI/Scripting/)（R5 归入 `Game.UI`） |
| 3 | rollrole.lua 移植到 C#，逐分支断言相等 | 高（数值、难度分支）— ✅ R4 已完成，见 [RollRoleService](../Assets/Scripts/Runtime/UI/RollRoleService.cs#L12) 与 [RollRoleServiceTests](../Assets/Tests/EditMode/RollRoleServiceTests.cs) |
| 4 | 补 main.lua 每个配置项的 C# 消费者映射；Config 改进程内 `Dictionary` | 高（几十个键）— ✅ R0 映射（[CONFIG_MAP.md](CONFIG_MAP.md)）+ R4 类型化为 [GameConfig](../Assets/Scripts/Runtime/Data/Core/GameConfig.cs#L15) |
| 5 | 40+ 个 condition / 40+ 个 action 扩展钩子收敛为显式接口（一个 `IExtension`/`Condition` 注册表），让 Mod 免 Lua 参与 | 中 |
| 6 | 让 Lua 覆盖变成「Mod 脚本」插槽之一，与 HybridCLR 程序集热更并列 | 中 |
| 7 | 切 HybridCLR；移除 xLua 依赖 | 高（需验证 30 个入口 + 5 个 `using XLua`） |

**最关键的主次判断**：30 个 Lua 入口里，29 个是「返回默认值待覆写」的回调，2 个是真配置 + 1 个是 446 行真逻辑。**换运行时之前，先做的是第 1、5 步——把「业务回调」和「Lua 作为覆盖机制」剥开。** 迁移顺序若先切 HybridCLR，等于在没理清回调边界的前提下替换底座。

## 11. 未解决的事

1. **配置键的消费者映射。** ✅ 已解决：R0 产出 [CONFIG_MAP.md](CONFIG_MAP.md)（50 键全部有消费者），R4 已类型化为 `GameConfig`。
2. **39 个「未调用」的辅助 Lua 文件。** `logic/ system/ common/ 3rd/` 不确定是否仍被引用，需要一次「是否被 require」的盘点。
3. **`test.lua` 和 `main.lua` 的硬编码 files 列表。** `ROOT_getLuaFiles` 已经决定加载 9 文件，但 [LuaScriptRuntime](../Assets/Scripts/Runtime/UI/Scripting/LuaScriptRuntime.cs#L23) 仍硬编码 `main`+`test`。
4. **多 Mod 并存。** 当前只有 `CurrentMod` 单一上下文，扩展 Mod 前要先定义「谁赢」的合并规则。
