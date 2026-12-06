<p align="center">
  <img align="center" src="https://hanjiasongshu.com/upload/201806/201806020931254713.png" height="128" alt="logo"/>
</p>

<h1 align="center">
金庸群侠传X
</h1>

<p align="center" style="font-size:1.2em; font-weight:bold; color:#ff0099;">
  ⚔️ 我亦淪落到 遊戲 都玩不起 ⚔️
</p>

<p align="center">
  一款基于 <b>Unity</b> 的《金庸群侠传X》逆向工程学习项目 · C# 主体 + Lua/xLua 脚本层 · 支持 Mod 模组
</p>

---

## 📖 项目简介

本工程是《金庸群侠传X v1.1.0.6》通过 **AssetRipper** 逆向工程获得，仅用于给爱好游戏开发和喜欢金庸类游戏的开发者作为学习参考。项目在还原原版游戏的基础上，完成了以下技术演进：

- 由 `uLua` 迁移至 `xLua`，并对原有 Lua 脚本进行适配
- 将旧版 Unity 项目升级至 Unity 6 LTS（`6000.3.30f1`）
- 迁移废弃 API、消除编译警告

核心代码共 **202** 个 C# 脚本、**75** 个 Lua 脚本、**15** 个关卡场景，覆盖完整的 RPG 玩法体系（战斗、技能、任务、存档、养成、Mod、小游戏）。

## 🏛️ 版权申明

仅用于学习和研究目的，无任何商业用途。游戏内部许多素材均来自于互联网，**禁止使用本游戏中任何元素应用到任何商业行为中**，若有侵犯您的权益，请与我们联系。

