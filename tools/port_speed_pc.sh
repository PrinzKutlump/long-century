#!/usr/bin/env bash
# Port speed check on one box: JS month and C# month at 1936, seed 7, same run.
# Ticket #1407 (owner rule: C# month within 2.0x of JS month on the same box).
# Steps mirror the CI campaign-timing job (.github/workflows/godot.yml) and tools/stress/run.js.
# Read-only: changes no game code. Writes results under ./speed-check-out/.
# Needs: node 22, .NET SDK 9 or 10 (DOTNET_ROLL_FORWARD=Major is set below), about 10 minutes.
set -euo pipefail
cd "$(dirname "$0")/.."
OUT="speed-check-out"
# Every step below reads this bundle (build, state dump, JS stress run). Export it once here;
# a prefix on one command does not reach the later node steps.
export LC_BUILD=dist/long-century.html
mkdir -p "$OUT"
LOAD_BEFORE=$(cut -d' ' -f1 /proc/loadavg 2>/dev/null || echo n/a)
echo "load average before: $LOAD_BEFORE (close other apps; the number is only good on a quiet box)"

echo "1/3 build the game and write the seed-7 month-1200 checkpoint"
node build.mjs
node --input-type=module - "$OUT/campaign-1936.json" <<'JS'
import { writeFileSync } from "node:fs";
import { coreText, runDump } from "./tools/state_dump.mjs";
runDump({ seed: 7, player: "SWI", months: 1200 }, (month, save) => {
  if (month === 1200) writeFileSync(process.argv[2], coreText(save));
});
JS

echo "2/3 JS month at 1936: 1320 months, seed 7, SWI (1936 decade is the last block)"
node tools/stress/run.js --seed 7 --player SWI --months 1320 --out "$OUT/js.json" > "$OUT/js.log" 2>&1
node -e '
const r = JSON.parse(require("fs").readFileSync(process.argv[1], "utf8"));
const d = (r.decades || []).find(x => x.year === 1936) || (r.decades || []).slice(-1)[0];
if (!d) { console.log("no 1936 decade in output; see speed-check-out/js.log"); process.exit(1); }
console.log("JS ms per month, 1936 decade: " + d.msPerMonth);
' "$OUT/js.json" | tee "$OUT/js-result.txt"

echo "3/3 C# month at 1936 (advance plus campaign view), 3 warm-up and 12 timed months"
export DOTNET_ROLL_FORWARD=Major
LC_CAMPAIGN_1936="$PWD/$OUT/campaign-1936.json" \
  dotnet test sim/LongCentury.Tests/LongCentury.Tests.csproj --configuration Release \
  --filter FullyQualifiedName~SeedSevenViewAndAdvanceAt1936 --logger "console;verbosity=detailed" \
  2>&1 | tee "$OUT/cs.log" | grep "ms/month" | tee "$OUT/cs-result.txt"
# The test prints its line only at detailed verbosity (xUnit hides passing output at normal).
if [ ! -s "$OUT/cs-result.txt" ]; then echo "C# ms/month line NOT found; see $OUT/cs.log"; exit 1; fi

LOAD_AFTER=$(cut -d' ' -f1 /proc/loadavg 2>/dev/null || echo n/a)
echo "load average after: $LOAD_AFTER"
JS_MS=$(sed -n 's/.*: \([0-9.]*\)$/\1/p' "$OUT/js-result.txt")
CS_MS=$(sed -n 's/.* advance and view: \([0-9.]*\) ms\/month.*/\1/p' "$OUT/cs-result.txt")
RATIO=$(awk -v c="$CS_MS" -v j="$JS_MS" 'BEGIN { printf "%.2f", c / j }')
echo "Ratio C# / JS = $RATIO (gate 2.0; JS $JS_MS, C# $CS_MS ms/month)" | tee "$OUT/ratio.txt"
echo "Post these numbers and the ratio on #1415 (B306)."
