# History lead plan (B45c, #159)

Status: **Draft**, not approved. First draft by AI Studio; corrected by Claude (#248). Owner approval is still needed.

Goal: historical events and dispatches for the whole world, written from scratch from primary and reference sources. The DeepSeek event dumps stay set aside (ledger B8, ticket #56).

## 1. Rules

1. **Triggers use region tables and world state, never a nation tag.** One rule for every nation (MASTER_PLAN rule 1, FX5 #101). A nation gets an event because its data says so (for example "has a province in the Italian region and owns Lombardy"), not because it is named `SAR`.
2. Events are deterministic: the same seed gives the same history. Randomness only from the game's seeded generator.
3. Every event carries a source note (book, treaty or table) in its data, not in its text.
4. Events change play only through the existing effect hooks. A new hook needs its own ticket.
5. The AI chooses between options by the payoff table for that event (game theory on every major decision), not by a fixed weight.

## 2. Five streams

| Stream | Examples |
|---|---|
| Diplomacy and war | Opium Wars, Crimean War, Austro-Prussian and Franco-Prussian wars, July crisis |
| Economy | Railway booms, panics of 1837 and 1873, gold standard, tariff reform |
| Politics | 1848, franchise expansion, strikes, Risorgimento, German unification, Tanzimat |
| Empire | Scramble for Africa, Indian annexations, treaty ports |
| Society | Public health, schooling acts, abolition, the Irish famine |

## 3. Event data shape (sample, region-based)

```js
{ id: "italy_alliance", from: 1858, to: 1860,
  when: S => S.region("ITALY").ownedBy(S.self) >= 1 && S.relation(S.self, "FRANCE") > 0,
  options: [{ label: "...", effect: "..." }, { label: "...", effect: "..." }],
  payoff: [[3, 2], [1, 3]] }
```

The real field names follow the current event format in `src/events.js`; read it with `python3 tools/fn.py --list src/events.js` before writing data. This sample shows only that triggers read regions and the AI reads a payoff table.

## 4. Where it stands

The game has 104 events and 79 dispatches (HI7). They are not yet audited.

## 5. Still open for #159

- [ ] Timeline per region (Europe, Ottoman lands and Middle East, South Asia, East Asia, Americas, Africa) with sources
- [ ] About 12 ranked events per hero nation (GBR, OTT, PUN, PRU, USA), triggers from region tables
- [ ] Audit table of the 104 events and 79 dispatches: id, year, trigger kind, keeps or rewrites
- [ ] Owner approval of this plan
