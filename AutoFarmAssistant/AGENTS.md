# AGENTS.md（本仓库规则，供本组与 AI 助手共同遵守）

更新日期：2026-12-16

## 允许改动的范围

- AutoFarmAssistant/ 目录内的源码（*.cs）、i18n、config.json、docs/、README.md、scripts/；
- 测试与工具仅允许在 workspace 的 .tools/verify/ 下新增或修改（af_tool、contract_test 等）；
- docs/ 下的约定文件（api.md、config.md、ai-qa.md、tools-boundary.md）。

## 禁止改动

- 禁止修改游戏目录（D:\,\steamapps\common\Stardew Valley）与 SMAPI 文件；部署只由固定部署步骤完成；
- 禁止修改存档二进制、注入内存、使用图像识别；
- 禁止绕过 ModEntry.ApplyConfigConstraints 直接放开配置取值范围；
- 禁止删除或放松既有检查（constraint / smoke / contract）。

## 密钥与依赖

- 禁止提交真实密钥、口令、个人信息；若必须使用密钥，放入 .env，且 .env 已写入 .gitignore；
- 禁止新增外部 NuGet/第三方依赖；仅允许引用游戏与 SMAPI 程序集。

## 一次改动怎样算通过（提交前必须全部满足）

1. 编译：csc 0 错误（命令见 README「开发与检查」章节）；
2. `python scripts/preflight.py` 全绿；
3. `af_tool check-mod / constraints / smoke-fishing` 全绿；
4. `contract_test` 全绿；
5. 涉及设置页或钓鱼时，人工复核 README 与 docs 已同步。

## 每条规则的检查归属

- 范围外文件：靠自觉（无自动检查；部署脚本只复制白名单文件，见 README）；
- i18n 三语言键一致、config.json 与 docs/config.md 字段一致、manifest 与 csproj 版本一致、.env 密钥检查、测试文件未被删除：由 scripts/preflight.py 把关；
- 编译：csc；字段与接口契约：contract_test；配置规则：af_tool constraints；钓鱼表面：af_tool smoke-fishing。

## 由踩过的问题得来的规则

- 「i18n 三个文件键必须一致」：源于 v1.3.x 时期多次只改 zh.json 漏改 zh-CN.json，导致部分玩家看到英文/缺键；
- 「契约测试对重载方法按名称匹配」：源于 Disarm 有两个重载，GetMethod 按名称取方法时抛 AmbiguousMatchException（报告05 修复记录）；
- 「门禁必须包含 preflight」：源于一次改动只跑了测试、没跑一致性检查，交付前才发现 docs/config.md 漏改字段表。
