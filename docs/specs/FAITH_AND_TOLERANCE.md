# Spec: pop groups, faith and the tolerance law (DEM1a #1464, DEM1b #1465, DEM3a-d #1466-#1469, DEM4a-b #1470-#1471)

Status: PROPOSAL for owner approval, 21 Dec 2026. Ledger B434. It adds religion and a new unrest source, so nothing is built until the owner approves the PR.
Owner decisions in force: Q3 "religion in 1.0" (19 Dec), N2 "about 10 faith groups" (20 Dec), rule 1 (same rules for every nation: data rows, no nation tags, tests may not branch on a tag).

## Plain-words design
- A pop group stays "type x culture" as today (12 types). Faith is NOT a third key on every pop group, because that could double the number of pop rows and slow the month (the 2.0x speed gate is still open). Faith is a share table on each province instead.
- Each culture belongs to a culture group (`data/export/CULG.json`, 52 cultures in 17 groups). A table maps each culture group to one main faith and at most one minority faith with a share. At game start every province gets `faith` = faith to share of its people, worked out from its pops. It stays fixed in 1.0 (conversion, missionaries and migration of faith are post-1.0).
- Each nation has a state faith: the faith with the most people across its provinces at game start, stored once as `country.faith`.
- Where a province's faith differs from the state faith, its pops get angrier each month. A tolerance law (four levels) softens that. Nothing here is special to a nation: it is the same formula everywhere.

## Ten faiths
`catholic`, `protestant`, `orthodox`, `sunni`, `shia`, `jewish`, `hindu`, `buddhist`, `eastern` (Confucian, Shinto and folk practice together), `animist`. (Sikh is counted inside `hindu`; the owner may split it later.)

## Table: culture group to faith (data in `Religion.cs`)
| CULG group | main faith | minority faith | minority share |
|---|---|---|---|
| en | protestant | catholic | 0.15 |
| fr | catholic | protestant | 0.05 |
| de | protestant | catholic | 0.45 |
| it | catholic | - | 0 |
| ib | catholic | - | 0 |
| nl | protestant | catholic | 0.40 |
| nd | protestant | - | 0 |
| ru | orthodox | jewish | 0.07 |
| bk | orthodox | sunni | 0.30 |
| tk | sunni | orthodox | 0.05 |
| ar | sunni | shia | 0.10 |
| pe | shia | sunni | 0.15 |
| in | hindu | sunni | 0.20 |
| ja | eastern | buddhist | 0.40 |
| ea | eastern | buddhist | 0.20 |
| sa | buddhist | animist | 0.10 |
| af | animist | sunni | 0.25 |
Main share is `1 - minority share`. These are proposals from general history; they are data and can be retuned without a code change.

## Rules
- Mix of a province = for each pop group, `n x main share` to the main faith and `n x minority share` to the minority, summed, then divided by the province population. Shares sum to 1 (test: within 1e-9). A province with no people has an empty mix.
- State faith = faith with the largest summed people over the nation's provinces at game start; ties go to the faith earlier in the list above.
- Mismatch of a province = `1 - mix[state faith]` (0 to 1).
- Tolerance law level `L` (0 to 3): 0 State faith only, 1 Tolerated, 2 Equal rights, 3 Secular. Default by government id (data in `ToleranceLaw.cs`): `abs` 0, `const` 1, `fasc` 0, `dem` 2, `pres` 2, `prol` 3. A stored `country.tol` overrides the default when present. In 1.0 no screen changes it (a later bill or decision can; owner choice below).
- Monthly unrest: for every province of a nation, every pop's `mil` rises by `0.03 x mismatch x (1 - 0.25 x L)`, kept inside 0 to 10 with `Helpers.Clamp`. Example: a province with 60% foreign faith under level 0 gains 0.018 militancy a month, about 0.2 a year; at level 3 it gains a quarter of that. Existing `Society.Month` drags militancy back down, so this is a pressure, not a runaway (tuning later, no owner approval needed).

## Ticket plan (file-disjoint, in order)
Test command for every C# ticket: `dotnet test sim/LongCentury.Tests --filter "FullyQualifiedName~<Class>"`. `data/export` is generated and is never hand-edited. `Society.cs` is 593 lines, so it only shrinks.
| ticket | files | needs | seed 7 |
|---|---|---|---|
| DEM1a #1464 | `sim/LongCentury.Sim/PopGroups.cs` (new), `sim/LongCentury.Tests/PopGroupsTests.cs` (new) | none | unchanged |
| DEM1b #1465 | `sim/LongCentury.Sim/Society.cs` | DEM1a | unchanged |
| DEM3a #1466 | `sim/LongCentury.Sim/Religion.cs` (new), `sim/LongCentury.Tests/ReligionTests.cs` (new), `sim/LongCentury.Sim/NewGameStart.cs` (one call at the end of `Start`) | DEM1b | changes (new `faith` fields) |
| DEM3b #1467 | `sim/LongCentury.Sim/ReligionUnrest.cs` (new), `sim/LongCentury.Tests/ReligionUnrestTests.cs` (new), `sim/LongCentury.Sim/Turn.cs` (one call after `Research.Month(state);`) | DEM3a | changes |
| DEM3c #1468 | `godot/ui/province_sheet.gd`, `godot/ui/strings.csv`, `godot/tests/province_sheet_test.gd` | DEM3a | no |
| DEM3d #1469 | `sim/LongCentury.Sim/Save.cs`, `sim/LongCentury.Tests/SaveTests.cs` | DEM3a | no |
| DEM4a #1470 | `sim/LongCentury.Sim/ToleranceLaw.cs` (new), `sim/LongCentury.Tests/ToleranceLawTests.cs` (new) | none | unchanged |
| DEM4b #1471 | `sim/LongCentury.Sim/ReligionUnrest.cs`, `sim/LongCentury.Tests/ReligionUnrestTests.cs` | DEM3b, DEM4a | changes |

