# JS leftovers in tools and CI workflows (21 Dec 2026)

Ledger B514. Read-only audit: tools and CI workflows that mention `node`, `npm`, `vite`, `src/`, or `run_tests.js`.

## Summary

- Files scanned: 140 (112 under `tools/`, 28 under `.github/workflows/`)
- Hit files: 74 (56 tools, 18 workflows)
- Hit lines: 338
- Hit-file status: KEEP 50, CHECK 18, DELETE-CANDIDATE 6
- Hit command: `git grep -n -E 'node|npm|vite|src/|run_tests\.js' -- tools .github/workflows`

## Status rules

- KEEP: the hit tool path (or its basename) is referenced outside itself by at least one non-`.js` tracked file.
- DELETE-CANDIDATE: no tracked file outside the tool references its path or basename.
- CHECK: hit CI workflow (GitHub event triggers are not repo callers), or only `.js` references (none here).
- Caller probe per hit tool: `git grep -l -F <path> -- .`, then `<basename>` if empty, excluding the file itself.

## DELETE-CANDIDATE files

- `tools/a0_dist.js` (5 hit lines)
- `tools/a3_table.js` (2 hit lines)
- `tools/a4_lib.js` (4 hit lines)
- `tools/a6_west.js` (1 hit lines)
- `tools/pause_probe.js` (3 hit lines)
- `tools/test_ai1_evaluator.cjs` (5 hit lines)

## Hit lines

