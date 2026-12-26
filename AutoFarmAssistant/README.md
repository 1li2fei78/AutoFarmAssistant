# Auto Farm Assistant（全自动农场助手）

一个《星露谷物语》(Stardew Valley 1.6) 的 SMAPI 模组：全自动种菜、浇水、收菜，并自动识别和保护巨型农作物。

## 功能

- **F8** 开始循环，**F9** 停止循环；两个按键均可在设置页面（或 config.json）中更改，例如改成 F1 / F2。
- **定时触发**：可设定一个游戏内时间（如 12:00），每天到点自动开始循环（默认关闭）。
- **循环状态提醒**：循环进行时，屏幕左上角持续显示"自动农场循环进行中…"，直到循环结束才消失。
- **巨型作物提醒**：发现巨型农作物时在左上角提醒（持续游戏内时间一天，点击即可关闭），并继续自动跳过保护。
- 自动**收获**所有成熟的普通农作物（果实直接进背包，镰刀作物掉落物自动拾取）。
- **背包满自动存宝箱**：背包放不下时，收获物自动存入附近的宝箱并在屏幕提示；附近没有宝箱才暂停收获。
- 自动**浇水**所有需要水的农作物（含本回合刚种下的）。
- 自动**补种**：收获后或空地上，自动用背包里的种子种菜；枯萎作物会被清除并重新利用土地。
- **自动钓鱼（F7）**：抛竿入水后按 F7 开启——自动咬钩、自动完成钓鱼小游戏（连宝箱也自动抓）；开启期间左上角持续显示"自动钓鱼进行中…"；收回鱼竿时自动停止；背包满时自动停止。
- **巨型农作物保护**：自动识别花椰菜 / 甜瓜 / 南瓜等巨型作物（及其模组扩展的巨型作物），绝不收获、不破坏其占地，其余普通作物照常处理。
- 支持温室、姜岛农场、花园盆（可在配置中开关）。

## 设置页面（内置，无需 GMCM）

按 **F10**（可改）打开游戏内的设置页面，直接修改以下内容，改动**即时保存**（写入 config.json，无需重启游戏）：

- **开始循环按键 / 结束循环按键 / 打开设置页按键 / 自动钓鱼按键**：点击该行后按下新按键即可（Esc 取消）；
- **定时触发**：开关 + 触发时间（游戏内时间）；
- **循环参数**：循环间隔（±50ms）、每轮动作上限（±50，0=不限）、宝箱搜索范围（±64px）；
- **功能开关**：自动收获、自动浇水、自动补种、清除枯萎作物、处理花园盆、屏幕提示、背包满时存入宝箱；
- **文本项**：只种指定种子、额外处理地点（点击行后直接输入，回车确认）。

操作提示：数值行**鼠标左键 +1 步、右键 −1 步**；鼠标悬停在该行时按 **←/→** 键也能微调；按住 **Shift** 可大步调整（×5）。滚轮滚动，Esc 关闭页面。

