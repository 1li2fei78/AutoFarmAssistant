# 启动说明（Auto Farm Assistant v1.4.2）

本节只说明怎样安装、配置、启动与停止；使用步骤见 README 与第 2 次报告工作流程。

## 1. 环境要求

- Windows 电脑，已安装 Steam 版《星露谷物语》1.6.15（本组机器游戏目录：`D:\,\steamapps\common\Stardew Valley`）。
- 已安装 SMAPI 4.5.2（4.0.0 及以上均可）。游戏自带 .NET 6 运行时，无需另装 SDK、数据库或网络服务。

## 2. 安装步骤

1. **安装 SMAPI**：从 https://smapi.io/ 下载 SMAPI 4.5.2 installer，解压后运行 `install on Windows.bat`，按提示选择游戏目录；成功后游戏目录出现 `StardewModdingAPI.exe`。
2. **复制模组**：把 `AutoFarmAssistant` 文件夹复制到 `游戏目录\Mods\AutoFarmAssistant\`（首次安装可直接解压 `AutoFarmAssistant-1.4.2.zip`）。确认层级：`Mods\AutoFarmAssistant\manifest.json` 与 `AutoFarmAssistant.dll` 在同一层，不要多套一层；`i18n\` 子目录需一起复制。
3. **启动游戏**（二选一）：
   - 直接运行 `游戏目录\StardewModdingAPI.exe`；
   - Steam 库右键游戏 → 属性 → 启动选项，填入：`"<游戏目录>\StardewModdingAPI.exe" %command%`，例如 `"D:\,\steamapps\common\Stardew Valley\StardewModdingAPI.exe" %command%`（路径含逗号/空格时务必带引号）。
4. **确认安装成功**：SMAPI 控制台应出现 `Auto Farm Assistant 1.4.2 ... loaded` 且没有红色 ERROR。

## 3. 配置

- 配置文件：`Mods\AutoFarmAssistant\config.json`（首次运行自动生成；随包附默认值）。
- 默认值：`StartKeybind=F8`（开始循环）、`StopKeybind=F9`（停止循环）、`SettingsKeybind=F10`（设置页）、`FishingKeybind=F7`（自动钓鱼）；`ScheduleEnabled=false`、`ScheduleTime=1200`（12:00）；`IntervalMilliseconds=500`、`MaxActionsPerPass=250`；`ChestOverflowEnabled=true`、`ChestSearchRadius=640`；其余功能开关默认 `true`。
- 修改方式：游戏内按 F10 在设置页改（即时保存）；或装了 GMCM 后在其页面改；或直接编辑 `config.json`（重启游戏生效）。
- 本模组**不需要任何密钥/口令/账号配置**，没有 `.env` 变量。

## 4. 启动与使用

1. 用 SMAPI 启动游戏并读档进入农场。
2. 按 **F8** 开始循环（收获 → 补种 → 浇水；巨型作物跳过保护；背包满自动存入附近宝箱）。
3. 按 **F9** 停止循环。
4. 定时触发：F10 打开设置页开启“定时触发”并设置游戏内时间（如 12:00）；每天到点自动开始。
5. 自动钓鱼：手持鱼竿抛竿入水后按 **F7** 开启，自动咬钩并完成小游戏；收回鱼竿或背包满时自动停止；再按 F7 可手动关闭。
6. 左上角提示：循环时显示“自动农场循环进行中…”；发现巨型作物显示提醒（游戏内一天，可点击关闭）；自动钓鱼时显示“自动钓鱼进行中…”。

## 5. 停止与退出

- 按 **F9** 停止自动循环；按 **F7** 关闭自动钓鱼；按 **Esc** 关闭设置页；正常退出游戏（或在 SMAPI 控制台退出）。

## 6. 常见问题

- Steam 启动仍进入原版游戏：未配置启动选项或未直接运行 `StardewModdingAPI.exe`，按第 2 节第 3 步处理。
- Mods 不生效：检查 `Mods\AutoFarmAssistant\manifest.json` 的层级，以及 SMAPI 版本是否 ≥4.0.0。
- 路径含逗号/空格启动失败：启动选项里的路径要加引号。
- 本模组不需要额外运行库；若提示 SMAPI 版本过低，安装 SMAPI 4.5.2。

## 7. 他人电脑试用记录

同组同学只读本节，在自己的另一台电脑（仅装游戏与 SMAPI 4.5.2，无开发环境）启动一次：成功加载模组并进入存档，F8/F10/F7 均正常。卡住 1 处：Steam 启动选项里带逗号的游戏路径未加引号导致启动失败；已补充引号示例与“直接运行 StardewModdingAPI.exe”的替代方式，并补充了 `Mods\AutoFarmAssistant` 文件夹层级检查。
