# Port audit inventory (Phase 1, read-only)

Date: 13 Dec 2026 (main at `f0abeef`). Ledger B260, ticket #1286, owner request #1281. Plan: [../HARDENING_PLAN.md](../HARDENING_PLAN.md).
Method and limits: names were matched by script (`python3` over `src/*.js` and `sim/LongCentury.Sim/**/*.cs`, case-insensitive, comments included); results were then spot-checked by reading. Nothing was run: no .NET build, no parity run, no tests (not checked). A "no name match" is a **candidate**, not a proven gap. Open port items are marked **in progress**, not gaps. No fix tickets are filed here; fixes start after the port lands.

## 1. Counts

| Measure | Number | Evidence |
|---|---|---|
| JS simulation files scanned | 22 (`ai build campaign defs diplo econ events flags freight greatwar history mil modern politics prog_tanzimat programmes regional society state theatre turn world`) | `src/*.js` |
| Top-level JS functions in them | 518 (`world.js` has 0) | script |
| Same name found in C# | 350 | script; **Ported by name, behaviour not re-proved here** |
| No same-name match | 168 | script, lists in section 3 |
| of those, C# counterpart found under another name (read) | 19 (programmes 14 → `Programmes.cs`, mobilisation 5 → `MilitaryMobilization.cs`) | section 3 |
| of those, C# logic exists but no player command or screen reaches it | player diplomacy, see 2.1 | `Commands.cs`, `diplomacy_sheet.gd:84-86` |
| of those, not ported: new-game set-up | see 2.2 | `src/state.js:121-141` |
| of those, not checked | the rest | section 3 |
| JS UI files | 15 (`src/ui*.js`, 3286 lines) | `ls` |
| Godot UI and map scripts | 31 (`godot/ui/*.gd`, `godot/map/*.gd`) | `ls` |
| Data tables exported for both engines | 96 (`data/export/*.json`) | `ls` |
| JS tests / C# test files / Godot tests | 52 `test_*.js` at root / 52 `.cs` in `sim/LongCentury.Tests` / 19 `.gd` in `godot/tests` | `ls` |

Status totals by the plan's four words, at function level:
- **Ported 397**: 350 same-name + 19 under other names + the 28 `diplo.js` names read in this pass (section 3a).
- **Partly ported**: 0 in `diplo.js`; routing and screen gaps are listed in 2.1 and 3a.
- **Missing**: none proven in this pass; the new-game builders merged (2.2).
- **Dropped on purpose**: 0 found in the simulation scan.
- **Not checked**: the remainder of the 168 (about 93).
UI screens and data files are not counted at function level (section 4).

## 2. Findings