本项目依据 [CC BY-NC-ND 4.0](https://creativecommons.org/licenses/by-nc-nd/4.0/) 许可证发布（详见 [License](License)）。

---

## 🎮 功能清单

核心玩法代码位于 `Assets/Scripts/Assembly-CSharp/JyGame/`，主要系统如下：

| 系统 | 说明 | 核心类 |
| --- | --- | --- |
| 🗡️ 战斗系统 | 回合制战斗、战斗 AI、攻击公式、伤害结算 | `Battle`、`BattleAI`、`AttackLogic`、`AttackFormula` |
| ⚔️ 技能系统 | 内功/外功/独门绝学、技能等级、奥义与心法 | `Skill`、`InternalSkill`、`SpecialSkill`、`Aoyi` |
| 📜 任务系统 | 剧情、任务链、触发器与事件 | `Story`、`Task`、`Trigger`、`TriggerLogic` |
| 💾 存档系统 | 存档读写、多存档槽 | `GameSave`、`SaveManager` |
| 🧭 角色养成 | 角色属性、成长模板、旋转属性（ROLL） | `Role`、`RoleGrowTemplate`、`RollRoleUI` |
| 🧩 Mod 模组 | 模组加载与管理、模组编辑器 | `ModManager`、`ModData`、`ModEditorResourceManager` |
| 🎲 小游戏 | 塔防、珍珑棋局、打地鼠、闪避等 | `Tower`、`ZhenlongqijuLogic`、`WhacAMole`、`Dodge` |

## 🛠️ 技术架构

- **语言**：C#（游戏主体）+ Lua（脚本层，经由 `xLua` 执行）
- **引擎**：Unity `6000.3.30f1`
- **脚本热更新**：[xLua](https://github.com/Tencent/xLua)
- **资源管理**：AssetBundle（`AssetBundleManager`）、`Resources`、`StreamingAssets`（按平台分包）

### 第三方依赖

| 库 | 用途 | 状态 |
| --- | --- | --- |
| [xLua](https://github.com/Tencent/xLua) | C# 下 Lua 编程支持 | ✅ 实际使用 |
| DOTween | 补间动画 | ✅ 实际使用 |
| [UnityTextToTextMeshProUpgradeTool](https://github.com/yasirkula/UnityTextToTextMeshProUpgradeTool.git) | Text → TextMeshPro 转换 | 🛠️ 编辑器工具 |
| [UnitySimpleFileBrowser](https://github.com/yasirkula/UnitySimpleFileBrowser.git) | 文件浏览器组件 | 🛠️ 编辑器工具 |
| Odin Inspector | 编辑器扩展 | ⚠️ 仅存引用、未实际 import |
| PrimeTween | 补间动画 | ⚠️ 仅存引用、未实际 import |

> ⚠️ `Odin Inspector` 与 `PrimeTween` 的引用仍存在于 `.csproj` 中，但代码未实际 `import`，属历史遗留，非运行所必需。

## 📁 目录结构

```text
├── Assets/
│   ├── Scripts/            # C# 脚本（主体游戏逻辑）
│   │   └── Assembly-CSharp/JyGame/   # 核心玩法代码
│   ├── XLua/               # xLua 运行时与示例
│   ├── Resources/          # 资源（含 Lua 脚本）
│   │   └── textassets/lua/ # Lua 脚本（system/jygame/logic/common/3rd）
│   ├── StreamingAssets/    # 流式资源（按平台分包）
│   ├── Plugins/            # 原生插件与 DLL（Android/iOS/WebGL/WSA/桌面）
│   ├── Scenes/             # 场景文件
│   ├── AnimationClip/ AnimatorController/ Sprite/ Texture2D/ UI/  # 美术资源
└── gamedata/               # 运行时游戏数据（modcache、moddata.xml）
```

## 🚀 构建与运行

### 环境要求

- **Unity** `6000.3.30f1`（Unity 6 LTS）
- **IDE**：[Rider](https://www.jetbrains.com/rider/) 或 Visual Studio

### 运行步骤

1. 使用 Unity Hub 打开本仓库目录，选择 Unity `6000.3.30f1` 版本
2. 等待编辑器首次导入完成
3. 打开入口场景 `Assets/Scenes/ModSelect.unity`，点击 **Play** 运行（或直接运行 Build Settings 中排在第一位的场景）
4. 打包时按 `File → Build Settings` 中已配置的场景顺序构建

### 场景清单

`ModSelect`（入口）→ `Loading`（加载过渡）→ `MainMenu` → `Map` → `Battle` 等，完整场景见 `Assets/Scenes/`。

## 🛠️ 开发环境

- 🥋 代码开发：[Rider](https://www.jetbrains.com/rider/)
- 🎮 游戏引擎：[Unity](https://unity.com/) `6000.3.30f1`

## 🍃 特别鸣谢

- [xLua](https://github.com/Tencent/xLua)：`C#` 下 `Lua` 编程支持
- [UnityTextToTextMeshProUpgradeTool](https://github.com/yasirkula/UnityTextToTextMeshProUpgradeTool.git)：`Unity Text` 到 `TMPro` 转换工具
- [UnitySimpleFileBrowser](https://github.com/yasirkula/UnitySimpleFileBrowser.git)：文件系统浏览器组件

---

<p align="center">
  🗡️ <em>"飞刀，又见飞刀"</em> 🗡️
</p>

---

<p align="center" style="font-size:1.2em; font-weight:bold; color:#d33a3a;">
<img src="https://mirrors.creativecommons.org/presskit/icons/cc.svg" style="max-width: 16px;max-height:16px;margin-left: .2em;"><img src="https://mirrors.creativecommons.org/presskit/icons/by.svg" style="max-width: 16px;max-height:16px;margin-left: .2em;"><img src="https://mirrors.creativecommons.org/presskit/icons/nc.svg" style="max-width: 16px;max-height:16px;margin-left: .2em;"><img src="https://mirrors.creativecommons.org/presskit/icons/nd.svg" style="max-width: 16px;max-height:16px;margin-left: .2em;">
<br/>
<a href="https://github.com/X-Heroes-of-Jin-Yong">X-Heroes-of-Jin-Yong</a> © 2025 by <a href="https://github.com/easterNday">easterNday</a> is licensed under <a href="https://creativecommons.org/licenses/by-nc-nd/4.0/">CC BY-NC-ND 4.0</a>
</p>
