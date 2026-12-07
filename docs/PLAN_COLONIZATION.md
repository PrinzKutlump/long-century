# Plan: colonization, inhospitable land and the scramble for Africa

Status: **plan only, awaiting the owner's yes.** No game code, no state-hash change. Owner ask: ledger **B146**, Owner request issue #871 (6 Dec 2026). Planning ticket: see the PR that adds this file (ticket `Closes` line and `Ledger: B146`).

Owner's words: *"Inhospitable land should be separate from colonizable land. Inhospitable lands colour should change based on their neighboring country. Add a colonization of uncolonized land and scramble for Africa etc."*

Context: the owner decided (6 Dec) that empty and inhospitable regions (Sahara, Arctic, Greenland, deserts) are **not provinces**; the map goes to 415 provinces (Europe 150, Americas 60, East and South-East Asia 70, rest unchanged; ledger B143). The simulation stays on 184 provinces until the owner approves the real-geography shapes (GIS2e), and the split is GIS2d. The rules ports GD11 to GD17 (Codex, frozen-JS parity) must not be disturbed.

---

## 1. Three kinds of land

Every piece of land on the map belongs to exactly one class. The class is data, not a nation check (project rule 1).

| Class | What it is | Has a province record? | Can be owned? | How it looks |
|---|---|---|---|---|
| **Owned province** | Settled, governed land: population, buildings, taxes, armies. | Yes | Yes, by a power or a native state | Owner's colour |
| **Colonizable land** | Unclaimed but settleable: much of interior Africa, Central Asia, the Pacific islands, the Amazon, the Australian and Canadian interior. | Yes, as a province with no owner at the start | Yes, by claim (section 2) | Pale hatched colour of "nobody yet", turning to the owner's colour once claimed and occupied |
| **Inhospitable land** | Sahara, Arctic, Greenland, deep deserts, high Tibet-style plateau. Too empty to govern. | **No.** Not a province, no population, no buildings, cannot be claimed or taxed. | No | Drawn in the colour of its neighbour (section 3) |

Why this split: the owner's rule says empty regions are not provinces. Colonizable land is different: it *is* a province, because the scramble only makes sense if a power can pick a specific region to claim. Inhospitable land is only a tint layer, so it costs no simulation time.

**Open question for the owner (Q1):** does the 415 count already include the colonizable interior of Africa, Central Asia and the Pacific? Recommended answer: yes, they are provinces with class `colonizable`. The 415 count is then unchanged; only the tags change. If not, the count grows and B143 must be reopened.

## 2. How colonization works

### 2.1 Stages for one colonizable province

1. **Expedition.** A power with a coastal or bordering owned province orders an expedition to a colonizable province. Cost: money and time. Time grows with distance and terrain (rough: 6 months for a neighbouring province, 12 to 24 months across an ocean or desert edge). Cost is paid up front.
2. **Claim.** When the expedition arrives, the province gets a *claim* for that power. A claim alone does not count as ownership.
3. **Effective occupation.** Within a set window (rough: 24 months) the claimant must keep a post there: troops or settlers present for a set number of months, plus a small upkeep. If not, the claim lapses and the province goes back to colonizable.
4. **Ownership.** After occupation the province becomes an owned colonial province. It gets a simple colonial administration (no population stats at first; see section 4 for the phased detail).

Native resistance and disease: each colonial province rolls a small monthly attrition, higher in tropical and arid terrain. This is the same kind of rule as the existing colonial-theatre attrition in DESIGN.md, so it is reused, not new.

### 2.2 Rivalry and treaties

- **Two claims on one province** is a *dispute*. The province stays unowned, both powers see a dispute marker, and the game offers a boundary treaty (split the province or give it to one side with compensation) or a contest (war goal "take a colony", already in the war-goal list).
- **Boundary treaties** between two powers fix the border for a region. A treaty is only valid while both sides keep to it; breaking it costs relations.
- **Spheres** (section 4) are treaty areas where the other powers agree not to claim. They are paper until occupied.

