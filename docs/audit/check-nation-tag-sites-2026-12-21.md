# Nation-tag literal audit in sim/LongCentury.Sim (B514, check-nation-tag-sites)

Date: 21 Dec 2026. Scope: `sim/LongCentury.Sim/**/*.cs` only (bin/obj excluded).

## Summary

- Scan range: all 62 nation tags in `data/export/WORLD.json` (the ticket's 17-tag grep list is a subset).
- Matching lines: **51** in **5** files; tag-literal occurrences: **92**.
- Real nation-tag sites: **43** lines / **84** occurrences, all in `Events.HistoricalCards.cs`.
- False positives: **8** lines / **8** occurrences: `BUR` pop type (6), `YEM` province id (1), `USA` comment (1).
- `NoNationTagsTests.cs` covers **0** of these 51 lines: the gate only flags direct comparisons (`==`, `!=`, `StrictEquals`, `Equals`, `case`, `is`), not call arguments, initializers, or lists.
- Proposed data target for every real site: structured fields on the matching event rows in `data/export/EVENTS.json` (the rows already back `historicalEvents.json`); no structured tag field exists there yet.

## Sites

| File:line | Tag(s) | What the code does | Covered by NoNationTagsTests.cs? | Proposed data field |
|---|---|---|---|---|
| `sim/LongCentury.Sim/BuildingsGreatWorks.cs:261` | YEM | Adds the Suez sea lane CAI-YEM; `YEM` is the province id, not a nation tag. | No | none: use `WORLD_PROVINCES_*.json` province id YEM (false positive) |
| `sim/LongCentury.Sim/EconIncome.cs:15` | BUR | Declares the pop-type code list Ptk; `BUR` is Bureaucrats in PTK/PTYPES, not Burma. | No | none: pop-type code from PTK.json/PTYPES.json (false positive) |
| `sim/LongCentury.Sim/EconIncome.cs:251` | BUR | Indexes payRate for the Bureaucrat pop type. | No | none: pop-type code BUR from PTK.json (false positive) |
| `sim/LongCentury.Sim/EconIncome.cs:588` | BUR | Reads the Bureaucrat pop count from stat.N. | No | none: pop-type code BUR from PTK.json (false positive) |
| `sim/LongCentury.Sim/Events.HistoricalCards.cs:16` | RUS, OTT, GBR, FRA | Crimea card registration: `crimeaTags` who list [RUS, OTT, GBR, FRA]. | No | EVENTS.json[crimea].who (list) |
| `sim/LongCentury.Sim/Events.HistoricalCards.cs:18` | RUS, OTT, RUS, OTT | Crimea condition: RUS and OTT must be alive and at peace. | No | RUS=EVENTS.json[crimea].aggressor; OTT=EVENTS.json[crimea].target |
| `sim/LongCentury.Sim/Events.HistoricalCards.cs:19` | OTT, RUS, OTT | Crimea condition: OTT not in RUS sphere and RUS-OTT relation below 20. | No | OTT=EVENTS.json[crimea].target; RUS=EVENTS.json[crimea].aggressor |
| `sim/LongCentury.Sim/Events.HistoricalCards.cs:26` | GBR, GBR, GBR, GBR | Mutiny registration/condition: who [GBR], alive, owns DEL and CAL. | No | GBR=EVENTS.json[mutiny].who; .actor |
| `sim/LongCentury.Sim/Events.HistoricalCards.cs:33` | JAP, JAP | Meiji registration/condition: who [JAP], alive, not civilized. | No | JAP=EVENTS.json[meiji].who; .actor |
| `sim/LongCentury.Sim/Events.HistoricalCards.cs:34` | JAP | Meiji condition: JAP has not had the Meiji choice/hold. | No | EVENTS.json[meiji].actor |
| `sim/LongCentury.Sim/Events.HistoricalCards.cs:38` | JAP | Meiji run: looks up the JAP country to restore Meiji. | No | EVENTS.json[meiji].actor |
| `sim/LongCentury.Sim/Events.HistoricalCards.cs:50` | RUS, JAP | Russo-Japanese card registration: who [RUS, JAP]. | No | EVENTS.json[rjwar].who (list) |
| `sim/LongCentury.Sim/Events.HistoricalCards.cs:51` | RUS, JAP, RUS, JAP | Russo-Japanese condition: RUS and JAP alive and at peace. | No | RUS=EVENTS.json[rjwar].defender; JAP=EVENTS.json[rjwar].attacker |
| `sim/LongCentury.Sim/Events.HistoricalCards.cs:52` | JAP | Russo-Japanese condition: JAP is civilized. | No | EVENTS.json[rjwar].attacker |
| `sim/LongCentury.Sim/Events.HistoricalCards.cs:54` | JAP, RUS | Russo-Japanese run: RNG and military score check for JAP versus RUS. | No | JAP=EVENTS.json[rjwar].attacker; RUS=EVENTS.json[rjwar].defender |
| `sim/LongCentury.Sim/Events.HistoricalCards.cs:55` | JAP, RUS | Russo-Japanese run: JAP may declare a prestige war on RUS. | No | JAP=EVENTS.json[rjwar].attacker; RUS=EVENTS.json[rjwar].defender |
| `sim/LongCentury.Sim/Events.HistoricalCards.cs:58` | JAP, RUS | Russo-Japanese run: JAP-RUS relations fall by 15. | No | JAP=EVENTS.json[rjwar].attacker; RUS=EVENTS.json[rjwar].defender |
| `sim/LongCentury.Sim/Events.HistoricalCards.cs:63` | AUS, RUS | Balkan card registration: who [AUS, RUS]. | No | EVENTS.json[balkan].who (list) |
| `sim/LongCentury.Sim/Events.HistoricalCards.cs:64` | AUS, RUS, OTT, AUS | Balkan condition: AUS, RUS and OTT alive; AUS and RUS at peace. | No | AUS/RUS=EVENTS.json[balkan].actors; OTT=EVENTS.json[balkan].bystander |
| `sim/LongCentury.Sim/Events.HistoricalCards.cs:65` | RUS, AUS, RUS | Balkan condition: RUS at peace and AUS/RUS are Great Powers. | No | EVENTS.json[balkan].actors |
| `sim/LongCentury.Sim/Events.HistoricalCards.cs:67` | AUS, RUS | Balkan run: AUS-RUS relations fall by 30. | No | EVENTS.json[balkan].actors |
| `sim/LongCentury.Sim/Events.HistoricalCards.cs:68` | AUS, RUS | Balkan run: AUS may declare a prestige war on RUS. | No | EVENTS.json[balkan].actors |
| `sim/LongCentury.Sim/Events.HistoricalCards.cs:72` | CHI, CHI, CHI | Boxers registration/condition: who [CHI], alive, owns PEK. | No | CHI=EVENTS.json[boxers].who; .actor |
| `sim/LongCentury.Sim/Events.HistoricalCards.cs:74` | CHI | Boxers run: rebels rise in PEK for CHI. | No | EVENTS.json[boxers].actor |
| `sim/LongCentury.Sim/Events.HistoricalCards.cs:116` | RUS | Crimea card (Russian player): lose 2 prestige. | No | EVENTS.json[crimea].aggressor |
| `sim/LongCentury.Sim/Events.HistoricalCards.cs:117` | RUS, OTT | Crimea card (Russian player): improve RUS-OTT relations by 25. | No | RUS=EVENTS.json[crimea].aggressor; OTT=EVENTS.json[crimea].target |
| `sim/LongCentury.Sim/Events.HistoricalCards.cs:125` | OTT | Crimea card (Ottoman player): look up the Ottoman country. | No | EVENTS.json[crimea].target |
| `sim/LongCentury.Sim/Events.HistoricalCards.cs:127` | RUS | Crimea card (Ottoman player): RUS gains 5 prestige. | No | EVENTS.json[crimea].aggressor |
| `sim/LongCentury.Sim/Events.HistoricalCards.cs:129` | RUS | Crimea card (Ottoman player): OTT owes RUS 15% for 36 months. | No | EVENTS.json[crimea].aggressor |
| `sim/LongCentury.Sim/Events.HistoricalCards.cs:135` | OTT | Crimea card: historical war goal targets OTT. | No | EVENTS.json[crimea].target |
| `sim/LongCentury.Sim/Events.HistoricalCards.cs:136` | RUS, OTT, GBR, FRA | Crimea card: RUS attacks OTT, GBR and FRA join as supporters unless the player. | No | RUS=EVENTS.json[crimea].aggressor; OTT=EVENTS.json[crimea].target; GBR/FRA=EVENTS.json[crimea].supporters |
| `sim/LongCentury.Sim/Events.HistoricalCards.cs:154` | GBR | Mutiny card (reform): look up the British country. | No | EVENTS.json[mutiny].actor |
| `sim/LongCentury.Sim/Events.HistoricalCards.cs:163` | GBR, GBR | Mutiny card (troops): GBR pays two months of income. | No | EVENTS.json[mutiny].actor |
| `sim/LongCentury.Sim/Events.HistoricalCards.cs:165` | GBR | Mutiny card (troops): new GBR army appears at DEL. | No | EVENTS.json[mutiny].actor |
| `sim/LongCentury.Sim/Events.HistoricalCards.cs:181` | JAP | Meiji card (west): restore JAP. | No | EVENTS.json[meiji].actor |
| `sim/LongCentury.Sim/Events.HistoricalCards.cs:185` | JAP | Meiji card (old): look up JAP to set hold/prestige. | No | EVENTS.json[meiji].actor |
| `sim/LongCentury.Sim/Events.HistoricalCards.cs:226` | JAP, RUS | Russo-Japanese card (Japanese player): JAP may declare war on RUS. | No | JAP=EVENTS.json[rjwar].attacker; RUS=EVENTS.json[rjwar].defender |
| `sim/LongCentury.Sim/Events.HistoricalCards.cs:228` | JAP, RUS | Russo-Japanese card (Japanese player): improve JAP-RUS relations by 25. | No | JAP=EVENTS.json[rjwar].attacker; RUS=EVENTS.json[rjwar].defender |
| `sim/LongCentury.Sim/Events.HistoricalCards.cs:233` | RUS | Russo-Japanese card (Russian player): RUS gains 2 prestige. | No | EVENTS.json[rjwar].defender |
| `sim/LongCentury.Sim/Events.HistoricalCards.cs:234` | JAP, RUS | Russo-Japanese card (Russian player): JAP-RUS relations fall by 30. | No | JAP=EVENTS.json[rjwar].attacker; RUS=EVENTS.json[rjwar].defender |
| `sim/LongCentury.Sim/Events.HistoricalCards.cs:235` | JAP, JAP, RUS | Russo-Japanese card: AI JAP may declare war on RUS. | No | JAP=EVENTS.json[rjwar].attacker; RUS=EVENTS.json[rjwar].defender |
| `sim/LongCentury.Sim/Events.HistoricalCards.cs:239` | RUS | Russo-Japanese card (Russian player): RUS loses 2 prestige. | No | EVENTS.json[rjwar].defender |
| `sim/LongCentury.Sim/Events.HistoricalCards.cs:240` | JAP, RUS | Russo-Japanese card (Russian player): improve JAP-RUS relations by 25. | No | JAP=EVENTS.json[rjwar].attacker; RUS=EVENTS.json[rjwar].defender |
| `sim/LongCentury.Sim/Events.HistoricalCards.cs:248` | RUS, AUS | Balkan card: the other party is RUS for AUS player, AUS for RUS player. | No | EVENTS.json[balkan].actors |
| `sim/LongCentury.Sim/Events.HistoricalCards.cs:272` | CHI | Boxers card: look up the CHI country. | No | EVENTS.json[boxers].actor |
| `sim/LongCentury.Sim/Events.HistoricalCards.cs:277` | CHI | Boxers card: change CHI relations with Great Powers. | No | EVENTS.json[boxers].actor |
| `sim/LongCentury.Sim/Events.HistoricalCards.cs:286` | CHI | Boxers card (crush): rebels rise in PEK for CHI. | No | EVENTS.json[boxers].actor |
| `sim/LongCentury.Sim/Money.cs:54` | USA | XML doc comment describing the JS nation-tag test; code reads `CreditShockNation` from WORLD.json by nation name. | No | none: comment only; data already in WORLD.json (false positive) |
| `sim/LongCentury.Sim/Society.cs:33` | BUR | Finds the Bureaucrat pop-type index in PopTypes. | No | none: pop-type code BUR from PTK.json (false positive) |
| `sim/LongCentury.Sim/Society.cs:473` | BUR | Shifts workers into the Bureaucrat pop type. | No | none: pop-type code BUR from PTK.json (false positive) |
| `sim/LongCentury.Sim/Society.cs:474` | BUR | Shifts workers out of the Bureaucrat pop type. | No | none: pop-type code BUR from PTK.json (false positive) |

## Not checked and why

- `src/` (frozen JS reference), `godot/`, `tools/`, tests, workflows: outside the ticket scope; the JS reference is frozen and cannot be changed.
- Data files (`data/export/*.json`, `data/geodata`): tags there are the data source the rule wants code to read, not hard-coded logic.
- Runtime tag strings built from data (for example `War.Ids`, `NationTagsByName`, `CrimeaNationTag`): these are already data lookups, not literals.
- Nation-tag comparisons without a 3-letter quoted literal (variable vs variable, regex checks): not a literal site; `NoNationTagsTests` owns the comparison gate.
- Non-ASCII or longer nation names/province names: not nation-tag literals.
