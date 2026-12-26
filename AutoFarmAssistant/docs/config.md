# config.json 字段表

存放位置：`Mods/AutoFarmAssistant/config.json`；代码侧由 `ModConfig.cs` 读写，所有约束统一在 `ModEntry.ApplyConfigConstraints` 中钳制。设置页（游戏内 F10）每次修改即时写回本文件。

| 字段 | 类型 | 必填 | 规则 / 取值范围 |
| --- | --- | --- | --- |
| `StartKeybind` | string（SButton 名称，如 "F8"） | 是 | 默认 "F8"；非法/为空时回退默认 |
| `StopKeybind` | string | 是 | 默认 "F9"；同上 |
| `SettingsKeybind` | string | 是 | 默认 "F10"；同上 |
| `FishingKeybind` | string | 是 | 默认 "F7"；自动钓鱼触发键，同上 |
| `ChestOverflowEnabled` | bool | 是 | 默认 true；背包满时收获物是否存入附近宝箱 |
| `ChestSearchRadius` | int | 是 | 64–2048（像素），默认 640；宝箱搜索半径 |
| `ScheduleEnabled` | bool | 是 | 默认 false |
| `ScheduleTime` | int（军事时间制） | 是 | 600–2550；按 10 分钟取整（如 1203→1200）；越界钳制 |
| `IntervalMilliseconds` | int | 是 | 100–10000，默认 500 |
| `MaxActionsPerPass` | int | 是 | 0–5000（0 = 不限），默认 250 |
| `HarvestCrops` | bool | 是 | 默认 true |
| `WaterCrops` | bool | 是 | 默认 true |
| `PlantSeeds` | bool | 是 | 默认 true |
| `ReplaceDeadCrops` | bool | 是 | 默认 true |
| `IncludeGardenPots` | bool | 是 | 默认 true |
| `ExtraLocationNames` | string[] | 否 | 可空列表，默认 [] |
| `PreferredSeedItemId` | string | 否 | 可空，物品 ID（如 "472"）；留空 = 自动 |
| `ShowHudMessages` | bool | 是 | 默认 true |
| `VerboseLogging` | bool | 是 | 默认 false |

说明：本表只覆盖主路径用到的字段；全部 19 个字段均被循环/设置页实际使用，无多余字段。
