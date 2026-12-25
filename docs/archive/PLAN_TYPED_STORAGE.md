# Typed storage migration for the C# month (B486, owner option A, 21 Dec 2026)

Owner chose option A on the speed card: move the hottest simulation data out of `JsObject` dictionaries into typed storage, in small steps. This plan is the order of work and the rules. Tickets: TS0 to TS9, ledger B486 to B495. Speed chain of record: #1402 (1.0x gate) and #1415 (2.0x gate, owner decided 14 Dec).

## Why
- `docs/audit/PHASE_TIMING.md` (21 Dec, seed 7, month 1203-1226): EconCore.Month 55%, MilitaryPhase 13%, Society.Month 12%, of a 208 ms month.
- `docs/OPENCODE_SPEED_PROMPT.md`: JsObject dictionary access is about 27% of self time. Micro-edits (SPD1-3) each missed the 5% floor. The real cost is the data layout.

## Rules for every step
1. **Output unchanged.** Seed-7 C# hash stays `0d32ec48` (`tools/state_core_hash_cs.txt`), and a 400-month C# dump is byte-identical to main (`dotnet run --project sim/LongCentury.Dump -- --from <month-0000.json> --months 400 --out DIR`, then `diff -r`).
2. **Saves and exports keep working.** `JsObject` stays the save and export shape. Typed stores are the runtime copy. Keys keep their insertion order when written back. `data/export` is generated, never hand-edited (see docs/AGENT_OPS.md). Godot reads the same saves, so TS8 checks it.
3. **Floating-point order does not change.** No reordering of sums, no new rounding.
4. **Per-step floor.** A step is kept only if its phase median is at least 5% lower than main on 5 alternating runs (same box). Under 5%: revert, post on #1402, close the PR.
5. **One step, one PR.** Each ticket names its Files and Needs. Two tickets that touch one file are ordered by Needs, never run in parallel.
6. **Phase targets** (combined over the phase, per the speed prompt): EconCore.Month -20%, MilitaryPhase -20%, Society.Month -20%.

## Chain
| Ticket | Ledger | What | Needs | Files |
|---|---|---|---|---|
| TS0 | B486 | This plan and the ticket rows | none | docs/PLAN_TYPED_STORAGE.md, docs/LEDGER.md, docs/ledger/B486.json to B495.json |
| TS1 | B487 | Typed pop snapshot: read-only copy of province pop groups, checked equal to JsObject | none | sim/LongCentury.Sim/PopStore.cs (new), PopGroups.cs |
| TS2 | B488 | Typed province numbers (population, owner id) with the same read-only check | TS1 | sim/LongCentury.Sim/ProvinceStore.cs (new) |
| TS3 | B489 | EconCore reads from TS1/TS2 stores; writes still go to JsObject | TS2 | sim/LongCentury.Sim/EconCore.cs |
| TS4 | B490 | Society GrowProvince and jobs read typed stores; writes still JsObject | TS2 | sim/LongCentury.Sim/Society.cs |
| TS5 | B491 | Write-back at phase end, original key order | TS3, TS4 | sim/LongCentury.Sim/TypedWriteBack.cs (new), EconCore.cs, Society.cs |
| TS6 | B492 | MilitaryPhase reads typed pops (after SPD5 #1628 merged or closed) | TS5, #1628 | MilitaryMonth.cs, MilitaryMonthlySupply.cs |
| TS7 | B493 | Money, Investment, FreightMatch on typed data (replaces SPD7, SPD8, SPD9) | TS5 | Money.cs, Investment.cs, FreightMatch.cs |
| TS8 | B494 | Save, export and Godot read check: saves from main and branch byte-identical at month 400 | TS6, TS7 | sim/LongCentury.Tests/SaveTests.cs |
| TS9 | B495 | Final gate: phase timing before and after, 2.0x stop gate (stop early if met), close-out notes | TS8 | docs/audit/PHASE_TIMING.md |

## Existing SPD tickets
- SPD0 #1623 (harness): done, on main (PR 1710).
- SPD4 #1627: landed on main (commit ad4fd77). Close the issue.
- SPD1 #1624, SPD2 #1625, SPD3 #1626: close. Micro-edits, missed the 5% floor. The Society part is covered by TS4.
- SPD5 #1628 (MilitaryMonth ArmyMonth): keep. It is file-disjoint from TS1 to TS5. TS6 waits for it.
- SPD6 #1629, SPD9 #1632 (blocked): close. Their work is folded into TS4 and TS7.
- SPD7 #1630, SPD8 #1631: close. Folded into TS7.

## File overlap (no two tickets in parallel)
- TS1 and TS2 are new files, so they never clash.
- TS3 and TS4 can run in parallel once TS2 is merged (different files).
- TS5 is the only ticket that touches EconCore.cs and Society.cs together.
- SPD5 (MilitaryMonth.cs) can run at the same time as TS1 to TS5.
- TS6 and SPD5 both touch military files, so TS6 waits for SPD5.

## Open points for the owner (not decided here)
- **Stop gate is 2.0x JS** (owner decision 14 Dec, PR 1408). The 1.0x text on #1402 is outdated. TS9 reports the 2.0x gate as the stop gate, and the chain stops early if TS9 shows it met. 1.0x is information only.
- Each step has a floor, so a step that does not pay off is closed, not forced.

## Risks
- Save shape drift: caught by TS8 and by the hash pin on every step.
- Key order drift in write-back: caught by the 400-month byte diff.
- Long chain with merges: keep PRs small; rebase in order.
