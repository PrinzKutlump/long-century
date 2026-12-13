# Theatre proof: src/theatre.js names against C# (GD39, #1344, ledger B275)

Read-only audit for H1.1 (`docs/audit/PORT_AUDIT_INVENTORY.md` section 3). The port sweep matched the 38 names in
`src/theatre.js` by script only. This pass read each JS body with `python3 tools/fn.py <name>` and searched C# for the
counterpart, then read the C# side where the name differs. No code change; no tickets filed.

Verdicts: **Ported 38** (of which 11 inlined in a larger C# method), **Gap 0**, **Dropped on purpose 0**.
The four names the ticket names as naval (`navFleets`, `navSync`, `navSplit`, `navDest`) and the two naval helpers
next to them (`nsGet`, `homeOf`) are ported but tested post-1.0 (#1013), not gaps.

| JS (line) | Verdict | C# counterpart | Reason |
|---|---|---|---|
| `thTypeOf` (8) | Ported | `Theatre.BrigadeKind` (`Theatre.cs:45`) | same three-way brigade kind |
| `thBrig` (13) | Ported | `Theatre.BrigadeCounts` (`Theatre.cs:52`) | counts per kind for a theatre |
| `thHub` (15) | Ported | `Theatre.Hub` (`Theatre.cs:67`) | best controlled province of the region |
| `thList` (17) | Ported | `Theatre.ListRegions` (`Theatre.cs:86`) | regions with holdings or armies |
| `thFoes` (19) | Ported | `Theatre.Foes` (`Theatre.cs:92`) | nations at war with the player |
| `thFronts` (20) | Ported | `Theatre.Fronts` (`Theatre.cs:107`) | enemy regions touching ours |
| `thObjs` (23) | Ported | `Theatre.Objectives` (`TheatreTransfers.cs:21`) | legal objectives per stance |
| `thLand` (29) | Ported | `Theatre.LandingPort` (`TheatreTransfers.cs:68`) | coastal enemy province to land on |
| `thEta` (30) | Ported | `Theatre.TransferEta` (`TheatreTransfers.cs:86`) | months along a route |
| `thCtx` (46) | Ported | `Theatre.BuildContext` (`TheatreOrders.cs:43`) | armies, enemies, loads and fronts |
| `thWorth` (54) | Ported | `Theatre.TargetWorth` (`TheatreOrders.cs:109`) | value of a target for a stance |
| `grpOf` (64) | Ported, inlined | grouped strength in `TheatreOrders.cs:109,180` | idle friendly armies near a target |
| `hash01` (87) | Ported | `Theatre.FrontHash` (`TheatreEvaluation.cs:110`) | deterministic FNV hash |
| `thZero` (88) | Ported, inlined | `FrontForce` default (`TheatreEvaluation.cs:8-14`) | empty force record |
| `thWhy` (92) | Ported | `BattleExplanation` (`MilitaryBattleFeedback.cs:110`) | plain reason for a battle result |
| `thNoteTake` (107) | Ported | `NoteLandBattle` (`MilitaryBattleFeedback.cs:27`) | records the province taken or lost |
| `newF` (111) | Ported, inlined | `FrontForce` (`TheatreEvaluation.cs:8-14`) | force record constructor |
| `addF` (112) | Ported, inlined | `SummarizeForce` (`TheatreEvaluation.cs:78`) | adds an army to the force |
| `finF` (113) | Ported, inlined | `SummarizeForce` (`TheatreEvaluation.cs:78`) | final averages and general |
| `thMine` (114) | Ported, inlined | own force in `Evaluate` (`TheatreEvaluation.cs:36-58`) | cached own force per region |
| `thTheirs` (115) | Ported, inlined | enemy force in `Evaluate` (`TheatreEvaluation.cs:27`) | cached enemy force per region |
| `thFog` (117) | Ported | `FrontForce.Fog` (`TheatreEvaluation.cs:12`) | uncertainty from cavalry share |
| `thTerrP` (118) | Ported, inlined | `FrontTerrain` (`TheatreEvaluation.cs:120`) | terrain defense plus half the fort |
| `thTerrAt` (119) | Ported | `FrontTerrain` (`TheatreEvaluation.cs:120`) | average terrain of the positions |
| `thTerrOwn` (120) | Ported, inlined | own terrain in `Evaluate` (`TheatreEvaluation.cs:56`) | own terrain average, cached |
| `thVal` (121) | Ported | `FrontProvinceValue` (`TheatreEvaluation.cs:136`) | worth of one ground province |
| `thCalc` (123) | Ported | `Evaluate` (`TheatreEvaluation.cs:149`) | odds, losses and fog for a fight |
| `defAll` (134) | Ported, inlined | `Defend` (`TheatreEvaluation.cs:184`) | best defensive posture |
| `thN1` (146) | Ported, inlined | number rounding (`TheatreEvaluation.cs:287`) | one-decimal display number |
| `thGens` (154) | Ported | `AssignTheatreLeaders` (`TheatreOrders.cs:142`) | generals to the biggest armies |
| `thRun` (168) | Ported | `RunLandOrders` (`TheatreOrders.cs:125`) | monthly land orders |
| `nsGet` (174) | Ported, post-1.0 (#1013) | `GetStation` (`TheatreNavalStations.cs:25`) | sea station record |
| `navFleets` (175) | Ported, post-1.0 (#1013) | `NavalFleets` (`TheatreNavalStations.cs:43`) | warship fleets of a nation |
| `navSync` (176) | Ported, post-1.0 (#1013) | `SyncFleets` (`TheatreNavalStations.cs:46`) | keeps fleets in a sea region |
| `navSplit` (177) | Ported, post-1.0 (#1013) | `SplitFleets` (`TheatreNavalStations.cs:57`) | splits warships from transports |
| `navDest` (179) | Ported, post-1.0 (#1013) | `NavalDestination` (`TheatreNavalStations.cs:95`) | sea region to sail to |
| `homeOf` (201) | Ported, post-1.0 (#1013) | `NavalBase` (`TheatreNavalStations.cs:73`) | best base for a fleet |
| `thRecruitTo` (226) | Ported | `DispatchRecruit` (`TheatreTransfers.cs:206`) | sends a new brigade to its theatre |

## How checked

- `python3 tools/fn.py <name>` for each of the 38 names gave the JS body and line above.
- `grep` over `sim/LongCentury.Sim/Theatre*.cs`, `MilitaryBattleFeedback.cs` and `Military*.cs` found each counterpart;
  where the C# name differs (`thTypeOf` to `BrigadeKind`) the C# body was read to confirm the same job.
- Naval names map to `TheatreNavalStations.cs` and stay post-1.0 (#1013); none is marked a gap.

## Not checked

- Behaviour equality of each pair: this document proves a counterpart exists and does the same named job, not a field-by-
  field lockstep diff. The 1200-month parity run is the behavioural check.
- The inventory's counts are not edited here (the ticket's Files line is this new document only); the follow-up that
  updates section 3 should mark the `theatre.js` row checked and move 38 names from "not checked" to Ported.
