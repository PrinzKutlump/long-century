# Spec: bonds and creditor control, data fields (FIN2a #1479)

Status: PROPOSAL for owner approval, 21 Dec 2026. Ledger B432. It changes the money rules (interest and default), so nothing is built until the owner approves the PR.
Owner decision in force: Q5 (19 Dec 2026) "bonds and creditor control". Same rules for every nation (rule 1).

## Today (checked in `Money.cs`)
One number `c.debt` per nation. Interest rate is recomputed every month from rank and debt-to-income (`InterestRate`: 3% top 8, 4.5% top 20, else 6%, plus 1.2% x d + 0.4% x d squared). `DefaultDebt` clears all debt, costs prestige, shuts credit for 120 months and angers the Great Powers.

## What FIN2a adds (data only, no behaviour yet)
`Money.cs` is 261 lines but the plan keeps it for the formulas (FIN2b to FIN2c). FIN2a adds `sim/LongCentury.Sim/Bonds.cs` (new) and `sim/LongCentury.Tests/BondsTests.cs` (new). It does not edit Money.cs. Test command: `dotnet test sim/LongCentury.Tests --filter "FullyQualifiedName~BondsTests"`.

| field | type | rule |
|---|---|---|
| Id | string | `"d"` + running number per game, unique |
| Debtor | string | tag of the borrowing nation |
| Creditor | string | `"home"` (own banks and citizens) or the tag of a lending nation. Foreign lenders must be Great Powers (top 8 by rank at issue) |
| Principal | double | money still owed, greater than 0 |
| RateYear | double | yearly interest fixed at issue = `Money.InterestRate` at that moment (so 0.03 to about 0.15); not recomputed |
| IssuedMonth | int | game month index `t` |
| TermMonths | int | 60, 120 or 240 (5, 10, 20 years) |
| MaturityMonth | int | `IssuedMonth + TermMonths`, stored so it is never recomputed |
| Status | string | `active`, `repaid`, `defaulted` |
| ControlShare | double | 0 to 0.5: share of the debtor's customs income paid to the creditor while `defaulted` (0 while active) |

Invariants the test checks: the sum of `Principal` over a debtor's `active` bonds equals `c.debt` (to 0.01); `MaturityMonth == IssuedMonth + TermMonths`; `Creditor != Debtor`; no nation tag is written in the code (tags only appear as data values).

A start-of-game helper turns each nation's existing `c.debt` into one `home` bond of 120 months at the current `InterestRate`, so old numbers keep their meaning. FIN2a ships the helper and its test; it is called from `NewGameStart` in FIN2b (seed 7 changes there, by design).

## Proposed rules for later tickets (needs owner yes, written here so the data fields are enough)
- FIN2b #1480: monthly interest per bond = `Principal x RateYear / 12`. Replaces the single recomputed rate.
- FIN2c #1481: a default marks the debtor's active bonds `defaulted`, gives each foreign creditor `ControlShare` 0.25 of customs income for 120 months (the same 120 as the existing credit ban), and pays home bondholders nothing. The old effects (prestige loss, Great Power anger) stay.
- Maturity: at `MaturityMonth` an active bond is repaid from the treasury if cash allows, otherwise rolled into a new bond at the current rate.

## Owner choices (pros and cons)
- Fixed rate at issue (proposed). Pro: borrowing early at a low rate pays off, clear to the player. Con: hash and economy change; AI budgets need a retune.
- Terms 5, 10 or 20 years. Pro: three simple choices. Con: longer terms mean rolling bonds in the 1936 end game.
- Creditor control 25% of customs for 10 years. Pro: gives a real cost to default without losing the country. Con: a strong lender can cripple a small nation; the cap (0.5) can be lowered.
