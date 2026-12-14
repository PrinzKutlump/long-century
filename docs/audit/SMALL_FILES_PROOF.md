# Small JS files: counterparts in C# (GD44, #1349, ledger B280)

Read-only proof for the 15 names the port sweep listed for `econ.js` (2), `turn.js` (2),
`freight.js` (1), `greatwar.js` (5), `history.js` (1), `regional.js` (1), `defs.js` (1) and
`flags.js` (2) (H1.1 in [PORT_AUDIT_INVENTORY.md](PORT_AUDIT_INVENTORY.md) §3). Each JS body was read
with `python3 tools/fn.py <name> <file>`; the C# line is the method that implements the same rules.
No code change and no new tickets in this PR.

Verdicts: **Ported** (a C# method with the same rules), **Ported inlined** (the rules live inside a
larger C# method), **Gap** (no counterpart), **Dropped on purpose**.

| JS (line) | Verdict | C# counterpart | Reason |
|---|---|---|---|
| `queuePid` (`econ.js:263`) | Ported inlined | `Buildings.BqMonth` (`sim/LongCentury.Sim/Buildings.cs:179`) | Promotes the entry with the same `tag + "/" + id` project id. |
| `queueEnd` (`econ.js:275`) | Ported inlined | `Buildings.BqMonth` (`Buildings.cs:190`), `Commands.EditQueue` (`Commands.cs:172`) | The drop and the removal are the same; the returned ledger record is discarded by both JS callers (`build.js:68`, `turn.js:131`). |
| `commandFunds` (`turn.js:101`) | Ported inlined | `Commands.Build` (`Commands.cs:125-130`) | Same first-month bill: `min(left, monthly order)` x `bp` for rail, factory and building. |
| `researchOrder` (`turn.js:183`) | Ported | `Research.Order` (`Research.cs:75`) | Start, add, remove and move with the same refusals, chain check and five-study cap. |
| `freightEdgeId` (`freight.js:7`) | Ported | `Freight.EdgeId` (`Freight.cs:43`) | The two province ids joined by a bar, in ordinal (code-unit) order. |
| `julyTies` (`greatwar.js:3`) | Ported | `GreatWar.Ties` (`GreatWar.cs:330`) | Ally 4, guarantee 5, sphere/overlord 3, plus one for a hostile enemy; same refusals. |
| `julyAlignment` (`greatwar.js:18`) | Ported | `GreatWar.Alignment` (`GreatWar.cs:353`) | Null on a tie, else the stronger side and its weight. |
| `julyJoin` (`greatwar.js:23`) | Ported | `GreatWar.Join` (`GreatWar.cs:362`) | Re-checks alignment and the answer, joins, records `joined`, resets wear and messages. |
| `startJulyWar` (`greatwar.js:33`) | Ported | `GreatWar.StartOutbreak` (`GreatWar.cs:50`) | Same `humble`/SER/historical/managed war and the same `july` block. |
| `chooseJulyCard` (`greatwar.js:93`) | Ported | `GreatWar.ChooseCard` (`GreatWar.cs:390`) | Conference, join/neutral/continue/exit/armistice; registered as `Events.JulyCard` (`:19`). |
| `decisionTaken` (`history.js:64`) | Ported inlined | `History.DecisionsTaken` (`History.cs:398`); `Buildings.Decided` (`Buildings.cs:899`) | Same `decDone[tag]` list and id test; the list helper plus an inline `Contains`. |
| `rememberRegional` (`regional.js:15`) | Ported | `Regional.RememberChoice` (`Regional.cs:575`) | Creates `G.regionalChoices` when missing and stores the key/value. |
| `tNm` (`defs.js:178`) | Ported inlined | `Research.DisplayName` (`Research.cs:203`); also `Buildings.cs:921`, `TheatreEvaluation.cs:299` | Same `^The ` test and `the ` + `slice(4)` in the three places that need it. |
| `flagSVG` (`flags.js:14`) | Gap | None | No C# or GDScript generator. The 78 SVGs in `godot/art/flags` (GODOT_PARITY B3) are never loaded: `godot/ui/nation_sheet.gd` builds no flag texture and `godot/ui/shell.gd` never loads `res://art/flags`. There is no `assets/flags` folder. |
| `flagOf` (`flags.js:30`) | Gap | None | Same, including the `c.formed` fallback (formed nations such as Germany). The nation sheet is the natural caller but resolves neither `formed` nor the tag to an SVG. |

## Counts

- Ported: **8**
- Ported inlined: **5** (`queuePid`, `queueEnd`, `commandFunds`, `decisionTaken`, `tNm`)
- Gap: **2** (`flagSVG`, `flagOf`)
- Dropped on purpose: **0**

## Proposed tickets for the Gap rows

This PR files no tickets. Proposed, one for both flag rows:

- **GD46: wire the 78 flag SVGs into the Godot nation sheet and top bar, including formed nations.**
  Load `godot/art/flags/<tag>.svg` (and the `formed` tag when set) in `nation_sheet.gd`, and show the
  same flag in the shell's nation header.

## How checked

`python3 tools/fn.py <name> <file>` for each JS body and `rg -n` in `sim/LongCentury.Sim` and
`godot/` for the C# and GDScript counterparts. Flag wiring was checked with
`rg -ni "flag" godot --glob '*.gd'` (only `size_flags_*` matches) and by listing
`godot/art/flags` (78 `.svg` files). Line numbers are from this tree. No `src/` file was changed.
