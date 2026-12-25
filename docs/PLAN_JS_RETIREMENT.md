# Plan: retire the JS game, make C# and Godot native

Ledger B446 (owner ask, 21 Dec 2026, issue #1648). Tickets JR1-JR14 = #1634-#1647 (B447-B460). Priority p3, label `after-hardening`: hardening and speed come first (owner, 21 Dec).

## Step 1 verdict: parity (checked 21 Dec 2026 on main ddf6f0e, Node 22, .NET 10 with roll-forward)

- `python3 tools/parity.py --seed 7 --months 1200`: **matches to month 1200** (JS vs C#, player SWI, byte-identical every month, 5 min).
- `dotnet test sim/LongCentury.Tests`: 462 passed, 0 failed.
- Every JS rules module has a C# file in `sim/LongCentury.Sim` (ai, build, campaign, diplo, econ, events, freight, greatwar, history, mil, modern, politics, programmes, regional, society, state, theatre, turn, world, plus new-game start). Godot has the screens (`godot/ui`).
- Not proven by this check: one seed and one player only (other seeds run in parity-nightly), screens and feel (phone tests #738/#763 are the owner's), and speed (2.0x gate was not met on 20 Dec, owned by #1411/#1402).
- Known non-JS items: `evaluateNationActions` is not wired into AI (new feature #1341, not parity).

## Why JS still blocks independence

1. Done (JR4, B450): `data/game/*.json` is edited by hand and no longer generated from JS.
2. C# tests use 24 `generate-*.mjs` fixture generators and `tools/parity.py` needs node and `dist/`.
3. `LongCentury.Dump` starts from a JS month-0 dump; `godot.yml` builds `dist/long-century.html`.
4. JS tiers (quick, full, browser...) and Capacitor/PWA shell still run in CI.
5. 100+ docs, three agent guides and 19 MB of `data/raw` describe or feed the old game.

## Order (nothing breaks; each step leaves main green)

| Phase | Tickets | What |
|---|---|---|
| A. C# owns its checks | JR1 #1634, JR2 #1635, JR3 #1636 | Native hash pins, dependency audit, C# month-0 dump |
| B. C# owns its data | JR4 #1637, JR5 #1638 | `data/export` becomes `data/game`, start file and flags made by C# |
| C. CI | JR6 #1639, JR7 #1640 | `sim.yml` without node; JS parity workflows manual only |
| D. Dead stuff | JR8 #1641, JR9 #1642, JR10 #1643, JR11 #1644 | Data audit then delete, archive stale docs, rewrite agent guides |
| E. Remove JS (owner cards) | JR12 #1645, JR13 #1646, JR14 #1647 | Move to `legacy/` with tag `v0-js-final`, drop parity tools and Capacitor/PWA, delete `legacy/` |

A and B and C and D are reversible and may run in parallel where Files do not overlap (JR1/JR2/JR8/JR10 are file-disjoint). E is not released until the owner says yes on a card; JR12 also needs one phone-tested Godot release candidate (JR13) so the frozen JS build is not the only playable copy.

**Owner decision (21 Dec 2026, card "Yes, move then delete"):** approved. Phase E may run, but only after the hardening and speed gates close (#1438 H5, #1402). Until then JR12-JR14 stay not ready.

## Rules
- JR12-JR14 (#1645-#1647): owner approved 21 Dec; `needs-owner` removed. Release only after the hardening and speed gates (#1438 H5, #1402) close. Not ready until then; no worker claims them early.
- Never delete the JS answer key before JR1 and JR3 pass without node.
- After JR13, `docs/PARITY.md` becomes historical; the native pins are the regression check.
