# Spec: technology prerequisites (RES2a to RES2d)

Status: PROPOSAL for owner approval, 21 Dec 2026. Ledger B432. It changes how the game plays (some techs become locked until a parent is known), so nothing here is built until the owner approves the PR.
Owner decision in force: Q6 (19 Dec 2026) "tech prerequisites yes". Same rules for every nation (rule 1): the table is data, no nation tags.

## What changes in play (plain words)
- Today any tech whose year is at most 4 years ahead can be researched in any order. After this, a tech needs its parent tech(s) first. Each field becomes one main road, with a few crossings between fields (for example Ironclads need Steam engines, Tanks need Internal combustion).
- Costs do NOT change. Cost is already `c x (1 + 0.25 x years ahead) x status`, with base `c = 400 + 28 x (year - 1836)` for all 69 techs (checked). The column below is for reference only.
- Techs a nation already owns at the start are kept as they are (no parent check on owned techs). Only new research is checked.
- The AI obeys the same rule (its pick and queue go through the same check), so the seed-7 state hash changes by design.

## Where the table lives and why
`data/export/TECHS.json` is generated from the frozen JS game and must not be hand-edited. The prerequisites are new data, so they go in C#, one file per field so five tickets never touch the same file:
`sim/LongCentury.Sim/TechPrereqs<Field>.cs`, each a `internal static partial class TechPrereqs` holding `internal static readonly (string Id, string[] Pre)[] <Field>` with one row per tech that has parents (roots are left out). `Techs.cs` is not edited. RES2c adds `TechPrereqs.cs` (lookup `Of(id)` joining the five arrays) and wires `Research.Ready` (which already reads a `pre` list, empty today).

## Test each field ticket adds
New file `sim/LongCentury.Tests/TechPrereqs<Field>Tests.cs` (one per field, so no clashes). It checks: every Id is a TECHS row of that field; every parent id exists; parent year <= own year; no tech lists itself; roots (no parents) are exactly the ones marked `-` below.
Command: `dotnet test sim/LongCentury.Tests --filter "FullyQualifiedName~TechPrereqs<Field>"`.

## Tables (id | name | year | base cost | parents)
Roots are marked `-`. Counts: army 15, navy 11, commerce 13, culture 13, industry 17 (total 69).


### Army field, ticket RES2a #1448 (B337), file `TechPrereqsArmy.cs`, array `Army`

| id | name | year | cost | parents |
|---|---|---|---|---|
| mil_drill | Post-Napoleonic drill | 1836 | 400 | - |
| army_mass | Mass conscription | 1836 | 400 | - |
| percussion | Percussion caps | 1845 | 652 | mil_drill |
| mil_eng | Military engineering | 1850 | 792 | percussion |
| staff | General staff | 1855 | 932 | mil_eng |
| rifled | Rifled muskets | 1860 | 1072 | staff |
| breech | Breech-loading rifles | 1870 | 1352 | rifled |
| rail_mil | Railway mobilization | 1875 | 1492 | breech, rail2 |
| mg | Machine guns | 1885 | 1772 | rail_mil, bessemer |
| smokeless | Smokeless powder | 1892 | 1968 | mg |
| howitzer | Quick-firing artillery | 1900 | 2192 | smokeless |
| trench | Trench warfare | 1910 | 2472 | howitzer |
| infiltration | Infiltration tactics | 1917 | 2668 | trench |
| tank | Tanks | 1917 | 2668 | trench, combust |
| mech | Mechanized warfare | 1930 | 3032 | infiltration, tank |

### Navy field, ticket RES2b1 #1449 (B338), file `TechPrereqsNavy.cs`, array `Navy`

| id | name | year | cost | parents |
|---|---|---|---|---|
| clipper | Clipper design | 1836 | 400 | - |
| steamer | Steam transports | 1845 | 652 | clipper, steam_eng |
| shell | Explosive shells | 1850 | 792 | steamer |
| ironclad | Ironclads | 1858 | 1016 | shell, steam_eng |
| turret | Rotating turrets | 1870 | 1352 | ironclad |
| cruiser | Steel cruisers | 1880 | 1632 | turret, bessemer |
| torpedo | Torpedoes | 1890 | 1912 | cruiser |
| dread | Dreadnoughts | 1906 | 2360 | torpedo, turret |
| radio | Wireless | 1912 | 2528 | dread, telegraph |
| plane | Military aviation | 1914 | 2584 | radio, combust |
| carrier | Naval aviation | 1925 | 2892 | plane |

### Commerce field, ticket RES2b2 #1450 (B339), file `TechPrereqsCommerce.cs`, array `Commerce`