### 2.3 Game theory: should a power race for a region or negotiate?

Two powers, A and B, both want the same region. Each chooses **Expand** (send an expedition now) or **Negotiate** (offer a treaty and wait). Illustrative payoffs (units of prestige-and-money value, not final numbers):

| A \ B | B expands | B negotiates |
|---|---|---|
| **A expands** | A 0, B 0 (split region 2 each, minus race cost 1 each, minus expected war cost 1 each) | A 3, B -1 (A takes all, minus its cost 1; B loses its claim and some prestige) |
| **A negotiates** | A -1, B 3 | A 1.5, B 1.5 (split region 2 each, minus talk cost 0.5 each) |

Reading the table:
- For each power, *Expand* is the better reply to either choice by the other (3 beats 1.5, and 0 beats -1). So expanding is the **dominant choice**, and both expanding (0, 0) is the outcome of greed alone.
- Both negotiating (1.5, 1.5) is better for both, but neither can trust the other to stay put. This is a prisoner's dilemma.
- **The design lever:** the game changes the payoffs, not the AI's wisdom. Three rules make *Negotiate* more attractive: (a) claims without occupation lapse (a bluff costs money); (b) a treaty signed at a conference is recognized by all signatories, so breaking it costs relations with every power at once; (c) a race that ends in war adds a large expected cost (raises the 0 to a bad outcome). With (a) to (c), the table turns into a game where *Negotiate* is the best reply to a negotiator, which gives a real choice.

The AI uses the same table with its own payoffs (its risk tolerance and its view of prestige). It is not allowed to know the other side's exact payoffs; it estimates them from the public record (claims, expeditions, treaties).

## 3. Inhospitable land: the colour rule

- Each inhospitable cell (a fixed mask over the map, from the shapes work) has no owner. Its *display* colour is the colour of its **dominant neighbour**.
- Dominant neighbour = the adjacent province owner with the **longest shared border** with that mask region. Tie-break: the lower province id. Deterministic, so the same seed draws the same map.
- The colour updates when a neighbour changes hands (monthly check, cached). A power that annexes a border province tints the desert next to it within one month.
- No nation checks: the rule reads owners and the mask only (rule 1).
- Mask is render data. The simulation never reads it, so it cannot change game results. **State hash: unchanged** by design.

**Decided (owner, 6 Dec 2026):** inhospitable land takes the colour of its dominant neighbour (Option 1). A neutral grey (Option 2) stays as a fallback setting if players read the colour as ownership.

## 4. Scramble for Africa (phase 1880s to 1900s)

What it is: a period when colonizable land in Africa is claimed quickly by several powers, a conference sets the rules, and the outcome is written down in treaties. It runs as an **event chain** (DESIGN.md "anchors") that opens on conditions, not on a fixed date only.

Trigger (rough): from 1880, when at least two great powers have active expeditions in Africa, *or* when a power has claimed a coastal African province and a rival has a sphere next door. The chain opens the **Conference** (1884 to 1885 style).

Conference rules (what the player or AI can sign):
1. Notify the others before claiming (a claim without notice is void).
2. Effective occupation required (as in 2.1).
3. Free trade in the river basins (no tariffs in specified provinces).
4. Spheres: each signatory may ask for a sphere; spheres are paper until occupied, then they become claims.
5. Disputes go to a boundary treaty or to a contest (2.2).

What the player decides: whether to sign, which sphere to ask for, how fast to occupy, and whether to break the rules. The AI signs when its payoff table (section 2.3) says signing beats racing.

Historical anchors: the transfers file (data/geo/transfers.csv, data only, not read by the game) and the research file (B144, gis1/PROVINCE_RESEARCH_2026-12.md) give dated transfers and claims. We use those dates as the *default* and as the check that the scramble rebuilds a plausible map; the game can then diverge.

Phase end (about 1900s to 1910s): the chain ends when all colonizable provinces in Africa are owned, or when a war over a dispute starts (feeds the Great War and the July crisis chain already in greatwar.js).

