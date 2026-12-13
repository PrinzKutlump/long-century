# Parity dump: the canonical core state (GD7, #740)

Ledger B122, B123. Plan: [GODOT_PLAN.md](GODOT_PLAN.md) §6 step 3 and §8 rule 5.

The C# simulation (`sim/`) is correct when, for the same seed and player, it writes the same text as the frozen JS game after every month. This file says exactly what that text is, so the C# writer can reproduce it byte for byte.

## Making the reference dumps

```
npx vite build                      # once; the tool reads dist/lc-app-bundle.js like century.js
node tools/state_dump.mjs 7 120     # seed 7, months 1 to 120, player SWI
node tools/state_dump.mjs 7 1200 --hashes-only --out /tmp/seed7
```

- Output: `month-NNNN.json` per month (NNNN = `G.t`, the months since 1 Jan 1836, four digits) and `hashes.txt` in `sha256sum` format (`<sha256>  month-NNNN.json`). `cd DIR && sha256sum -c hashes.txt` checks the files.
- Options: `--player TAG` (default `SWI`, as `century.js`) or `--player AI` (no player); `--out DIR` (default `/tmp/lc_state_dump/seed-<seed>`); `--start` also writes month 0, the state `newGame` makes; `--hashes-only` skips the JSON files.
- Size and time (seed 7): about 1.2 MB per month early on; 120 months take about 10 s and 145 MB; 1200 months with `--hashes-only` take about 2 minutes.
- Month loop: the same as `century.js`. Each month, a pending card takes its default (`cardDefault`), then `advanceCampaign` runs for a living player, otherwise `monthTick`. The dump is taken after the month.
- Taking it changes nothing (`saveJSON` only reads), so the month-1200 hash equals the pinned `stateCoreHash` in `tools/state_core_hash.txt` (`b6c8020c…`, checked 5 Dec 2026).

## What the text is

```
core = JSON.stringify(JSON.parse(saveJSON() without "modelRev":N,), drop every key named "ext")
```

1. **Source object.** `saveJSON()` in `src/state.js`: the global `G` plus `nextArmyId` (the id counter `UID`), `saveSchema`, `modelRev` and `ruleset`.
2. **Left out.**
   - Every key in `SAVE_SKIP` (`src/state.js`): caches and derived fields such as `plist`, `_n`, `grainFreight`. Read that set from the JS source when porting; it is the list.
   - Keys in `SAVE_OWN_ONLY` (`localMarket`, `landUse`) on any object whose `o` is not the player.
   - The `modelRev` field (it moves with code revisions, not with game outcomes).
   - Every key named `ext` at any depth (room for extensions that do not count towards parity).
   - Values that `JSON.stringify` drops: `undefined` and functions in objects (in arrays they become `null`).
3. **Key order.** The order the JS object holds its keys, which the C# side must copy, not sort:
   - Keys that look like array indexes (`0`, `7`, `120`: digits with no leading zero, below 2^32 - 1) come first, in rising numeric order. Then every other key in the order it was first added. Today only `constructionLedger` has such keys.
   - Re-adding a deleted key moves it to the end. The C# writer needs insertion-ordered dictionaries and the same order of creation as the JS code.
4. **Numbers.** As JavaScript `Number.prototype.toString` (ECMAScript Number::toString): the shortest digits that read back to the same double.
   - Plain notation from 1e-6 up to below 1e21 (`0.000001`, `123.45`, `100000000000000000000`); exponent notation outside it with a sign and no leading zeros (`1e-7`, `1.5e+21`). Seed 7 month 120 has 1,593 numbers in exponent form.
   - Whole numbers have no `.0`. `-0` is written `0`. `NaN` and `Infinity` are written `null`.
   - In .NET, `double.ToString("R")` is not the same; use a shortest round-trip formatter and then apply the rules above (for example `1E-07` must become `1e-7`).
5. **Strings.** JSON.stringify escaping: `\"`, `\\`, `\b`, `\f`, `\n`, `\r`, `\t`; other characters below U+0020 as `\u00XX` with lower-case hex; lone surrogates as `\udXXX`; everything else, `/` and non-ASCII letters included, as raw UTF-8. Files are UTF-8 with no byte-order mark.
6. **Layout.** No spaces or new lines anywhere, no new line at the end of the file. `true`, `false`, `null` in lower case.

The hash is SHA-256 of the UTF-8 bytes of that text, written as 64 lower-case hex digits.

## The lockstep diff (GD8, #741)

```
python3 tools/parity.py --seed 7 --months 12            # runs both engines, needs the Vite build and the .NET 9 SDK
python3 tools/parity.py --js DIR --cs DIR               # compare two existing dump folders
```

