# Decision: split Buildings.cs and correct the nation-tag sites (H3d2 #1430, H3d3 #1431)

Status: planner decision, 21 Dec 2026, ledger B432. No gameplay change, so no owner approval is needed; seed-7 hash must stay the same.

## What the checks found (21 Dec 2026, main b3f98ba)
1. `Buildings.cs` is 925 lines, over the 600-line cap. `Society.cs` is 593 lines (under the cap); `Money.cs` 261, `Investment.cs` 381, `Economy.cs` 447.
2. The pattern `"[A-Z]{3}"` used to size the tickets (64 and 63 sites) mostly matches things that are not nation tags: province ids (SYD, TOR, CAI, ...), pop-type codes (CRA, BUR = bureaucrat, LAB, FAR, ...), ideology codes (REA, CON, ...) and table names (BLD, PTK). Checked against the 62 nation tags of `data/export/WORLD.json`, the real nation-tag sites are:
   - `Buildings.cs:538` `SuezPowers = { "GBR", "FRA" }`
   - `Money.cs:50` `"USA"` in `CreditInvestmentFactor` (a JS copy; the tag test stays valid as data, see below)
   - `Buildings.cs:737` `"YEM"` is a province id in `AddLane` (not a nation) and `Society.cs` `BUR` is the bureaucrat pop type (not Burma): leave both.
   `Investment.cs` and `Economy.cs` have none. Replacing pop-type or province codes with "nation data" would be wrong.

## Decision
- H3d2 #1430 becomes two steps in one branch: (a) a pure move that splits `Buildings.cs` into three files of one `public static partial class Buildings`; (b) the two tag fixes.
  - `Buildings.cs`: lines 1 to 497 (about 500 lines): building orders, costs, AI building.
  - `BuildingsGreatWorks.cs` (new): from the `GwState` doc comment (line 499) to the end of `GwFx` (line 824), plus the `SuezPowers` field (about 330 lines).
  - `BuildingsFactories.cs` (new): `FactoryCan` and the helpers after it, lines 825 to 925 (about 100 lines). Private helpers used by more than one part become `internal`.
  - Step (a) changes only `partial` and file placement; the seed-7 hash and `BuildingsTests` stay the same.
- H3d3 #1431 shrinks to the Money.cs tag and a check that Society.cs, Investment.cs, Economy.cs hold no nation tag. `Society.cs` is not split (593 lines, nothing to add).
- Reading a tag from nation data follows H3a (`Campaign.cs`, PR #1601): look up the tag by nation name in `Tables.Get("WORLD")["nats"]` (rows have `n` and `tag`). Names: "United Kingdom", "France", "United States". Each file keeps its own six-line lookup now; H3e #1432 merges the copies.
- Acceptance replaces the grep count: `grep -nE '"(GBR|FRA|USA)"' sim/LongCentury.Sim/Buildings*.cs sim/LongCentury.Sim/Money.cs` prints only comments, and every `.cs` file under `sim/LongCentury.Sim` touched is at most 600 lines.
