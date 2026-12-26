# 工具边界（允许与拒绝）

存放位置：`docs/tools-boundary.md`。工具：`af_tool`（本地命令行，基于 .NET 6 与仓库内引用程序集，无远程服务）。

## 允许（白名单命令）

1. `check-mod`：读取指定模组 DLL 的元数据（目标框架、类型清单），用于冒烟检查模组能否被加载；
2. `constraints`：对 config 钳制规则运行 8 条断言（interval / schedule / max actions / chest radius），用于验证"一轮循环"的配置规则；
3. `smoke-fishing`：检查 AutoFisher 的公开表面（类型、方法、Armed 属性）与 ModConfig.FishingKeybind 字段。

## 拒绝（越权或越界一律拒绝并记录原因）

1. 读取/修改仓库以外的任意文件（含 `.env`、游戏存档、用户目录）——`read` 等命令不在白名单，直接拒绝；
2. 执行任意命令（`run`、shell 等）——工具不提供该能力；
3. 越界参数：不存在的命令、非法路径（DLL 不存在时返回 NOT_FOUND）。

## 记录方式

每次调用输出一行 `[时间] af_tool <参数摘要>`；拒绝时输出 `DENIED: <提示>` 与 `原因:`，作为调用记录。