Run rule (B252, 13 Dec 2026): use Node 22 (V8 12.4) and the .NET 10 SDK with `DOTNET_ROLL_FORWARD=Major` (the .NET 9 target rolls forward), and run from a clean `npx vite build`; a last-digit difference at month 1 in `c.GBR.fill.tobacco` means the C# side ran on another .NET runtime whose `Math` functions differ, so re-run on that setup before reporting a divergence. Verified 13 Dec 2026 on main 08b00de: JS and C# both print `0.9200844631272266` at month 1, matches to month 3.

- The C# side is `sim/LongCentury.Dump`: it reads the JS month-0 dump into `State` (sim/LongCentury.Sim), runs `Turn.Month` for each month and writes the same files as `state_dump.mjs` with `State.CoreText()`. `newGame` is not ported yet (its parts belong to the module tickets), so the C# world starts from the JS month 0.
- Output: `matches to month N`, or the first differing month and field in JS key order, JS value first: `month 1, t: 1 vs 0`. A same-values-different-bytes case names the first differing byte (a number or string format bug).
- `--require N` sets how many months must match for exit 0 (default: all). The quick tier runs `--months 3 --require 0` while `Turn.Month` is empty; each module ticket raises it as its part lands.
- Checked 5 Dec 2026: month 0 of seed 7 is byte-identical (sha256 `69727f19…`), and re-writing the JS months 60 and 120 (1,775 and 1,593 numbers in exponent form) gives the same bytes.
- Answer key for the number writer: `sim/LongCentury.Tests/canon-numbers.txt` (3,036 doubles and their JS text, made by `generate-canon-fixture.mjs`).

## One function at a time (GD9a, #773)

`monthTick` runs every module, so a module port cannot match a whole month until every module is ported. The step check compares one function on its own:

```
python3 tools/parity.py --step econMonth --at 12        # seed 7, player SWI by default
node tools/state_dump.mjs 7 13 --step econMonth --at 12 --hashes-only --out DIR   # the JS half only
```

