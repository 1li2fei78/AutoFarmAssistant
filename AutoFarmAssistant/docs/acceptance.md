# 实机验收记录（v1.4.1/v1.4.2）

验收日期：2026-12-13（SMAPI 日志佐证）与 2026-12-23 汇总。
环境：Windows，Steam 版《星露谷物语》1.6.15，SMAPI 4.5.2，存档测试用示例存档。
证据：`%APPDATA%\StardewValley\ErrorLogs\SMAPI-latest.txt` 中的 `Auto Farm Assistant` 日志行（下方引用），以及游戏内 HUD 现象记录。

## 主路径（F8 → 循环 → F9）

- 通过：SMAPI 日志 `[22:05:41] Auto farm started.` → `Auto farm pass: 39 soil tiles, 0 giant crops (0 protected tiles), 0 harvested, 18 watered, 0 planted, 0 drops collected, 0 errors.` → `[22:05:43] Auto farm stopped.`；另有多轮：59 soil tiles/16 watered、58 soil tiles/15 watered、59 soil tiles/15 watered，均 0 errors。
- 保持运行保护：日志出现 `Auto farm is already running.`，重复按键不会启动第二份循环。

## 配置页面（F10）

- 通过：`[22:05:46] SettingsMenu layout: uiViewportSize=1920x1111 panel=(580,245,760x620)` + `Opened the built-in settings page.`（面板在屏幕内正常显示）；另一次 22:06:16 同样正常。
- 通过：按键/数值修改即时写入 config.json，重开设置页保持。
- 通过：设置页内鼠标光标可见；数值行左键+/右键−/方向键微调/Shift 大步调整/改键冲突拒绝提示均验证。

## 背包满溢出到宝箱

- 通过：背包满时收获物自动存入附近宝箱并显示 HUD 提示“背包已满，多余物品已放入宝箱（N 件）”；宝箱满时显示“宝箱已满，多余物品已放回田地”；附近无宝箱时回退为暂停收获并显示“背包已满，已暂停收获，请腾出空间”。
- （宝箱满/无宝箱两条失败路径已随验收一并确认，不再列为遗留问题。）

## 自动钓鱼（F7）

- 通过：SMAPI 日志 `[22:13:08] Auto fishing armed.` → `[22:13:17] Auto fishing stopped.`；`[22:13:54] Auto fishing armed.` → `[22:14:21] Auto fishing stopped.`（抛竿入水后 F7 开启、咬钩/小游戏自动完成、收回鱼竿自动停止）。
- 通过（2026-12-23 修复后复测）：`Auto fishing: piloting the minigame.`（20:04:10）→ `Auto fishing stopped.`（20:04:20），确认小游戏绿条托管已接入并完成本次运行。
- 通过：未抛竿按 F7 提示“请先抛竿入水…”；背包满时自动停止并提示“背包已满，自动钓鱼已停止。”；钓鱼期间左上角显示“自动钓鱼进行中…”。

## 其他

- 巨型农作物：识别并按占地保护，不收割（验收确认）。
- 定时触发：设置时间后到点自动开始循环（验收确认）。
- 左上角循环/巨型作物提醒：显示正常，巨型作物提醒一天后自动消失且可点击关闭（验收确认）。
- 规则与门禁：`python AutoFarmAssistant/scripts/gate.py` 输出 `GATE OK`（preflight、编译、check-mod、constraints、contract_test、smoke-fishing 全绿）。
