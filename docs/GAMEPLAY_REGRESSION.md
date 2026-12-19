# 核心游戏流程回归验证

2026-12-19 · 实测基线，在运行中的 Unity Editor（6000.3.30f1）里用 CLI 驱动完成，未修改源码，未写入真实存档。本文是后续每轮重构的对照基线；新发现的问题在 §6 单独列出。

**结论：核心流程可以端到端走通，但进入「普通战斗」的入口有一个真实缺陷。** 新建角色、进入大地图、存读档、战斗初始化都正常；唯一坏在 `SwitchGameScene("battle", ...)` 的 `case "battle"` 分支没给选人场景喂正确的战斗 key，导致进选人时就抛空引用异常。

## 1. 验证环境

| 项 | 值 |
| --- | --- |
| Unity | 6000.3.30f1，进程 74717（项目内置 Editor） |
| CLI | unity 1.3.0（最新 1.4.0 可用，本次未升级） |
| Pipeline 包 | com.unity.pipeline 1.0.1 |
| 启动场景 | 构建列表首场景是 ModSelect；实测打开的是 MainMenu |
| 存档目录 | `gamedata/`（非 WebGL/mobile 时走 `DirectoryInfo(".")` 结果） |

## 2. 自动化测试

`unity command test run --mode editor --filter-type assembly --filter Game.EditModeTests` → 基线 **26 个用例全部 Passed**，0 失败 0 报错（R2 新增 `ExtensionRegistryTests` 4 个、R3 新增 `RuntimeDecouplingTests` 4 个、R4 新增 `GameConfigTests` 2 个与 `RollRoleServiceTests` 12 个，R5 新增 `BattleSimulationTests` 8 个、`StoryFlowTests` 5 个、`AssemblyLayeringTests` 2 个，当前共 **63 个用例全部 Passed**）。

覆盖类别：`InputBindingsTests`（快捷键、序列化、键鼠独立）、`InputModuleTests`（场景只用新 InputModule）、`LuaSmokeTests`（Lua 解析程序集、模块回退、配置加载）、`RollRoleLuaTests`（旧 Lua 创角难度分支参考路径）、`RollRoleServiceTests`（C# 创角 7 个难度分支、题目/头像/奖励队友数据、全部选项与难度矩阵的 Lua-vs-C# 差分相等、周目/试炼奖励、随机修正总和）、`GameConfigTests`（50 个配置默认值与内置 `main.lua` 逐键相等、`MOD_MODE` 覆盖）、`ResourceCatalogTests`（内置资源目录），R2/R3 的 `ExtensionRegistryTests`（扩展接口注册表/默认实现/Lua 适配器）、`RuntimeDecouplingTests`（运行时封装层边界与物品数据容器），以及 R5 的 `BattleSimulationTests`（攻击核心 golden 数值、团队缩放/珍珑/调和/减伤，锁 D-002）、`StoryFlowTests`（剧情游标推进、跳对白仅跳过连续 DIALOG、结果条件匹配）、`AssemblyLayeringTests`（11 个代表类型所属程序集与禁止的反向依赖）。项目目前没有 `Game.*` 命名的 PlayMode 用例（只有 Unity.InputSystem 自带的集成测试）。

## 3. 新建角色流程（端到端实测）

从 MainMenu `OnNewGame()` 一路走到确认创角：

