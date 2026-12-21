# Spec: creditor control and customs (FIN3a #1484, FIN3b #1485)

Status: PROPOSAL for owner approval, 21 Dec 2026. Ledger B434. It moves customs money between nations after a default, so nothing is built until the owner approves the PR.
Owner decision in force: Q5 "bonds and creditor control" (19 Dec). It builds on `docs/specs/BONDS.md` (FIN2a-c): bonds have a debtor, a creditor (`home` or a Great Power tag as data), a status and a `ControlShare`. Rule 1 (same rules for every nation).

## Plain-words design
When a nation defaults, each foreign lender takes a slice of its customs income for 10 years. Home bondholders get nothing. If many lenders are owed, the total slice is capped at half of customs, shared by who is owed most. The debtor keeps the rest. Nothing is taken once the 10 years pass.

## Rules
- Control exists for a bond with `Status = defaulted`, a foreign creditor (`Creditor != "home"`), `ControlShare > 0` and `state.T < ControlUntil`. `ControlUntil` (int month, default 0 = none) is a NEW field FIN3a adds to the bond record in `Bonds.cs`; FIN2c (#1481) sets it to the default month + 120 (the same 120 as the credit ban in `Money.DefaultDebt`) when it marks bonds defaulted. A planner comment on #1481 says so.
- Raw share per creditor = 0.25 (the `ControlShare` FIN2c writes). Sum over creditors of one debtor above 0.5 is scaled down in proportion to each creditor's defaulted principal so the total is exactly 0.5. Shares are rounded with `Helpers.R2` after scaling.
- Monthly: `amount = share x stat.tariffs` of the debtor (`stat.tariffs` is the customs income already computed by `EconCore.Month`). The debtor's treasury `tr` drops by the sum of amounts, each creditor's `tr` rises by its amount. A creditor that no longer exists (not alive) receives nothing and the share is dropped, not given to others.
- Same for the player and the AI. No nation tag appears in logic; Great Power status comes from the existing rank used by `Money.InterestRate`.

## Ticket plan
Test command: `dotnet test sim/LongCentury.Tests --filter "FullyQualifiedName~CreditorsTests"`. `Money.cs` (273 lines) and `EconIncome.cs` (597 lines, at the cap) are not edited.
| ticket | files | needs | seed 7 |
|---|---|---|---|
| FIN3a #1484 | `sim/LongCentury.Sim/Creditors.cs` (new), `sim/LongCentury.Tests/CreditorsTests.cs` (new), `sim/LongCentury.Sim/Bonds.cs` (add the `ControlUntil` field only) | FIN2c merged | unchanged (reads only) |
| FIN3b #1485 | `sim/LongCentury.Sim/CustomsControl.cs` (new), `sim/LongCentury.Tests/CustomsControlTests.cs` (new), `sim/LongCentury.Sim/Turn.cs` (one call right after `EconCore.Month(state, false);`) | FIN3a | changes only if a nation defaults with a foreign creditor in 1200 months |
Turn.cs note: DEM3b adds a line after `Research.Month(state);` in the same method; if a rebase conflicts, keep both lines.

### FIN3a (Creditors.cs)
`public sealed record CreditorRow(string Creditor, double Principal, double Share)`.
- `Creditors.List(State state, string debtorTag)`: one row per creditor with active or defaulted bonds, `Principal` summed, `Share` = principal / total principal, sorted by principal descending then tag ascending (stable). Includes `home` as a row.
- `Creditors.ControlShares(State state, string debtorTag)`: creditor tag to scaled share per the rules (only foreign, defaulted, inside 120 months; empty otherwise).
- Use the bond accessor FIN2a created in `Bonds.cs`; do not copy the bond list.
- Tests (hand-built bonds): (1) one active home bond: list has `home` 100%, control empty; (2) one foreign defaulted bond: share 0.25; (3) three foreign defaulted bonds of 100, 100, 200: raw 0.25 each scaled to 0.5 total, shares 0.125, 0.125, 0.25; (4) `ControlUntil` already passed: empty; (5) sort order and `Share` sums to 1 within 1e-9; (6) no nation tag in the code.

### FIN3b (CustomsControl.cs)
`CustomsControl.Month(State state)`: for every alive debtor with non-empty `Creditors.ControlShares`, move the money as in Rules and record `stat.customsLost` (debtor, this month) for the later economy screen. Tests: debtor with customs 100 and shares 0.25 and 0.125: debtor treasury down 37.5, creditors up 25 and 12.5; total money unchanged (conservation within 1e-9); dead creditor gets nothing and nobody else gains; no control once 120 months pass; a debtor with no foreign bonds is untouched. Add the case to the money conservation check in `ConservationTests.cs` only if that file already lists money transfers; otherwise state why not in the PR.

## Owner choices (pros and cons)
- Slice of customs, not of all taxes. Pro: matches the history (Egypt, Ottoman Empire, China had customs taken) and is easy to read. Con: a nation with tiny trade loses little, so the penalty is weak for it.
- Total cap 50% and shared by who is owed most. Pro: a default hurts but never ends a country. Con: a bigger lender gains an edge over a smaller one in the same default.
- Ten years of control. Pro: equals the credit ban, so one clock explains both. Con: a long punishment for a small default; the number is one constant.