### DEM1a (PopGroups.cs)
`public sealed record PopGroup(string Type, string Culture, double Size)`; `PopGroups.Of(JsObject province)` returns the groups in stored order (reads `pops`, fields `t`, `c`, `n`); `PopGroups.Count(province)`; `PopGroups.Total(province)` = sum of `n`; `PopGroups.ByType(province)` = type to summed `n`. Test (hand-built province like `SocietyTests.PromotionCarries...`): three groups (two types, one repeated type in two cultures) give Count 3, the right Total, ByType with two keys; an empty `pops` gives 0. No state is read or written.
### DEM1b (Society.cs)
Replace the private `Pops` enumerator and `PopCounts`/`CountType` bodies so they call `PopGroups` where it gives the same numbers. Net line count of `Society.cs` must not rise. Acceptance: `SocietyTests` pass unchanged; seed-7 month-1200 hash before and after is identical (state both in the PR).
### DEM3a (Religion.cs)
`Religion.Faiths` (the ten ids, in the order above); `Religion.Rows` (the 17-row table); `Religion.Mix(JsObject province)` as in Rules; `Religion.StateFaith(State state, JsObject country)`; `Religion.Assign(State state)` writes `province.faith` (JsObject faith to share, 0 to 1) for every province and `country.faith` (string) for every alive nation, called once from the end of `NewGameStart.Start`. Culture to group comes from `Tables.Get("CULG")`; a culture missing from CULG throws `InvalidDataException` (test it); there is no silent default. Tests: every one of the 17 groups present in CULG has a row; shares sum to 1; mix of a hand-built province; state faith tie-break; `Assign` on a seed-7 new game gives every province with people a mix summing to 1.
### DEM3b (ReligionUnrest.cs)
`ReligionUnrest.Month(State state)` applies the monthly rule to every alive nation's provinces, level 0 until DEM4b. Tests: no change when mismatch 0; a province with mismatch 1 raises `mil` by 0.03; `mil` never exceeds 10; deterministic (no `Helpers.Rng` draw).
### DEM3c (province sheet row)
In `_people_rows()` or a new `_faith_rows()`, show the faith mix from `_province.get("faiths", {})` (faith id to share 0 to 1), largest first, at most 3 rows, as `tr("UI_FAITH_<ID>") + " " + percent`. New strings in `strings.csv`: `UI_PROV_FAITH` "Faith" and ten `UI_FAITH_<ID>` names. The row is hidden when `faiths` is missing or empty (the C# view does not supply it yet; a later view ticket adds `faiths` to the province summary and `docs/GODOT_VIEW_CONTRACT.md`). Test command: `godot --headless --path godot --script res://tests/province_sheet_test.gd` (CI does not run it unless `godot.yml` is in Files; say so in the PR). Layout check at 915x412 and 640x360.
### DEM3d (save format)
`Save.FormatVersion` 1 to 2; the load error text says "v2"; a version-1 save is rejected (no old-save compatibility, owner rule B122). Tests: round trip keeps `province.faith` and `country.faith`; a hand-written format-1 header is rejected with the legacy message.
### DEM4a (ToleranceLaw.cs)
`ToleranceLaw.Names` (four level ids `state`, `tolerated`, `equal`, `secular`), `ToleranceLaw.Level(JsObject country)` = `country.tol` when present else the government default. Tests: default for each of the six `GOVS` ids; override wins; level always 0 to 3 (a stored 7 clamps to 3).
### DEM4b (effect)
`ReligionUnrest.Month` uses `ToleranceLaw.Level` in the factor. Tests pin the numbers: mismatch 1, level 0 gives +0.03, level 3 gives +0.0075 (to 1e-9).

## Owner choices (pros and cons)
- Faith as a province table (proposed). Pro: no extra pop rows, so the month stays fast and saves stay small. Con: a Sunni minority is not tied to a pop type (landlords versus labourers), so the picture is coarser.
- Ten faiths with Sikh inside Hindu. Pro: matches the "about 10" card. Con: Punjab loses its own identity; one more row later fixes it.
- Tolerance law not among the six bill laws and not changeable in 1.0 screens. Pro: keeps the owner's six-law list intact. Con: a player cannot lower religious unrest by law until a later ticket; the owner may swap it in for one of the six (one table row).
- Unrest effect is small (0.03 a month). Pro: safe for balance. Con: players may barely notice faith until a later pass raises it.
