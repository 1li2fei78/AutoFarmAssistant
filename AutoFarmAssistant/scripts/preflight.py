# -*- coding: utf-8 -*-
"""preflight.py — 提交前一致性检查（AGENTS.md 规则的自动把关）。

检查项：
1. i18n 三个语言文件的键集合完全一致；
2. config.json 的字段与 docs/config.md 字段表一致；
3. manifest.json 的 Version 与 csproj 的 <Version> 一致；
4. 若存在 .env，必须已被 .gitignore 忽略（密钥禁令）；
5. 既有测试工具（af_tool、contract_test）未被删除。

发现违规时以非 0 状态退出并打印原因。安装与用法见 README「开发与检查」。
"""
import json
import re
import sys
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
MOD = ROOT / "AutoFarmAssistant"
failed = 0


def report(ok, name, detail=""):
    global failed
    if not ok:
        failed += 1
    print(f"  {'PASS' if ok else 'FAIL'} {name}" + (f": {detail}" if detail else ""))


def load_json(path):
    with open(path, encoding="utf-8") as f:
        return json.load(f)


print("=== preflight: i18n 键一致性 ===")
langs = {}
for lang in ("default", "zh", "zh-CN"):
    langs[lang] = set(load_json(MOD / "i18n" / f"{lang}.json").keys())
all_keys = set().union(*langs.values())
for lang, keys in langs.items():
    missing = sorted(all_keys - keys)
    report(not missing, f"{lang}.json 键齐全", "缺 " + ", ".join(missing) if missing else "")

print("=== preflight: config.json 与 docs/config.md 字段一致 ===")
config_keys = set(load_json(MOD / "config.json").keys())
doc_lines = (MOD / "docs" / "config.md").read_text(encoding="utf-8").splitlines()
doc_keys = {
    m.group(1)
    for line in doc_lines
    for m in [re.match(r"^\|\s*`(\w+)`\s*\|", line)]
    if m
}
missing_in_doc = sorted(config_keys - doc_keys)
missing_in_config = sorted(doc_keys - config_keys)
report(not missing_in_doc and not missing_in_config, "字段表一致",
       f"config 缺 {missing_in_config}；docs 缺 {missing_in_doc}"
       if missing_in_doc or missing_in_config else "")

print("=== preflight: manifest 与 csproj 版本一致 ===")
manifest_version = load_json(MOD / "manifest.json")["Version"]
csproj = (MOD / "AutoFarmAssistant.csproj").read_text(encoding="utf-8")
m = re.search(r"<Version>([^<]+)</Version>", csproj)
csproj_version = m.group(1) if m else "(none)"
report(manifest_version == csproj_version, "版本号一致",
       f"manifest={manifest_version}, csproj={csproj_version}")

print("=== preflight: 密钥禁令 ===")
env_file = MOD / ".env"
if env_file.exists():
    gitignore = (MOD / ".gitignore").read_text(encoding="utf-8")
    report(".env" in gitignore, ".env 已被 .gitignore 忽略",
           ".env 存在但未被忽略，禁止提交")
else:
    report(True, "无 .env 文件（无密钥）")

print("=== preflight: 测试未被删除 ===")
for tool in ("af_tool", "contract_test"):
    report((ROOT / ".tools" / "verify" / f"{tool}.cs").exists(),
           f"测试工具 {tool} 存在")

print("PREFLIGHT OK" if failed == 0 else f"PREFLIGHT FAILED ({failed} 项)")
sys.exit(0 if failed == 0 else 1)
