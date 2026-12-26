# 核心接口约定：一轮自动农场循环

约定文件：本文件（`docs/api.md`）。调用形式：游戏内函数调用（无 HTTP/命令行）。

## 请求

- 触发：游戏内按开始键（默认 F8，可在设置页或 config.json 更改）；或开启定时触发后，每天游戏内时间到达 `ScheduleTime` 时自动触发。
- 调用路径：`ModEntry.StartAutomation()` → `FarmAutomation.RunPass()`。
- 参数：无（全部参数来自 `config.json`，见 `docs/config.md`）；循环每 `IntervalMilliseconds`（默认 500ms）执行一轮，每轮最多 `MaxActionsPerPass`（默认 250）个动作。

## 成功

返回 `AutomationResult` 对象（`AutomationResult.cs`），字段全部为 ≥0 整数：

| 字段 | 含义 |
| --- | --- |
| `Locations` | 处理的地点数 |
| `Soils` | 扫描的耕地块数 |
| `GiantCrops` | 识别到的巨型作物数 |
| `ProtectedTiles` | 被保护（跳过）的巨型作物占地格数 |
| `Harvested` | 收获棵数 |
| `Watered` | 浇水块数 |
| `Planted` | 补种棵数 |
| `DeadCropsRemoved` | 清除枯萎作物数 |
| `CollectedDrops` | 自动拾取的掉落物数 |
| `ChestItems` | 因背包满存入宝箱的件数 |
| `ChestFullFallbacks` | 宝箱也放不下、放回田地的件数 |
| `InventoryFullSkips` | 因背包满跳过的收获数 |
| `Errors` | 处理异常的格子数 |

示例（真实日志，SMAPI 控制台 `Auto farm pass:` 行）：

```json
{"Locations":3,"Soils":51,"GiantCrops":0,"ProtectedTiles":0,"Harvested":0,"Watered":27,"Planted":0,"DeadCropsRemoved":0,"CollectedDrops":0,"InventoryFullSkips":0,"Errors":0}
```

## 失败

以下失败在本课题中都会实际发生：

| 代码 | 发生条件 | 行为 | 给使用者的提示 |
| --- | --- | --- | --- |
| `HOST_ONLY` | 非主机玩家按开始键 | 不启动，仅记录日志 | "只有主机玩家才能启动自动农场。" |
| `NOT_READY` | 菜单打开/事件中/暂停 | 排队，玩家空闲后自动开始 | "自动农场已启动，稍后自动开始工作。" |
| `INVENTORY_FULL` | 背包放不下收获物 | 附近有宝箱（`ChestSearchRadius` 内）时，所有放不下的收获物逐件存入宝箱（含多种作物同时成熟、镰刀作物与额外产出）并提示；没有宝箱才跳过收获 | "背包已满，多余物品已放入宝箱（N 件）。" 或 "背包已满，已暂停收获，请腾出空间。" |
| `CHEST_FULL` | 背包与附近宝箱都放不下 | 多余物品放回田地，其余继续 | "宝箱已满，多余物品已放回田地。" |
| `RANGE_CLAMPED` | 配置值越界 | 按 `docs/config.md` 的规则钳制并写回 | 设置页数值直接显示钳制后的值 |

`Errors > 0` 时：该格子处理异常被跳过并在 SMAPI 日志输出 `Error at ...`，不影响其余格子继续处理。

## 自动钓鱼（F7）

- **请求**：抛竿入水后（鱼漂等待阶段）按 F7 → `AutoFisher.TryArm()`；再次按 F7 手动关闭。
- **成功**：自动咬钩（与游戏内"自动上钩"附魔同一调用），并自动操作钓鱼小游戏（绿条始终压住鱼，有宝箱时先取宝箱再追鱼），HUD 提示"自动钓鱼已开启"；武装期间左上角持续显示"自动钓鱼进行中…"横幅，直到停止。
- **失败/停止**：
  - `NOT_CAST`：鱼漂未入水时按 F7 → 不开启，提示"请先抛竿入水…"；
  - `REELED_IN`：玩家收回鱼竿（含鱼上钩收线、手动取消）→ 自动停止，提示"自动钓鱼已停止。"；
  - `INVENTORY_FULL`：背包满 → 自动停止，提示"背包已满，自动钓鱼已停止。"。
