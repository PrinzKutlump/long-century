# Port speed profile: C# 1936 month, where the time goes (14 Dec 2026, ticket #1411, ledger B307)

Measurement only. No game code changed in this PR. Seed 7, campaign month 1200 checkpoint (JS core dump, hash b6c8020c...79c2a9, the pinned value), 5 warm-up and 24 timed months.

## Alternating benchmark on this box (medians of 24 months, ms)
| Run | JS month | C# month, main | C# month, JsObject experiment |
|---|---|---|---|
| Baseline, round 1 (checkpoint runs) | 53.6 / 53.5 / 49.3 | 95.8 / 106.0 / 116.3 | n/a |
| Final, 3 alternating rounds | 48.6 / 48.4 / 49.9 (median 48.6) | 101.9 / 92.1 / 103.7 (median 101.9) | 105.6 / 108.1 / 103.3 (median 105.6) |

Ratio C# to JS on this box: about 2.1x (final rounds), 2.0x (first rounds). The 2.0x gate is not clearly met. The box is noisy: C# medians move by about 15 percent between rounds.

## Profile (sampling trace, self time, whole month)
- `JsObject.set_Item` about 15 to 18 percent of self time, `JsObject.Get` about 11 to 13 percent. Most of this is the dictionary lookup itself.
- `Helpers.ProvsOf` about 6 percent: a `FindAll` over all 415 provinces, one indexer read per province, called from many places each month.
- `EconIncome.Spend`, `Society.Shift`, `Freight.FreightTree`, `Turn.RoundHouseholdState`: 2 to 4 percent each.

## Experiment that did not help (not merged)
Single lookup for JsObject writes (`CollectionsMarshal.GetValueRefOrAddDefault`) and an initial capacity of 8 for the value table and key list. Parity held: seed-7 month 1200 matches JS byte for byte (hash unchanged), and the C# test project passes 457 of 457. But the alternating benchmark showed no gain (105.6 ms against 101.9 ms), so the change was reverted.

## Next ideas (for the next ticket, not done here)
- Cut the number of JsObject reads in EconCore's per-province loop, for example by reading each province's fields once into locals.
- Make `ProvsOf` cheap: an index from nation tag to provinces, rebuilt only when ownership changes. This needs a parity check for every caller.