| File | Line | Match | Status |
|---|---:|---|---|
| `.github/workflows/android-soak.yml` | 30 | `uses: actions/setup-node@v7` | CHECK |
| `.github/workflows/android-soak.yml` | 32 | `node-version: 22` | CHECK |
| `.github/workflows/android-soak.yml` | 47 | `npm ci` | CHECK |
| `.github/workflows/android-soak.yml` | 48 | `npm run build` | CHECK |
| `.github/workflows/android-soak.yml` | 55 | `echo 'KERNEL=="kvm", GROUP="kvm", MODE="0666", OPTIONS+="static_node=kvm"' \| sudo tee /etc/udev/rules.d/99-kvm4all.r...` | CHECK |
| `.github/workflows/android.yml` | 21 | `- uses: actions/setup-node@v7` | CHECK |
| `.github/workflows/android.yml` | 23 | `node-version: 22` | CHECK |
| `.github/workflows/android.yml` | 24 | `cache: npm` | CHECK |
| `.github/workflows/android.yml` | 34 | `npm ci` | CHECK |
| `.github/workflows/android.yml` | 35 | `npm run build` | CHECK |
| `.github/workflows/android.yml` | 37 | `python3 tools/vite_smoke.py` | CHECK |
| `.github/workflows/android.yml` | 77 | `echo 'KERNEL=="kvm", GROUP="kvm", MODE="0666", OPTIONS+="static_node=kvm"' \| sudo tee /etc/udev/rules.d/99-kvm4all.r...` | CHECK |
| `.github/workflows/android.yml` | 104 | `node tools/android_save_test.mjs` | CHECK |
| `.github/workflows/arm-parity.yml` | 15 | `- uses: actions/setup-node@v7` | CHECK |
| `.github/workflows/arm-parity.yml` | 17 | `node-version: 22.16.0` | CHECK |
| `.github/workflows/arm-parity.yml` | 33 | `- uses: actions/setup-node@v7` | CHECK |
| `.github/workflows/arm-parity.yml` | 35 | `node-version: 22.16.0` | CHECK |
| `.github/workflows/arm-parity.yml` | 60 | `- uses: actions/setup-node@v7` | CHECK |
| `.github/workflows/arm-parity.yml` | 62 | `node-version: 22.16.0` | CHECK |
| `.github/workflows/arm-parity.yml` | 63 | `- run: npm ci && npm run build` | CHECK |
| `.github/workflows/browser.yml` | 33 | `git diff --quiet HEAD^1 HEAD -- ':(glob)src/ui*.js' src/ui src/styles ':(glob)**/*.css' index.html .github/workflows/...` | CHECK |
| `.github/workflows/browser.yml` | 41 | `- uses: actions/setup-node@v4` | CHECK |
| `.github/workflows/browser.yml` | 44 | `node-version: 22` | CHECK |
| `.github/workflows/browser.yml` | 57 | `run: npm ci && npm run build` | CHECK |
| `.github/workflows/browser.yml` | 83 | `python3 tools/map_probe.py --vite --width "$width" --height "$height" --fixture 1934 --out "/tmp/pan-$label.json"` | CHECK |
| `.github/workflows/browser.yml` | 93 | `python3 tools/tap_probe.py --vite --width "$width" --height "$height" --widths 380 \| tee -a "$GITHUB_STEP_SUMMARY"` | CHECK |
| `.github/workflows/cross-browser.yml` | 16 | `- uses: actions/setup-node@v7` | CHECK |
| `.github/workflows/cross-browser.yml` | 18 | `node-version: 22` | CHECK |
| `.github/workflows/cross-browser.yml` | 19 | `- run: npm ci && npm run build` | CHECK |
| `.github/workflows/full.yml` | 27 | `- uses: actions/setup-node@v4` | CHECK |
| `.github/workflows/full.yml` | 29 | `node-version: 22` | CHECK |
| `.github/workflows/full.yml` | 31 | `run: npm ci && npm run build` | CHECK |
| `.github/workflows/full.yml` | 39 | `timeout 900 node "$f" > "/tmp/logs/$f.log" 2>&1; rc=$?` | CHECK |
| `.github/workflows/full.yml` | 40 | `# Same rule as run_tests.js: a FAIL/FAILED/ERROR line counts even when the exit code is 0.` | CHECK |
| `.github/workflows/full.yml` | 64 | `- uses: actions/setup-node@v4` | CHECK |
| `.github/workflows/full.yml` | 66 | `node-version: 22` | CHECK |
| `.github/workflows/full.yml` | 68 | `run: npm ci && npm run build` | CHECK |
| `.github/workflows/full.yml` | 71 | `if node century.js 7 SWI --quiet > /tmp/century.out 2>&1 &&` | CHECK |
| `.github/workflows/full.yml` | 82 | `node tools/stress/run.js --seed 7 --player SWI --months 744 --resume 240,720 --out /tmp/full-resume.json` | CHECK |
| `.github/workflows/full.yml` | 83 | `node <<'NODE'` | CHECK |
| `.github/workflows/full.yml` | 84 | `const assert = require('node:assert/strict');` | CHECK |
| `.github/workflows/geodata.yml` | 22 | `- uses: actions/setup-node@v4` | CHECK |
| `.github/workflows/geodata.yml` | 24 | `node-version: 22` | CHECK |
| `.github/workflows/geodata.yml` | 28 | `npm install -g mapshaper@0.8.7` | CHECK |
| `.github/workflows/geodata.yml` | 99 | `- uses: actions/setup-node@v4` | CHECK |
| `.github/workflows/geodata.yml` | 101 | `node-version: 22` | CHECK |
| `.github/workflows/geodata.yml` | 103 | `run: npm install -g mapshaper@0.8.7` | CHECK |
| `.github/workflows/godot.yml` | 27 | `node sim/LongCentury.Tests/generate-fixture.mjs` | CHECK |
| `.github/workflows/godot.yml` | 42 | `- uses: actions/setup-node@v4` | CHECK |
| `.github/workflows/godot.yml` | 44 | `node-version: '22'` | CHECK |
| `.github/workflows/godot.yml` | 52 | `node build.mjs` | CHECK |
| `.github/workflows/godot.yml` | 53 | `node --input-type=module - "$RUNNER_TEMP/campaign-1936.json" <<'JS'` | CHECK |
| `.github/workflows/godot.yml` | 54 | `import { writeFileSync } from "node:fs";` | CHECK |
| `.github/workflows/night.yml` | 8 | `- src/ui/pixiMap.js` | CHECK |
| `.github/workflows/night.yml` | 28 | `- uses: actions/setup-node@v7` | CHECK |
| `.github/workflows/night.yml` | 30 | `node-version: 22` | CHECK |
| `.github/workflows/night.yml` | 36 | `run: npm ci` | CHECK |
| `.github/workflows/night.yml` | 39 | `npm run build` | CHECK |
| `.github/workflows/night.yml` | 55 | `npm run build` | CHECK |
| `.github/workflows/night.yml` | 91 | `- uses: actions/setup-node@v7` | CHECK |
| `.github/workflows/night.yml` | 93 | `node-version: 22` | CHECK |
| `.github/workflows/night.yml` | 99 | `npm ci` | CHECK |
| `.github/workflows/night.yml` | 100 | `LC_SITE_BASE=/${{ github.event.repository.name }}/ npm run build` | CHECK |
| `.github/workflows/night.yml` | 140 | `- uses: actions/setup-node@v7` | CHECK |
| `.github/workflows/night.yml` | 142 | `node-version: 22` | CHECK |
| `.github/workflows/night.yml` | 143 | `- run: npm ci && npm run build` | CHECK |
| `.github/workflows/night.yml` | 145 | `run: node tools/stress/run.js --seed ${{ matrix.seed }} --player SWI --resume 240,720,1080 --out stress.json` | CHECK |
| `.github/workflows/night.yml` | 148 | `run: node tools/cal_harness.js ${{ matrix.seed }} calibration.json` | CHECK |
| `.github/workflows/night.yml` | 162 | `- uses: actions/setup-node@v7` | CHECK |
| `.github/workflows/night.yml` | 164 | `node-version: 22` | CHECK |
| `.github/workflows/night.yml` | 167 | `npm ci && npm run build` | CHECK |
| `.github/workflows/night.yml` | 186 | `- uses: actions/setup-node@v7` | CHECK |
| `.github/workflows/night.yml` | 188 | `node-version: 22` | CHECK |
| `.github/workflows/night.yml` | 191 | `npm ci && npm run build` | CHECK |
| `.github/workflows/offline.yml` | 16 | `- uses: actions/setup-node@v7` | CHECK |
| `.github/workflows/offline.yml` | 18 | `node-version: 22` | CHECK |
| `.github/workflows/offline.yml` | 19 | `- run: npm ci && npm run build && pip install playwright` | CHECK |
| `.github/workflows/parity-nightly.yml` | 21 | `- uses: actions/setup-node@v4` | CHECK |
| `.github/workflows/parity-nightly.yml` | 23 | `node-version: 22` | CHECK |
| `.github/workflows/parity-nightly.yml` | 28 | `run: npm ci && npx vite build` | CHECK |
| `.github/workflows/quick.yml` | 21 | `- uses: actions/setup-node@v4` | CHECK |
| `.github/workflows/quick.yml` | 23 | `node-version: 22` | CHECK |
| `.github/workflows/quick.yml` | 26 | `if (npm ci && npm run build) > /tmp/build.log 2>&1; then` | CHECK |
| `.github/workflows/quick.yml` | 45 | `- name: Syntax check (node --check)` | CHECK |
| `.github/workflows/quick.yml` | 48 | `for f in src/*.js; do` | CHECK |
| `.github/workflows/quick.yml` | 49 | `if node --check "$f" > /tmp/check.log 2>&1; then` | CHECK |
| `.github/workflows/quick.yml` | 63 | `timeout 30 node "$f" > "/tmp/logs/$f.log" 2>&1` | CHECK |
| `.github/workflows/quick.yml` | 65 | `# Same rule as run_tests.js: a FAIL/FAILED/ERROR line counts even when the exit code is 0.` | CHECK |
| `.github/workflows/readability.yml` | 14 | `- uses: actions/setup-node@v7` | CHECK |
| `.github/workflows/readability.yml` | 16 | `node-version: 22` | CHECK |
| `.github/workflows/readability.yml` | 17 | `- run: npm ci && npm run build` | CHECK |
| `.github/workflows/readability.yml` | 18 | `- run: npm install --prefix "$RUNNER_TEMP/a11y" axe-core@4.10.3 && pip install playwright` | CHECK |
| `.github/workflows/release.yml` | 25 | `- uses: actions/setup-node@v4` | CHECK |
| `.github/workflows/release.yml` | 27 | `node-version: 22` | CHECK |
| `.github/workflows/release.yml` | 63 | `npm ci` | CHECK |
| `.github/workflows/release.yml` | 64 | `LC_SITE_BASE=/${{ github.event.repository.name }}/ npm run build` | CHECK |
| `.github/workflows/seeds.yml` | 28 | `- uses: actions/setup-node@v4` | CHECK |
| `.github/workflows/seeds.yml` | 30 | `node-version: 22` | CHECK |
| `.github/workflows/seeds.yml` | 34 | `npm ci && npm run build` | CHECK |
| `.github/workflows/seeds.yml` | 37 | `node century.js "$seed" AI > "outcomes/head/$seed.jsonl"` | CHECK |
| `.github/workflows/seeds.yml` | 52 | `npm ci && npm run build` | CHECK |
| `.github/workflows/seeds.yml` | 55 | `LC_BUILD="$RUNNER_TEMP/seeds-base/dist/lc-app-bundle.js" node century.js "$seed" AI > "outcomes/base/$seed.jsonl"` | CHECK |
| `.github/workflows/stress.yml` | 46 | `- uses: actions/setup-node@v4` | CHECK |
| `.github/workflows/stress.yml` | 48 | `node-version: 22` | CHECK |
| `.github/workflows/stress.yml` | 50 | `run: npm ci && npm run build` | CHECK |
| `.github/workflows/stress.yml` | 54 | `node tools/stress/plan.js --shard ${{ matrix.shard }} --of 24 --seeds "$SEEDS" --fuzz-seeds "$FUZZ_SEEDS" ${SEATS:+--...` | CHECK |
| `.github/workflows/stress.yml` | 56 | `xargs -P 4 -L 1 sh -c 'node --max-old-space-size=3072 tools/stress/run.js --seed "$0" --player "$1" --fuzz "$2" --res...` | CHECK |
| `.github/workflows/stress.yml` | 75 | `- uses: actions/setup-node@v4` | CHECK |
| `.github/workflows/stress.yml` | 77 | `node-version: 22` | CHECK |
| `.github/workflows/stress.yml` | 86 | `run: npm ci && npm run build` | CHECK |
| `.github/workflows/stress.yml` | 106 | `- uses: actions/setup-node@v4` | CHECK |
| `.github/workflows/stress.yml` | 108 | `node-version: 22` | CHECK |
| `.github/workflows/stress.yml` | 116 | `node tools/stress/report.js stress-out > stress-report.md` | CHECK |
| `.github/workflows/ui-gallery.yml` | 21 | `- uses: actions/setup-node@v7` | CHECK |
| `.github/workflows/ui-gallery.yml` | 23 | `node-version: 22` | CHECK |
| `.github/workflows/ui-gallery.yml` | 25 | `(cd before && npm ci && npm run build)` | CHECK |
| `.github/workflows/ui-gallery.yml` | 26 | `(cd after && npm ci && npm run build)` | CHECK |
| `.github/workflows/weak-machine.yml` | 16 | `- uses: actions/setup-node@v7` | CHECK |
| `.github/workflows/weak-machine.yml` | 18 | `node-version: 22` | CHECK |
| `.github/workflows/weak-machine.yml` | 19 | `- run: npm ci && npm run build` | CHECK |
| `tools/a0_a2.js` | 5 | `const fs = require("node:fs");` | KEEP |
| `tools/a0_a2.js` | 6 | `const path = require("node:path");` | KEEP |
| `tools/a0_dist.js` | 4 | `const vm = require("node:vm");` | DELETE-CANDIDATE |
| `tools/a0_dist.js` | 5 | `const { createHash } = require("node:crypto");` | DELETE-CANDIDATE |
| `tools/a0_dist.js` | 6 | `const { performance } = require("node:perf_hooks");` | DELETE-CANDIDATE |
| `tools/a0_dist.js` | 10 | `const nodes = new Map();` | DELETE-CANDIDATE |
| `tools/a0_dist.js` | 17 | `document: { addEventListener() {}, querySelector: s => nodes.get(s), createElement: () => ({}), body: { appendChild: ...` | DELETE-CANDIDATE |
| `tools/a0_lib.js` | 7 | `const fs = require("node:fs");` | KEEP |
| `tools/a0_lib.js` | 8 | `const path = require("node:path");` | KEEP |
| `tools/a0_lib.js` | 9 | `const crypto = require("node:crypto");` | KEEP |
| `tools/a0_lib.js` | 70 | `const { compileFunction } = require("node:vm");` | KEEP |
| `tools/a0_observer_report.js` | 4 | `const fs = require("node:fs");` | KEEP |
| `tools/a0_observer_report.js` | 5 | `const path = require("node:path");` | KEEP |
| `tools/a0_profile.js` | 16 | `const fs = require("node:fs");` | KEEP |
| `tools/a0_profile.js` | 17 | `const path = require("node:path");` | KEEP |
| `tools/a0_profile.js` | 55 | `say(`A0 item 3: provincial-economy path cost, seed ${seed}, nobody human, node ${process.version}, wall ${((Date.now(...` | KEEP |
| `tools/a0_profile.js` | 61 | `const out = { seed, node: process.version, from: FROM, periods: {} };` | KEEP |
| `tools/a2_italy_probe.js` | 5 | `const nodes=new Map();` | KEEP |
| `tools/a2_italy_probe.js` | 6 | `const b={console,performance,digest:t=>createHash("sha256").update(t).digest("hex"),memory:()=>0,args:{seed:+seed,pla...` | KEEP |
| `tools/a3_century.js` | 3 | `* node tools/a3_century.js <seed> <months> <seat\|-> ...   ("-" = nobody)` | KEEP |
| `tools/a3_probe.js` | 3 | `* node tools/a3_probe.js <seed> <buildA.html> <buildB.html> [player]` | KEEP |
| `tools/a3_probe.js` | 7 | `const fs = require("node:fs");` | KEEP |
| `tools/a3_probe.js` | 8 | `const vm = require("node:vm");` | KEEP |
| `tools/a3_probe.js` | 11 | `const nodes = new Map();` | KEEP |
| `tools/a3_probe.js` | 13 | `document: { addEventListener() {}, querySelector: s => nodes.get(s), createElement: () => ({}), body: { appendChild: ...` | KEEP |
| `tools/a3_table.js` | 2 | `/* A3: section T table from century.js outputs. node tools/a3_table.js <prefix> <seed>... (files validation/results/e...` | DELETE-CANDIDATE |
| `tools/a3_table.js` | 3 | `const fs = require("node:fs");` | DELETE-CANDIDATE |
| `tools/a3_timing.js` | 3 | `* node tools/a3_timing.js <seed> <fromMonth> <months> <buildA.html> <buildB.html> [player]` | KEEP |
| `tools/a3_timing.js` | 7 | `const fs = require("node:fs");` | KEEP |
| `tools/a3_timing.js` | 8 | `const vm = require("node:vm");` | KEEP |
| `tools/a3_timing.js` | 9 | `const { performance } = require("node:perf_hooks");` | KEEP |
| `tools/a3_timing.js` | 12 | `const nodes = new Map();` | KEEP |
| `tools/a3_timing.js` | 14 | `document: { addEventListener() {}, querySelector: s => nodes.get(s), createElement: () => ({}), body: { appendChild: ...` | KEEP |
| `tools/a3_timing.js` | 24 | `console.log("MODEL_REV A=" + A.rev() + " B=" + B.rev() + ", seed " + seed + ", player " + player + ", node " + proces...` | KEEP |
| `tools/a4_lib.js` | 3 | `const path = require("node:path");` | DELETE-CANDIDATE |
| `tools/a4_lib.js` | 4 | `const vm = require("node:vm");` | DELETE-CANDIDATE |
| `tools/a4_lib.js` | 11 | `const nodes = new Map();` | DELETE-CANDIDATE |
| `tools/a4_lib.js` | 14 | `document: { addEventListener() {}, querySelector: s => nodes.get(s), createElement: () => ({}), body: { appendChild(n...` | DELETE-CANDIDATE |
| `tools/a6_west.js` | 2 | `/* A6 report: which uncivilised states westernise and when, Punjab rp in 1900. Usage: node tools/a6_west.js <seed>... */` | DELETE-CANDIDATE |
| `tools/agent_stats.py` | 69 | `node = data.get(f"p{n}") or {}` | KEEP |
| `tools/agent_stats.py` | 70 | `out[n] = {k: ((node.get(k) or {}).get("totalCount") or 0)` | KEEP |
| `tools/ais1_research_assistant.mjs` | 1 | `#!/usr/bin/env node` | KEEP |
| `tools/ais1_research_assistant.mjs` | 5 | `* - Build-time / server-side helper only; never imported by simulation or game UI (engine-files.json, src/ui*.js).` | KEEP |
| `tools/ais1_research_assistant.mjs` | 10 | `import fs from "node:fs";` | KEEP |
| `tools/ais1_research_assistant.mjs` | 11 | `import path from "node:path";` | KEEP |
| `tools/ais1_research_assistant.mjs` | 12 | `import { fileURLToPath } from "node:url";` | KEEP |
| `tools/ais1_research_assistant.mjs` | 260 | `console.error("Usage: node tools/ais1_research_assistant.mjs [--offline] [--kind quote\|fact\|milestone\|all] [--regi...` | KEEP |
| `tools/ais2_newspaper_templates.mjs` | 1 | `import fs from "node:fs";` | KEEP |
| `tools/ais2_newspaper_templates.mjs` | 2 | `import path from "node:path";` | KEEP |
| `tools/android_save_test.mjs` | 2 | `import assert from "node:assert/strict";` | KEEP |
| `tools/android_save_test.mjs` | 3 | `import { execFileSync } from "node:child_process";` | KEEP |
| `tools/android_save_test.mjs` | 4 | `import { setTimeout as delay } from "node:timers/promises";` | KEEP |
| `tools/build_source.js` | 3 | `const { readFileSync } = require("node:fs");` | KEEP |
| `tools/build_source.js` | 4 | `const { join } = require("node:path");` | KEEP |
| `tools/cal_harness.js` | 3 | `// per-snapshot data as JSON. It does not change the engine. Usage: node tools/cal_harness.js <seed> <out.json>` | KEEP |
| `tools/cal_harness.js` | 4 | `const fs = require("node:fs"), vm = require("node:vm");` | KEEP |
| `tools/cal_harness.js` | 5 | `const { createHash } = require("node:crypto");` | KEEP |
| `tools/cal_harness.js` | 6 | `const { basename } = require("node:path");` | KEEP |
| `tools/cal_harness.js` | 13 | `node: process.version` | KEEP |
| `tools/cal_harness.js` | 15 | `const nodes = new Map();` | KEEP |
| `tools/cal_harness.js` | 19 | `document: { addEventListener() {}, querySelector: s => nodes.get(s), createElement: () => ({}), body: { appendChild: ...` | KEEP |
| `tools/calibrate_cow.py` | 4 | `Calibration only: reads the built game (dist/lc-app-bundle.js, run `npm run build` first) through` | KEEP |
| `tools/calibrate_cow.py` | 51 | `procs.append(subprocess.Popen(["node", os.path.join(ROOT, "tools", "cal_harness.js"), str(s), f"/tmp/cal_seed_{s}.jso...` | KEEP |
| `tools/calibrate_cow.py` | 191 | `"vite.config.js", "package-lock.json", "build.py", "build.mjs"],` | KEEP |
| `tools/calibrate_cow.py` | 205 | `f"- Game build `{build_file.name}`, Node `{build['node']}`. The JavaScript read by the harness has SHA-256 `{build['s...` | KEEP |
| `tools/check_licences.py` | 24 | `"public/pwa-512x512.png", "public/pwa-maskable-512x512.png", "src/platform/audio.js", "src/ui_audio.js",` | KEEP |
| `tools/check_licences.py` | 25 | `"src/flags.js", "tools/export_flags.mjs", "tools/gen_pwa_icons.mjs", "tools/gis_land.py", "tools/shapes_1836.py",` | KEEP |
| `tools/check_tokens.py` | 2 | `"""FE1 (#596): check src/styles/tokens.css.` | KEEP |
| `tools/ci/arm-parity/campaign.py` | 8 | `actual = subprocess.check_output(["node", "-p", "process.arch"], text=True).strip()` | KEEP |
| `tools/ci/arm-parity/campaign.py` | 11 | `subprocess.run(["node", "century.js", seed, 'SWI', "--quiet"], check=True)` | KEEP |
| `tools/ci/readability/audit.py` | 10 | `axe = Path(os.environ["RUNNER_TEMP"]) / "a11y/node_modules/axe-core/axe.min.js"` | KEEP |
| `tools/ci/readability/audit.py` | 45 | `})).violations.flatMap(rule => rule.nodes.map(n=>({target:n.target,why:n.failureSummary})))""")` | KEEP |
| `tools/coord.py` | 689 | `problems += code_pr_problems(body, pr_paths)  # every PR that changes sim/, src/ or godot/ (B427)` | KEEP |
| `tools/coord_checks.py` | 26 | `CODE_DIRS = ("sim/", "src/", "godot/")  # a PR changing these needs the seed-7 hash lines and a test line (B427)` | KEEP |
| `tools/coord_checks.py` | 256 | `"""A PR that changes sim/, src/ or godot/ needs both seed-7 hash lines and a test line. Docs-only PRs pass."""` | KEEP |
| `tools/coord_checks.py` | 261 | `out.append("changes sim/, src/ or godot/ but the body has no `State hash, seed 7, before:` line with a value")` | KEEP |
| `tools/coord_checks.py` | 263 | `out.append("changes sim/, src/ or godot/ but the body has no `State hash, seed 7, after:` line with a value")` | KEEP |
| `tools/coord_checks.py` | 265 | `out.append("changes sim/, src/ or godot/ but the body has no test line (`- Local: <command and result>`)")` | KEEP |
| `tools/coord_checks.py` | 437 | `assert len(code_pr_problems("", ["src/x.js"])) == 3` | KEEP |
| `tools/coord_checks.py` | 463 | `elif re.match(r"\s*`?T:", m.group(1)) or not re.search(r"`\|python3\|dotnet\|godot\|node", m.group(1)):` | KEEP |
| `tools/coord_checks.py` | 540 | `new = t(41, "Files: godot/tests/new_test.gd (new), tools/coord.py\nTest: `node tools/coord.py`", ["ready"])` | KEEP |
| `tools/export_data.mjs` | 2 | `// Read-only: loads the engine sources in a sandbox, never changes src/. Usage:` | KEEP |
| `tools/export_data.mjs` | 3 | `//   node tools/export_data.mjs            write data/export/` | KEEP |
| `tools/export_data.mjs` | 4 | `//   node tools/export_data.mjs --check    exit 1 if data/export/ differs from a fresh export` | KEEP |
| `tools/export_data.mjs` | 10 | `import { createRequire } from "node:module";` | KEEP |
| `tools/export_data.mjs` | 11 | `import { readFileSync, writeFileSync, mkdirSync, readdirSync, unlinkSync } from "node:fs";` | KEEP |
| `tools/export_data.mjs` | 12 | `import { dirname, join } from "node:path";` | KEEP |
| `tools/export_data.mjs` | 13 | `import { fileURLToPath } from "node:url";` | KEEP |
| `tools/export_flags.mjs` | 2 | `// Run with node tools/export_flags.mjs, or add --check to verify tracked exports.` | KEEP |
| `tools/export_flags.mjs` | 3 | `import { mkdirSync, readdirSync, readFileSync, writeFileSync } from "node:fs";` | KEEP |
| `tools/export_flags.mjs` | 4 | `import { runInNewContext } from "node:vm";` | KEEP |
| `tools/export_flags.mjs` | 15 | `read("src/flags.js") + "\n;({ tags: Object.keys(FLAGS), render: flagSVG })",` | KEEP |
| `tools/export_flags.mjs` | 17 | `{ filename: "src/flags.js", timeout: 1000 },` | KEEP |
| `tools/export_view_fixture.mjs` | 2 | `// Read-only: loads the engine sources in a sandbox like tools/export_data.mjs, never changes src/. Usage:` | KEEP |
| `tools/export_view_fixture.mjs` | 3 | `//   node tools/export_view_fixture.mjs            write godot/tests/fixtures/campaign_view_seed7.json` | KEEP |
| `tools/export_view_fixture.mjs` | 4 | `//   node tools/export_view_fixture.mjs --check    exit 1 if the fixture differs from a fresh export` | KEEP |
| `tools/export_view_fixture.mjs` | 6 | `// tools/state_dump.mjs), then the view is read with the JS campaignView() from src/turn.js.` | KEEP |
| `tools/export_view_fixture.mjs` | 12 | `import { writeFileSync, readFileSync, mkdirSync } from "node:fs";` | KEEP |
| `tools/export_view_fixture.mjs` | 13 | `import { dirname, join } from "node:path";` | KEEP |
| `tools/export_view_fixture.mjs` | 14 | `import { fileURLToPath } from "node:url";` | KEEP |
| `tools/fn.py` | 7 | `<file> is a name in src/ (build.js or build) or a path. Without <file>, all src/*.js are searched.` | KEEP |
| `tools/fn.py` | 31 | `sys.exit(f"fn.py: no source file '{name}' (looked in src/)")` | KEEP |
| `tools/fn.py` | 172 | `sys.exit(f"fn.py: '{name}' not defined in {'src/*.js' if not file_arg else file_arg}")` | KEEP |
| `tools/format_world.py` | 84 | `write_module(root / "src/world.js", [*lines, "};"])` | KEEP |
| `tools/game_preview.py` | 16 | `raise RuntimeError("Build the game first with npm run build")` | KEEP |
| `tools/game_preview.py` | 18 | `import { preview } from "vite";` | KEEP |
| `tools/game_preview.py` | 24 | `["node", "--input-type=module", "-e", script],` | KEEP |
| `tools/gen_pwa_icons.mjs` | 1 | `import fs from "node:fs";` | KEEP |
| `tools/gen_pwa_icons.mjs` | 2 | `import path from "node:path";` | KEEP |
| `tools/layout_check.py` | 14 | `The exit code is 1 on any violation, so run_tests.js can fail the build. Uses the system Chrome through Playwright.` | KEEP |
| `tools/layout_check.py` | 47 | `const own = [...e.childNodes].some(n => n.nodeType === 3 && n.textContent.trim());` | KEEP |
| `tools/ledger.py` | 11 | `A done or partial row needs a probe (or nosrc:true for process rows): a regex that must match somewhere in src/*.js. ...` | KEEP |
| `tools/map_geometry.mjs` | 2 | `import { readFileSync, writeFileSync } from "node:fs";` | KEEP |
| `tools/map_geometry.mjs` | 3 | `import vm from "node:vm";` | KEEP |
| `tools/map_geometry.mjs` | 8 | `const source = files.map((file) => read(`src/${file}`)).join("\n");` | KEEP |
| `tools/map_geometry.mjs` | 22 | `const target = new URL("src/ui/mapGeometry.json", root);` | KEEP |
| `tools/map_geometry.mjs` | 24 | `if (readFileSync(target, "utf8") !== json) throw new Error("Regenerate map geometry with node tools/map_geometry.mjs");` | KEEP |
| `tools/map_probe.py` | 93 | `atlas_option(pg, a.vite)` | KEEP |
| `tools/map_probe.py` | 94 | `pg.goto(game_url()); pg.locator("#start h1").wait_for(); loader(pg); settle(pg); verify_atlas(pg, a.vite)` | KEEP |
| `tools/map_probe.py` | 109 | `nodes = max(m["svgNodes"] for r in runs for m in r["measure"].values())` | KEEP |
| `tools/map_probe.py` | 119 | `("live SVG nodes (worst zoom)", str(nodes), "<= 1500", nodes <= 1500),` | KEEP |
| `tools/map_probe.py` | 125 | `ap.add_argument("--vite", action="store_true", help="measure the PixiJS renderer in the Vite app")` | KEEP |
| `tools/map_probe.py` | 155 | `atlas_option(pg, a.vite)` | KEEP |
| `tools/map_probe.py` | 162 | `verify_atlas(pg, a.vite)` | KEEP |
| `tools/nation_actions_fixture.js` | 1 | `// GD33 (#1333, B273): answer key for the C# port of evaluateNationActions (src/ai.js).` | KEEP |
| `tools/nation_actions_fixture.js` | 2 | `// Read-only: loads src/ai.js in a sandbox, runs the function on hand-built cases (every horizon, a tie that goes to` | KEEP |
| `tools/nation_actions_fixture.js` | 6 | `// Usage (from the repo root): node tools/nation_actions_fixture.js` | KEEP |
| `tools/nation_actions_fixture.js` | 7 | `const fs = require("node:fs");` | KEEP |
| `tools/nation_actions_fixture.js` | 8 | `const path = require("node:path");` | KEEP |
| `tools/nation_actions_fixture.js` | 9 | `const vm = require("node:vm");` | KEEP |
| `tools/nation_actions_fixture.js` | 12 | `const source = fs.readFileSync(path.join(root, "src/ai.js"), "utf8");` | KEEP |
| `tools/parity.py` | 19 | `Needs the Vite build (npx vite build) and the .NET 9 SDK. The C# world starts from the JS month-0 dump until` | KEEP |
| `tools/parity.py` | 135 | `js_command = ["node", "tools/state_dump.mjs", str(args.seed), str(at + 1), "--hashes-only", "--player", args.player,` | KEEP |
| `tools/parity.py` | 180 | `run(["node", "tools/state_dump.mjs", str(args.seed), str(args.months), "--start", "--player", args.player, "--out", j...` | KEEP |
| `tools/pause_probe.js` | 2 | `/* CLOCK1a probe: each "Pause the clock when" switch changes what advanceStop returns, and each major-event signal is...` | DELETE-CANDIDATE |
| `tools/pause_probe.js` | 3 | `const assert = require("node:assert/strict");` | DELETE-CANDIDATE |
| `tools/pause_probe.js` | 4 | `const vm = require("node:vm");` | DELETE-CANDIDATE |
| `tools/port_speed_pc.sh` | 6 | `# Needs: node 22, .NET SDK 9 or 10 (DOTNET_ROLL_FORWARD=Major is set below), about 10 minutes.` | KEEP |
| `tools/port_speed_pc.sh` | 11 | `# a prefix on one command does not reach the later node steps.` | KEEP |
| `tools/port_speed_pc.sh` | 18 | `node build.mjs` | KEEP |
| `tools/port_speed_pc.sh` | 19 | `node --input-type=module - "$OUT/campaign-1936.json" <<'JS'` | KEEP |
| `tools/port_speed_pc.sh` | 20 | `import { writeFileSync } from "node:fs";` | KEEP |
| `tools/port_speed_pc.sh` | 28 | `node tools/stress/run.js --seed 7 --player SWI --months 1320 --out "$OUT/js.json" > "$OUT/js.log" 2>&1` | KEEP |
| `tools/port_speed_pc.sh` | 29 | `node -e '` | KEEP |
| `tools/repomap.py` | 2 | `"""Generate docs/REPOMAP.md: a one-page map of src/ functions, tools/, and ticket prefixes.` | KEEP |
| `tools/repomap.py` | 29 | `"""Return list of (relpath, [fn:line, ...]) for src/*.js using tools/fn.py --list."""` | KEEP |
| `tools/repomap.py` | 91 | `"## `src/` functions (`tools/fn.py --list`)",` | KEEP |
| `tools/research_pace.js` | 2 | `/* Research pace: node tools/research_pace.js <seed> [root]  (root = a checkout with a built dist; default this one)` | KEEP |
| `tools/research_pace.js` | 6 | `const path = require("node:path"), vm = require("node:vm");` | KEEP |
| `tools/research_pace.js` | 8 | `const { createHash } = require("node:crypto");` | KEEP |
| `tools/research_pace.js` | 10 | `const nodes = new Map();` | KEEP |
| `tools/research_pace.js` | 12 | `document: { addEventListener() {}, querySelector: s => nodes.get(s), createElement: () => ({}), body: { appendChild: ...` | KEEP |
| `tools/scroll_test.py` | 7 | `change by at most 24 px across that press. Needs Vite build (run LC_TEST_BUILD=1 npm run build first).` | KEEP |
| `tools/sound_test.py` | 1 | `"""A26 acceptance test for era sound cues (src/ui_audio.js).` | KEEP |
| `tools/state_dump.mjs` | 2 | `// Usage: node tools/state_dump.mjs <seed> <months> [--player TAG\|AI] [--out DIR] [--start] [--hashes-only]` | KEEP |
| `tools/state_dump.mjs` | 15 | `// Needs the Vite build (npx vite build) like century.js; LC_BUILD picks another bundle.` | KEEP |
| `tools/state_dump.mjs` | 16 | `import { createHash } from "node:crypto";` | KEEP |
| `tools/state_dump.mjs` | 17 | `import { mkdirSync, writeFileSync } from "node:fs";` | KEEP |
| `tools/state_dump.mjs` | 18 | `import { createRequire } from "node:module";` | KEEP |
| `tools/state_dump.mjs` | 19 | `import { join } from "node:path";` | KEEP |
| `tools/state_dump.mjs` | 20 | `import { compileFunction } from "node:vm";` | KEEP |
| `tools/stress/plan.js` | 3 | `* node tools/stress/plan.js --shard 3 --of 24 [--seeds 12] [--seats AI,SWI,...] [--fuzz-seeds 4]` | KEEP |
| `tools/stress/report.js` | 3 | `* Usage: node tools/stress/report.js <dir> [> report.md]` | KEEP |
| `tools/stress/report.js` | 5 | `const fs = require("node:fs");` | KEEP |
| `tools/stress/report.js` | 6 | `const path = require("node:path");` | KEEP |
| `tools/stress/run.js` | 4 | `* Usage: node tools/stress/run.js --seed 7 --player SWI [--fuzz N] [--resume 120,480] [--span 24] [--out f.json]` | KEEP |
| `tools/stress/run.js` | 5 | `* --player AI runs with no human seat. Reads dist/lc-app-bundle.js (npm run build first).` | KEEP |
| `tools/stress/run.js` | 7 | `const fs = require("node:fs");` | KEEP |
| `tools/stress/run.js` | 9 | `const vm = require("node:vm");` | KEEP |
| `tools/stress/run.js` | 10 | `const crypto = require("node:crypto");` | KEEP |
| `tools/stress/run.js` | 11 | `const { performance } = require("node:perf_hooks");` | KEEP |
| `tools/stress/run.js` | 48 | `const nodes = new Map();` | KEEP |
| `tools/stress/run.js` | 53 | `document: { addEventListener() {}, querySelector: s => nodes.get(s), createElement: () => ({}),` | KEEP |
| `tools/stress/run.js` | 54 | `body: { appendChild(n) { nodes.set("#" + n.id, n); } } },` | KEEP |
| `tools/tap_probe.py` | 26 | `ap.add_argument("--vite", action="store_true", help="measure the PixiJS renderer in the Vite app")` | KEEP |
| `tools/tap_probe.py` | 36 | `atlas_option(pg, a.vite)` | KEEP |
| `tools/tap_probe.py` | 41 | `verify_atlas(pg, a.vite)` | KEEP |
| `tools/test_ai1_evaluator.cjs` | 1 | `const assert = require("node:assert/strict");` | DELETE-CANDIDATE |
| `tools/test_ai1_evaluator.cjs` | 2 | `const fs = require("node:fs");` | DELETE-CANDIDATE |
| `tools/test_ai1_evaluator.cjs` | 3 | `const path = require("node:path");` | DELETE-CANDIDATE |
| `tools/test_ai1_evaluator.cjs` | 4 | `const vm = require("node:vm");` | DELETE-CANDIDATE |
| `tools/test_ai1_evaluator.cjs` | 6 | `const source = fs.readFileSync(path.join(__dirname, "../src/ai.js"), "utf8");` | DELETE-CANDIDATE |
| `tools/test_ais1_research.mjs` | 1 | `#!/usr/bin/env node` | KEEP |
| `tools/test_ais1_research.mjs` | 2 | `import assert from "node:assert/strict";` | KEEP |
| `tools/test_ais1_research.mjs` | 3 | `import fs from "node:fs";` | KEEP |
| `tools/test_ais1_research.mjs` | 4 | `import path from "node:path";` | KEEP |
| `tools/test_ais1_research.mjs` | 5 | `import { fileURLToPath } from "node:url";` | KEEP |
| `tools/test_ais1_research.mjs` | 111 | `assert.ok(!content.includes("@google/genai"), `Engine file src/${f} must not import @google/genai`);` | KEEP |
| `tools/test_ais1_research.mjs` | 112 | `assert.ok(!content.includes("ais1_research_assistant"), `Engine file src/${f} must not import assistant`);` | KEEP |
| `tools/test_ais2_templates.mjs` | 1 | `#!/usr/bin/env node` | KEEP |
| `tools/test_ais2_templates.mjs` | 2 | `import assert from "node:assert/strict";` | KEEP |
| `tools/test_ais2_templates.mjs` | 3 | `import fs from "node:fs";` | KEEP |
| `tools/test_ais2_templates.mjs` | 4 | `import path from "node:path";` | KEEP |
| `tools/test_ais2_templates.mjs` | 5 | `import vm from "node:vm";` | KEEP |
| `tools/test_ais2_templates.mjs` | 6 | `import { performance } from "node:perf_hooks";` | KEEP |
| `tools/test_ais2_templates.mjs` | 7 | `import { fileURLToPath } from "node:url";` | KEEP |
| `tools/test_ais2_templates.mjs` | 107 | `assert.ok(!code.includes("@google/genai"), `src/${f} must not call Gemini`);` | KEEP |
| `tools/test_ais2_templates.mjs` | 108 | `assert.ok(!code.includes("ais2_newspaper_templates"), `src/${f} must stay decoupled`);` | KEEP |
| `tools/test_gw2_projects.mjs` | 1 | `#!/usr/bin/env node` | KEEP |
| `tools/test_gw2_projects.mjs` | 2 | `import assert from "node:assert/strict";` | KEEP |
| `tools/test_gw2_projects.mjs` | 3 | `import fs from "node:fs";` | KEEP |
| `tools/test_gw2_projects.mjs` | 4 | `import path from "node:path";` | KEEP |
| `tools/test_gw2_projects.mjs` | 5 | `import vm from "node:vm";` | KEEP |
| `tools/test_gw2_projects.mjs` | 6 | `import { performance } from "node:perf_hooks";` | KEEP |
| `tools/test_gw2_projects.mjs` | 7 | `import { fileURLToPath } from "node:url";` | KEEP |
| `tools/test_gw2_projects.mjs` | 188 | `assert.ok(mappedGw.has(gwid), `Existing src/build.js GW id '${gwid}' not mapped`);` | KEEP |
| `tools/vite_smoke.py` | 3 | `Serves dist/ with `npx vite preview`, opens it in headless Chrome at phone size, starts a game,` | KEEP |
| `tools/vite_smoke.py` | 5 | `Run with the same LC_TEST_BUILD setting as `npx vite build`:  python3 tools/vite_smoke.py` | KEEP |
| `tools/vite_smoke.py` | 21 | `sys.exit("FAIL vite preview exited")` | KEEP |
| `tools/vite_smoke.py` | 23 | `sys.exit("FAIL vite preview did not start")` | KEEP |
| `tools/vite_smoke.py` | 27 | `server = subprocess.Popen(["npx", "vite", "preview", "--host", "127.0.0.1", "--port", str(PORT), "--strictPort"],` | KEEP |
| `tools/vite_smoke.py` | 65 | `os.killpg(server.pid, signal.SIGTERM)  # npx starts vite as a child: stop the whole group` | KEEP |
| `tools/vite_smoke.py` | 68 | `print("PASS vite smoke" if not problems else f"{len(problems)} problem(s)")` | KEEP |
| `tools/worker_pr_check.py` | 13 | `5. No nation-tag branch (`== 'GBR'`) in added code lines of sim/, src/ or godot/.` | KEEP |
| `tools/worker_pr_check.py` | 37 | `CODE_DIRS = ("sim/", "src/", "godot/")` | KEEP |
| `tools/works_board_test.py` | 21 | `unchanged   (V2c.9.7) node century.js 7 hash. (All tests, pan and label budgets are run by their own commands.)` | KEEP |
| `tools/works_board_test.py` | 432 | `run = subprocess.run(["node", "century.js", "7"], capture_output=True, text=True, cwd=ROOT)` | KEEP |
| `tools/works_board_test.py` | 434 | `check("unchanged: node century.js 7 hash identical", h and h[-1] == HASH, h[-1] if h else run.stdout[-200:])` | KEEP |

## What is not checked, and why

- Binary and generated files outside tracked `tools/` and `.github/workflows/` are not listed as hits.
- Files elsewhere in the repo are searched only for caller references, not listed as hit rows.
- Workflow event triggers, schedules and branch-protection wiring are outside the repo grep; all hit workflows are CHECK.
- The grep is literal over line text; comments and strings are included, and callers are name references, not runtime call graphs.
- Docs and ledger references count as non-`.js` references, so a doc-only mention is KEEP rather than DELETE-CANDIDATE.
- No file was deleted and no code changed.
