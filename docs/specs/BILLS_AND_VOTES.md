# Spec: bills and votes, data fields (POL3a #1472) and the six big laws (POL3d1 #1475, POL3d2 #1476)

**Partly replaced on 25 Dec 2026 by [LAWS_DESIGN.md](LAWS_DESIGN.md)**: groups vote instead of parties, tariffs have
no four levels, and every law may become a bill. Where the two differ, LAWS_DESIGN.md wins.

Status: PROPOSAL for owner approval, 21 Dec 2026. Ledger B432. It changes how laws are passed, so nothing is built until the owner approves the PR.
Owner decisions in force: Q4 "laws pass by bills and votes"; 20 Dec "six bill laws: franchise, working hours, child labour ban, poor relief, public schooling, tariff level (owner may swap)"; rule 1 (same rules for every nation, differences from data).

## Where the code goes (and why not Politics.cs)
`Politics.cs` is 587 lines, so adding fields there breaks the 600-line cap. POL3a adds two new files and does not touch Politics.cs:
- `sim/LongCentury.Sim/Bills.cs` (new): the types below plus `Bills.Open(country)` / `Bills.Log(country)` read helpers.
- `sim/LongCentury.Tests/BillsTests.cs` (new): round-trip, field-range and no-nation-tag checks. Command: `dotnet test sim/LongCentury.Tests --filter "FullyQualifiedName~BillsTests"`. Seed 7: unchanged by POL3a if nothing creates a bill yet; the empty lists are added to the country in `NewGameStart` only when POL3c lands, so POL3a keeps the hash.

## Bill (what is proposed)
| field | type | rule |
|---|---|---|
| Id | string | `"b"` + running number per game, unique |
| Law | string | one of `franchise`, `hours`, `child`, `relief`, `school`, `tariff` |
| From | int | current level of the law when proposed |
| To | int | wanted level; must be From+1 or From-1 (one step at a time), inside the law's level range |
| Proposer | string | nation tag of the proposing country (the bill is always domestic) |
| Backer | string | ideology code (REA CON LIB SOC ANL COM FAS) of the biggest supporting group, for the news line |
| ProposedMonth | int | game month index `t` |
| VoteMonth | int | `ProposedMonth + 2` (two months of debate) |
| Status | string | `open`, `passed`, `failed`, `vetoed`, `withdrawn` |

At most 3 bills are open per country; a law with an open bill cannot get a second one.

## Vote record (what happened), kept in `billLog`, newest last, at most 20 per country
| field | type | rule |
|---|---|---|
| BillId | string | the bill voted on |
| Month | int | game month of the vote |
| ForShare | double | 0 to 1, rounded to 2 decimals with `Helpers.R2`, share of weighted votes for |
| AgainstShare | double | 0 to 1, `ForShare + AgainstShare` = 1 within 0.01 |
| Passed | bool | `ForShare > 0.5` (a tie fails); decided in POL3b, stored here |
| VetoedBy | string or null | `"ruler"` when the government has `elect` 0 and the ruler blocks it (proposed rule, POL3b); else null |
| Turnout | double | 0 to 1, share of adults who may vote under the current franchise |

Weights come from the existing `Politics.Votes(state, country)` (franchise level times pop-type weights `VOTEW`), so a wider franchise changes who decides. No nation tag appears in the vote code.

## The six big laws (proposed levels, all one-step bills)
Existing reforms are reused, so no save or UI change for them. Two are new.
| law id | name | levels | source | from year |
|---|---|---|---|---|
| franchise | Franchise | 0 Landed, 1 Wealth-weighted, 2 Universal male, 3 Universal | existing reform `vote` | 1836 |
| hours | Working hours | 0 No limit, 1 Fourteen, 2 Twelve, 3 Ten, 4 Eight | existing reform `hours` | 1860 |
| child | Child labour | 0 No limit, 1 Under 10 banned, 2 Under 12 banned, 3 Under 14 banned | NEW | 1840 |
| relief | Poor relief | 0 None, 1 Parish relief, 2 Workhouses, 3 State relief | NEW (separate from the later decree `unemp`) | 1836 |
| school | Public schooling | 0 None, 1 Trinket, 2 Low, 3 Acceptable, 4 Good | existing reform `school` | 1850 |
| tariff | Tariff level | 0 Free (cap 15%), 1 Low (30%), 2 Medium (50%), 3 Protective (75%) | NEW; replaces the two-way `trade` switch cap (free 0.15, prot 0.75 already in `TRADE`) | 1836 |

Ticket split (file-disjoint, new C# files, not `data/game`, so no two tickets touch one data file):
- POL3d1 #1475: `sim/LongCentury.Sim/BillLawsA.cs` (franchise, hours, child) and `sim/LongCentury.Tests/BillLawsATests.cs`.
- POL3d2 #1476: `sim/LongCentury.Sim/BillLawsB.cs` (relief, school, tariff) and `sim/LongCentury.Tests/BillLawsBTests.cs`. Needs POL3d1 only for the shared type `BillLaw` (id, name, level names, from-year, per-ideology stance); POL3d1 creates it in `BillLawsA.cs`.
- Each file holds one `BillLaw` row per law, with `Stance` = ideology to a number from -1 to +1 for "raise the level". Test: each row has the levels above, a stance for all 7 ideologies, from-year inside 1836-1936.

Proposed stances for "raise one level" (REA CON LIB SOC ANL COM FAS):
| law | REA | CON | LIB | SOC | ANL | COM | FAS |
|---|---|---|---|---|---|---|---|
| franchise | -1 | -0.5 | 0.8 | 1 | 1 | 0.6 | -0.8 |
| hours | -0.8 | -0.4 | 0.2 | 1 | 0.6 | 1 | 0.2 |
| child | -0.6 | -0.2 | 0.6 | 1 | 0.6 | 1 | 0.3 |
| relief | -0.4 | 0.2 | -0.2 | 1 | 0.4 | 1 | 0.4 |
| school | -0.2 | 0.2 | 0.8 | 0.8 | 0.4 | 0.8 | 0.6 |
| tariff | 0.6 | 0.8 | -0.8 | 0 | -0.6 | 0 | 0.8 |

## What changes in play
- Today reforms change by decision or event. After POL3b/POL3c the six laws change only by a bill that wins a majority, and the AI proposes bills the same way as the player.
- Stances above are the main balance lever. They are proposals; they can be tuned later without owner approval, but the list of six laws, the one-step rule, the two-month debate and "a tie fails" are owner choices.

## Owner choices (pros and cons)
- Six laws as listed. Pro: matches the 20 Dec card; three reuse existing reforms (cheap). Con: tariff law overlaps the existing trade switch, so POL3d2 must retire that switch's cap.
- Swap any law for another (for example Pensions or Minimum wage, both already exist as reforms). Pro: trivial now, because every law is one table row. Con: later swaps need a save-format change.
- Ruler veto only where `elect` is 0. Pro: absolute monarchies feel different through data. Con: players may find vetoes frustrating; can be switched off with one flag.
