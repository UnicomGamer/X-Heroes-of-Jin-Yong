# 任务与剧情 (Quest)

**Status:** implemented · **Updated:** 2026-12-06 · [GDD](../../GDD.md)

游戏以剧情任务链驱动:剧本(Story)、任务(Task)、触发器(Trigger)与地点(LocationBlock)共同编织主线与支线。世界时间流逝推动限时剧情;全程通过 Lua 脚本(`triggerlogic.lua`)与 C# 触发器互操作,是"金庸情怀与还原"支柱的实现层。

## Rules

1. 剧本由 `Story` 承载,内含 `StoryAction` 动作序列;任务由 `Task` 定义,内含 `TaskLocation` 地点与 `TaskFinish` 完成条件(条件 = `Condition` 列表 + `TriggerLogic.judge`)。
2. 任务完成判定:遍历 `TaskFinish`,当某组 `Condition` 全部满足时,清空当前任务,依 `Task.Result` 跳转场景(`SwitchGameScene`)。
3. 剧情完成度用 `RuntimeData.KeyValues` 中的 `FLAG_` 前缀旗标、`TIMEKEY_` 前缀限时标记、以及剧情名键记录;`IsStoryFinished` 检查剧情名是否已存在键值。
4. 世界时间 `Date` 以 `yyyy-MM-dd HH:mm:ss` 存储,默认从 `0001-01-01 14:00` 起;`DateToGameTime` 转为"江湖X年X月X日X时"。
5. 好感度(`HAOGAN` + 角色键,默认 50)与道德(`daode`,默认 50)为长期变量,供触发器判定分支。
6. 触发逻辑经 `TriggerLogic.judge` + Lua `triggerlogic.lua` 扩展,支持属性、物品、好感、旗标、时间等条件。

## Numbers

| Name | Value | Unit | What to watch in playtests |
|---|---|---|---|
| 默认道德 | 50 | 值 | `daode` |
| 默认好感 | 50 | 值 | 每角色 `HAOGAN<key>` |
| 默认时间起点 | 0001-01-01 14:00:00 | 时间 | `Date` |
| 默认村落/地点 | 大地图 / 南贤居 | 地点 | `gamestart_location` |
| 默认开场剧本 | 新手村_出生 | 剧本 | `gamestart_story` |
| 江湖纪年 | 时间戳换"江湖X年" | — | `DateToGameTime` |

## Edge cases

- **限时剧情超时**:`CheckTimeFlags` 遍历 `TIMEKEY_` 项,超 `days` 后返回剧情名并移除键,推动限时情节。
- **旗标重复添加**:`AddFlag` 覆盖写;旗标不携带值,仅存时间戳。
- **任务无完成条件**:`judgeFinishTask` 在无匹配 finish 时返回 false,任务保持挂起。
- **存档恢复剧情**:`PrevStory` 记录当前剧情,Load 后恢复;剧情完成状态存于 KeyValues。

## Open questions

- [ASSUMPTION] 剧情/任务数据主要存于 XML 资源(未逐一核对内容),文档描述其结构而非具体剧情文本。

## History

- 2026-12-06: 自 `RuntimeData.cs`、`Task.cs`、`Story.cs`、`TriggerLogic.cs` 盘点编写。
