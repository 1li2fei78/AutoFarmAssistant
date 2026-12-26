# CONTEXT.md（项目上下文）

更新日期：2026-12-23

## 目标

课题 10「游戏自动 AI」：为《星露谷物语》(Stardew Valley 1.6) 编写一个 SMAPI 模组 Auto Farm Assistant，让游戏自动完成农场「收获 → 补种 → 浇水」循环；识别并保护巨型农作物；背包满时把多余收获物存入附近宝箱；抛竿入水后按 F7 自动钓鱼。操作方式：F8 开始循环、F9 停止、F10 打开内置设置页、F7 自动钓鱼（按键均可改），支持按游戏内时间定时触发循环。

## 现状

版本 v1.4.2。主循环（FarmAutomation）与自动钓鱼（AutoFisher）均已实现，通过编译级验证与离线冒烟/契约测试（af_tool、contract_test）；内置设置页（AutoFarmSettingsMenu）可改按键与参数；约定文件为 docs/api.md、docs/config.md；提示渠道为游戏内 HUD 与 SMAPI 日志。**实机验收已完成（2026-12-13，详见 docs/acceptance.md）：主循环、设置页、宝箱溢出、自动钓鱼、巨型作物保护、定时触发均通过；此前遗留的实机验收项已全部关闭。** 交付说明见 docs/startup.md。

## 约定

- 配置字段与取值范围：docs/config.md（19 个字段，统一在 ModEntry.ApplyConfigConstraints 钳制）。
- 循环统计口径：AutomationResult（13 个整数字段，含 ChestItems、ChestFullFallbacks），示例与失败种类（HOST_ONLY / NOT_READY / INVENTORY_FULL / CHEST_FULL / RANGE_CLAMPED）见 docs/api.md。
- 自动钓鱼约定：抛竿入水后 F7 武装；自动咬钩（与游戏"自动上钩"附魔同路径）；自动完成小游戏；收回鱼竿或背包满自动停止，见 docs/api.md。
- 助手问答存放：docs/ai-qa.md（问题 → 回答要点 → 依据文件 → 实测验证 → 已收录/未收录）。
- 工具白名单：docs/tools-boundary.md（af_tool 仅支持 check-mod / constraints / smoke-fishing）。

## 不做

- 不做图像识别、不注入内存、不修改存档二进制。
- 不自动耕地、不自动买种子（第 6 周评估）。
- 不识别第三方把巨型作物放进 objects 的变体（第 6 周）。
- 不依赖 Generic Mod Config Menu（内置设置页为主，GMCM 仅作可选集成）。
- 工具不提供文件读取与任意命令执行（白名单外一律拒绝）。
