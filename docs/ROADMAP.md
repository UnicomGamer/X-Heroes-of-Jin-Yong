# 开发路线图

2026-12-19 · 把四份文档收敛成一份执行顺序：[现状](ARCHITECTURE_CURRENT.md) → [脚本盘点](SCRIPT_AND_MOD_INVENTORY.md) → [回归基线](GAMEPLAY_REGRESSION.md) → [目标架构](ARCHITECTURE.md)。待修复项见 [问题清单](#问题清单)。

**原则：每一步都能编译、能过回归，不做大爆炸重构。** 数值保真（D-002）是铁律，迁移前后用同一套断言锁死原版公式。

## 阶段总览

| 阶段 | 目标 | 产出 | 依赖 |
| --- | --- | --- | --- |
| R0 | 补链路 / 立断言 | 战斗数值测试 + 配置消费者映射 | 无（先行）|
| R1 | 修入口缺陷 + 建测试护栏 | `case "battle"` 修复 + 黑屏根因 | R0 |
| R2 | 扩展接口收敛 | `IExtension` + 注册表 + 默认实现 | R1 |
| R3 | 运行时解耦 | LuaManager 拆「运行时封装 / 业务入口」 | R2 |
| R4 | 真逻辑与配置回 C# | RollRoleService 移植 + 类型化 Config | R3 |
| R5 | 程序集分层 | 11 程序集的目标边界 | R4 |
| R6 | 接 HybridCLR、移除 xLua | Mod 程序集热更 | R5 |

## R0 — 补链路，立断言（先行）

在动任何运行时之前，把「看不见的账」先看清。

- [x] **补配置键消费者映射**。产出 [CONFIG_MAP.md](CONFIG_MAP.md)：47 键全部有消费者、无死配置，分「CommonSettings 代理 / 场景直接 GetConfig / 模块直接 GetConfigXXX」三类读取通路，是 R4 类型化 Config 的前置。
- [~] **战斗数值独立测试**。**结论：当前做不了脱离 Unity 的独立测试**。公式本体 [GetAttackResult](../Assets/Scripts/Runtime/Combat/AttackLogic.cs#L1272) 深度耦合 `BattleSprite`/`BattleField`（MonoBehaviour 派生、`Sprite`/`Color`），虽随机源是 `System.Random`（[Tools](../Assets/Scripts/Runtime/Core/Tools.cs#L18)，非 UnityEngine.Random），但对象模型仍绑死 Unity。真正独立测试须等 R3/R5 抽出 `BattleSimulation` 后补；在此之前 D-002 回归闸门用 [ResourceCatalogTests](../Assets/Tests/EditMode/ResourceCatalogTests.cs) 这类 EditMode 内实测兜底。
- [x] **查 Lua 残留**。`logic/system/common/3rd` 是彻底残留：主入口 `ROOT_getLuaFiles` 只 require 9 个 `jygame/*.lua`，这 9 个脚本无一依赖 logic 栈，LuaManager/LuaTool 也未额外加载——可安全删除（留到 R3 清理）。

## R1 — 修入口缺陷 + 建护栏

- [ ] **修 `case "battle"` 入口空引用**（[回归 §6-1](GAMEPLAY_REGRESSION.md#6-发现的问题)）：让 `case "battle"` 像 `tower`/`huashan`/`trial` 一样设置 `CurrentSceneValue`，并给 [RoleSelectUI.Start](../Assets/Scripts/Runtime/UI/RoleSelectUI.cs#L25) 加 null 防护。用回归流程复跑一遍「剧情 → 普通战斗 → 选人」确认。
- [ ] **定位主菜单背景纯黑**（回归 §6-3 + 本轮中断前定位）。根因线索：`MAINMENU_BG = 地图.桃花岛` → [GetImage](../Assets/Scripts/Runtime/Resource/Resource.cs#L91) → `AssetBundleManager.GetMap`，需确认 Editor 直读 vs AB 加载路径、AB 是否就绪。修完主菜单背景应显示。

## R2 — 扩展接口收敛（最关键的架构步）

盘点结论：30 个 Lua 入口里 29 个是「返回默认值待覆写」的回调。这一步把它们变成显式接口，**不切任何运行时**。

- [ ] 在 `Game.Mod.Abstraction` 定义 7 组 `IExtension` 接口（`IBattleExtension`/`IAttackExtension`/`IBuffExtension`/`ISkillExtension`/`IAIExtension`/`IItemExtension`/`IStoryExtension`），对应目标架构 §5。
- [ ] 把 [8 个 `_extend` Lua 示例](SCRIPT_AND_MOD_INVENTORY.md#4-扩展层) 的默认值内联为**默认实现**，装进注册表。
- [ ] C# 侧 30 处 `LuaManager.Call` 改走注册表回调（回调名→接口方法映射）。**行为等价**，跑 R0/R1 的回归。
- [ ] 目标架构 §5 的「Lua 适配器」留一个接口实现，过渡期旧 Mod 字面量 `jygame/*.lua` 仍能跑。

## R3 — 运行时解耦

- [ ] 拆 [LuaManager](../Assets/Scripts/Runtime/Core/LuaManager.cs) 成「运行时封装」（LuaEnv 生命周期/加载器）和「业务入口」（GetConfig/Call 语义）。
- [ ] 5 个 `using XLua` 文件收敛到只剩运行时封装层触碰 xLua 类型。
- [ ] 5 个 xLua asmref 的边界摸清：哪几个是数据/协议，哪几个是环境宿主。

## R4 — 真逻辑与配置回 C#

- [ ] **移植 rollrole.lua 446 行**成 `RollRoleService`，逐分支写相等断言（难度/周目/AutoSaveOnly 三处输入要对齐 [GameEngine.NewGame](../Assets/Scripts/Runtime/Core/GameEngine.cs#L121)）。
- [ ] **配置类型化**：`main.lua` 的 `ROOT_getConfigList` → `GameConfig`（字段 + 类型 + 默认值 + 说明），替代 `Dictionary<string,object>` 强制转型。依赖 R0 的消费者映射。
- [ ] 保留旧 `RollRoleLuaTests` 等价断言，迁移后仍通过。

## R5 — 程序集分层

按目标架构 §3 的 11 程序集，分步拆，每步能编译能回归：

- [ ] 先抽 `Game.Data`（领域类型 + 序列化），这是最底层、收益最大。
- [ ] 抽 `Game.Combat`（战斗规则/Buff/AI），**这一步产出 `BattleSimulation` 后，立即补 R0 挂起的战斗数值独立测试**（公式解耦 → 纯函数 → 锁 D-002 数值）。
- [ ] 抽 `Game.Story` + `Game.Gameplay`（从 MapUI/RuntimeData 抽离，**同步去掉 RuntimeData 对 mapUI/roleSelectUI 的双向引用**）。
- [ ] `Game.UI`/`Game.Bootstrap`/`Game.Mod.*` 收尾。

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
| 2 | 主菜单/大地图背景纯黑：`maps` AssetBundle 只在经过 `Loading(MainMenu)` 场景时加载，直接打开 MainMenu 场景 Play 时 `MapAssets=null` | 本轮反馈 + 实测坐实 | ✅ 已修（[MainMenu.Start](../Assets/Scripts/Runtime/UI/MainMenu.cs#L117) 检测 AB 未就绪时协程补加载，实测「直接 Play MainMenu」后 AB 就绪、背景 sprite 加载成功）| R1 |
| 3 | `main.lua` 配置键消费者映射缺失 | 盘点 §11-1 | ✅ 已补（见 [CONFIG_MAP.md](CONFIG_MAP.md)：47 键全部有消费者，无死配置）| R0 |
| 4 | `logic/system/common/3rd` Lua 是否仍被 require | 盘点 §11-2 | ✅ 已查（彻底残留，不被运行时的 9 个 `jygame/*.lua` 引用，可删）| R0 |
| 5 | 多 Mod 合并规则缺失（当前单 `CurrentMod`）| 盘点 §11-4 | 待设计 | R5 后 |
| 6 | HybridCLR Mod 程序集载体格式未定 | 目标架构 §9-1 | 待核 | R6 |
| 7 | 旧 Mod Lua 兼容边界（永久 vs 迁移期）| 目标架构 §9-2 | 待决 | R6 |
| 8 | 配置读取机制分散 + `GetConfig<T>` 缺键静默返回默认值（吞错）| CONFIG_MAP §3 | 待改（R4 类型化时处理）| R4 |
| 9 | `randomBattleMusics` 是唯一全小写键，风格不一致易漏 | CONFIG_MAP §3 | 待改（R4 类型化时统一）| R4 |

## 下一步

从 **R0** 开始——纯静态，不碰运行时：先补配置键消费者映射，再立战斗数值测试。R0 完成后进 R1 修两个已记录的问题（入口空引用 + 主菜单/大地图背景黑屏）。