| 步骤 | 实测结果 |
| --- | --- |
| 进入创角 | `RollRole` 场景，`RollRoleUI.active=True`，问答菜单亮相 |
| 开局八问 | q1–q7 选项数依次 6/5/5/4/5/5/6，与 [rollrole.lua](../Assets/Resources/textassets/lua/jygame/rollrole.lua.lua) / [RollRoleService](../Assets/Scripts/Runtime/UI/RollRoleService.cs#L12) 的分支数一致；q0/q9 为「继续..」前导 |
| 难度分支 | 一周目非自动存档时呈现正常 4 个难度选项（简单/进阶/炼狱/无悔）|
| 姓名输入 | 输入「测试侠」，确认后进入头像选择 |
| 头像选择 | 24 个头像项，`headSelectMenu.OnConfirm()` 后回到欢迎剧情 |
| 生成角色 | `makeRole` 名字「测试侠」，`makeMoney=6100`，`makeItems=12`，`Round=1`，`AutoSaveOnly=False`，`GameMode=normal`；`resetButton_Click()` 重掷后保持角色/金钱/物品有效 |
| 确认进入 | `okButton_Click()` → 切到 `Map` 场景 |

**R4 回归（2026-12-19）**：以上流程在非 `MOD_MODE` 下改走 C# `RollRoleService`（`RollRoleUI.Show → ShowQuestion → ShowInputName → ShowHeadSelect → Reset → JumpSelectCallback`），实测 `Map` 队伍 1 人、金币 6100、位置 `新手村_出生`；随后设置 `CurrentSceneValue="测试战斗"` 进入 `BattleSelectRole`/`Battle`，开启自动战斗后 `Status` 由 `Acting` 推进至 `Win`（存活 5/5），控制台无新增 error。回归未写入真实存档，Play Mode 写入的 `gamedata/moddata.xml` 已还原。

**R5 回归（2026-12-19）**：11 程序集拆分后按同一路径复测：`MainMenu.OnNewGame()` → `RollRole`（q0–q9 题目按钮依次点击、姓名默认「小虾米」确认、头像确认、欢迎继续、角色确认按钮）→ `Map`，实测队伍 1 人、金币 6100、物品 6、`Round=1`、`mapUI != null`；随后 `SwitchGameScene("battle", "")` 并把 `CurrentSceneValue` 设为「测试战斗」，场景进入 `Battle`（无待选槽位自动确认），调用 `BattleField.OnAuttoBattleSet(true)` 后 `Status` 由 `Acting`/`AI` 推进至 `Win`（存活 5/5，敌方 0），控制台无新增 error。Play Mode 写入的 `gamedata/moddata.xml` 已还原，未触碰 `gamedata/saves/`。

## 4. 大地图与数据完整性

进入 `Map` 后：

| 数据 | 实测值 |
| --- | --- |
| 队伍 | 1 人 |
| 金币 | 6100（与创角 makeMoney 一致）|
| 大地图 | 大地图 |
| MapUI | active，正常渲染 |

## 5. 存读档往返

用 `RuntimeData.Save()` 产出的 XML，经 `SaveManager` 写到临时槽 `regression_test.sav`，再读回：

- 写读往返字符串**逐字节相等**（roundtrip OK，长度 1004）。
- 变异验证：把 `Team[0].Name` 改成「改名前」→ `Load` 原档 → 恢复「测试侠」，队伍 1 人、金币 6100 完整。
- 临时槽已删除，`gamedata/saves/` 下只有 2026-12-06 的旧 `fastsave`，**本次未触碰任何真实存档**。

## 6. 发现的问题（回归基线）

### P0 — `case "battle"` 不喂战斗 key，进选人即空引用

**现象：** `RuntimeData.Instance.gameEngine.SwitchGameScene("battle", "")` 后进入 `BattleSelectRole` 场景，控制台抛
`NullReferenceException`，堆栈指向 [RoleSelectUI.cs:30](../Assets/Scripts/Runtime/UI/RoleSelectUI.cs#L30)。

**根因链：**
1. [GameEngine.cs](../Assets/Scripts/Runtime/Bootstrap/GameEngine.cs#L218) 的 `case "battle"` 只做了 `battleType = BattleType.Common` 和回调绑定，**没有设置 `CurrentSceneValue`**（对比下面的 `tower`/`huashan`/`trial` 三个分支都显式 `CurrentSceneValue = battle.Key`）。
2. [RoleSelectUI.Start](../Assets/Scripts/Runtime/UI/RoleSelectUI.cs#L25) 用 `ResourceManager.Get<Battle>(gameEngine.CurrentSceneValue)` 取战斗，`CurrentSceneValue` 为空时返回 null。
3. 原第 30 行 `Load(battle.Key, ...)` 对 null 的 `battle` 取 `.Key` → NRE（R1 已改为 null 防护并输出明确 error）。

**影响：** 所有通过 `case "battle"` 普通分支触发的战斗（剧情战斗的正常入口）都会在进选人时崩溃。这不是「剧情能玩」的障碍，而是「普通战斗进不去」。`tower`/`huashan`/`trial` 因为设了 key 没受此影响。

**修复方向（第 4 步决策后再动）：** 让 `case "battle"` 像兄弟分支一样设置 `CurrentSceneValue`，并为 `RoleSelectUI.Start` 加 null 防护。是否修、怎么修，留到目标架构验证阶段。

### 备注

- 手工把 `CurrentSceneValue` 设为「测试战斗」后，选人、进战斗、战斗初始化均正常，所以问题**只在入口分支**，战斗本体没有问题。
- 战斗实测：`Battle` 场景正常渲染 13 个精灵，`Status` 从 `UISelectMove`（当前角色郭靖）推进，攻击按钮可切换到 `UISelectTarget`。

## 7. 待办状态（本次未变）

回归中踩到的 `case "battle"` 缺陷属于脚本盘点的延伸，不写入待办清单；待办仍与 [SCRIPT_AND_MOD_INVENTORY.md](SCRIPT_AND_MOD_INVENTORY.md#11-未解决的事) 一致，留到全部跑完后统一处理。
