# The Long Century 1.1 and after

> **Godot (owner, 5 Dec 2026, ledger B122 and B123, #730; reworked by GD31 #733).** Everything after 1.0 is built in Godot. 1.0 moves to about September 2027 (GODOT_PLAN §6), so the update dates below move by about five months; the themes and their order stay. Most 1.x tickets are post-parity Godot tickets GD101–GD112 ([GODOT_TICKET_MAP.md](archive/GODOT_TICKET_MAP.md)); the last column of §2 names each one.

Status: 27 Nov 2026 (Claude, ledger B59). Everything the owner asked for that is not in 1.0 lives here; ledger rows are never dropped. 1.1 work starts only after 1.0 is live, except where a 1.0 ticket needs it. Agents as in `docs/PLAN_1_0.md` section 2.

## 1. Release rhythm after launch

One update every 4 to 6 weeks, each with a devlog post and a short video. Every update keeps crash-free sessions at 99.5% or better and the store rating at 4.3 or better. Updates are built and tested by the same night shift.

| Update | Target | Theme |
|---|---|---|
| 1.1 | about October 2027 (was May 2027) | Full daily world (DAY5 to DAY7, DAY9), society and interest groups (SOC2), fronts and canals on the map |
| 1.2 | about November to December 2027 | Trade and finance: trade page and treaties, taxes by sector, banking and the gold standard, freight by route length |
| 1.3 | early 2028 | Navy and industry depth: shipyards and unique ships, naval training, modernisation programmes, more buildings and great works, renovation |
| 1.4 | spring 2028 | Online extras (all optional, game stays offline): Ask the Historian, voice orders, cloud saves, player profile and online challenges; intro and event video |
| 1.5 | mid 2028 | The 1917 scenario (Sykes-Picot), the liquid-glass old-book theme, city backgrounds, Steam version (Godot desktop export, same C# simulation) |

## 2. Tickets moved to 1.x (label `v1.1`)

| Ticket | Work | Agent | Note | Godot successor |
|---|---|---|---|---|
| #5 | FD2 (F0): freight by route length, not per crossing | Codex |  | GD103 |
| #9 | PL3a: engine source split (no line over 300 chars, hash identical) | Codex |  | done (JS reference) |
| #11 | WD5a: fetch HYDE 3.2 in CI, population by admin-1 for 1830–1900 | Codex |  | unchanged: data work, read by both engines |
| #26 | art/M2a: Natural Earth province crosswalk candidates | Codex |  | unchanged: data work |
| #39 | A13 Improve naval training and quality | Codex |  | GD105 |
| #40 | A17 Sykes-Picot alternate scenario through WWII (design) | Codex |  | GD107 |
| #42 | A21 Shipyards and unique ships (design first) | Codex |  | GD105 |
| #45 | A28 Trade page with treaties, boycotts and tariffs | Codex |  | GD103 |
| #65 | A23: taxes by category with sector effects | Codex |  | GD103 |
| #66 | A24: renovate and restore great works | Codex |  | GD103 |
| #67 | A14: modernisation for navy, education and constitution | Codex |  | GD104 |
| #70 | B8: more buildings and great works | Codex |  | GD103 |
| #84 | A10: map provinces for Alexandria, Suez, Benghazi and Baku | Codex |  | GD108 |
| #86 | AND5: redo AI Studio's useful engine ideas as reviewed changes | Codex |  | done (JS reference) |
| #109 | DAY5: economy on the daily clock | Codex | daily economy (option A) | GD101 |
| #110 | DAY6: pops, society and politics on the daily clock | Codex |  | GD101 |
| #111 | DAY7: research, diplomacy, events and AI on the daily clock | Codex |  | GD101 |
| #113 | DAY9: remove the month counter, rebalance, 4 ms per day | Codex |  | GD101 |
| #117 | MAP4: fronts, occupation and canals on the map | Codex |  | GD28 |
| #123 | SOC2: strata, standard of living, interest groups, legitimacy, laws | Codex |  | GD104 |
| #140 | PROG1c: player profile, unlocks and online challenges | Codex |  | GD110 |
| #41 | A18 Liquid-glass old-book look (design first) | AI Studio | optional theme on the design system | GD109 |
| #43 | A25 Great work and city background pictures | AI Studio |  | GD109 |
| #127 | AIS3: design an "Ask the Historian" adviser (online) | AI Studio |  | GD110 |
| #128 | AIS4: voice minister and voice orders (after AIS3) | AI Studio |  | GD110 |
| #129 | AIS5: cloud save backup and sign-in (Firebase) | AI Studio |  | GD110 |
| #132 | AIS8: AI video for the intro and event cinematics | AI Studio |  | unchanged: media; plays in Godot's video player (GD110 for online parts) |

## 3. Not yet ticketed (from PLAN_V3 section 3)

Demography DM1 to DM6, elections PO4, production methods and private investment EC1 to EC4, money and banking FI1 to FI3, treaty ports TR3, naval races and coaling NV2 and NV3, total-war economy MI11, flavour packs for every nation (NF), AI personalities AI5,  portraits for every leader. The planner opens these as tickets when their update comes up, as Godot tickets (C# in `sim/`, screens in `godot/`) with ids after GD112; none is ever built on the JS reference.
