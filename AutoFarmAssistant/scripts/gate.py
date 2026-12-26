# -*- coding: utf-8 -*-
"""gate.py — 质量门禁：preflight → 编译 → check-mod → constraints → contract → smoke-fishing。

一条命令运行：python AutoFarmAssistant/scripts/gate.py
（参数可用 --dotnet/--refs/--refpack/--python 覆盖默认值，见 --help）

任何一步失败立即停止并返回非 0；通过输出 GATE OK。
"""
import argparse
import subprocess
import sys
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
MOD = ROOT / "AutoFarmAssistant"
SDK = ROOT / ".dotnet6"
OUT_DLL = MOD / "bin" / "Release" / "AutoFarmAssistant.dll"
SRC_FILES = [
    "ModEntry.cs", "ModConfig.cs", "FarmAutomation.cs", "AutomationResult.cs",
    "AutoFarmSettingsMenu.cs", "AutoFisher.cs", "AssemblyInfo.cs",
    "IGenericModConfigMenuApi.cs",
]
COMMON_CSC = ["/nologo", "/target:library", "/langversion:10.0",
              "/nullable:enable", "/optimize+", "/debug-", "/define:TRACE",
              "/nostdlib+", "/noconfig",
              "/nowarn:CS1701,CS1702,CS1591,CS0067,CS0649"]


def run_step(title, args):
    print(f"===== {title} =====", flush=True)
    print("$ " + " ".join(args), flush=True)
    result = subprocess.run(args, cwd=str(ROOT))
    if result.returncode != 0:
        print(f"GATE FAILED at: {title} (exit {result.returncode})")
        sys.exit(result.returncode)
    print(f"----- {title}: OK -----", flush=True)


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument("--python", default=sys.executable)
    parser.add_argument("--dotnet", default=str(SDK / "dotnet.exe"))
    parser.add_argument("--refs", default=str(ROOT / ".tools" / "refs"))
    parser.add_argument("--refpack",
                        default=str(SDK / "packs" / "Microsoft.NETCore.App.Ref"
                                    / "6.0.36" / "ref" / "net6.0"))
    args = parser.parse_args()

    csc = str(SDK / "sdk" / "6.0.428" / "Roslyn" / "bincore" / "csc.dll")
    verify = ROOT / ".tools" / "verify"

    run_step("preflight", [args.python, str(MOD / "scripts" / "preflight.py")])

    compile_args = [args.dotnet, "exec", csc,
                    f"/out:{OUT_DLL}"] + COMMON_CSC
    for ref in sorted(Path(args.refpack).glob("*.dll")):
        compile_args.append(f"/reference:{ref}")
    for ref in sorted(Path(args.refs).glob("*.dll")):
        compile_args.append(f"/reference:{ref}")
    for src in SRC_FILES:
        compile_args.append(str(MOD / src))
    run_step("compile (csc)", compile_args)

    run_step("af_tool check-mod",
             [args.dotnet, "exec", str(verify / "af_tool.dll"),
              "check-mod", args.refs, str(OUT_DLL)])
    run_step("af_tool constraints",
             [args.dotnet, "exec", str(verify / "af_tool.dll"),
              "constraints", args.refs, str(OUT_DLL)])
    run_step("contract_test",
             [args.dotnet, "exec", str(verify / "contract_test.dll"),
              args.refs, str(OUT_DLL), str(MOD / "i18n")])
    run_step("af_tool smoke-fishing",
             [args.dotnet, "exec", str(verify / "af_tool.dll"),
              "smoke-fishing", args.refs, str(OUT_DLL)])

    print("GATE OK")
    return 0


if __name__ == "__main__":
    sys.exit(main())
