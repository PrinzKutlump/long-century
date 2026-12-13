# GD40: `mil.js` counterparts in C#

Read-only proof for the 26 names the port sweep listed for `src/mil.js` (H1.1 in
[PORT_AUDIT_INVENTORY.md](PORT_AUDIT_INVENTORY.md) §3). Each JS body was read with
`python3 tools/fn.py <name> mil.js`; the C# line is the method that implements the same rules.
No code change in this PR.

Verdicts: **Ported** (a C# method with the same rules), **Ported, inlined** (the rules live inside a
larger C# method), **Gap** (no counterpart), **Dropped on purpose**.

| JS (line) | Verdict | C# counterpart | Reason |
|---|---|---|---|
| `uStat` (9) | Ported | `MilitaryBattle.BattleUnitStat` (`MilitaryBattle.cs:133`) | Same land/naval base, tech and `modUnitX` modifiers (the modifier is inlined). |
| `portCaps` (36) | Ported | `Military.PortCapacity` (`Military.cs:341`) | Counts idle fleets' unit capacity and subtracts transports in the port; `skip` is kept. |
| `depPort` (37) | Ported | `MilitaryTransport.DeparturePort` (`MilitaryTransport.cs:61`) | The first path province not land-adjacent to the start. |
| `supLim` (48) | Ported | `Military.SupplyLimit` (`Military.cs:370`) | Terrain `sup`, rail, fort and depot, the same formula. |
| `seaOpen` (51) | Ported | `MilitaryLand.CoastalSupplyOpen` (`MilitaryLand.cs:273`) | Friendly vs hostile naval power, `foe <= mine*2.5+10`. |
| `supplyLine` (53) | Ported | `MilitaryLand.LandSupplyHops` (`MilitaryLand.cs:234`) | BFS over land to a friendly controller, else a coast hop plus three; cached per snapshot. |
| `findPath` (58) | Ported | `MilitaryLand.FindMovementPath` (`MilitaryLand.cs:24`) | Same Dijkstra edges: land time with rail and overcrowding, sea lanes with capacity and faction checks. |
| `genFx` (83) | Ported | `MilitaryBattle.BattleGeneral` (`MilitaryBattle.cs:103`) | The largest army's general gives `1+.08*atk/def`. |
| `leadTag` (84) | Ported, inlined | `MilitaryLand.LandArmyTag` (`MilitaryLand.cs:173`) + `MilitaryBattle.LargestBattleArmy` (`MilitaryBattle.cs:15`) | Callers use `LandArmyTag(LargestBattleArmy(arr))`, e.g. `MilitaryBattle.cs:250`. |
| `seaFight` (87) | Ported | `MilitarySeaCombat.ResolveSeaBattle` (`MilitarySeaCombat.cs:10`) | Six rounds, front/back fire, `rng` damage roll and the same settle call. |
| `landFight` (96) | Ported | `MilitaryBattle.ResolveLandBattle` (`MilitaryBattle.cs:201`) | Three rounds, frontage, terrain, generals, breakout and pursuit. |
| `casualty2` (119) | Ported | `MilitaryBattle.ApplyBattleCasualties` (`MilitaryBattle.cs:316`) | Splits men by brigade share and calls the casualty rule per tag. |
| `avgOrg` (128) | Ported | `MilitaryBattle.AverageBattleOrg` (`MilitaryBattle.cs:118`) | Strength-weighted organisation. |
| `retreatTo` (130) | Ported | `MilitaryLand.LandRetreatDestination` (`MilitaryLand.cs:176`); `MilitarySeaCombat.RetreatFleet` (`MilitarySeaCombat.cs:62`) | Split by domain; the scores and `rng()` tiebreak match. |
| `casualty` (133) | Ported | `MilitaryLand.ApplyLandCasualties` (`MilitaryLand.cs:287`) | Skips `REB`, raises `we` by population and shrinks `SOL` pops. |
| `rebelCheck` (167) | Ported | `MilitaryMonth.CheckRebellions` (`MilitaryMonth.cs:113`) | Held provinces, three-month counter, secession block and rebel win. |
| `dist2` (173) | Ported, inlined | `World.Hypot` (`World.cs:88`), `Theatre.TheatreDistance` (`TheatreTransfers.cs:14`), `NewGameBuild.Dist` | Province-centre distance; callers compute it directly. |
| `laneIntercept` (186) | Ported | `MilitarySeaCombat.InterceptLane` (`MilitarySeaCombat.cs:87`) | Both the destination and origin checks, patrol odds and the return to the start. |
| `bestBase` (201) | Ported | `Theatre.NavalBase` (`TheatreNavalStations.cs:73`) | Port score, distance, capital bonus, sea region and the hostile-fleet skip. |
| `genCap` (207) | Ported, inlined | `Military.LeaderMonth` (`Military.cs:404`) | `min(10, 1+ceil(landUnits/10))` is the assignment cap. |
| `aiGens` (218) | Ported | `Military.AssignAiLeaders` (`Military.cs:432`) | Largest armies first, the 3-brigade rule and the 1.5 score margin. |
| `mobOf` (223) | Ported | `Military.Mobilization` (`MilitaryMobilization.cs:11`) | Returns or creates `c.mob` with `st`, `tg`, `tk`. |
| `mobRate` (224) | Ported, inlined | `Military.MobilizationPlan` (`MilitaryMobilization.cs:38`) | `.012*(1+2*techFx(mob))*modMobX`. |
| `mobPlan` (227) | Ported | `Military.MobilizationPlan` (`MilitaryMobilization.cs:32`) | Targets, room, men, cost, work and share, same order. |
| `mobCan` (232) | Ported, inlined | `Military.Mobilize` (`MilitaryMobilization.cs:67`) | The status, 3-month wait, room and cost refusals are the same strings. |
| `mobRaise` (240) | Ported | `Military.RaiseMobilizedUnits` (`MilitaryMobilization.cs:153`) | Phase targets, supply room, FAR/LAB draw and the `.7/.35` new units. |

## Counts

- Ported: **21**
- Ported, inlined: **5** (`leadTag`, `dist2`, `genCap`, `mobRate`, `mobCan`)
- Gap: **0**
- Dropped on purpose: **0**

No Gap row, so no follow-up ticket titles are proposed by this proof.
