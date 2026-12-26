# AI 助手问答存放约定（材料条目 / 问题 / 回答 / 依据 / 实测）

本课题含 AI 助手辅助开发。助手相关材料按以下格式逐条存放在本文件，一条记录五元组：

**问题 → 回答要点 → 依据文件 → 实测验证 → 状态（已收录 / 未收录）**

- 依据文件：`.reference/` 目录下的《星露谷物语》1.6.15 反编译源码快照（与游戏版本一致），或 SMAPI 4.5.2 程序集文档；
- 实测验证：SMAPI 日志（`%APPDATA%\StardewValley\ErrorLogs\SMAPI-latest.txt`）、`verify` / `constraint_test` 离线测试输出，或游戏内 HUD 现象；
- 未收录：只使用游戏公开 API，不依赖未文档化的内部实现；此类条目在状态列标"未收录"。

## 条目

### 1. 巨型农作物如何识别、存放在哪？
- 回答：巨型作物是 `GameLocation.resourceClumps` 中的 `GiantCrop`（`width`×`height` 占地），不是 `location.objects`；按左上角 `Tile` 展开全部占地并加入保护集合。
- 依据：`source_game_StardewValley_TerrainFeatures_GiantCrop.cs`、`source_game_StardewValley_GameLocation.cs`（resourceClumps 声明）。
- 实测：循环启动提示"保护 N 个巨型作物"；SMAPI 日志 `N giant crops (M protected tiles)`。
- 状态：已收录（官方类型；第三方把巨型作物放进 objects 的变体标未收录，见报告差距表）。

### 2. 设置页面板为什么跑到屏幕外？
- 回答：1.6 中 `Game1.uiViewport.X/Y` 继承世界相机坐标（实测 3591,847），只能使用 `Width/Height` 居中，不能加 X/Y 偏移。
- 依据：`source_game_StardewValley_Game1.cs`（PushUIMode 中 uiViewport 赋值）、`source_game_StardewValley_Menus_GameMenu.cs`（原版只用 Width/Height 居中）。
- 实测：调试日志 `SettingsMenu layout: uiViewport=(3591,847,1280x720)` 定位；修正后 `panel=(260,60,760x620)` 显示正常。
- 状态：已收录。

### 3. 全屏遮罩为什么盖住鼠标光标？
- 回答：游戏在菜单绘制之前画鼠标光标（`drawMouseCursor` 调用点早于 `DrawMenu`），全屏遮罩后画会盖住光标；需在菜单 `draw` 末尾用相同参数重画一次光标。
- 依据：`source_game_StardewValley_Game1.cs`（第 13613 行调用点、14776–14788 行光标绘制条件）。
- 实测：v1.2.3 部署后设置页光标可见。
- 状态：已收录。

### 4. 玩家不在农场时，收获物怎么进背包？
- 回答：调 `Crop.harvest` 后，把本轮新产生的 `Debris.item` 逐条加入玩家背包；装不下的搬回目标地点的 `debris` 列表，避免掉落在玩家当前位置。
- 依据：`source_game_StardewValley_Crop.cs`（harvest 与 createItemDebris 路径）、`source_game_StardewValley_GameLocation.cs`（debris 集合）。
- 实测：循环日志 `N drops collected`；编译与加载级验证通过。
- 状态：已收录。

### 5. 为什么不用 `dotnet build` 编译？
- 回答：本机无 .NET SDK 且 NuGet 首次运行要写 `%LOCALAPPDATA%\NuGet` 被环境拦截；改用 SDK 自带的 Roslyn csc 直接编译（`build-csc` 流程），csproj 保留给有 SDK 的环境。
- 依据：本机环境实测（NuGet 迁移目录创建被拒）；交付源码中的 `AutoFarmAssistant.csproj`、`build.ps1`。
- 实测：csc 编译 0 错误 0 警告，产物通过 verify 元数据校验。
- 状态：未收录（环境限制，不写入游戏内逻辑）。
