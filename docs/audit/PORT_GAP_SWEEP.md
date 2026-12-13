# Port gap sweep (13 Dec 2026, read-only, owner ask via coordinator)

Method: names matched by script over `src/*.js` and `sim/LongCentury.Sim`, then concept-level reads of the C# counterparts. Behaviour equality is not proven here; the parity audit (#762, #1075) owns that.

## Real gaps (tickets filed)
| Area | Gap | JS or Godot location | Ticket |
|---|---|---|---|
| Diplomacy | Five stances disabled in the Godot sheet although C# orders are merged | `godot/ui/diplomacy_sheet.gd:84-86` | B270, #1329 |
| Diplomacy | `CampaignView` has no `diplomacy` block (casus belli, facts) | `src/diplo.js:179,282`; `sim/LongCentury.Sim/CampaignView.cs` | B271, #1330 |

Already ticketed, still open: new game from C# (#1292, #1322), colonisation (#917), save slots caller (#1280, in progress).

## Checked and found ported at concept level (not proven equal)
- `pickTech`, `techAvail` (`src/society.js:89-90`): `Research.Pick` and `Research.Available` (`sim/LongCentury.Sim/Research.cs:56,138`).
- `thWorth` (`src/theatre.js`): `TheatreEvaluation.cs` front values.
- `findPath` (`src/mil.js`): `MilitaryLand.FindMovementPath` (`MilitaryLand.cs:24`).
- `tzOdds` and Tanzimat programme: `Programmes.cs`, edict in `History.cs`.
- `projProgress`, build costs: `Buildings.cs:102`, `Projects.cs`.
- Migration, ideology, shifts: `Society.cs` (`Migrate`, `Ideology`, `Shift`).

## Dead code (no caller in JS or C#)
- `Events.Ev` (`sim/LongCentury.Sim/Events.cs:503`): no caller in `src/` and no caller in `sim/`. Candidate for deletion; no ticket.

## Needs owner decision (no ticket)
- `evaluateNationActions` (`src/ai.js:21`): no JS caller; no C# match. The hardening plan cites it as the game-theory evaluator. Port or delete.

## Intentionally left out
- Naval units and fleet movement in `theatre.js` (`navFleets`, `navSync`, `navSplit`, `navDest`): post-1.0, #1013.
- Map tilt: post-1.0, #648.
- JS-only UI (`src/ui*.js`, audio, music, motion, opening, day, moments).
- Paused JS tickets (`paused:js`), Figma tickets, phone tests (#738, #763), 415-province shapes (#862, after the port).

## Not checked
- About 90 of 168 unmatched names: most of `mil.js`, `theatre.js`, `society.js`, `build.js`, `prog_tanzimat.js` and `programmes.js` have concept matches only.
- Godot screen detail beyond the diplomacy sheet.
