# Programmes proof (GD42, #1347, ledger B278)

Date: 14 Dec 2026 (main at `5616198`). Read-only audit for step H1.1: no code changes, no tickets filed.

Scope: the 23 names the port sweep matched by script in `docs/audit/PORT_AUDIT_INVENTORY.md` section 3 (14 in
`src/programmes.js`, 9 in `src/prog_tanzimat.js`). Method: read every JS body and the named C# side, then record the
counterpart or the reason for none. Behaviour equality is not proven here; the parity audit (#762, #1075) owns it.

## Counts

| Verdict | Rows |
|---|---|
| Ported (same logic in a separately named C# method) | 5 |
| Ported inlined (same logic inside another C# method) | 15 |
| Gap | 0 |
| Dropped on purpose | 3 |
| **Total** | **23** |

## src/programmes.js (14)

| JS name (line) | Verdict | C# file:line | Reason |
|---|---|---|---|
| `progRegister` (11) | Ported inlined | `Programmes.cs:28`, `ProgrammeMonth.cs:14` | Definitions are exported to `data/export/PROGRAMMES.json` and read from the table; C# has no runtime registry. |
| `progUnregister` (14) | Dropped on purpose | - | No production caller in the frozen JS (only `test_programmes.js` exposes it); C# definitions are static exported data. |
| `progEnsure` (15) | Ported inlined | `ProgrammeMonth.cs:21` | Creates an empty `prog` object when it is missing; it does not repair existing entries. |
| `progNum` (16) | Dropped on purpose | - | Only `progSanitize` used it; that repair path is dropped (next row). |
| `progSanitize` (18) | Dropped on purpose | - | Repairs old or hand-damaged saves; owner decision B123 ends save compatibility (`Save.cs:145-146`) and LCGD1 saves are checksummed (`Save.cs:161-163`). |
| `progStart` (29) | Ported inlined | `ProgrammeMonth.cs:40`, guard `:27-29` | Start state is built field for field; the `ok(c)` test becomes the `lean` sponsor-key test, equal for the three exported definitions (comment `:26`). |
| `progCost` (35) | Ported inlined | `Programmes.cs:44`, `:121` | Cost is read from `cost.tr` and `cost.rp` where used; absent fields count as 0. |
| `progAfford` (36) | Ported | `Programmes.cs:121` `CanAfford` | Same treasury and research-point comparison. |
| `progOpenPhase` (38) | Ported | `Programmes.cs:124` `OpenPhase` | Same gates: begun/done (`Order` 29-33), year window 132-133, last-failure lock 135-137, war and exhaustion 139-142; the choice/payoff table is rebuilt only in `BestChoice`. |
| `progEV` (47) | Ported inlined | `Programmes.cs:106-117` (`BestChoice`) | Same payoff p x gain - (1-p) x loss - spent, with spent = 2 months of income + 2 months of research. |
| `progBest` (51) | Ported | `Programmes.cs:94` `BestChoice` | Same margin `5 - lean[TAG]` and the highest value above it; unaffordable cards are skipped. |
| `progAdvance` (55) | Ported inlined | `Programmes.cs:72-80` | Same phase++, stall reset, completion, and the player-or-20k-pop announcement. |
| `progCommand` (57) | Ported | `Programmes.cs:26` `Order` | Same flow: open phase, choice, cost, roll, support, history kept at 12, momentum, effects, stall limit; routed from `Commands.cs:46`. |
| `progMilitancy` (71) | Ported inlined | `Programmes.cs:173` (`Militancy` local) | Same province/pop loop and 0-10 clamp; JS returns a count that no caller uses. |

## src/prog_tanzimat.js (9)

| JS name (line) | Verdict | C# file:line | Reason |
|---|---|---|---|
| `tzSup` (7) | Ported inlined | `Programmes.cs:160-161` (`Average`) | Missing support reads as 50; an empty group list also gives 50. |
| `tzAvg` (8) | Ported inlined | `Programmes.cs:160-161` (`Average`) | Same mean over the named groups. |
| `tzNon` (9) | Ported inlined | `Programmes.cs:171` (`Minority`) | Pop test `!Investment.Accepted(c, q.c)`, used as the `Militancy` filter. |
| `tzRel` (10) | Ported inlined | `Programmes.cs:185` (`Relations`) | Same two-way relation change, skipping self, absent and dead nations. |
| `tzMod` (11) | Ported inlined | `Programmes.cs:201` (`Modern`) | Adds to `modern` capped at 100, and only when the nation is not `civ`. |
| `tzUn` (12) | Ported inlined | `Programmes.cs:180` (`Unrest`) | Same province `un` change clamped to 0-100. |
| `tzOdds` (14) | Ported | `Programmes.cs:147` `Odds` | Same formula (base+.05, backers vs resisters /250, momentum, stall, loan) and .08-.92 clamp; `equal`/`parliament` add the community groups as in JS. |
| `stateWeakness` (16) | Ported inlined | `MilitaryMonth.cs:155-177` `SecessionBlocked` | The five tests are counted inline: lost land within 60, war exhaustion or unrest, default within 120, army under half the patron's, patron guarantee; threshold `TANZ_SECESSION_NEED`. |
| `tanzimatDef` (34) | Ported inlined | `data/export/PROGRAMMES.json`; `Programmes.cs:166`; `ProgrammeMonth.cs:52` | Template replaced by exported phase and choice data; conditions, odds and win/fail effects are hand-ported in `OpenPhase`, `Odds`, `ApplyEffect`; the monthly tick is `Tick`. |

## Notes

- Outside the 23: `progMonth` (73) matched by name (`Steps.Ported["progMonth"]`, `Turn.cs:18,84` -> `ProgrammeMonth.Run`);
  `secessionBlocked` (29) is inlined at the call site (`MilitaryMonth.cs:143`); the constants `TANZ_ID`, `TANZ_ORTHODOX`,
  `TANZ_PATRON`, `TANZ_SECESSION_NEED` are exported data tables.
- The exported definitions keep each function body as `$fn` text for reference only (`Data.cs:22,94`); C# never runs it,
  so every rule above is a hand port.
- The edict hint is content, not one of the 23: `History.cs:139` (tanzimatEdict card) points at the programme card and
  `History.cs:395` reads `prog.tanzimat`.
- Found outside the 23 and not counted (no ticket filed): no Godot screen reads `prog` or lists programme choices (no
  `programme` string under `godot/`), so a player's programme auto-starts and ticks but no card can be chosen; the order
  route itself exists (`Commands.cs:46`, tested at `CommandTests.cs:160-173`). Proposed ticket title: "Expose programme
  cards (phase, choices, payoff, order) on the Godot Government page".
- Port evidence: `ProgrammeAiTests.cs:12-25` checks the seed-7 answer keys at months 36 and 39; `CommandTests.cs:160-173`
  checks a `programme` order. Not run locally: this machine has .NET SDK 8 and the projects target .NET 9; CI runs them.
