#!/usr/bin/env python3
"""GD8 (#741): lockstep parity diff between the frozen JS game and the C# simulation (docs/PARITY.md).

Runs tools/state_dump.mjs (JS) and sim/LongCentury.Dump (C#) for the same seed and player, then compares the
month-NNNN.json files month by month. Prints 'matches to month N', or the first differing month and field, e.g.
  month 37, prov.LON.pop: 18234.5 vs 18234.25   (JS value first, C# value second)

Usage:
  python3 tools/parity.py [--seed 7] [--months 12] [--player SWI] [--require N]
  python3 tools/parity.py --js DIR --cs DIR      (compare two existing dump folders, nothing is run)
  python3 tools/parity.py --step econMonth --at 12 [--seed 7] [--player SWI]   (GD9a #773: one month function)

--step NAME --at M checks one ported function on its own: the JS game writes the full state just before and after
NAME runs in month M; C# loads the "before" state, runs only its port (sim/LongCentury.Sim/Steps.cs) and the two
"after" states are compared. Prints 'step NAME at month M matches' or the first differing field.

--require N: exit 0 only if every month up to N matches (default: all months). CI uses --require 0 while the C#
world is empty: month 0 must match byte for byte, and the first differing month is reported.
Needs the Vite build (npx vite build) and the .NET 9 SDK. The C# world starts from the JS month-0 dump until
newGame is ported.
"""
import argparse
import json
import os
import re
import subprocess
import sys
import tempfile

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
DUMP_PROJECT = os.path.join(ROOT, "sim", "LongCentury.Dump", "LongCentury.Dump.csproj")


def months_in(folder):
    found = {}
    for name in os.listdir(folder):
        m = re.fullmatch(r"month-(\d{4,})\.json", name)
        if m:
            found[int(m.group(1))] = os.path.join(folder, name)
    return found


def show(value):
    text = json.dumps(value, ensure_ascii=False)
    return text if len(text) <= 80 else text[:77] + "..."


def first_difference(a, b, path=""):
    """First differing field in JS document order, as (path, js value, cs value); None if equal."""
    if isinstance(a, dict) and isinstance(b, dict):
        keys_b = list(b.keys())
        for i, key in enumerate(a.keys()):
            sub = f"{path}.{key}" if path else key
            if key not in b:
                return (sub, a[key], "(missing)")
            if i < len(keys_b) and keys_b[i] != key:
                return (f"{path or '(root)'} key order", f"{key} at {i}", f"{keys_b[i]} at {i}")
            found = first_difference(a[key], b[key], sub)
            if found:
                return found
        for key in b:
            if key not in a:
                return (f"{path}.{key}" if path else key, "(missing)", b[key])
        return None
    if isinstance(a, list) and isinstance(b, list):
        for i, (x, y) in enumerate(zip(a, b)):
            found = first_difference(x, y, f"{path}[{i}]")
            if found:
                return found
        if len(a) != len(b):
            return (f"{path}.length", len(a), len(b))
        return None
    # bool is an int in Python: compare types too, so true never equals 1.
    if type(a) is not type(b) and not (isinstance(a, (int, float)) and isinstance(b, (int, float))
                                       and not isinstance(a, bool) and not isinstance(b, bool)):
        return (path or "(root)", a, b)
    return None if a == b else (path or "(root)", a, b)


def compare_bytes(a, b):
    """None if equal, else a message naming the first differing field (or byte)."""
    if a == b:
        return None
    found = first_difference(json.loads(a), json.loads(b))
    if found is None:
        return f"same values but different bytes (number or string format), first byte {first_byte(a, b)}"
    field, x, y = found
    return f"{field}: {show(x)} vs {show(y)}"


def compare(js_dir, cs_dir, out=print):
    """Returns (last matching month or -1, message)."""
    js, cs = months_in(js_dir), months_in(cs_dir)
    shared = sorted(set(js) & set(cs))
    if not shared:
        return -1, "no month present in both folders"
    last = -1
    for month in shared:
        with open(js[month], "rb") as f:
            a = f.read()
        with open(cs[month], "rb") as f:
            b = f.read()
        diff = compare_bytes(a, b)
        if diff is None:
            last = month
            continue
        return last, f"month {month}, {diff}"
    return last, f"matches to month {last}"


