# The Long Century: Simulation Architecture, 4-Phase Plan & Daily Progression

- **Date:** 2026-11-26
- **Source:** Heard in AI Studio
- **Scope:** Proposal for Claude and Codex ticket creation, coordination, and ledger tracking

---

## 1. Owner Asks & Decisions (in Owner's own words)
- "Before modifying any code, inspect every file in this project and follow this strict workflow: Codebase audit & target schema, 4-Phase Implementation Plan"
- "Preserve & Extend: Keep existing visual theme, navigation, and working features."
- "Single Deterministic Simulation Engine: Centralize all turn calculations inside one pure tick pipeline executed in strict causal order: 1. Infrastructure & Market Access -> 2. Building Production & Input Shortages -> 3. Trade Routes & Tariffs -> 4. Dynamic Market Prices -> 5. Wages, Dividends, Taxes & Investment Pool -> 6. Construction Queue -> 7. Pop Needs, SoL, Literacy & Radicalism -> 8. Interest Group Clout, Legitimacy & Law Enactment -> 9. Tech Research -> 10. AI Diplomacy & Frontline War."
- "Mathematical & Balance Guardrails (Prevent Death Spirals): Clamp dynamic goods prices strictly between 0.25x and 1.75x of Base Price with smooth dampening. Floor Input Shortage and Market Access throughput penalties at 0.15x. Guarantee every playable starting country begins Turn 1 with slightly positive cash flow (+£ net balance) and stable Radicalism."
- "Mobile-First Causal UX: Maintain >= 44px touch targets, bottom slide-up drawers for deep inspection, zero horizontal screen overflow. Make core KPIs (Treasury Balance, Market Price, Market Access %, SoL, Radicalism %, Legitimacy %) tappable to display compact 2-3 bullet 'Causal Breakdown' showing exact active modifiers."
- "plan for a daily progression instead of one month turn"
- "Refactor the game engine's date logic in src/engine/state.ts to handle daily increments instead of monthly turns, updating the state interface to track the exact date including day, month, and year."

---

## 2. 4-Phase Implementation Plan

### Phase 1: Engine Foundation & Mathematical Guardrails (Completed in AI Studio)
- **Engine Core (`src/engine/`):**
  - `src/engine/types.ts`: Comprehensive schema extensions (`CalendarDateState`, `State`, `InitialEngineState`, `InfraState`, `TradeRoute`, `MarketGoodState`, `InvestmentPoolState`, `PoliticsState`, `TechState`, `CausalBreakdown`).
  - `src/engine/state.ts`: Initial state management, `createInitialEngineState`, `getPlayerEngineState`, `setStartingTreasury`, `renameCountryState`, `advanceEngineDate`, and daily date calculations (`isLeapYear`, `getDaysInMonth`, exact day/month/year).
  - `src/engine/migrate.ts`: Deterministic, idempotent save migration and price/access clamping.
  - `src/engine/simulation.ts`: 10-step monthly tick orchestrator, causal breakdown generator (`computeCausalBreakdown`), multi-route trade, same-month construction promotion.
- **Build Integration:**
  - `scripts/transpile-engine.cjs`: Zero-dependency stripper (`node:module.stripTypeScriptTypes`) integrated into classic single-file bundle (`build.mjs`), Vite dev server (`vite.config.js`), and test harnesses.
- **UI & Layout:**
  - `index.html`: Layout container `#app` with live placeholders (`#val-treasury`, `#val-date`, `#hdr-date`, `#hdr-country`).
  - `src/main.js`: Dynamically synchronizes state changes to DOM elements.
  - `src/ui.js` & `src/ui2.js`: Wired `whyNet`, `whyPrice`, `whyAccess`, and mini-tap causal breakdown sheets.

### Phase 2: Population Needs, Standard of Living (SoL), Literacy & Politics (Next)
- Pop needs basket by strata (Poor, Middle, Rich) driving SoL (1–99).
- Radicalism and Loyalism calculation based on SoL shifts vs. expected standard of living.
- Interest Groups (Landowners, Armed Forces, Clergy, Industrialists, Intelligentsia, Trade Unions, Rural Folk, Petite Bourgeoisie) with clout calculations derived from wealth, voting laws, and institution levels.
- Legitimacy and Law enactment pipeline with causal breakdown drawers.

### Phase 3: Dynamic Market Prices, Production Methods & Infrastructure (Next)
- Provincial Infrastructure vs. usage throughput: clamping market access $[0.15, 1.00]$.
- Building production methods with input substitution and shortage dampening (floored at $0.15\times$).
- Bilateral trade routes and tariff revenue streaming into private/state investment pools.

### Phase 4: AI Diplomacy, Strategic Theatres & Frontline War (Next)
- Geopolitical AI evaluation: threat deterrence, coalition formation, colonial expansion logic.
- Strategic theater commands with supply lines and naval blockades tied directly to the access floor.
- Frontline combat resolution and war exhaustion mechanics.

---

## 3. Daily Progression Architecture

### Two-Tier Execution Loop:
1. **Daily Tick (Fast Path - Runs every day):**
   - $O(\text{armies} + \text{fronts})$ execution cost.
   - Advances `day`, `dayTotal`.
   - Steps army movements, transit days, and siege ticks.
   - Increments daily treasury upkeep ($\text{monthly net} / 30$).
   - Checks daily historical event triggers and decision timers.
2. **Monthly Tick (Deep Simulation Pass - Runs on Day 1 of each month):**
   - Executes the 10-step causal simulation pipeline (`src/engine/simulation.ts`).
   - Rebalances dynamic market prices, pops needs, wages, dividends, investment pool, and technology research.
   - Maintains sub-130ms / month performance budget.

---

## 4. Modified Files in AI Studio Ready for Export / Branching:
- `engine-files.json`
- `tsconfig.json`
- `scripts/transpile-engine.cjs`
- `src/engine/types.ts`
- `src/engine/state.ts`
- `src/engine/migrate.ts`
- `src/engine/simulation.ts`
- `src/main.js`
- `index.html`
- `src/ui.js`
- `src/ui2.js`
- `src/ui3.js`
- `src/ui4.js`
- `src/ui3.css`
- `tools/ledger.py`
- `test_phase1_sim.js`
- `docs/inbox/2026-11-26-daily-progression-and-state.md`
- `docs/inbox/2026-11-26-simulation-and-daily-progression-plan.md`