如果还装了 [Generic Mod Config Menu](https://www.nexusmods.com/stardewvalley/mods/5098)，也可照常在 GMCM 里改同样的设置；两处修改都写同一个 config.json。

## 安装要求

- 已安装 [SMAPI](https://smapi.io/) 4.0.0 或更高版本。
- 游戏版本 1.6 及以上。

## 安装方法

1. 安装 SMAPI（如果还没有）。
2. 把整个 `AutoFarmAssistant` 文件夹复制到游戏目录的 `Mods` 文件夹下，例如：
   `...\Stardew Valley\Mods\AutoFarmAssistant\`
3. 通过 SMAPI 启动游戏，读档后按 **F8** 开始，**F9** 停止。

> 首次运行后可在 `Mods\AutoFarmAssistant\config.json` 中调整设置，改完重启游戏生效。

## 使用说明

- 按 **F8**（或你自定义的开始键）启动循环，**F9**（或自定义的结束键）停止；按 **F10** 打开内置设置页改按键和各项参数，循环进行时左上角会持续显示状态提示。
- 开启定时触发后，每天游戏内时间到点自动开始循环（例如 `ScheduleTime=1200` 即中午 12:00）。
- 发现巨型农作物时左上角会弹提醒（持续游戏内时间一天，点击即可关闭），巨型作物照常被跳过保护。
- 只会使用你**背包里已有的种子**补种；把想种的种子放进背包即可。若只想种一种，在配置中设置 `PreferredSeedItemId`（如 `"472"` 或 `"(O)472"`）。
- 只会处理**已耕好的土地**（锄过的地）以及花园盆；不会自动耕地。
- 背包满时：收获物自动存入**附近的宝箱**（默认搜索半径 640 像素，可调），并提示"多余物品已放入宝箱"；多种作物同时成熟、镰刀作物与额外产出也会逐件存入，不留在田地；附近没有宝箱才暂停收获。
- **自动钓鱼**：抛竿入水后按 **F7** 开启，自动咬钩并自动完成小游戏；收回鱼竿（或背包满）时自动停止；每次抛竿后需再按一次 F7。
- 多人联机时只有主机玩家能启动（避免其他玩家的数据无法保存）。

## 配置说明（config.json）

| 键 | 默认值 | 说明 |
| --- | --- | --- |
| `StartKeybind` | "F8" | 开始循环的按键（SButton 名称，如 "F1"）。 |
| `StopKeybind` | "F9" | 结束循环的按键（SButton 名称，如 "F2"）。 |
| `SettingsKeybind` | "F10" | 打开内置设置页的按键。 |
| `FishingKeybind` | "F7" | 自动钓鱼的触发按键（抛竿入水后按）。 |
| `ChestOverflowEnabled` | true | 背包满时是否把收获物存入附近宝箱。 |
| `ChestSearchRadius` | 640 | 寻找宝箱的搜索半径（像素），64–2048。 |
| `ScheduleEnabled` | false | 是否启用按游戏内时间定时触发。 |
| `ScheduleTime` | 1200 | 定时触发的游戏内时间（军事制，1200 即 12:00），600–2550。 |
| `IntervalMilliseconds` | 500 | 循环间隔（毫秒），100–10000。 |
| `MaxActionsPerPass` | 250 | 每轮最大动作数，防止大农场卡顿；0 表示不限。 |
| `HarvestCrops` | true | 是否自动收获。 |
| `WaterCrops` | true | 是否自动浇水。 |
| `PlantSeeds` | true | 是否自动种菜。 |
| `ReplaceDeadCrops` | true | 是否清除枯萎作物并重新利用土地。 |
| `IncludeGardenPots` | true | 是否同时处理花园盆。 |
| `ExtraLocationNames` | [] | 额外要处理的地点名，例如 `["FarmHouse", "Shed"]`。 |
| `PreferredSeedItemId` | "" | 只种这个种子；留空则自动使用背包里任何可种的种子。 |
| `ShowHudMessages` | true | 是否显示屏幕提示（左下角的启动/停止提示）。 |
| `VerboseLogging` | false | 是否在 SMAPI 日志里输出每轮详细统计。 |

## 默认处理的地点

- 所有农场地点（`IsFarm`，含各类自定义农场）。
- 温室（`IsGreenhouse`）。
- 数据中 `CanPlantHere` 为 true 的地点（如姜岛农场 `IslandWest`）。
- 在 `ExtraLocationNames` 中列出的地点（如农舍、小屋）。

## 巨型作物说明

巨型作物（花椰菜、甜瓜、南瓜、齐瓜等）是占地 3×3（或模组自定义尺寸）的特殊对象，本模组会扫描并记住它们的全部占地：

- 不收获、不浇水、不破坏这些格子上的任何东西；
- 其他格子的作物照常全自动处理；
- 想收获巨型作物时，自己用斧头砍掉即可（本模组绝不代劳）。

## 开发与检查（本组规则与门禁）

- 开发规则见 [AGENTS.md](AGENTS.md)：允许/禁止的改动范围、密钥与依赖禁令、一次改动怎样算通过；规则由 `scripts/preflight.py` 与质量门禁 `scripts/gate.py` 把关。
- **提交前检查**：`python AutoFarmAssistant/scripts/preflight.py`——校验 i18n 三语言键一致、config.json 与 docs/config.md 字段一致、manifest 与 csproj 版本一致、.env 密钥禁令、测试未被删除；违规时以非 0 状态退出并打印原因。
- **质量门禁（一条命令）**：`python AutoFarmAssistant/scripts/gate.py`——依次运行 preflight → csc 编译 → af_tool check-mod → af_tool constraints → contract_test → af_tool smoke-fishing，任一步失败立即停止。脚本默认路径可用 `--dotnet/--refs/--refpack/--python` 覆盖。
- 安装方法：无需额外安装；把上述两条命令加入你与本组 AI 助手的"提交/交付前必跑"钩子即可（本组无 git 仓库，钩子挂在部署脚本之前执行）。

## 编译（可选）

需要 .NET 6 SDK。指定游戏目录和 SMAPI 目录（装有 SMAPI 时 DLL 就在游戏根目录）：

```powershell
dotnet build -c Release `
  -p:GamePath="D:\SteamLibrary\steamapps\common\Stardew Valley" `
  -p:SmapiPath="D:\SteamLibrary\steamapps\common\Stardew Valley"
```

也可以设置环境变量 `STARDEW_VALLEY_GAME_PATH` 和 `STARDEW_SMAPI_PATH` 后直接 `dotnet build -c Release`。