def first_byte(a, b):
    i = next((i for i, (x, y) in enumerate(zip(a, b)) if x != y), min(len(a), len(b)))
    return f"{i}: {a[max(0, i - 30):i + 30]!r} vs {b[max(0, i - 30):i + 30]!r}"


def run(cmd, allow=()):
    result = subprocess.run(cmd, cwd=ROOT, capture_output=True, text=True)
    if result.returncode != 0 and result.returncode not in allow:
        sys.stderr.write(result.stdout[-2000:] + result.stderr[-2000:])
        raise SystemExit(f"parity: command failed: {' '.join(cmd[:4])} ...")
    return result


def step_parity(args):
    work = args.work or tempfile.mkdtemp(prefix="lc_step_")
    if args.step == "execCommand":
        cases = ("queueRemove", "queueMove", "repayall", "research", "researchQueue", "subject", "rail", "factory", "building", "queue", "reform", "programme")
        return max(check_step(args, os.path.join(work, kind), kind) for kind in cases)
    return check_step(args, work)


def check_step(args, work, command_case=None):
    js_dir, cs_dir = os.path.join(work, "js"), os.path.join(work, "cs")
    at = max(args.at, 36) if command_case == "programme" else args.at
    js_command = ["node", "tools/state_dump.mjs", str(args.seed), str(at + 1), "--hashes-only", "--player", args.player,
                  "--step", args.step, "--at", str(at), "--out", js_dir]
    if command_case:
        js_command.extend(["--command-case", command_case])
    run(js_command)
    result = run(["dotnet", "run", "--project", DUMP_PROJECT, "-c", "Release", "--", "--step-from", js_dir, "--out", cs_dir], allow=(3,))
    label = f"parity seed {args.seed} {args.player}: step {args.step} at month {at}"
    if command_case:
        label += f" ({command_case})"
    if result.returncode == 3:
        print(f"{label}: not ported yet in C# (add it to Steps.Ported)")
        return 1
    with open(os.path.join(js_dir, "step-after.json"), "rb") as f:
        a = f.read()
    with open(os.path.join(cs_dir, "step-after.json"), "rb") as f:
        b = f.read()
    diff = compare_bytes(a, b)
    print(f"{label}: " + ("matches" if diff is None else diff))
    return 0 if diff is None else 1


def main(argv=None):
    ap = argparse.ArgumentParser(description=__doc__.split("\n")[0])
    ap.add_argument("--seed", type=int, default=7)
    ap.add_argument("--months", type=int, default=12)
    ap.add_argument("--player", default="SWI")
    ap.add_argument("--require", type=int, default=None, help="months that must match (default: all)")
    ap.add_argument("--js", help="existing JS dump folder (skips running)")
    ap.add_argument("--cs", help="existing C# dump folder (skips running)")
    ap.add_argument("--work", help="folder for the dumps (default: a temporary folder)")
    ap.add_argument("--step", help="check one JS month function on its own, for example econMonth")
    ap.add_argument("--at", type=int, default=12, help="month of the --step check (default 12)")
    args = ap.parse_args(argv)
    if args.step:
        return step_parity(args)
    if args.months < 1:
        ap.error("--months must be at least 1")

    if bool(args.js) != bool(args.cs):
        ap.error("--js and --cs go together")
    if args.js:
        js_dir, cs_dir = args.js, args.cs
    else:
        work = args.work or tempfile.mkdtemp(prefix="lc_parity_")
        js_dir, cs_dir = os.path.join(work, "js"), os.path.join(work, "cs")
        run(["node", "tools/state_dump.mjs", str(args.seed), str(args.months), "--start", "--player", args.player, "--out", js_dir])
        run(["dotnet", "run", "--project", DUMP_PROJECT, "-c", "Release", "--", "--from", os.path.join(js_dir, "month-0000.json"),
             "--months", str(args.months), "--out", cs_dir])

    last, message = compare(js_dir, cs_dir)
    print(f"parity seed {args.seed} {args.player}: {message}")
    require = max(months_in(js_dir)) if args.require is None else args.require
    return 0 if last >= require else 1


if __name__ == "__main__":
    sys.exit(main())
