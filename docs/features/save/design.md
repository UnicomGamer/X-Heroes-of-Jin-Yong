# 存档 (Save)

**Status:** implemented · **Updated:** 2026-12-06 · [GDD](../../GDD.md)

游戏提供 6 个存档槽,支持手动存读与自动存档/快速存档。存档经 TripleDES 加密并以 CRC16 校验防篡改;Mod 模式下按 mod 隔离存档目录。

## Rules

1. 存档数量上限 `MAX_SAVE_COUNT = 6`。另有自动存档键 `autosave` 与快速存档键 `fastsave`。
2. 存档内容由 `RuntimeData.Save()` 序列化:队伍 Team、跟队 Follow、当前任务、物品 Items、箱子 Xiangzi、键值对 KeyValues,经 `Tools.SerializeXML` 输出 XML。
3. 读档 `RuntimeData.Load` 先 `LuaManager.Reload()` 重载 Lua,再反序列化并重建各实体(角色/物品/键值)。
4. 存档加密:`SaveManager.crcjm` 用 MD5(密钥 `$t611@mods`)派生 TripleDES 密钥,ECB/PKCS7 加密后 Base64,再前置 CRC16 校验和;`crcm` 反向解密并校验。
5. 存档目录:`gamedata/saves/`(桌面)或 `Application.persistentDataPath`(移动/WebGL);Mod 模式下为 `gamedata/modcache/<mod>/saves/`。
6. 周目继承:箱中物品 Xianzi 与试炼角色 TrialRoles 跨周目保留(见 progression)。

## Numbers

| Name | Value | Unit | What to watch in playtests |
|---|---|---|---|
| 存档槽上限 | 6 | 个 | `MAX_SAVE_COUNT` |
| 加密算法 | TripleDES(MD5 派生密钥)+ CRC16 校验 | — | ECB/PKCS7 |
| 箱子格上限 | 8 + Round×6 | 格 | `MAX_XIANGZI_ITEM_COUNT` |
| 默认持久化路径 | `./gamedata/`(桌面)/ persistentDataPath(移动) | — | `CommonSettings.persistentDataPath` |

## Edge cases

- **Mod 隔离**:切换 mod 时 `GlobalData.CurrentMod.key` 改变存档目录,避免 mod 间存档串用。
- **加密失败**:`crcm` 校验不符返回空串,读档按失败处理。
- **周目继承清空**:`NextZhoumuClear` 重建存档关键字段(见 progression),仅保留箱子与试炼角色。

## Open questions

- [ASSUMPTION] 存档加密密钥与算法为逆向所得,已保留原样;若原版算法另有变化则以 `SaveManager.cs` 为准。

## History

- 2026-12-06: 自 `SaveManager.cs`、`RuntimeData.Save/Load` 盘点编写。