- JS: `state_dump.mjs --step NAME --at M` wraps the month function `NAME` and, on its first call in month M, writes `step-before.json` and `step-after.json` (the **full** state: the save fields plus the SAVE_SKIP caches such as `_popD` and `grainFreight` and every `ext`; only `plist` is left out, it repeats `G.prov`) and `step.json` (name, month, the call's arguments). The wrapper only reads the state: the month hashes are unchanged (test_state_dump.js checks it). Functions declared with `const` cannot be wrapped.
- C#: `LongCentury.Dump --step-from DIR --out DIR2` loads `step-before.json`, runs the port registered under the same name in `Steps.Ported` (sim/LongCentury.Sim/Steps.cs) with the same arguments and writes `step-after.json` with `State.FullText()`. Not registered: exit code 3, reported as "not ported yet".
- parity.py prints `step NAME at month M matches` or the first differing field.
- Limits: state outside `G` (module-level `let` caches in the JS files, for example `_FG`) is not in the dump; a port that needs it rebuilds it, and the ticket says so. One alias exists in `G`: `cabinetReports[].to.incomes` is the same object as `cabinetBase.incomes`; after a load they are two copies.
- First ported step: `roundHouseholdState` (src/turn.js), matching at months 0, 12 and 60 for seed 7; the quick tier checks it at month 12.
- GD9b (#775): `moneyMonth` matches at months 12 (minting branch), 60 (credit cut), 120 and 300; `histYear` at 0, 12 and 120. JS value rules the ports share are in `sim/LongCentury.Sim/Js.cs` (`x||0`, truthiness, `===`, undefined vs null through `JsObject.Get`); data tables through `Tables`.
- GD9c (#776): `freightMonth` (src/freight.js, result in the `grainFreight` cache) matches at months 6, 12, 120, 300 and 600. Map links (`ADJ`, `SEAADJ`, `RAIL_ADJ`) live outside `G` in JS; `World.cs` rebuilds them from the WORLD table with V8's `Math.hypot` algorithm. `War.cs` holds `hostile`, `warSide` and `warOf` from mil.js ahead of GD12.
- GD9d (#777): `investMonth` (econ.js 231-349 and 453-473: project payment and completion, upgrades, factory starts, foreign investment, the player's construction ledger) matches at months 3, 12, 36, 60, 120, 300 and 600 with player SWI, and 240, 303, 450, 610, 900 and 1188 with `--player GBR` (the player's ledger, building completions, foreign mills and upgrades all occur there). The 25 building effects (`BLD[k].up`, build.js) are in `Projects.Up`; `InvestmentTests` checks each against its `$fn` source. `PIPE` and `LVG` are rebuilt at the start of the port as in JS. `JsMath.Pow` is V8's fdlibm `Math.pow` ported bit for bit: .NET `Math.Pow` differs in the last digit for about 7% of cubes (answer key `pow-cases.txt`, made by `generate-pow-fixture.mjs`).
- Data tables: `Data.Load(dir)` (sim/LongCentury.Sim/Data.cs) reads every `data/export` table in engine order with `$ref`, `$set` (`JsSet`), `$map` (`JsMap`), `$num`, `$undef` and `$fn` (`JsFunction`, source kept) decoded as `export_data.mjs` decodes them; shared rows stay one object. `StepTests` encodes them back and compares with the files.

## Rules for port PRs

- The JS hashes never change. A port PR states its parity result from `tools/parity.py` (GD8): the month up to which it matches, or the first differing month and field.
- Where the maths library gives a different last digit (`Math.pow`, `Math.exp`), the port uses one shared helper and the ticket says so (GODOT_PLAN.md §8 rule 5). `Js.Pow` (V8's pow) exists; the answer keys come from Node 22 (V8 12.4), so the reference Node version must not change without regenerating them.

## Land operations (GD12f, #939)

`LandOperationsTests` compares the frozen JavaScript order and the C# order, including route and ETA, then runs the land movement, battle, and siege steps in reference order. It checks the full resulting state, including arrival flags, battle and retreat results, casualties, occupation and the RNG seed. It checks supply hop counts after the same steps. Regenerate the fixture with Node 22 using `node sim/LongCentury.Tests/generate-land-operations-fixture.mjs`.

With the Vite build and .NET 9 SDK, run:

```sh
dotnet test sim/LongCentury.Tests --filter 'FullyQualifiedName~LandOperationsTests|FullyQualifiedName~MilitaryLandTests|FullyQualifiedName~LandBattleTests|FullyQualifiedName~SiegeTests|FullyQualifiedName~CoastalSupplyTests'
for month in 12 60 120; do
  python3 tools/parity.py --seed 7 --step battleTick --at "$month"
  python3 tools/parity.py --seed 7 --step siegeTick --at "$month"
done
python3 tools/parity.py --seed 7 --months 120 --require 0
```

The whole-month comparison first differs at month 1, field `t` (JS 1, C# 0). The C# turn remains a stub. Military monthly integration is tracked in #914.

Expected, not a bug (planner, 12 Dec 2026): the `t` field is the month counter that the JS turn advances in `monthTick`. The C# turn loop does not call `monthTick` until #997 (GD17b) and #998 (GD17c) merge, so `t` stays 0 at month 1. Every whole-month comparison fails at month 1 until then. The isolated step checks above are the ones to trust before that.

## Military monthly phase (GD12, #968)

`Turn.MilitaryPhase` runs rival strength, theatre planning, AI fleet planning, mobilization and recruitment, then the army month. The building action runs after military preparation for each eligible AI country, as in `monthTick`. The full campaign turn calls this phase when GD17 wires the remaining simulation modules.

```sh
dotnet test sim/LongCentury.Tests --filter FullyQualifiedName~MilitaryMonthTests
for month in 12 60 120; do
  for step in thSync thMonth armyMonth; do
    python3 tools/parity.py --seed 7 --step "$step" --at "$month"
  done
done
python3 tools/parity.py --seed 7 --months 120 --require 0
```

The integrated frozen-JS fixtures cover phase order, theatre assignment, movement, battle, blockade, supply, reinforcement, recruitment, leadership, rebel control, and save/resume. The first end-to-end campaign difference remains month 1, `t: 1 vs 0`, while the full C# turn loop is pending in GD17.

## Monthly diplomacy (GD13, #989)

`Diplomacy.Month` follows `diploMonth` from the frozen reference, including ranking, claims and infamy, influence, relations and alliances, colonization, payments, coalitions, guarantees, peace and AI wars. The integrated fixture compares three month snapshots and runs the same sequence across save/resume. The surrounding campaign turn will call this method during GD17.

```sh
dotnet test sim/LongCentury.Tests --filter 'FullyQualifiedName~ClaimsCrises|FullyQualifiedName~Diplomacy|FullyQualifiedName~WarBookkeeping|FullyQualifiedName~WarDeclaration|FullyQualifiedName~MilitaryMonthTests'
for month in 3 12 60 120; do
  python3 tools/parity.py --seed 7 --step diploMonth --at "$month"
done
python3 tools/parity.py --seed 7 --months 120 --require 0
```

The full campaign comparison first differs at month 1, `t: 1 vs 0`, while the C# turn loop remains pending. The isolated monthly comparisons start from the full JavaScript state of the selected month.
