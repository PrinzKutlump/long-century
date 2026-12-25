# The Long Century: master plan v3.1 (rules, waves, tickets, targets)

> **Godot, v4 of this plan (owner, 5 Dec 2026, ledger B122 and B123, #730; reworked by GD31 #733).** Read §G first. The rules in §1, the targets in §T and the design behind every ticket still apply; the waves (§3), the ticket rows' build steps (§4) and the lanes are now the Godot ones in §G. Where a row below names PixiJS, Vite, Capacitor, a worker, IndexedDB or the WebView, it is a **JS reference** record, not an instruction.

## G. The plan in Godot (v4, 5 Dec 2026)

**Phases instead of waves.** Waves 0–4 and stages S0–S8 are replaced by phases G0–G7 of [GODOT_PLAN.md](GODOT_PLAN.md) §6: records (G0), map prototype on the A56 (G1), parity tools (G2), the simulation in C# (G3), screens (G4), saves, sound and Android (G5), parity and switch (G6), then the features not built yet and the release (G7). The owner play session of §3.5 stays at every gate.

**Ticket families in Godot.** Each §4 family reaches Godot as follows (ticket by ticket: [GODOT_TICKET_MAP.md](archive/GODOT_TICKET_MAP.md)).

| §4 family | Godot ticket | What changes |
|---|---|---|
| QA, FX, CA | GD8, GD29, GD102, GD112 | Stress and calibration run on the C# engine through `dotnet test` and the seeds workflow; fixes come after parity |
| PL, PB | GD1, GD2, GD102 | Godot project, pinned version, C# library, CI tiers; public repo rules unchanged |
| SV | GD25 | New save format from the first Godot save; no old-save import (B123) |
| PF | GD17 | C# month within 2.0x of the JS month at 1936 on the same box; PF2/PF3 only if Gate 2 misses |
| MP, WD, NF | GD6, GD108 | Data exported once to `data/export/*.json`; province rollout after parity |
| DM, FD, TR, FI, EC, SO, PO, RS, DP, NV, MI, HI | GD9–GD16, then GD103–GD107 | Port what is built exactly; unbuilt tickets become post-parity Godot tickets |
| AI | GD16, GD106 | AI budget ported; evaluator after parity |
| UI, AR | GD18–GD24, GD28, GD109 | Screens as Godot scenes on one Theme; art files carry over |
| AN, MD, RL | GD1, GD27, GD26, GD111 | Godot Android export, audio, closed test |
| DAY, MAP | GD101, GD3–GD5, GD28 | Map first (G1); daily clock after parity |
| AIS, REV | GD110 | Online extras, never inside the simulation |
| Port tickets GD0–GD31 | as GODOT_PLAN §8 | The port itself |

**Rules that read differently in Godot.** Rule 5: the game is the Godot Android app; the JS builds are kept only as the reference. Rule 7: the C# `Rng` copies the JS xorshift32 draw for draw. Rule 14: budgets are measured on the C# engine (CI) and the Godot APK on the A56. Rule 15: a port PR states the JS hash (unchanged) and its lockstep parity result. Rule 16: the port copies the monthly step exactly; `dt` steps start with GD101. Rule 17: new state is added after parity, as optional fields with defaults in the C# state classes.

**Lanes in Godot** (replace §6 for new work). S simulation: `sim/` (C#) and its tests. G Godot: `godot/` scenes, GDScript, shaders, theme. D data and tools: `data/`, `tools/` export, dump and parity scripts, `art/geo/`. Q quality: stress, seeds, docs. R reference: `src/`, `ui*.js`, `century.js`, frozen except read-only export tools (CLAUDE.md). A ticket that needs S and G is split, simulation first.

**Review routine** (§7) adds one step: every port PR is checked against its lockstep diff (`tools/parity.py`) and the JS hash pins must be unchanged.

Status: v3.2, 2 Dec 2026 (ledger B89: lessons from an external audit, additive); v3.1 1 Dec 2026 (owner approved; ledger B88). Re-sequences v2 into four waves with checkpoints; no ticket cut. What changed: §0.

Status: plan, 24 Nov 2026 (Claude), after a full audit, a cleanup of all plans and a 316-century stress run. **Supersedes** master plan v1 and every plan now in `docs/archive/` (GPT plan, engine plan, UI/art plan, civilising plan, PLAN.md, checkpoint plans, the 24 Nov review). Detail that still applies is cited as "[archive: file §]". Game design: `docs/DESIGN.md`. Verified state and stress results: `docs/STATUS.md`. Map detail: `docs/MAP_PROVINCES_PLAN.md`, `docs/ART_MAP_GPT_PLAN.md` (their rules sections yield to §1 below).

Roles (owner, 27 Nov 2026, ledger B21): Codex, Claude and Google AI Studio may all implement tickets; Claude also plans, writes ticket issues, audits PRs and maintains docs and the stress tier; the owner decides, plays and merges. **Order of work: plan v3 (`docs/PLAN_V3.md`, approved 27 Nov 2026, ledger B58) governs milestones and 1.0 scope; this file remains the ticket catalogue and targets.**

## 0. What changed in v3.1 (owner approved, 1 Dec 2026, ledger B88)

> **JS reference note.** §0 and §0.1 record the v3.1 and v3.2 changes for the JavaScript build. v4 (Godot) is §G.

The work is re-sequenced into four waves with checkpoints; **no ticket is cut**. §2, §4, §T, §R, §6 and §7 carry over from v2 word for word (§6 and §4 gain lines, nothing is removed). Rules 14 and 15 are extended and rules 16–19 added.

| # | Change | Reason |
|---|---|---|
| 1 | Stages S0–S8 become Waves 0–4 (§3); the old stage list maps onto them | Daily clock (DAY), worker (AND7) and map contract (VM1) land before the deep systems, so those are written once |
| 2 | Clock-agnostic systems (rule 16) | Wave 3 design and fixtures can start during Wave 2 without being rewritten for the daily clock |
| 3 | PF0 tests the speed of the daily clock first, with a fallback chosen in advance | 4 ms per day is about 120 ms per month, and Wave 3 adds systems on top; the risk is measured before DAY3–DAY7 are built |
| 4 | Alpha at the end of Wave 2; releases in steps (Alpha, 1.0, 1.1–1.3) | Testers and the owner play early; nothing is dropped, it ships in order |
| 5 | Wave 3 split into 3A, 3B, 3C, each with a gate and a time limit (§3.4) | One gate over ~90 tickets hides which system broke calibration and can stall for months |
| 6 | An owner play session at every gate (§3.5) | The gates measure correctness; this measures whether the game is good to play |
| 7 | Simulation in the worker, map from a fixed summary (VM1), map engine trial (MAP0) | Smooth map while a turn runs; the renderer can be swapped (PixiJS, MapLibre GL, Godot fallback) without touching the simulation |
| 8 | New tickets QA6, QA7, SV6, PF0, VM1, MAP0, PO7, RS10, UIR2, UIR3; H6 gets a row (§4, last section) | Step 0 audit findings (no finite-number guard, two save skip lists, hash for additive work) and the owner's Phase 1–4 ask (#462) |
| 9 | Owner tickets #464–#470 mapped onto plan tickets (§3.6) | One name per job |
| 10 | Design principle "deep simulation, few levers" (rule 19, DESIGN §11) | Owner, 1 Dec 2026: budget and top bar in the cost → lever → effect style |
| 11 | Automation notes move to `docs/AUTOMATION.md` | A plan of work, not a setup guide; DeepSeek is not adopted (roles per B21 unchanged) |
| 12 | `src/engine/types.ts` stays (the live `state.ts` imports it); only `simulation.ts` and `migrate.ts` are deleted (PL2) | Deleting `types.ts` breaks the Vite build |

### 0.1 v3.2 (2 Dec 2026, ledger B89): lessons from the external audit

The owner asked for the review to sharpen the plan, not to order changes. Nothing is cut and no scope moves. The review and what was done with each point are in `docs/REVIEW_2026-12-02_external_audit.md`. New tickets are in §4 (V3.2 new tickets): AND9, AND10, SV7, MAP6, RL7, REV0, GIT1, CI1. Habits adopted:
- **Check the plan against the tree.** Before a wave starts, `tools/coord.py audit` and the board are read, so a ticket already merged is not planned twice.
- **Platform rules are tickets, not surprises.** Play deadlines, WebView limits and GPU memory have an owner and a gate (AND9, AND10, SV7, MAP6, RL7).
- **Repository weight is watched, never rewritten without the owner** (GIT1).
- **Facts from outside are verified at the source before they enter the plan** (the Play target level was checked on Google's page; one date in the review, 1 Feb 2027 for 16 KB, was not confirmed).

## 1. Rules (one list; the archived plans' rule lists are retired)

1. **Same rules for every nation**, player and AI. Differences come from data (flavour packs, region tables, events). No nation tag in core code.
2. **Game theory on every major decision**: one evaluator for adviser and AI (DESIGN §10).
3. **War by theatre**: no selecting or dragging individual armies; infantry, cavalry and artillery stay distinct; armies are visible and move on the map, and theatre orders are given with easy map controls (owner 27 Nov, B57; LIVING_WORLD §3.2).
4. **Phone, landscape only** (owner, 28 Nov 2026, B67): test at 915x412 and 640x360, 100% and 125% text, 44 px targets, no overflow, map ≥ 55% of the width with a panel open, rail plus top strip ≤ 15%. Rules: docs/LANDSCAPE.md.
5. **Offline first** (owner 27 Nov, B41): the whole game works without a connection; online extras (ads, cloud saves, the Historian, store) are welcome but never inside the simulation. **Full app** (B20, B46, B122): the Godot Android app is the game (simulation in C#, screens in GDScript). JS reference note: until G6 the Vite and single-file builds of the JavaScript game are kept only as the reference for parity.
6. **Saves**: old saves need not load until the first alpha (owner, 24 Nov). A save made by a build must load in that build and continue **exactly** (the stress tier checks this). From the alpha on, saves of the same release line load (SV5).
7. **Randomness only from `rng()`**; previews never draw from it. No scratch value is read in a month in which it was not recomputed.
8. **Stated effects are applied effects**, no more and no less.
9. **Ids from data**: provinces, nations and regions are read from tables; an event whose actors no longer exist does not fire.
10. **Conservation**: goods, money and people have a source and a sink.
11. **Art from allowed sources only**: our own, AI-made with prompt on record (owner 27 Nov, B42), PD, CC0, OFL, MIT, ISC, Apache-2.0 or BSD, each in `docs/ASSETS.md`. No raw Correlates of War files in the public repository.
12. **Plain English** on screen; a disabled button says why.
13. **Owner's standing wishes**: nation flags; a Settings cheat adding £100 million per press in **test builds only**, removed from the public release (B51, CHEAT1); Android first (B20, replaces "web only, no APK"); a modern UI with the Devlet-i Âliyye old-book look as an optional theme (A18).
14. **Budgets** (until PL8 measures a phone; rewritten for the daily clock by DAY0/DAY9): simulation ≤ 4 ms per day at 1926–36 on the C# engine (JS reference today ≤ 90 ms per month median on CI; Godot Gate 2: C# month within 2.0x of the JS month at 1936 on the same box, both numbers reported); map frame ≤ 17 ms median, ≤ 25 ms p95 on the A56; app package within Google Play's limits (base module ≤ 200 MB compressed; large media in asset packs or loaded on demand; owner 27 Nov, B50: no 3 MB cap), kept as small as practical because big installs lose players; save ≤ 300 ms blocked screen and load ≤ 3 s (the old 1 MB save cap retires with SV1/SV3). Baseline 1 Dec 2026, seed 7 SWI: worst month 87 ms, largest save 955,898 B. If PF0 chooses the monthly fallback, the per-day budget is replaced by ≤ 130 ms worst month.
15. **Process**: one ticket, one branch `t/<id>-<slug>`, one PR; a ticket names its state-hash change and why; CI decides pass or fail; no merge with a red stress run on the same base (from QA1). Engine PRs also state `stateCoreHash` before and after; an additive ticket leaves it unchanged with its flag off (QA7).
16. **Clock-agnostic systems** (v3.1): a system written or rewritten from now on is a step `step(state, dt)`, `dt` being the fraction of a month (1 today, 1/30 after DAY1). Rates are per month times `dt`; thresholds use accumulators, never `t%n`. A fixture runs each new system at `dt=1` and at thirty steps of `dt=1/30`; totals agree within 1%.
17. **Additive state** (v3.1): new state lives under `ext` (`G.ext`, `c.ext`, `p.ext`; `p.x` is the map coordinate), gets its default in `ensureExt`, and is switched on by a flag in `G.ext.rules`. No field is renamed, retyped or removed except by a ticket that says so and migrates saves.
18. **Finite numbers** (v3.1): no non-finite number enters the saved state; the stress tier walks the state every 12 months and fails on the first one, naming field and month (QA6).
19. **Deep simulation, few levers** (owner, 1 Dec 2026): every page opens on a few controls, each showing cost → lever → effect, with the adviser's suggestion marked; the depth is one tap below, every effect number opens its causes (DESIGN §11).

## 2. Re-evaluation of the previous plan

| Previous choice | Verdict | Change |
|---|---|---|
| Foundations first (CI gates, saves, source split) | **Keep** | Add stability: four engine bugs found by the stress tier go first (FX1–FX4) |
| Alpha as a narrow Punjab grain scenario | **Keep, but not alone** | The owner plays every Pages build from now (QA5); the alpha stays the tutorial slice |
| Grow to 230–260 provinces after the pilot | **Keep with a new gate** | Month time is already over budget in the 1930s on many seats (Node p95 164 ms); province batches MP7+ wait for perf headroom (PF1–PF3) |
| Design specified system by system | **Incomplete** | Missing: demography as a hub, religion, national flavour packs, naval races, war exhaustion, trade policy, money and banking, history ledger. Added in DESIGN and in new tracks DM, NF, NV, TR, FI |
| Programmes (Tanzimat, Meiji, unification) as the flavour vehicle | **Keep inside a wider frame** | Flavour packs (NF) hold programmes, decisions, modifiers and AI inclinations as data |
| Old targets (wars 30–45, states destroyed 8–15) | **Retired** | Targets from COW by kind and decade (§T) |
| Milestones M0–M8 | **Renamed Stages S0–S8** | "M" clashed with the old art tickets M0–M7 and the military tests `test_m*.js` |
| Review four times a day with merges by Claude | **At risk** | This session's merge attempt was refused by the permission classifier; the owner merges, or allows Claude's merges for the scheduled review |

## 3. Waves and gates (v3.1; replaces stages S0–S8)

> **JS reference note.** Waves 0–4 below were the order of work for the JavaScript build; in Godot they are replaced by phases G0–G7 (§G). Ticket-by-ticket order: `docs/ROADMAP.md` §2, to be regenerated from this section (ticket on the plan PR). Every gate also needs §3.5 (owner play session).

| Old stage | Now |
|---|---|
| S0 | Wave 0 and Wave 1 |
| S1 | Wave 2 (map) |
| S2 | Wave 2 alpha |
| S3 | Wave 3, performance first |
| S4 / S5 / S6 | Wave 3A / 3B / 3C |
| S7 | Wave 3 batches (MP11–MP13), Wave 4 (art, scenarios) |
| S8 | Wave 4 release |

### 3.0 Presentation reset (owner approved 4 Dec 2026, ledger B94; runs before and beside Wave 1 leftovers)

Goal: the game looks and feels like a modern grand strategy game on the Galaxy A56 before anything else grows. Detail: `docs/retro/DIRECTION_2026-12-04.md`.

1. **Map first:** MAPDATA1 #144, MAP1 #114, MAPLOOK1 #374, MAPFEEL1 #373, MAPPERF2 #350, then MAP2 #115 and MAP3 #116 with real unit and building art.
2. **Figma first for screens:** FIG1 (tokens and frame set), FIG2, FIG3. The owner approves a screen in Figma before Codex builds it.
3. **Blender night job:** BLN1 scaffold, BLN2 terrain relief, BLN3 land units, BLN4 ships, BLN5 buildings; era looks 1836, 1870, 1914; nation colour masks.
4. **Nation brain in parallel (rule 1: same rules for every nation):** AI1 evaluator, NB1 goals and character data, AI2, NB2 war warning meter.
5. **Less owner work:** AUTO1 auto-merge for green hash-neutral PRs the owner approved, AUTO2 start agents from GitHub, AUTO3 daily digest.
Ticket numbers: FIG1 #558, FIG2 #559, FIG3 #560, BLN1 #561 to BLN5 #565, UNIT1 #566, NB1 #567, AI1 #568, AI2 #569, NB2 #570, AUTO1 #571, AUTO2 #572, AUTO3 #573.
6. **Process freeze:** until the owner signs off the presentation on the A56 (30-minute session), no new CI, process or documentation tickets are opened, except for fixes to what exists. Engine feature tickets wait unless they are in items 1 to 5.
7. **Gate P:** map at 915x412 shows relief, borders, units and buildings; pan and zoom feel smooth on the A56; three screens built from approved Figma frames; owner says yes.
8. **Map and look owner (owner, 4 Dec 2026, B104–B107):** Claude owns every map and look ticket, with full briefs for Claude Sonnet and Haiku agents; the Figma map frame is redesigned as a real atlas first; armies are tabletop pieces; map option B, a gentle tilt up close (B108, #647); until Fri 11 Dec 2026 at least 7 of every 10 merged changes are visible on the phone. Order: `docs/MAP_LOOK_ORDER.md`.

### 3.1 Wave 0: unblock (days)
Merge or close every open PR with green CI (first #471, the `ext` scaffold). Owner settings: PB2 branch protection, Pages on.

### 3.2 Wave 1: foundations, fixes, file split, Android baseline
- **CI and repo:** PB2–PB5, PL1, PL2 (delete `simulation.ts`, `migrate.ts`; keep `types.ts`), PL6, PL7, SEC1, QA1–QA4, **QA6**, **QA7**.
- **Engine fixes:** FX1 (#27) first (blocks SV4 and every resume claim), FX2–FX4, CA1.
- **File split:** PL3a, PL3b, PL4, PL5, WD1, NF0, FX5, NF1. `econMonth` is split into named steps in its present order (first step of rule 16). Splits are done by a script that moves whole functions and checks both hashes (`docs/AUTOMATION.md`).
- **Saves and UI:** SV1–SV4, **SV6**, FX6, UI10, UI11, AUD3.
- **Simulation off the screen thread:** **VM1**, then AND7 (#91) once SV6 has merged.
- **Android gate:** AND3 (#80) in week 1 so the owner tests on the Galaxy A56 throughout, AND4 (#81), AND5 (#86), AND6 (#90), PL8, PL9 (#141), DEP1 (#142), **MAP0**.
- **Android and Play hardening (v3.2):** AND9 (API 36, safe areas, back), AND10 (16 KB check), SV7 (native save backup, after SV1), CI1, GIT1. MAP6 follows MAP0; RL7 and REV0 start early because they have waiting time (14 days, owner's console check).

**Gate:** stress tier green (0 crashes, 0 invariant breaks including QA6, 0 resume divergences, 0 phantom income); `ui_sweep.py` 0 violations; AND4 and PL8 pass on the A56; owner picks the map engine (MAP0).

### 3.3 Wave 2: daily clock, true map, evaluator, alpha
- **Speed test first:** **PF0** before DAY3–DAY7.
- **Daily clock:** DEC1 (#89), DAY0 (#104), DAY1 (#105, with a save epoch; `G.t` stays derived from `G.day` until RL1), DAY2–DAY7 (DAY5 ports the rule-16 steps from PL3), DAY8 (#112), DAY9 (removes writes to `G.t`), BAL1.
- **True map:** MP1a/b/c, MP2–MP5, MAPDATA1 (#144), SEA1 (#149).
- **Living map and UI shell:** MAP1 (with a map-mode picker), MAP2–MAP5 (#136), AND8 (#92), UIR1 (#145), **UIR2**, **UIR3**, UI2, UI4, UI5, MP14.
- **Evaluator:** AI1–AI6, UI3.
- **Alpha (end of the wave):** FD2, FD3a/b, FD4, FD5, UI1a, UI9, SC1 (Punjab grain tutorial), RL1, RL3, QA5.

**Gate:** DAY9 stress green at ≤ 4 ms per day (or PF0's fallback budget); A56 pan and zoom p95 ≤ 25 ms; owner approves the 184-province map (MP2), the modern UI (AND8) and the alpha (five testers' pass marks; owner has played three Pages builds).

### 3.4 Wave 3: deep systems and calibration
Performance first, then province batches: PF1–PF3, SO4, MP6–MP13, HP1 (#147, its own gate: ≤ 4 ms per day at the full count), HP2 (#148).

| Sub-wave | Tickets | Gate (§T) |
|---|---|---|
| **3A Economy, food, demography** | WD2–WD5 (#11), CA2–CA4, FD6, FD7, EC1–EC6, TR1–TR3, FI1–FI3, DM1–DM6, SO1a, SO3, CA5 | Population within 15% of Maddison; literacy bands; famines and defaults per century; price index 0.6–1.8 |
| **3B Politics and programmes** | PO1–PO6, **PO7**, SOC2, RS1–RS9, **RS10** | ≥ 10 reforms per century; Japan, Ottoman, Germany, Italy windows on ≥ 6 of 8 seeds |
| **3C Diplomacy, navy, war** | DP1–DP7, NV1–NV3, MI1–MI4, MI6–MI11 | War counts by kind and decade in COW bands; war length p90 ≤ 48 months; CHI ≤ 15% GP by 1900 |
| Dashboards (alongside) | UI1b, UI6, UI7, UI8, UI12, UI13, CAUSE1, PROG2 | EC6 drill-down sums match |

3A, 3B and 3C run in parallel lanes as their dependencies merge. **Time limit:** each sub-wave gets a calendar budget set at its start (first estimate from the measured merge rate). When it runs out, any target still outside its band is logged in `docs/STATUS.md` as a known gap with its numbers and a ticket, and the wave closes; the band is not widened. The full 316-century stress run closes Wave 3.

### 3.5 Owner play session (every gate)
The owner plays one campaign of at least 30 minutes on the A56 build of the gate and writes three to ten lines on what felt wrong or slow. Claude turns each line into a ledger row and a ticket. A gate is not passed without it.

### 3.6 Owner Phase 1–4 tickets (#462) on plan tickets
| Ticket | Owner wording | Plan ticket |
|---|---|---|
| #463 P1a | `ext` namespace, core hash | Kept (PR #471); rules 15 and 17 |
| #464 P1b | Production methods | EC1 |
| #465 P1c | Infrastructure and market-access penalties | FD2, FD6 |
| #466 P1d | Local vs market price | FD6 (all 31 goods) |
| #467 P1e | Construction sector queue, private investment pool | EC2, with DAY4 |
| #468 Phase 2 | Interest groups, clout, approval, bureaucracy, institutions, probabilistic laws | PO1–PO3, PO7 |
| #469 Phase 3 | Innovation spread, tech modifiers, trade routes, tariffs, convoys, diplomacy, infamy | RS1, RS10, TR1, NV1, DP1–DP3 |
| #470 Phase 4 | Frontline warfare and mobilization | MI3, MI9, MI10, MI11, with DAY3 |

### 3.7 Releases in steps (scope unchanged)
- **Alpha:** end of Wave 2 (Pages build and test APK).
- **1.0 (Play Store):** Wave 3A done, plus the war and politics already in the game, Wave 4 release tickets (RL2, RL4–RL6, REL1, REV1–REV3, CHEAT1, SC5).
- **1.1, 1.2, 1.3:** Wave 3B, Wave 3C, then the Wave 4 flavour, media and online extras, as updates. Saves of the same release line load (SV5).

## 4. Tickets

> **JS reference note.** These rows describe each ticket as planned for the JavaScript build; build steps that name PixiJS, Vite, Capacitor, Playwright, IndexedDB, the worker or the WebView are reference only. The design and acceptance intent carries to the Godot successor in §G and GODOT_TICKET_MAP.md.

Size: S under 60k tokens; M one day; L split first. "After": tickets that must merge first. A ticket becomes a GitHub issue labelled `ticket` when its "after" list has merged. ✔ done, ◐ PR open.

### QA Quality and stress (Claude writes tooling; Codex fixes what it finds)
| ID | Ticket | Size | After | Done when |
|---|---|---|---|---|
| QA1 | Stress tier: `tools/stress/` and `stress.yml` (316 centuries, resume checks, fuzzing, interface sweep of 62 nations) ◐ branch `t/stress-harness` | S | — | Merged; weekly run on main; report in the job log |
| QA2 | Conservation checks in the stress runner: goods (supply = use + stock change + loss), money (minted, destroyed, external flows), people (births − deaths ± migration) | M | QA1 | Report sections for each; zero breaches on main after FX1 |
| QA3 | Resume checks in the full tier (seed 7 at months 240 and 720) | S | FX1 | Full tier fails on divergence |
| QA4 | Per-run JSON as a release asset of the weekly run, so reviewers without artifact access can read it | S | QA1 | Asset attached |
| QA5 | Owner playtest loop: each Pages build has a feedback link; owner notes become `feedback` issues | S | PB5 | Three owner sessions recorded |

### FX Fixes from the stress tier (engine lane, label `balance` where outcomes change)
| ID | Ticket | Size | After | Done when |
|---|---|---|---|---|
| FX1 (#27) | **Phantom factory output and resume divergence.** In `econMonth` production, a factory skipped by `if(f.lv<=0\|\|!goodOK(c,f.g))continue` keeps last month's `_out`, `_e`, `_im`; settlement then pays revenue on output never made (64 level-0 factories at 1856, 104 at 1896 on seed 3) and, because `_im` is not saved, a loaded game prices inputs differently (40 of 948 resume checks diverge). Zero them on skip; compute `im` where used | S | — | Stress: 0 resume divergences, 0 level-0 factories with output; hash change explained |
| FX2 | **Endless wars**: p90 62 months, max 337. Exhaustion forces talks; a stalemate past 36 months ends in a white or status-quo peace through the evaluator | M | FX1 | p90 ≤ 48, max ≤ 120 months on 128 seeds |
| FX3 | **Treasury discipline**: GBR (17 of 256 runs, ~182 months negative, low −£954k) and China (10 runs, ~319 months) run deficits for years. Find the spending path (GBR: `companyBudget` special case in `econ.js`; China: army upkeep?) and make every actor cut or borrow by the same rule | M | FX1 | No nation below zero for more than 12 consecutive months on 128 seeds |
| FX4 | **Save size**: 82 of 316 runs exceed 1 MB (max 1.18 MB). Folded into SV1 (#4), now the second engine ticket; interim trims only if SV1 slips | S | — | Max ≤ 1 MB on the stress set, or SV1 merged |
| FX5 | **Nation tags in core**: 18 tag comparisons in `state`, `econ`, `build`, `modern`, `politics` move into data (pack fields) | M | WD1 | grep finds none in core files; hash identical except where noted |
| FX6 | **Page layout sweep**: Research, Military, Politics, Nation, Works-as-page, World and Overview fail the layout audit (8,396 violations, mostly controls under 44 px and clipped labels) | M | PL3b | `tools/stress/ui_sweep.py` reports 0 for these pages at 360×740 @125% |

### PB Public repository (✔ PB1, PB6; ◐ PB2 settings, PB5)
| ID | Ticket | Size | After | Done when |
|---|---|---|---|---|
| PB2 | **Owner settings** from `docs/PUBLIC_REPO_SETTINGS.md`: branch protection on `main` (*now* off), required checks quick and full, fork-PR approval | — | — | Settings confirmed |
| PB3 | Derived calibration data only (Codex claimed) | S | — | Report regenerates without raw COW |
| PB4 | Re-run geodata in public; release `geodata-run-1` | S | PB2 | Checksums match |
| PB5 | Pages deploy (◐ #25). **Owner: enable Pages with source "GitHub Actions" before merging** (*now* off; the deploy job would fail) | S | Pages on | Game opens from the Pages address on the phone |

### PL Platform and CI (◐ PL1 #23)
| ID | Ticket | Size | After | Done when |
|---|---|---|---|---|
| PL1 | CI gates ◐ #23 (audited APPROVE) | S | — | A planted failure turns CI red |
| PL2 | CI wall-clock diet (minutes are free on a public repo): docs skip CI, 2 balanced shards, cancel superseded runs | S | PB2 | Full tier ≤ 10 min |
| PL3a | Source split, engine files: no line over 300 chars, no file over 600 lines | M | PL1 | Hash identical on seeds 3 and 7 |
| PL3b | Source split, interface JS and CSS | M | PL3a | Layout and Playwright tests pass |
| PL4 | Province ids as data (~350 literals to region tables) | M | PL3a | No province literal in engine code |
| PL5 | ESLint minimal and `@ts-check` on `G`, nation, province | M | PL3b | Zero errors |
| PL6 | Tests into `tests/engine` and `tests/browser`, one quiet runner | S | PL3b | CI uses it |
| PL7 | Outcome policy: hash for refactors only; features judged by the §T table from the seeds and stress tiers | S | PL1, QA1 | Seeds tier writes §T to the run summary |
| PL8 | Phone bench: `?bench` mode, Playwright 4× CPU throttle in CI, owner runs it on the Galaxy A56 | M | SV1 | First phone numbers in `docs/PERF.md` |

### SV Saves
| ID | Ticket | Size | After | Done when |
|---|---|---|---|---|
| SV1 | IndexedDB saves, worker compression, file export and import | M | PL1 | 5 MB save round-trips; ≤ 300 ms blocked screen |
| SV2 | Save epoch 2: delete legacy repair, decode paths and `testdata/` legacy fixtures; refuse older saves with a plain message | M | SV1 | Legacy code and fixtures gone |
| SV3 | Lossless compact encoding (ideology arrays, pops column-wise, derived fields out) | M | SV2 | Save → load → continue identical |
| SV4 | Save/resume invariance in the quick tier | S | FX1 | In quick tier |
| SV5 | From the alpha: same-release-line saves load | S | RL1 | Test loads the previous alpha save |

### PF Performance (new)
| ID | Ticket | Size | After | Done when |
|---|---|---|---|---|
| PF1 | Profile the slowest months (worst single month 1.1 s; JAP and FRA seats 200 ms/month in the 1930s) by system, from the stress seeds | S | QA1 | Table of causes in `docs/PERF.md` |
| PF2 | Fix the top two causes (caching, quarterly demography for small pops, bounded histories) | M | PF1 | Node p95 ≤ 110 ms |
| PF3 | Pop merging (SO4) if PF2 is not enough | M | PF2 | Node p95 ≤ 90 ms; outcomes within bands |

### MP Map and provinces (detail: MAP_PROVINCES_PLAN, ART_MAP_GPT_PLAN). M2a crosswalk ✔ (private PR #17; public issue #26 to be re-scoped as MP1a)
| ID | Ticket | Size | After | Done when |
|---|---|---|---|---|
| MP1a/b/c | Historical shapes at 184 with evidence notes: Europe and Middle East / Asia / Americas and Africa | M each | — | `cuts.geojson` notes; ART plan M2 checks |
| MP2 | Owner checkpoint: preview build, contact sheets, `adj_diff.md` | S | MP1 | Owner approves |
| MP3 | Adjacency switch and straits table | M | MP2 | 8-seed table not worse by 10% |
| MP4 | `provinces.csv` generates `world.js` | M | PL4, MP3 | Byte-identical rerun |
| MP5 | Pilot 186: Lombardy/Venetia, Peshawar/Kashmir | M | MP4, FD2 | Cede Lombardy, Venetia stays Austrian |
| MP6 | Seam list from COW Territorial Change v6 and the OHM diff | M | owner data | Every 1836–1936 transfer mapped |
| MP7–MP10 | Batches: Italy and Germany; Balkans and Black Sea; successor-state regions; Punjab and North India | M each | MP5, MP6, **PF2** | Budgets, tap probe, calibration by decade and region |
| MP11–MP13 | Middle East and Africa; East and South-East Asia; Americas | M each | MP10 | Same |
| MP14 | Small-province play on the phone (chooser, search, labels from regional zoom) | M | MP5 | Tap probe passes |

### WD World data and NF national flavour (new track NF)
| ID | Ticket | Size | After | Done when |
|---|---|---|---|---|
| WD1 | Nation table as data (tags, capitals, government, status, colours, formables, dormant nations) | M | PL4 | Generated; hash identical |
| WD2 | Culture **and religion** by province for 1836, with sources | M | MP4 | Regional review table |
| WD3 | Resources and terrain checked against Natural Earth and HYDE cropland | M | MP4 | Changes listed |
| WD4 | Successor states: cores and conditions (Baltic, Poland, Czechoslovakia, Yugoslavia, Arab states, Ireland) | M | MP9 | 1918–22 states appear on 6 of 8 seeds after a Great War |
| WD5 | 1836 population and GDP by province from HYDE and Maddison (WD5a issue #11 open) | M | MP4 | Totals within 10% of Maddison |
| NF0 | Flavour-pack schema and loader: modifiers, AI inclinations, programmes, decisions, start notes, challenge, unit and ship names | M | WD1 | Schema test; packs for 3 nations load |
| NF1 | Move every nation-specific rule into packs (with FX5) | M | NF0 | No tag tests in core |
| NF2 | Great-power packs: GBR, FRA, PRU, AUS, RUS, OTT, USA | M | NF1 | Owner check against DESIGN §9.3 |
| NF3 | Asian packs: JAP, CHI, PUN, SIA, PER, plus the princely-state template | M | NF1 | Owner check |
| NF4 | Regional templates: German and Italian minors, Balkans, Latin America, Africa, Central Asia | M | NF1 | Every nation has a pack or template |
| NF5 | Decisions as data (Corn Law repeal, serf emancipation, Alaska sale, Janissary abolition, canal concessions) open to anyone meeting the conditions | M | NF0, HI1 | 20 decisions; same rules |

### DM Demography (new)
| ID | Ticket | Size | After | Done when |
|---|---|---|---|---|
| DM1 | Religion on pops (data from WD2), with state religion and tolerance laws | M | WD2 | Saves and UI show it |
| DM2 | Vital rates: births and deaths from nutrition, health services, urbanisation, literacy (demographic transition) | M | DM1 | Population by region and decade within 15% of Maddison on 6 of 8 seeds |
| DM3 | Promotion and demotion review (factory workers, clerks, bureaucrats) | M | DM2 | Type shares by 1900 within bands |
| DM4 | Migration and emigration on one rule (with SO1b) | M | DM2 | Conservation test; Atlantic emigration by decade |
| DM5 | Manpower link: mobilisation and casualties remove workers and change births | M | DM2, MI3 | Fixture: a long war lowers output and population |
| DM6 | Demography page and lens | M | DM2 | Phone layout check |

### FD Food, freight and markets (◐ FD1 #22)
| ID | Ticket | Size | After | Done when |
|---|---|---|---|---|
| FD1 | B1 freight graph and save/resume comparison ◐ #22 (audited: merge after PL1 so its full run passes the hash gate) | S | — | CI green with PL1 gate |
| FD2 | Freight by route length (#5) | S | FD1 | Split route keeps freight |
| FD3a/b | Grain stocks, harvests, storage; relief and emergency imports | M each | FD2 | A silo cannot release more than it holds; relief cannot create grain |
| FD4 | Punjab grain scenario | M | FD3b | Playable from the start screen |
| FD5 | Paired 3- and 24-month runs; famine 2–8 per century | S | FD4 | Table |
| FD6 | Freight and prices for all goods | M | FD5 | Price indices 0.6–1.8 |
| FD7 | Routes lens and trade ledger UI | M | FD6 | Phone layout check |

### TR Trade policy (new) and FI Finance (new)
| ID | Ticket | Size | After | Done when |
|---|---|---|---|---|
| TR1 | Tariff schedules by good group; free-trade and protection laws through bills | M | FD6, PO2 | Trade war fixture |
| TR2 | Canals and straits as conditional world projects (Suez, Panama, Kiel; Straits regime) | M | FD6 | Suez opens 1860–1880 on 6 of 8 when funded |
| TR3 | Treaty ports, unequal treaties, extraterritoriality, customs unions | M | DP1 | China and Japan fixtures |
| FI1 | Money standard choice (silver, bimetallic, gold) and central bank | M | EC3 | Panic halves with a central bank |
| FI2 | Panics spread through creditors and trade partners | M | FI1 | 1873 and 1929 contagion fixtures |
| FI3 | Creditor control after default (customs administration) | M | EC3 | Ottoman and Egypt fixtures |

### EC Economy (detail [archive: engine plan C1–C4, G1–G2])
| ID | Ticket | Size | After | Done when |
|---|---|---|---|---|
| EC1 | Production methods, textile chain first | M | FD6 | Shortage flips profitability |
| EC2 | Private investment, shares, rival capacity | M | EC1 | A queued rival changes the decision |
| EC3 | Debt maturities, refinancing, default (test AI cash shortage first) | M | FX3 | 2–6 defaults per century; Ottoman 1–3 of 8 |
| EC4a/b | Commodity coverage with conservation fixtures | M each | EC1, QA2 | Fixtures pass |
| EC5 | Steel spread fix | S | CA1 | Top-8 steel shares within 2× of COW |
| EC6 | Dashboard numbers reconcile | S | EC4b | Drill-down sums match |

### SO Society and PO Politics
| ID | Ticket | Size | After | Done when |
|---|---|---|---|---|
| SO1a | Schools, colleges, skills, method adoption | M | EC1 | Trained province adopts sooner |
| SO1b | Migration (merged into DM4) | — | — | — |
| SO2 | Public health and mortality (merged into DM2) | — | — | — |
| SO3 | Culture acceptance, assimilation, minority grievance, religion | M | DM1 | Regional table |
| SO4 | Pop merging (as PF3) | — | — | — |
| PO1 | Group influence from jobs, ownership, franchise | M | DM3 | Provinces react differently to one bill |
| PO2 | Bills, coalitions, amendments, votes | M | PO1 | Pivotal group decides |
| PO3 | Services and grievances | M | PO2 | Unfunded mandate shows a shortfall |
| PO4 | Elections and franchise | M | PO2 | ≥ 10 reforms per century |
| PO5 | Rebellion, secession and civil war as one rule (*now* only the scripted US civil war) | M | PO1 | Civil wars by decade vs COW intra-state |
| PO6 | Cabinet and government review | S | PO2 | Owner check |

### RS Research and programmes (✔ A5, A6, A6b, C0, C1 Tanzimat)
| ID | Ticket | Size | After | Done when |
|---|---|---|---|---|
| RS1 | Tech prerequisites and eras | M | — | No tech before its prerequisites |
| RS2 | Military tech adoption vs COW | S | RS1 | ±10 years |
| RS3 | Meiji on the programme engine | M | RS1 | Japan westernises 1866–85 on 6 of 8 (*now* 81% of runs) |
| RS4 | German unification routes | M | MP7 | Germany 1866–75 on 6 of 8 |
| RS5 | Italian unification phases | M | MP7, RS4 | Italy 1859–72 on 6 of 8 |
| RS6 | Programmes panel UI | M | RS3 | Phone check |
| RS7 | Programme validation, 8 seeds | S | RS5, EC3 | Targets |
| RS8 | Variants: China, Siam, Egypt, Persia | M | RS7 | Each on ≥ 3 of 8 |
| RS9 | Diffusion and inventions inside windows | M | RS1 | First adopter varies across seeds |

### DP Diplomacy and NV Navy (NV new)
| ID | Ticket | Size | After | Done when |
|---|---|---|---|---|
| DP1 | Executable treaty clauses, transit first | M | FD6 | Treaty changes freight and cash |
| DP2 | Negotiation: accept, counter, defer, refuse | M | DP1, AI1 | Fixture passes |
| DP3 | Subjects, blocs, colonial administration (India's princely states as clauses) | M | DP2 | A subject can refuse on autonomy |
| DP4 | Alliances calibrated to COW | S | CA1 | Within bands |
| DP5 | Congresses and coalitions | M | DP2 | ≥ 3 congresses per century |
| DP6 | Spheres and ranking review (*now* China a great power in 49% of runs by 1900) | S | EC6 | NMC top 8 at 1914 on 6 of 8 |
| DP7 | Influence as a currency (market access, investment rights, crisis backing) | M | DP2 | Fixture |
| NV1 | Navy acting on freight: blockade cuts deliveries; patrol protects lanes (was MI5) | M | FD6 | Blockade fixture |
| NV2 | Naval races and arms-limit treaties (repeated game) | M | NV1, AI3 | Race and treaty both occur across seeds |
| NV3 | Coaling stations and naval bases as reach | M | NV1 | Fleets beyond reach lose readiness |

### MI Military and war
| ID | Ticket | Size | After | Done when |
|---|---|---|---|---|
| MI1 | War frequency by kind and decade (*now* 3.5 wars in the 1830s vs COW 0; 2.8 in the 1910s vs 10) | M | CA1, FX2 | Each decade within COW ± 50% |
| MI2 | Army sizes vs COW NMC (*now* China and the USA in the top 8 in 93–94% of runs) | S | CA1 | Rank correlation ≥ 0.7 at 1914 |
| MI3 | Theatre supply through procurement and freight | M | FD6 | Shortfall lowers readiness |
| MI4 | Peace valuation and clause executor | M | DP1 | Mutually better settlement accepted |
| MI6 | Successor-state wars 1918–22 | M | WD4 | 1910s wars in band |
| MI7 | Great War audit | S | MI1 | Outbreak 1905–1920 on 6 of 8 |
| MI8 | Colonial wars (*now* the "take a colony" goal is never used) | M | HI4 | Extra-state wars per decade within ± 50% |
| MI9 | War goals in use: free a people, make a vassal, humble (*now* 83% of wars are "take a province") | M | MI4 | Goal mix report |
| MI10 | Casualties and manpower drain (with DM5) | M | DM5 | Long wars cost population |
| MI11 | Mobilisation economy in total war (factories to arms, rationing) | M | MI3, EC1 | Great War fixture |

### HI History and events
| ID | Ticket | Size | After | Done when |
|---|---|---|---|---|
| HI1 | Events as data using region tables and actor roles | M | PL4 | No province literal in events |
| HI2 | Journals: stage, actors, deadline, durable outcome | M | HI1 | Closes cleanly when its state dies |
| HI3 | Unification with consent and integration | M | RS5 | Failed vote leaves state coherent |
| HI4 | Colonisation and the Scramble | M | MP11 | Partition by 1914 on 6 of 8 |
| HI5 | Post-war settlement and new states | M | WD4, MI4 | Owner check |
| HI6 | Regional anchors (Punjab 1839–49, India 1857, Meiji, Taiping) | M | HI2 | Owner check |
| HI7 | Event audit: each of 104 events and 79 dispatches checked for stated = applied effects, history's choice and AI weight | M | HI1 | Table in docs |

### AI Evaluator
| ID | Ticket | Size | After | Done when |
|---|---|---|---|---|
| AI1 | Evaluator core (legal actions incl. waiting, payoffs by horizon, runner-up, reversal) | M | — | Fixture; same output for adviser and AI |
| AI2 | Building and budget through the evaluator | M | AI1, FX3 | No AI treasury below zero from construction |
| AI3 | War and peace | M | AI1, MI4 | War counts in bands |
| AI4 | Bills and programmes | M | AI1, PO2 | Owner check |
| AI5 | Caching and caps | S | AI3 | Month within budget |
| AI6 | Personalities from pack inclinations | S | AI1, NF0 | Seeds differ by personality, not by tag code |

### UI Interface
| ID | Ticket | Size | After | Done when |
|---|---|---|---|---|
| UI1a | Comprehensive dashboard: scorecard and trends | M | SV1 | Phone check |
| UI1b | Drill-down to provinces | M | UI1a, EC6 | Sums match |
| UI2 | Search, region chips, recents, pins | M | PL3b | Any province in ≤ 3 taps |
| UI3 | Decision sheet with the evaluator's table | M | AI1 | Owner check |
| UI4 | Lenses incl. historical and religion | M | MP2 | Pan budget |
| UI5 | Shared components and page headers | M | PL3b | First action within 520 px |
| UI6 | Ledger with debts | S | EC3 | Owner check |
| UI7 | Treaty builder | M | DP2 | Owner check |
| UI8 | Military page: theatres and peace offers | M | MI4 | Owner check |
| UI9 | Coach and tutorial for the Punjab scenario | M | FD4 | 4 of 5 testers finish unaided |
| UI10 | Accessibility checks in CI | S | PL6 | Browser tier |
| UI11 | Page layout sweep in the browser tier (with FX6) | S | FX6 | Required check |
| UI12 | History ledger: results against real history | M | UI1a | Owner check |
| UI13 | Chronicle timeline | S | UI1a | Owner check |

### AR Art, SC Scenarios, CA Calibration, RL Release
| ID | Ticket | Size | After | Done when |
|---|---|---|---|---|
| AR1–AR8 | Icons, emblems and flags, coasts and sea, relief, cities and infrastructure, war on the map, scenes, credits [ART_MAP_GPT_PLAN] | M each | as v1 | As v1 |
| SC1 | Punjab grain packaging | S | FD4 | One tap |
| SC2 | Every-nation parity runs | M | S4 | Differences explained |
| SC3 | Start screen with scenarios and notes | S | SC1 | Owner check |
| SC4 | Sikh Empire 1839 scenario | M | HI6, MP10 | Owner check |
| SC5 | Bookmarks 1861, 1871, 1914 from calibrated seeds | M | S6 | Each bookmark's outcomes in bands |
| CA1 | Like-for-like calibration (wars by kind, India apart) (#6) | S | — | Regenerated from clean checkout |
| CA2 | `docs/TARGETS.md` from COW, Maddison, HYDE (§T) | S | CA1 | Used by seeds and stress tiers |
| CA3 | GDP and population by region and decade | M | CA2 | Report |
| CA4 | Weekly calibration report (merged into the stress report) | S | QA1 | In the report |
| CA5 | Literacy calibration (*now* 1900 medians GBR 55, FRA 48, RUS 8 against ≥ 60, ≥ 60, 20–45) | S | SO1a | In band on 6 of 8 |
| RL1 | Alpha build, feedback template, five testers | S | S2 | Pass marks |
| RL2 | PWA | M | AR4 | Installs offline on Android |
| RL3 | Phone gate on the Galaxy A56 | S | PL8 | Within budgets |
| RL5 | Release notes from PR titles | S | PL2 | Each release |
| RL6 | Version stamp and feedback link on the Pages build | S | PB5 | Owner check |

### AN Android and platform, MD media, RL release additions (owner, 27 Nov 2026: ledger B20, B24, B25, B27, B28)
| ID | Ticket | Size | After | Done when |
|---|---|---|---|---|
| AND3 (#80) | Debug APK built by CI on every merge | S | — | APK installs on the A56 |
| AND4 (#81) | PixiJS map phone test: go, or plan Godot | M | AND3 | Owner's go or no-go on the A56 |
| AND5 (#86) | Redo AI Studio's reverted ideas as reviewed tickets | S | — | One child ticket per idea |
| AND6 (#90) | Android app basics: back button, sound pause, storage, splash | S | AND3 | Checked on the A56 |
| AND7 (#91) | Month in a background worker | M | PL3a | Hash identical; 60 fps during a month |
| AND8 (#92) | Modern UI design system (liquid glass optional) | M | — | Owner approves; child tickets per page |
| DEC1 (#89) | Decide daily progression or monthly turns | S | — | Decided daily by the owner, 27 Nov (B24) |
| MED1 (#93) | Media pipeline: pictures, unit and building sprites, budgets | M | AND4 | Sample sprite and picture through the pipeline |
| MUS1 (#94) | Music of the era | M | MED1 | 3 tracks per era, off by default |
| SEC1 (#96) | Security baseline (dependency checks, secret scanning, CSP, network only from online extras) | S | — | CI fails on a high advisory |
| REL1 (#95) | Commercial release plan for Google Play | S | — | docs/RELEASE.md with owner decisions |
| RL4 | Google Play release build: signing, closed test, listing | M | REL1, RL3 | Closed test passes |
| PL9 (#141) | Tests and tools on the full app, single file retired | M | AND3 | Every tool runs on the Vite build |
| DEP1 (#142) | Publish the Vite build on Pages and the APK on releases | S | AND3, PL9 | Pages installs as an app on the A56 |
| AUD3 (#143) | One sound system (SND cues + AUD + music) | S | — | One setting controls all sound |
| MAPDATA1 (#144) | Province geometry as a data asset for the PixiJS map | M | MP4 | Same shapes in both maps; hash unchanged |
| UIR1 (#145) | Rebuild every page on the modern design system (child ticket per page) | L | AND8 | Layout sweep passes; features keep working |
| CHEAT1 (#146) | Cheat only in test builds, removed from the Play release | S | RL4 | Release build has no cheat; test build keeps it |
| HP1 (#147) | Historical province census with sources; owner sets the target count | M | — | Table with sources; owner approves |
| HP2 (#148) | Map and engine at the historical province count; regional rollout | L | HP1, DAY2, MAP1 | Budgets hold at the HP1 count |
| SEA1 (#149) | Sea areas (zones) for fleets, trade and blockades | M | MAPDATA1 | Fleets move zone to zone; fixtures pass |
| GW2 (#150) | Historical great projects for every region and nation | M | B8, AIS1 | 3 per major nation, 1 per region |

### DAY Daily clock, MAP living map, presentation (owner, 27 Nov 2026: B24, B29, B30–B39; design in LIVING_WORLD.md)
| ID | Ticket | Size | After | Done when |
|---|---|---|---|---|
| DAY0 (#104) | Living-world design approved; DESIGN §2.1, §7, §11 and rules 3 and 14 updated | S | — | Owner approves; command model chosen |
| DAY1 (#105) | Calendar and clock (`G.day`), End Day button replaces End Month, durations as dates, save epoch | M | DAY0 | 30 End Day presses equal one old month; hash change stated |
| DAY2 | Scheduler: daily, staggered daily, smoothed daily systems in causal order | M | DAY1 | Registry test; outcomes in bands |
| DAY3 | Movement and war daily | L | DAY2 | War counts and lengths in bands |
| DAY4 | Construction daily, railway segments | M | DAY2 | Build counts in bands |
| DAY5 | Economy daily (staggered production, smoothed prices, daily cash flow) | L | DAY2 | §T economy targets in bands |
| DAY6 | Pops, society, politics daily | M | DAY5 | Population, literacy, reforms in bands |
| DAY7 | Research, diplomacy, events and AI daily | M | DAY2 | Event counts and war frequency in bands |
| DAY8 (#112) | Date controller: pause, speeds, auto-pause, month progress bar | S | DAY1 | Owner check on the A56 |
| DAY9 | Remove `G.t`, rebalance, 4 ms per day budget | M | DAY3–DAY7 | Stress tier green |
| MAP1 | PixiJS map renderer, layers, level of detail | L | AND4 | Pan p95 ≤ 25 ms on the A56 |
| MAP2 | Armies and fleets moving on the map, battles, sieges | L | DAY3, MAP1 | Owner check |
| MAP3 | Infrastructure and buildings on the map, scaffolding, trains | M | DAY4, MAP1 | Owner check |
| MAP4 | Fronts, occupation, cities by size, canals | M | MAP2 | Owner check |
| MAP5 (#136) | Theatre controls on the map (draw-an-arrow orders, one-tap stances, army card, battle moments, undo) | M | MAP2, DAY3 | Owner finds it easy on the A56 |
| LOAD1 | Loading screen: public-domain pictures, sourced quotes, facts, progress bar | M | MED1 | 50 quotes and 50 facts with sources |
| NEWS1 | Newspaper front page from game events | M | DAY7 | Owner check |
| PROG1a (#120) | Eras that change the campaign | M | DAY7, AIS6 | Eras arrive in historical windows |
| PROG1b (#139) | National milestones and beat-history score | M | UI12, NEWS1 | 40 milestones; yearly score |
| PROG1c (#140) | Player profile, unlocks, online challenges | M | PROG1b, AIS5, REV1 | Unlocks work offline |
| PROG2 | Progress indicators on everything that grows | S | DAY4 | Owner check |
| CAUSE1 | Causal breakdown on every key number | M | UI1a | Sums match |
| SOC2 | Strata, standard of living, radicalism, interest groups, legitimacy, laws | L | DAY6, PO1 | Groups react differently to one law |
| BAL1 | Balance guardrails (price band, penalty floors, positive opening cash flow) | S | DAY5 | Fixture per guardrail |

### AIS Google AI Studio features (owner, 27 Nov 2026: B40; plan in AI_FEATURES.md; suggested agent AI Studio)
| ID | Ticket | Size | After | Done when |
|---|---|---|---|---|
| AIS1 (#125) | Historical research assistant with Search grounding | M | — | 50 quotes and 50 facts with checked sources |
| AIS2 (#126) | Newspaper templates built offline | M | — | 300 reviewed templates; filled deterministically |
| AIS3 (#127) | Design optional "Ask the Historian" | S | CAUSE1 | Owner approves or drops |
| AIS4 (#128) | Voice minister and voice orders | M | AIS3 | Owner check |
| AIS5 (#129) | Cloud save backup and sign-in | M | REL1 | Save round-trip identical; works offline |
| AIS6 (#130) | AI art pipeline: style guide, backgrounds, event pictures, portraits, sprites | M | MED1 | Style guide approved; first 20 pictures and a sprite sheet in the manifest |
| AIS7 (#131) | AI music for each era | M | MED1 | 3 tracks per era reviewed |
| AIS8 (#132) | AI video: intro and event cinematics | M | AIS6 | Intro under 30 s; game identical without it |
| REV1 (#133) | Revenue design (ads, purchases) | S | — | Owner approves the model |
| REV2 (#134) | Ads and in-app purchases in the Android app | M | REV1, AND3 | Test ad and purchase on the A56; offline unaffected |
| REV3 (#135) | Consent screen, privacy policy, Play forms | S | REV1 | Consent shown in the EU test region |

### V3.1 New tickets (owner, 1 Dec 2026, ledger B88)
| Id | Ticket | Size | After | Acceptance |
|---|---|---|---|---|
| QA6 | Finite-state invariant: stress tier walks the state every 12 months and fails on a non-finite number (rule 18) | S | QA1 | A planted NaN fails with field and month |
| QA7 | `stateCoreHash` (save without `ext` and `modelRev`) pinned and checked by `tools/check_century.py` | S | #471 | An additive PR with its flag off leaves it unchanged |
| SV6 | One save skip list shared by `ui.js` and `sim.worker.js` | S | — | Same state saves byte-identical from either thread |
| VM1 | Map summary contract: typed arrays per province (owner, controller, colour key, unrest), army and front lists, sent as changes after each tick; the map reads only this | M | SV6 | Map renders from the summary alone; transfer ≤ 1 ms per tick on the A56 |
| MAP0 | Map engine trial on the A56: PixiJS vs MapLibre GL (offline, our own province shapes), frame time, labels, taps | M | VM1, AND4 | Owner picks one; numbers in STATUS.md |
| PF0 | Daily clock speed test: DAY2 scheduler with today's systems at `dt=1/30`, measured in Node and on the A56. Fallback chosen now: if it misses 4 ms per day, the simulation stays monthly with smooth daily playback (DAY1 calendar, DAY8 controls) | M | DAY2 | Measured ms per day; owner confirms the path |
| PO7 | Bureaucratic capacity and institutions (levels, upkeep, effects) from administration spending and literacy (#468) | M | PO1 | Capacity limits reforms and services; fixture |
| RS10 | Innovation spread: techs known abroad get cheaper with trade and literacy (#469) | S | RS1 | Spread order follows trade ties in 6 of 8 seeds |
| UIR2 | Budget sheet in the cost → lever → effect style: spending sliders with money in, projected effect out (no `rng()` draw), adviser's mark, Apply and Cancel only; effect numbers open CAUSE1 | M | UIR1 | Preview equals the applied result next month; 44 px; fits 640x360 |
| UIR3 | Top bar: five headline numbers with trends, each one tap to its page, inside the 15% strip limit | S | UIR1 | Layout audit 0 violations at 915x412 and 640x360 |
| H6 | Events for Europe, the Americas and Asia built from scratch (see §R) | L | HI1 | Count and spread by region and decade in §T bands; audited by HI7 |

### V3.2 New tickets (2 Dec 2026, ledger B89)
| Id | Ticket | Size | After | Acceptance |
|---|---|---|---|---|
| AND9 (#500) | Play target API 36, edge-to-edge safe areas, predictive back | S | AND3 | HUD not clipped on the A56 at 915x412; back works |
| AND10 (#501) | 16 KB native-library alignment check in CI | S | AND3 | CI fails on a misaligned library; plugins pass |
| SV7 (#502) | Native save backup ring (3 generations, survives WebView eviction) | M | SV1 | IndexedDB wiped in a test, last save restored; empty state never replaces a backup |
| MAP6 (#503) | Map texture and GPU memory budget (compressed textures, labels, context loss) | M | MAP0 | 30-minute soak on the A56, no context loss |
| RL7 (#504) | Closed test with 12 or more testers for 14 days | S | RL1 | Play Console shows the requirement met; RL4 waits for it |
| REV0 (#505) | Owner check of Play merchant and payments eligibility | S | — | Written answer in STATUS.md before REV1 |
| GIT1 (#506) | Stop repository weight growing (raw data, screenshots) | S | — | Size report; no history rewrite without the owner |
| CI1 (#507) | Map the 16 workflows to the four tiers | S | — | Table merged; nothing deleted without a replacement |

## T. Targets (one table; measured by the seeds and stress tiers)

| Measure | Now (stress, 256 unfuzzed runs) | Target | Source |
|---|---|---|---|
| Crashes, invariant breaks | 0, 0 | 0, 0 | — |
| Save/resume divergence | 40 of 948 checks | 0 | P7 |
| Inter-state wars per decade | 3.5, 4.9, 5.8, 6.6, 6.0, 5.1, 3.5, 2.9, 2.8, 1.3, 0.6 (1830s–1930s) | COW 0, 4, 5, 8, 4, 3, 3, 6, 10, 2, 4, each ± 50% | COW Inter-State v4 |
| Wars per century, all kinds | 44.1 (22–72) | inter-state 49 ± 25%; colonial and civil counted apart | COW |
| War length | median 11, p90 62, max 337 months | p90 ≤ 48, max ≤ 120 | — |
| States destroyed per century | 17.4 (12–26) | 10–20, with causes reported | COW system membership |
| New or restored states | 3.2 | ≥ 12 (successor states 1918–22) | COW |
| Germany forms | seed 7: Aug 1866 (stress figure pending a metric fix) | 1866–1875 on 6 of 8 | — |
| Italy forms | 70% of runs, all 1859–1870, median 1861 | 1859–1872 on 6 of 8 | — |
| Japan westernises | 94% of runs; 81% in 1866–85 | 1866–1885 on 6 of 8 | — |
| Other states westernised by 1914 | 5.5 | 2–6 | — |
| Defaults per century | 0.6; Ottoman 0% | 2–6; Ottoman 1–3 of 8 | — |
| Great powers 1900 | GBR, FRA, USA, RUS, PRU ≥ 93%; CHI 49% | CHI ≤ 15% | — |
| Top-8 armies 1914 | CHI 93%, USA 94% | rank correlation ≥ 0.7 with COW NMC | COW NMC |
| Literacy 1900 | GBR 55, FRA 48, RUS 8 | GBR, GER, FRA ≥ 60; RUS 20–45 | — |
| Population by region and decade | to measure (DM2) | within 15% of Maddison | Maddison 2023 |
| Price indices | 0.70–1.35 | 0.6–1.8 | — |
| Famines | to measure (FD5) | 2–8 per century | — |
| Treasury | GBR, CHI negative for years | none below zero > 12 months | — |
| Month time (Node, CI) 1926–36 | median 109, p95 164 ms | median ≤ 90, p95 ≤ 110 | — |
| Save size | median 0.98 MB, 26% over 1 MB | ≤ 1 MB until SV1; then time budget | — |
| Interface | 0 page errors; 8,396 layout violations on 7 pages | 0 | — |

## R. Resources and outside drafts (added 2026-11-25)
- Assets: only `original`, CC0 or public-domain items; rules, sources and the manifest check are in docs/ASSETS.md. The owner or a networked agent downloads; the checker admits.
- DeepSeek files are set aside and not integrated. The missing events (Europe, Americas, Asia) are built from scratch under the H6 ticket; the determinism tool and roadmap it was to deliver already exist here as `tools/stress/`, `tools/state_hash.txt` and this plan.

## 5. Order and pace (v3.1)

> **JS reference note.** Order and pace in Godot: GODOT_PLAN §6 (launch estimate about September 2027). The list below is the JS order of 1 Dec 2026.

1. **Now (Wave 0):** merge #471 and every green PR; PB2 settings.
2. **Wave 1:** FX1 (#27) and SV6 in the engine lane, FX6 in the interface lane, QA6 and QA7 so every later PR is gated, AND3 (first APK to the A56), the split script, then PL3a/PL3b; VM1, AND7, MAP0.
3. **Wave 2:** PF0 before DAY3–DAY7; map and evaluator in parallel lanes; alpha.
4. **Wave 3:** performance first, then 3A, 3B, 3C in parallel lanes under their time limits.
5. **Wave 4** and the 1.x releases (§3.7).

Pace: estimated from the merge rate measured over the previous two weeks, re-estimated at each review (§7). The v2 figure (7–9 weeks for ~150 tickets) is withdrawn as unmeasured.

## 6. Lanes

> **JS reference note.** Lanes for the JavaScript files; Godot lanes are in §G.

| Lane | Owns | Never touches |
|---|---|---|
| E engine | `src/` engine files, `test_*.js`, `century.js` | `ui*.js`, `*.css`, `art/` |
| M map and data | `art/geo/`, `data/`, `tools/` (data and calibration), generated tables | other engine logic |
| U interface and art | `src/ui*.js`, `src/*.css`, `src/flags.js`, `art/` (not `art/geo`) | engine files |
| Q quality (Claude) | `tools/stress/`, `.github/workflows/stress.yml`, docs | game code |

A ticket that needs two lanes is split into two PRs (engine first, interface second). Automation and agent routing: `docs/AUTOMATION.md`.

## 7. Review routine (Claude, once a day and on PR events, per plan v3; scheduled task "Long Century plan review")

1. Audit every open PR with finished CI (APPROVE or CHANGES, numbered). The owner merges; ask in one line.
2. Open issues for tickets whose "after" list has merged, keeping five ready and at most one in progress per lane.
3. Read the latest stress report (weekly, and on any `stress/**` push); turn new failures into FX tickets.
4. Post a short status on the claims board.
5. Change this plan only when evidence requires it, as a docs-only PR.
