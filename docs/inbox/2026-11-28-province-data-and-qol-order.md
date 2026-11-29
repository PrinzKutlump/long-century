# Request: 400-province plan approval fixes, province data (HPD1 & HPD2), QoL plan and research method

- Date: 2026-11-28
- Channel: heard in AI Studio

## Owner Ask (Owner's own words):
"The 400-province plan (#147) is approved and merged with three owner fixes (Kamchatka RUS; Malaya & Singapore GBR; Rupert's Land GBR). Today's order:
1. #171 HPD1: province data for Europe and the Ottoman Empire, one row per province in data/provinces/plan.csv (id, name, 1836 owner, capital, terrain, 1836 population with source, coastal, neighbours) plus shapes cut from Natural Earth (public domain) with a note and source per cut. Use the same ids as plan.csv.
2. #172 HPD2: the same for South Asia and North America.
3. #160 QoL plan (docs/QOL_PLAN.md) and #125 research method.
Open one pull request per ticket with your token. Never write the token into any file, commit, pull request or comment. Edit only the files each ticket names; do not edit docs/PLAN_1_0.md again unless a ticket asks for it."

## Scope & Target Deliverables
1. **Approval Fixes (#147):** Apply the three owner fixes to `data/provinces/plan.csv`:
   - `SIN` (Kamchatka & Siberian North) -> 1836 owner: `RUS`
   - `MLY` (Malaya & Singapore) -> 1836 owner: `GBR`
   - `RUP` (Rupert's Land) -> 1836 owner: `GBR`
2. **#171 HPD1 (Europe & Ottoman Empire):** Complete 1836 province data in `data/provinces/plan.csv` with `id`, `name`, `owner_1836`, `capital`, `terrain`, `population_1836`, `population_source`, `coastal`, `neighbours`. Define Natural Earth Admin-1 / Admin-0 mappings in `art/geo/province_map.csv` and historical cut definitions with evidence notes in `art/geo/cuts.geojson`.
3. **#172 HPD2 (South Asia & North America):** Complete 1836 province data for South Asia (50 provinces) and North America in `data/provinces/plan.csv` and matching shapes/cuts in `art/geo/province_map.csv` and `art/geo/cuts.geojson`.
4. **#160 (QoL Plan):** Author `docs/QOL_PLAN.md` detailing mobile-first ergonomics, batch commands, map readability, notifications, ledger/budget clarity, undo/confirm flows, and tablet/landscape adaptations.
5. **#125 (Research Method):** Author `docs/RESEARCH_METHOD.md` specifying the grounding workflow, primary/secondary sources hierarchy (HYDE 3.3, Maddison 2023, COW v6, official 1830s censuses), cross-validation rules, and prompt engineering protocols.