| id | name | year | cost | parents |
|---|---|---|---|---|
| banking | Private banking | 1836 | 400 | - |
| mercantile | Mercantilism | 1836 | 400 | - |
| exchange | Stock exchanges | 1845 | 652 | banking |
| telegraph | The telegraph | 1846 | 680 | exchange |
| joint | Joint-stock companies | 1850 | 792 | telegraph |
| central | Central banking | 1860 | 1072 | joint, banking |
| colonial | Colonial administration | 1860 | 1072 | joint, steamer |
| freight | Railway freight | 1870 | 1352 | central, rail2 |
| stats | National statistics | 1880 | 1632 | freight, telegraph |
| limited | Limited liability | 1885 | 1772 | stats, joint |
| telephone | The telephone | 1890 | 1912 | limited, telegraph |
| assembly | Mass marketing | 1913 | 2556 | telephone, assembly_line |
| keynes | Economic management | 1930 | 3032 | assembly |

### Culture field, ticket RES2b3 #1451 (B340), file `TechPrereqsCulture.cs`, array `Culture`

| id | name | year | cost | parents |
|---|---|---|---|---|
| romantic | Romanticism | 1836 | 400 | - |
| ideal | Idealism | 1840 | 512 | romantic |
| empiric | Empiricism | 1850 | 792 | ideal |
| vaccin | Vaccination | 1850 | 792 | ideal, empiric |
| realism | Realism | 1860 | 1072 | empiric |
| darwin | Natural selection | 1865 | 1212 | realism |
| antisep | Antisepsis | 1870 | 1352 | darwin |
| mass_school | Mass education | 1875 | 1492 | antisep, telegraph |
| sociology | Social science | 1885 | 1772 | mass_school |
| germ | Germ theory | 1890 | 1912 | sociology, antisep |
| modernism | Modernism | 1905 | 2332 | germ |
| psych | Psychology | 1915 | 2612 | modernism |
| antibio | Antibiotics | 1928 | 2976 | psych, germ |

### Industry field, ticket RES2b4 #1452 (B341), file `TechPrereqsIndustry.cs`, array `Industry`

| id | name | year | cost | parents |
|---|---|---|---|---|
| water | Water-powered mills | 1836 | 400 | - |
| mech_spin | Mechanized spinning | 1836 | 400 | - |
| rail1 | Early railways | 1840 | 512 | water |
| steam_eng | Steam engines | 1845 | 652 | rail1 |
| canning | Canning | 1845 | 652 | rail1 |
| bessemer | The Bessemer process | 1856 | 960 | steam_eng |
| rail2 | Iron railways | 1860 | 1072 | bessemer |
| mech_farm | Mechanized farming | 1860 | 1072 | bessemer |
| refine | Oil refining | 1870 | 1352 | rail2, steam_eng |
| dynamo | The dynamo | 1880 | 1632 | steam_eng |
| rail3 | Steel railways | 1880 | 1632 | rail2 |
| chem | Chemical fertilizer | 1890 | 1912 | mech_farm, bessemer |
| combust | Internal combustion | 1895 | 2052 | chem, refine |
| electrify | Electrification | 1905 | 2332 | combust, dynamo |
| assembly_line | The assembly line | 1913 | 2556 | electrify |
| tractor | Tractors | 1920 | 2752 | chem, combust |
| synth | Synthetics | 1930 | 3032 | chem, electrify |

## Cross-field links (all in the tables above)
Steam engines to Steam transports and Ironclads; Iron railways to Railway mobilization and Railway freight; Bessemer to Machine guns, Steel cruisers and Chemical fertilizer; Internal combustion to Tanks, Military aviation and Tractors; Telegraph to Wireless, Telephone, National statistics and Mass education; Dynamo to Electrification; Assembly line to Mass marketing; Germ theory to Antibiotics.
Cross links point only at techs of the same year or earlier. The tables have no cycles (checked by script).

## Tickets after approval
- RES2a #1448 army, RES2b1 #1449 navy, RES2b2 #1450 commerce, RES2b3 #1451 culture, RES2b4 #1452 industry: independent, can run in parallel (file-disjoint; the old chain "Needs RES2a" is dropped).
- RES2c #1453 (Research.cs and TechPrereqs.cs): needs all five. Seed 7: changes (AI research order).
- RES2d #1454 (locked row in the research screen): needs RES2c.

## Options the owner can pick instead (pros and cons)
- Proposed: one road per field plus crossings. Pro: simple to read, strong history feel, easy to test. Con: a nation cannot skip ahead inside a field.
- Looser: only the cross-field links, no same-field chain. Pro: more freedom. Con: weak "no tech before its parent" and most of the feel is lost.
- Stricter: add a second parent to every tech. Pro: tighter history. Con: more locked rows, harder to balance, slower research for small nations.
