# Sim split: 184 to 413 provinces (plan, ledger B142)

**Owner decisions (6 Dec 2026):** the game moves to the new province shapes ("Yes, sim split next"). **Coordinator rule (6 Dec 17:10 UTC): the split waits until after the parity gate GD17**, because the frozen JS game (184 provinces) is the answer key for the Godot rules port. Changing the sim's province list before then breaks the comparisons.

This document and `data/geo/map_to_sim.csv` change no code and no sim data. The seed-7 state hash does not move.

## 1. Order of work

| Step | What | Changes game? | When |
|---|---|---|---|
| S0 | This plan and `data/geo/map_to_sim.csv` (each new shape to a current 184 province) | no | now |
| S1 | Map layer uses the 413 shapes; every tap resolves through `map_to_sim.csv` to a current sim id | no (ids unchanged) | after GIS2 map work, can run before GD17 |
| S2 | Correspondence table: every old 184 province gets its children (new shapes), and a rule for the 25 old provinces with no shape (see §3) | no | after GD17 |
| S3 | Sim data for the 413: population, goods, neighbours, sea flags, buildings, for each child | yes | after GD17 |
| S4 | Switch the sim to 413 ids, new answer key (JS reference rebuilt for 413 or a new parity plan), eight-seed comparison, new seed-7 pin | yes | after GD17, owner's yes on the PR |

## 2. Codex tickets: untouched by this plan

- GD11 to GD17 (rules port, parity gate at GD17) keep the 184 ids. Nothing in S0 or S1 edits `sim/` or the JS game.
- S2 to S4 are new tickets, created after GD17 closes. They do not reopen GD11 to GD17.

## 3. Problems the table shows (for the owner)

- 368 of the 413 shapes sit inside an old province by largest overlap; 45 are closest to one (their centre is not inside any old shape).
- **Resolved (boundary pass PR #884):** all 184 current sim provinces now have a shape with the same id (`provinces_1836_km.geojson`, 414 shapes). The earlier list of 25 gaps is closed.
- **Sahara (SAH):** the sim's old SAH is The Sahara (empty land, no shape; owner: empty regions are not provinces). The shape id SAH in the 1836 boundary file is The Western Sahara, which is kept as an inhospitable shape. The two share an id by accident; the sim split must give the new province its own id.
- NAG and BRR have shapes missing from the boundary file (see the report from PR #866).
- Empty and inhospitable regions: six candidates are tagged in `provinces_1836_km.geojson` (`terrain`), and the Empty Quarter (RUB) is proposed inhospitable. Inhospitable land is not colonizable; its colour follows `neighbour_id`.

## 4. Mapping table (S1)

`data/geo/map_to_sim.csv`: one row per map shape, with `sim_province_id` (a current 184 id), `rule` (`largest overlap` or `nearest old shape`), and `approximate`. The map draws the 413 shapes and resolves taps and owners through this table, so the game's ids and state do not change in S1.

## 5. Acceptance for S4 (later)

- Eight-seed comparison from the `seeds` workflow, with the owner's yes on the PR.
- New seed-7 pin in the PR, with the reason.
- Every one of the 25 gaps in §3 is resolved (a child shape, or a logged owner decision to drop it).
- The phone save and load budget is measured again (save ≤ 300 ms, load ≤ 3 s).