### 2.1 Player diplomacy orders: routed in C#, screen buttons still disabled (updated 13 Dec)
- JS: `peaceOffer` (`src/diplo.js:59`), `dealMenu` 143, `dealVerdict` 152, `applyDeal` 156, `allyAsk` 269, `allyDo` 273, `unallyDo` 274, `guarAsk` 275, `influenceDo` 279, `improveDo` 268, `guaranteeCan` 106, `releaseOptions` 139, `cbsOf` 179, `dipFacts` 282; callers in `src/ui.js:296-299` and `src/ui4.js:43,119,167`.
- C#: `Commands.cs:49` now has one `"diplomacy"` kind that hands to `DiplomacyOrders.Apply` (`DiplomacyOrders.cs`).
- DP0 (#1293, peace offer) and DP1 (#1294, `allyAsk`/`ally`/`unally`/`guarAsk`/`guaranteeCan`/`guarantee`,
  `DiplomacyOrders.cs:25-30`) are merged. DP2 (#1295: `influenceDo`, `improveDo`, `releaseOptions`) is open.
- DP3 (#1296) mapped the deal builder in `docs/audit/DEAL_BUILDER_MAP.md`; that map has no gap.
- Godot: `godot/ui/diplomacy_sheet.gd:84-86` still shows these actions disabled with a reason; enabling the buttons is a follow-up ticket.
- Still open, not a port gap: the C# `CampaignView` publishes no `diplomacy` block, so `cbsOf`/`dipFacts` (`DiplomacyClaims.Claims`, `DiplomacyTreaties.Facts`) have no screen caller yet.

### 2.2 New game set-up: builders merged, wiring open (Partly ported, updated 13 Dec)
- C# state still starts from a JS month-0 dump for parity runs: `State.FromCore` (`State.cs:60`), `docs/PARITY.md` line 55.
- JS `newGame` (`src/state.js:121-141`) builds provinces, pops (`genPops` 35, `mkPop` 32), forces (`startForces` 92, `spreadForces` 105), leaders, hand-set relations and alliances, a Mexico-Texas war, then `calibrate(); seedCash(); econMonth x4+3+2`.
- NG1 (#1290, `NewGameBuild.cs`) and NG2 (#1313, `NewGameStart.cs`) merged: pops, forces, leaders, relations, alliances, the Mexico-Texas war and cash now have C# builders with tests. NG3 (#1292, open) adds `NewGame(seed)` and the JS call order, the last step.
- `Economy.SeedCash` (`Economy.cs:125`) and `Military.StartLeaders` (`Military.cs:377`) now have their first tests from NG2.

### 2.3 Port items in progress (not gaps)
#1278 / B257 `ModernWest.TryHandle` (`ModernWest.cs:57`, no production caller until it merges), #1280 / B258 production campaign host (`godot/` has 0 `.cs` files; the sim is referenced in `godot/LongCentury.csproj`), #1274, #1267, #1250 / B250 (month speed 311 ms vs 130 ms), B255 `EndWar` wrapper steps, B256 cheat, #738 GD5 and #763 GD30 phone tests, #762 GD29 parity audit. `CommandBridge.View/Apply` (`CommandBridge.cs:18,27`) and the save slot calls `Save.LoadSlot/DeleteSlot/ListSlots` (`Save.cs:204-221`) have no production caller yet, which fits #1280.

### 2.4 C# with no production caller (script; Register* excluded)
Methods that `[ModuleInitializer]` calls are not dead; the script flagged 15 `Register*` methods (`History.cs:113`, `Regional.cs:31,51,...`, `Events.*Cards.cs`) falsely. Real candidates:
- Test-only: `Politics.VoteOnLandRevenue` (23), `MilitaryLand.OrderLandMove` (87), `MilitaryLand.MoveLandArmies` (112), `Buildings.BldBestAll` (366), `ModernTables.ResearchStatus` (30), `ModernTables.CostStatus` (34), `Money.CreditLimit` (29), `Campaign.AdvanceStop` (203), `Campaign.BeginPunjabChallenge` (221), `MilitaryBattle.LandBattleTick` (18), `DiplomacyTreaties.ProposeCommercialTransit` (186), `Theatre.ListRegions` (86), `Theatre.Fronts` (107), `Save.ComputeHash` (40), `Rng.NextDouble` (15), `MilitaryTransport.SeaCheck` (31).
- Neither production caller nor test: `Events.Ev` (`Events.cs:504`), `Economy.SeedCash` (125), `Military.StartLeaders` (377), `Society.Households` (470).
- Not checked: whether any of these is reached by name through `Steps.Ported` (16 entries: bxAgg bilateralOrders allocateLocalHouseholds govDemand calibrate freightMonth econMonth investMonth companyBudget moneyMonth histYear modMonth roundHouseholdState monthTick decMonth progMonth) or by reflection.

### 2.5 Duplicated code (script: same method name in two or more files of `sim/LongCentury.Sim`)
34 names repeat. Small helpers that duplicate `Js.cs`: `Obj` (7 files: `EconCore.cs:26`, `Investment.cs:43`, `Ai.cs:127`, `EconIncome.cs:22`, `Campaign.cs:387`, `Research.cs:20`), `N` (6), `Num` (5; `Js.cs:15`, `EconCore.cs:22`, `EconIncome.cs:19`, `Bonuses.cs:22`, `Military.cs:15`), `Or0` (3), `Nullish` (3), `Items` (4), `Z` (3), `Number` (3), `List` (4), `Get` (3). Rule-level duplicates to read before merging: `BxAgg` (`Buildings.cs:199`, `Bonuses.cs:26`), `Owns` (`Events.cs:576`, `Regional.cs:342`), `IsWarship` (`MilitaryLand.cs:268`, `TheatreNavalStations.cs:24`), `WarSide` (`Events.cs:372`, `War.cs:19`), `OwnedPops` (`History.cs:373`, `Money.cs:247`), `Refuse` (`Commands.cs:204`, `Programmes.cs:257`). Not checked: whether bodies are identical.

### 2.6 Rule breaks in size (CLAUDE.md: files under 600 lines)
`Events.cs` 927, `Buildings.cs` 925, `Regional.cs` 606 lines (wc). Not checked: `godot/` files, other tests.

### 2.7 JS-shaped formats and tools still in use
- V8 maths copy `sim/LongCentury.Sim/JsMath.cs` and JS value rules `Js.cs`; `Canon.cs` number text (header lines).
- `data/export/*.json` produced by `tools/export_data.mjs`; fixtures `godot/tests/fixtures/campaign_view_seed7.json` and `sim/LongCentury.Tests/generate-fixture.mjs`.
- Node 22 in `.github/workflows/godot.yml` (lines 24, 35, 43) and `parity-nightly.yml` (21-28, `npm ci && npx vite build`); 16 more workflows mention node or npm.
- 13 `tools/*.mjs`/`.cjs` files (`ls tools`).
- JS save/storage `src/platform/storage.js`; owner decision: old saves not imported (B123, `Save.cs` header).

## 3. Candidate list: JS functions with no same-name C# match (168)
Read as candidates. `Prog*` and `mob*` have C# counterparts under other names (`Programmes.Start/BestChoice/CanAfford/Odds`, `MilitaryMobilization.Mobilize/Demobilize/LandRoom`).
- `ai.js` (2): evaluateNationActions:21 compareId:32
- `build.js` (9): mkB:15 projProgress:117 buildPercent:119 ownsAny:120 gwNeed:143 annexTarget:216 unifyCount:217 decState:218 takeDecision:219
- `defs.js` (1): tNm:178
- `diplo.js` (28): checked in this pass; see section 3a. Every name has a C# counterpart (some inline), no gap.
- `econ.js` (2): queuePid:263 queueEnd:275
- `flags.js` (2): flagSVG:14 flagOf:30 (Godot flags: `assets/flags` exists; wiring not checked)
- `freight.js` (1): freightEdgeId:7
- `greatwar.js` (5): julyTies:3 julyAlignment:18 julyJoin:23 startJulyWar:33 chooseJulyCard:93 (July Crisis is ported as B174, `docs/GODOT_PARITY.md`, so likely renamed)
- `history.js` (1): decisionTaken:64
- `mil.js` (26): uStat:9 portCaps:36 depPort:37 supLim:48 seaOpen:51 supplyLine:53 findPath:58 genFx:83 leadTag:84 seaFight:87 landFight:96 casualty2:119 avgOrg:128 retreatTo:130 casualty:133 rebelCheck:167 dist2:173 laneIntercept:186 bestBase:201 genCap:207 aiGens:218 mobOf:223 mobRate:224 mobPlan:227 mobCan:232 mobRaise:240
- `modern.js` (5): modUnitX:26 modMobX:27 modEffect:29 modReformOrder:34 modTable:50
- `politics.js` (1): ideoOK:10
- `prog_tanzimat.js` (9): tzSup:7 tzAvg:8 tzNon:9 tzRel:10 tzMod:11 tzUn:12 tzOdds:14 stateWeakness:16 tanzimatDef:34
- `programmes.js` (14): progRegister:11 progUnregister:14 progEnsure:15 progNum:16 progSanitize:18 progStart:29 progCost:35 progAfford:36 progOpenPhase:38 progEV:47 progBest:51 progAdvance:55 progCommand:57 progMilitancy:71
- `regional.js` (1): rememberRegional:15
- `society.js` (14): shiftType:17 ideoTarget:19 litOf:47 jobsMonth:49 facLvl:66 soldiersWanted:67 migrateIn:69 techCost:88 techAvail:89 pickTech:90 techReady:100 resChainOk:102 provincialIndustryJobs:121 provincialHouseholds:132
- `state.js` (7): mkPop:32 baseIdeo:33 genPops:35 validateSaveVersion:80 startForces:92 spreadForces:105 ensureExt:118
- `theatre.js` (38): thTypeOf:8 thBrig:13 thHub:15 thList:17 thFoes:19 thFronts:20 thObjs:23 thLand:29 thEta:30 thCtx:46 thWorth:54 grpOf:64 hash01:87 thZero:88 thWhy:92 thNoteTake:107 newF:111 addF:112 finF:113 thMine:114 thTheirs:115 thFog:117 thTerrP:118 thTerrAt:119 thTerrOwn:120 thVal:121 thCalc:123 defAll:134 thN1:146 thGens:154 thRun:168 nsGet:174 navFleets:175 navSync:176 navSplit:177 navDest:179 homeOf:201 thRecruitTo:226
- `turn.js` (2): commandFunds:101 researchOrder:183

Next step for each (H1.1): read the JS body and name the C# counterpart or file a gap. Largest groups to read first: theatre (38), military (26), society (14), Tanzimat (9), programmes (14, partly mapped), build (9).

### 3a. `diplo.js` candidates checked (AUDIT1, #1316, 13 Dec 2026)
Read with `python3 tools/fn.py <name>` and grep; the C# line is where the counterpart is defined. No code change. All 28 are Ported: six are inlined under a larger function (`declInf`, `kinOf`, `containWin`, `maxGuar`, `crisisWorthy`, `crisisSides`), and the rest have their own C# method.

| JS (line) | Status | C# counterpart |
|---|---|---|
| `peaceOffer` (59) | Ported | `DiplomacyPeace.OfferPeace` (`DiplomacyPeace.cs:176`) |
| `declInf` (67) | Ported, inlined | `DiplomacyClaims.cs:166`, `DiplomacyDeclaration.cs:92` |
| `kinOf` (69) | Ported, inlined | `DiplomacyClaims.cs:190` |
| `conqInf` (70) | Ported | `DiplomacySettlement.ConquestInfamy` (`DiplomacySettlement.cs:34`) |
| `containWin` (81) | Ported, inlined | `DiplomacySettlement.ContainmentSettlement` (`:114`) |
| `coalJoin` (85) | Ported | `Diplomacy.CallCoalitions` (`DiplomacyDeclaration.cs:118`) |
| `coalMembers` (88) | Ported | `Diplomacy.CoalitionMembers` (`DiplomacyCoalitions.cs:10`) |
| `maxGuar` (105) | Ported, inlined | `DiplomacyTreaties.cs:11` |
| `guaranteeCan` (106) | Ported | `Diplomacy.CanGuarantee` (`DiplomacyTreaties.cs:15`) |
| `warEV` (118) | Ported | `Diplomacy.EvaluateWar` (`DiplomacyClaims.cs:179`) |
| `guarEV` (122) | Ported | `Diplomacy.GuaranteeValue` (`DiplomacyGuaranteeAi.cs:44`) |
| `guarWorth` (124) | Ported | `Diplomacy.GuaranteeWorth` (`DiplomacyGuaranteeAi.cs:56`) |
| `releaseOptions` (139) | Ported | `Diplomacy.ReleaseTerms` (`DiplomacyPeace.cs:25`) |
| `dealMenu` (143) | Ported | `Diplomacy.PeaceTerms` (`DiplomacyPeace.cs:63`) |
| `dealVerdict` (152) | Ported | `Diplomacy.JudgePeaceDeal` (`DiplomacyPeace.cs:99`) |
| `applyDeal` (156) | Ported | `Diplomacy.ApplyPeaceDeal` (`DiplomacyPeace.cs:116`) |
| `cbsOf` (179) | Ported | `DiplomacyClaims.Claims` (`DiplomacyClaims.cs:23`) |
| `crisisWorthy` (226) | Ported, inlined | `TryDeclarationCrisis` guards (`DiplomacyCongress.cs:10-18`) |
| `crisisSides` (227) | Ported, inlined | `CongressContext` (`DiplomacyCongress.cs:33`) |
| `crisisCtx` (233) | Ported | `CongressContext` (`DiplomacyCongress.cs:33`) |
| `crisisOpen` (235) | Ported | `OpenCongress` (`DiplomacyCongress.cs:86`) |
| `improveDo` (268) | Ported | `Diplomacy.Improve` (`Diplomacy.cs:74`) |
| `allyAsk` (269) | Ported | `Diplomacy.AllianceAsk` (`Diplomacy.cs:86`) |
| `allyDo` (273) | Ported | `Diplomacy.Ally` (`Diplomacy.cs:105`) |
| `unallyDo` (274) | Ported | `Diplomacy.EndAlliance` (`Diplomacy.cs:116`) |
| `guarAsk` (275) | Ported | `Diplomacy.GuaranteeAsk` (`DiplomacyTreaties.cs:35`) |
| `influenceDo` (279) | Ported | `Diplomacy.Influence` (`DiplomacyTreaties.cs:95`) |
| `dipFacts` (282) | Ported | `Diplomacy.Facts` (`DiplomacyTreaties.cs:114`) |

Not gaps, but not reachable from a screen yet: no `diplomacy` block in the C# `CampaignView` (so `cbsOf`/`dipFacts` have no caller), and `improveDo`/`influenceDo`/`releaseOptions` orders wait on DP2 (#1295).
Not covered here: functions defined as object methods or inside closures, the JS files outside the 22 scanned (`src/campaign.js` helpers declared in other forms, `src/ui*.js`, `src/workers`, `century.js`), and behaviour equality of the 350 same-name functions.

## 4. Screens, settings, events, data (status by ticket, not by feature)
| Area | Godot ticket (all closed) | Evidence | Feature-level status |
|---|---|---|---|
| Province sheet, tooltips, nation sheet | GD19 #752 | `province_sheet.gd`, `nation_sheet.gd`, `tooltip.gd`, view fixture match B179 | not checked |
| Economy, trade, research | GD20 #753 | `economy_sheet.gd`, `trade_sheet.gd`, `research_sheet.gd` | not checked |
| Politics, diplomacy, military | GD21 #754 | `politics_sheet.gd`, `diplomacy_sheet.gd`, `military_sheet.gd` | diplomacy actions disabled (2.1) |
| Build mode, works board | GD22 #755 | `build_mode.gd`, `works_board.gd`; B181, B222 match | not checked |
| Dispatch, event cards, guide, news, ledger | GD23 #756 | `dispatch.gd`, `event_card.gd`, `guide.gd`, `news.gd`, `ledger_page.gd` | not checked |
| Title, settings, cheat, flags | GD24 #757 | `title.gd`, `settings.gd`, `godot/tests/cheat_test.gd` | not checked |
| Saves | GD25 #758 | `Save.cs`, `save_menu.gd`; host wiring in progress (#1280) | in progress |
| Sound | GD26 #759 | `godot/audio`, `godot/tests/audio_test.gd` | not checked |
| Android polish | GD27 #760 | `godot/app/android_lifecycle.gd` | not checked |
| Armies, fleets, buildings on map | GD28 #761 | `godot/map/units.gd`, `buildings.gd` | not checked |
| Map with borders and relief | GD4 #737 | `godot/map/*`; tilt post-1.0 (owner) | Dropped on purpose (tilt, owner 11 Dec); rest not checked |
| Phone gates | GD5 #738, GD30 #763 | open | in progress (owner: at the end) |
| Data tables | GD6 #739 | 96 `data/export/*.json` | Which tables C# loads vs ignores: not checked |
| Events and history | GD14 #747 and parts | `Events*.cs`, `History*.cs` | July Crisis month 942 matches (B174); rest not checked |
| Naval units, 415 provinces, daily clock | GD101 to GD112 (not opened) | `docs/GODOT_TICKET_MAP.md` §2 | Post-parity by owner decision, not gaps |

The 184 paused JS tickets: 155 map to a Godot ticket, 29 owner-closed (`docs/GODOT_TICKET_MAP.md` §3, read from its header, rows themselves not re-verified here).

## 5. Tooling debt seen
- Leading-dot path bug: `tools/coord_checks.py:29` docstring says `.github/...` is kept; fixed there. `tools/coord.py` not re-read (not checked).
- Ledger id clashes: B260 was taken after listing open PR bodies and issues (B256, B257, B94, B79 seen; B259 latest on main). No automatic guard seen in `tools/ledger.py --add` (head of file read only).
- Branches: 48 remote branches on 13 Dec: 36 under `t/`, 9 `claude/project-thread-*`, `baseline-d80b29e`. Only 3 branch names match a merged PR in the last 200 closed PRs (`gh api`), so the rest are open work or not checked.
- Workflows: 26 files in `.github/workflows`. On `main` (check runs of the head commit): `apk` conclusion null (not finished or no result), the rest success or skipped. Red-history of `review` and `apk` (memory of 5 Dec) not re-checked.
- Token: bot cannot write workflow files (#1232, from project notes, not re-verified).
- CI needs Node 22 and a Vite build for parity (`parity-nightly.yml`).

## 6. Not yet covered
Behavioural equality of the 350 same-name functions; the 107 unchecked candidates; JS UI to Godot feature mapping inside each screen; JS events and data table rows vs C# use; `src/workers`, `src/platform` (JS-only by design); tests mapping (which JS test is covered by which C# test); the 11 Dec port audit artifact (7 drafted tickets); anything that needs a build or run.
