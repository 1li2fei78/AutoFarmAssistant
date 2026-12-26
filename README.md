# Auto Farm Assistant

《星露谷物语》(Stardew Valley) 1.6 的 SMAPI 自动化模组：全自动收菜、浇水、补种，识别并保护巨型作物；背包满时自动把多余收获物存入附近宝箱；抛竿入水后按 F7 自动钓鱼。支持游戏内设置页（F10）和定时触发。

当前版本：**v1.4.2**（适用 Stardew Valley 1.6.15 / SMAPI 4.5.2，SMAPI 4.0+ 与游戏 1.6+ 均可）。

## 下载与安装

1. 安装 [SMAPI](https://smapi.io/)（4.0.0 或更高版本；推荐 4.5.2）。
2. 下载安装包：[dist/AutoFarmAssistant-1.4.2.zip](dist/AutoFarmAssistant-1.4.2.zip)。
3. 解压到游戏目录的 `Mods\` 下，确认层级为 `Mods\AutoFarmAssistant\manifest.json`（不要多套一层）。
4. 运行 `StardewModdingAPI.exe` 启动游戏。

详细启动/配置说明见 [AutoFarmAssistant/docs/startup.md](AutoFarmAssistant/docs/startup.md) 与 [AutoFarmAssistant/README.md](AutoFarmAssistant/README.md)。

## 功能与按键

- **F8** 开始自动循环；**F9** 停止循环（均可在设置页改键）。
- **F10** 打开内置设置页：改按键、定时开关与时间、间隔、每轮动作上限、功能开关、宝箱搜索半径、偏好种子等；改动即时保存到 `config.json`。
- 自动收获成熟作物并回收掉落物；自动用背包里的种子补种并浇水；自动识别并保护巨型农作物（resourceClumps 中的 GiantCrop，不收获、不破坏其占地）。
- **背包满自动存宝箱**：附近的宝箱会接收所有放不下的收获物（包括多种作物同时成熟、镰刀收割作物与额外产出）；没有宝箱时才暂停收获并提示。
- **F7 自动钓鱼**：抛竿入水后按 F7，自动咬钩（与游戏内“自动上钩”附魔同一调用）并完成钓鱼小游戏；收杆或背包满时自动停止。
- 按游戏内时间定时触发开始（默认关闭）。
- 支持温室、姜岛农场、花园盆（可在配置中开关）；多人联机时仅主机玩家可启动。

## 仓库结构

```
AutoFarmAssistant/          模组源码与项目文档
  AutoFarmAssistant.csproj / manifest.json / config.json
  ModEntry.cs / FarmAutomation.cs / AutoFisher.cs / AutoFarmSettingsMenu.cs
  ModConfig.cs / AutomationResult.cs
  i18n/                       中英文提示文案
  docs/                       API、配置、启动、验收等文档
  scripts/                    开发期一致性检查与质量门禁脚本
  AGENTS.md / README.md / CONTEXT.md
dist/AutoFarmAssistant-1.4.2.zip   可直接安装的模组包
LICENSE                     MIT 许可证
```

## 从源码构建

需要 .NET 6 SDK。指定游戏目录与 SMAPI 目录（装有 SMAPI 时 DLL 就在游戏根目录）：

```powershell
dotnet build -c Release `
  -p:GamePath="C:\Program Files (x86)\Steam\steamapps\common\Stardew Valley" `
  -p:SmapiPath="C:\Program Files (x86)\Steam\steamapps\common\Stardew Valley"
```

也可以设置环境变量 `STARDEW_VALLEY_GAME_PATH` 和 `STARDEW_SMAPI_PATH` 后直接 `dotnet build -c Release`。项目内的 `scripts/preflight.py` 与 `scripts/gate.py` 是开发时的一致性检查/质量门禁脚本，依赖开发环境与本机游戏程序集，普通使用者无需运行。

## 数据与安全

- 本模组为本地单机游戏内模组：不连接网络、不需要账号或密钥、不修改存档二进制、不使用图像识别或内存注入。
- 配置保存在 `Mods\AutoFarmAssistant\config.json`，启动时统一做范围钳制。
- 游戏存档备份由 SMAPI 自带的 Save Backup 完成。

## 许可

本项目以 MIT 许可证开源，详见 [LICENSE](LICENSE)。

## 致谢

开发与验收记录见 `AutoFarmAssistant/docs/`。本模组基于 SMAPI 开发，感谢 Stardew Valley 模组社区与 SMAPI 作者。