## 5. How this fits the 415 shapes and the port

| Item | Depends on | Changes game results? | Port impact |
|---|---|---|---|
| Land class tag on each province (data) | Shape approval (GIS2e) | No (data only) | None; GD9 onward reads the same data |
| Inhospitable mask and colour rule (render) | GD4 map (#737), class tag | No (render only) | Map layer only; adds one ticket after GD4 |
| Colonization rules (expedition, claim, occupation, lapse) | Parity gate G3 (GD17 passes, JS hashes match) | **Yes** (new rules, new pins) | New module after GD17; needs balance flag and eight-seed comparison |
| Disputes, treaties, rivalry | Colonization rules | Yes | New module |
| Scramble chain and conference | Treaties, historical data (B144) | Yes | New event chain |
| Split of 184 into 400+ provinces (GIS2d) | Approved shapes (GIS2e) | **Yes** (province count) | Own ticket; hash pins change |

**Which port tickets wait or change?**
- **Nothing in GD11 to GD17 changes.** They port the rules as they are in the frozen JS, so parity can be checked line by line. The colonization module is new work and must come *after* the port is proven, otherwise the diff against the JS answer key is no longer valid.
- **GD4 (#737, map)** gets one new acceptance check: the vector coast and border lines (already noted on #737). The inhospitable colour layer is a follow-up ticket, not a change to GD4's scope.
- **GD9 and GD25 to GD29** (Claude-owned saves, map and tests): the save format must allow the new `class` and `claim` fields. Add them as optional fields so old tests stay green; no version bump needed (no old-save compatibility is needed, per the Godot decision).
- **Phase order:** the colonization module waits for gate G3 (GD17 parity). Owner rule from 6 Dec: a port ticket is assigned only after its dependencies are merged and `coord audit` is clean.

## 6. Options for the owner (plain words)

**Option A (recommended): phased.** First tag the land and tint the inhospitable land (no change to how the game plays). Then add colonization as a new module after the port is proven. Last, add the scramble chain.
- Pros: the port is not disturbed; the map looks right early; each step can be checked with the parity diff; the game-theory rules can be tested one at a time.
- Cons: colonization arrives later (after gate G3, roughly the middle of the port); the scramble is the last piece.

**Option B: colonization now in the JS game.** Rejected by the owner's JS freeze (no feature or balance change to `src/`). Listed for completeness.

**Option C: tint only, no colonization for 1.0.** Cheapest. Inhospitable land looks right, but the land stays empty and the scramble is not in the game.
- Pros: least work; least risk.
- Cons: misses the owner's explicit ask for colonization and the scramble.

**Decided (owner, 6 Dec 2026):** Option A (phased). Q1 answered from the 415 list: colonizable land is already in the count (20 unadministered provinces, several of them desert or Arctic, which the owner may reclassify as inhospitable; this is open and changes the count).

## 7. Ticket list (proposed; each needs the owner's yes before it is labelled `ready`)

Godot ticket ids continue from GD31 (GODOT_PLAN). Each ticket needs `Ledger: B146` (or a new row) and an acceptance line.

| Ticket | Scope | Hash change | Waits for | Priority |
|---|---|---|---|---|
| GD32 | Land class tag on each province, plus the "exact-fit" check (below) | No | GIS2e shape approval | p2 |
| GD33 | Inhospitable mask and dominant-neighbour colour (render only) | No | GD4 #737, GD32 | p2 |
| GD34 | Colonization module: expedition, claim, occupation, lapse, attrition | Yes, new pins | GD17 parity gate G3 | p2 |
| GD35 | Disputes, boundary treaties, spheres, the payoff rule for AI | Yes | GD34 | p2 |
| GD36 | Scramble chain: trigger, Conference, rules, phase end | Yes | GD35, B144 data | p2 |
| GD37 | AI colonization behaviour (uses the table in 2.3) | Yes | GD36 | p3 |
| GD38 | Owner playtest of the scramble on the A56 (balance check) | No | GD36 | p3 |

**Exact-fit check (in GD32):** a test that proves the design covers the Victoria-2-style uncolonized province concept without copying any data from that game. Acceptance: (a) every colonizable province has no owner at start, a settle cost, and no population; (b) every inhospitable cell belongs to no province and has at least one neighbouring province; (c) no province is both colonizable and inhospitable; (d) the counts of each class match the owner's 415 split. Only our own data (B143 research, the approved shapes) is used. The fields are compared against the concept list in this plan, not against another game's files.

## 8. Risks

- The 415 shapes are not approved yet (GIS2e). Everything here waits for them; nothing in this plan changes until then.
- The scramble could make the game too historical (every power races the same way). The payoff table exists to make the choice real; it must be playtested (GD38).
- Inhospitable colour may mislead players into thinking neighbours own the desert. Option B above is the fallback.
- Numbers in section 2.3 and section 2.1 are illustrative and must be tuned in GD34 and GD35 with the balance flag.

---

## 9. Ticket status and the next draft (6 Dec 2026)

| Ticket | State | Notes |
|---|---|---|
| GD32 #876 | merged (PR #878, squash 69bcd98) | Land classes on main: owned 394, colonizable 15, inhospitable 6 (owner decision, 6 Dec). |
| GD33 #877 | built, PR open (render only, no hash change) | Tint rule: named neighbour from terrain.json first, then longest shared border, then nearest centre. Code: godot/map/bake_tint.py (writes generated/tint.json), tint.gd (rule), tint_layer.gd (copies neighbour owner onto the fill), tint_check.gd (CI step). Stacked on the 415-shape bake (PR #904), which must merge first. Not yet checked on the A56. |
| GD34 #878+ | draft (this section) | Claim and expedition rules as data and tests. No engine change before gate G3 (GD17 parity). |

### 9.1 GD34 draft: claim and expedition rules as data and tests

**Goal:** write the claim and expedition rules as a data table and a test plan, so the engine module (later) reads a fixed table instead of inventing numbers. No game code changes in this ticket.

**Data (new, `data/colonial/expedition_rules.csv`):** one row per terrain class for colonizable provinces:

| terrain | months to arrive (base) | extra months per 1,000 km from the nearest owned coast | cost per month (money units, illustrative) | attrition per month (illustrative) |
|---|---|---|---|---|
| temperate interior | 6 | 1 | 2 | 0.2% |
| tropical forest | 9 | 2 | 3 | 0.8% |
| savanna | 7 | 1 | 2 | 0.4% |
| highland | 9 | 1 | 3 | 0.5% |
| coastal lowland | 4 | 0 | 2 | 0.2% |
| island | 12 | 0 | 4 | 0.3% |

These numbers are illustrative only and are tuned in GD35 with the balance flag. They are data, not code, so tuning does not need an engine change.

**Occupation rule (data):** a claim lapses after 24 months unless a post is kept for 12 months in the window (troops or settlers present, plus upkeep). Constants in the same data file.

**Test plan (for the later engine ticket, written now):**
1. Every colonizable province has a terrain row (no missing terrain). Check: `tools/check_expedition_rules.py` (new, data only).
2. Arrival time is monotone in distance (more distance never arrives sooner).
3. A claim without a post lapses at exactly the window end (month check, not a range).
4. Two claims on one province make a dispute; neither owns it.
5. The payoff table in section 2.3 is checked with the same numbers as the data (no second copy of the numbers).
6. Hash: the seed-7 state hash does not move in this ticket.

**Acceptance (GD34 draft):**
- `data/colonial/expedition_rules.csv` and the constants file exist and pass the checker.
- `tools/check_expedition_rules.py` exits 0 and prints the row count.
- No file under `sim/` or `godot/` changes in this ticket (grep check in the PR).
- Hash: none (data and tools only).

**Depends on:** GD32 (merged). **Waits for:** nothing for the data; the engine module waits for G3.
**Priority:** p2. **Ledger:** B146.
