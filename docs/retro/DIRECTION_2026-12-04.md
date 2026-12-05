# Is the game worth continuing? Direction review, 4 Dec 2026

Written by Claude for the owner (Owner request #555; also answers #549 and #550; ticket #556; ledger B91, B92, B93). It looks at the game as it stands on `main` (`b4beab6`), answers the owner's questions, and proposes a change of direction. **Nothing here changes the plan, the game or the review rules until the owner approves the decisions in section 9.**

## 1. Short answer

**Yes, it is worth continuing, but not in the way work has gone this week.**

- The part that is hard to build is good. Every one of the 62 nations runs on the same rules, the engine has no hidden randomness, saves and a 100-year run are checked every night, and outcomes are measured against real history. Most mobile strategy games have a much thinner simulation than this.
- The part the player sees is still a prototype. The owner is right about the graphics, map, units and screens (section 2).
- The map has not improved because no agent has worked on it. The owner said on 29 Nov that "the game is played on the map, every other thing comes later" (B81). About 140 pull requests have merged since 27 Nov, but the map tickets MAP1 #114, MAPDATA1 #144, MAPLOOK1 #374 and MAPFEEL1 #373 have **no claim, no comment and no pull request**. Plan v3.1 (1 Dec, written by Claude) put the true map in Wave 2, behind the Wave 1 foundations, which contradicted B81. Agents took the work that was easiest for them: tests, CI, file splits and documents.
- The fix is a change of priority, not a change of engine or language. PixiJS can draw a beautiful map; ours looks plain because it has no real shapes, no terrain and no art, not because of PixiJS.

## 2. What the game looks like today

Screenshots taken at 915x412 from the Vite build (the one the phone runs), 4 Dec 2026:

| Area | Today | What the owner asked for |
|---|---|---|
| Map shapes | Straight-edged cells around each province centre; Italy, Spain and the Balkans do not look like themselves | Real coasts and borders (B7, B81); Miller projection |
| Map look | Flat colour fills, thin lines, no terrain, no rivers, plain blue sea | 2.5D: shaded terrain, depth, painted relief up close and antique atlas far out (B56, 29 Nov choice) |
| Units | A small coloured box with a number | Units visible on the map that feel good (B56); rendered-figure look for units and portraits (30 Nov choice) |
| Buildings | One brown house icon repeated in every province | Buildings and railways appear on the map as they are built (B29) |
| Screens | Clean parchment style, but text-heavy lists and small cards | UI at least as good as Devlet-i Âliyye (B6); "few levers" budget sheet and top bar (B88) |
| Pictures and music | 3 sample pictures in `assets/samples`, none in the game; no music files | About 105 pictures (IMGB1 #402); era music (MUS1 #94) |

## 3. Options

| Option | What happens | For | Against |
|---|---|---|---|
| **A. Continue with a presentation reset (recommended)** | Keep the engine; for the next weeks, the map, units and screens are the only priority; Figma and Blender become the design tools | Keeps the expensive part; the owner sees change on the phone within weeks | Engine depth (Wave 3) waits; needs the agents steered to the map |
| B. Keep the engine, move the screen to Godot | Rebuild the map and screens in Godot | Strong 2D and 3D tools | The engine is JavaScript; Godot cannot run it as it is, so it must be ported or bridged. Months of work, and the tests would have to be rebuilt. Still the fallback only if the A56 test fails (B20) |
| C. Stop or start over | — | No more cost | Throws away a working, tested world simulation |

## 4. The presentation reset (option A)

One goal for the next phase: **the owner opens the game on the A56 and the map, units and main screens look like a finished game.** Engine features, CI extensions and new process tickets wait until the owner signs this off at a play session (§3.5 of the master plan).

### 4.1 Map
1. **Real shapes first** (MAPDATA1 #144, PB4 #14): province borders from the public geodata release (Natural Earth and OpenHistoricalMap, already built in CI), drawn with smooth borders, coasts and major rivers.
2. **Terrain base** (MAPLOOK1 #374): one painted relief image for the world, made in Blender from free elevation data (NOAA ETOPO, public domain) and Natural Earth's shaded relief, cut into tiles. Province colours sit on top as a light tint, so mountains, plains and deserts show through.
3. **Two looks by zoom** (owner's 29 Nov choice): painted relief up close; antique atlas (paper, engraved coasts, nation names) when zoomed out.
4. **Feel** (MAPFEEL1 #373): inertia, smooth pinch, easing. Every map PR quotes an A56 frames-per-second reading (MAP_STANDARD).
5. **Then** the 400-province plan (HP1, SAVEMIG1 #353) on top of the real shapes.

### 4.2 Units, ships and buildings
- One small 3D model per type in Blender (line infantry, cavalry, artillery, sail warship, steam warship, transport), with three era versions (1836, 1870, 1914) and a colour mask so each nation's colour is applied in the game.
- Rendered to 2D pictures from the same angle as the map (a slight tilt for the 2.5D look), so the phone shows pictures, not 3D. The army size stays as a number beside the figure.
- The same pipeline makes building icons (factory, fort, port, rail station, mine) that appear in the province when built.
- Models come from free CC0 packs where they fit, otherwise built in Blender by script; every source goes in `docs/ASSETS.md`.

### 4.3 Screens (UI and UX)
- **Figma is where screens are designed and approved.** One design file with a page per screen, both phone sizes (915x412 and 640x360), and shared colours, type and components. A first file exists (budget sheet UIR2, made 1 Dec).
- Order: design system → top bar and left rail → province panel → build menu (BUILD2 #376) → budget sheet (UIR2) → army and war panel → the six core pages.
- The owner approves each screen in Figma (the Figma phone app can show it) before any code. Codex builds from the Figma file; the PR shows a screenshot next to the Figma frame.
- Devlet-i Âliyye stays the reference for what "good enough" means (B6).

## 5. Figma and Blender: how each helps

| Tool | Cost | Use in this project | Who drives it |
|---|---|---|---|
| **Figma** | Free Starter plan; one design file with a page per screen | Screen designs, design system, approval before code, hand-off to Codex | Claude through the connected Figma tools; the owner comments in Figma |
| **Blender** | Free (open source) | Units, ships, buildings, the terrain relief and the map frame; rendered to 2D pictures | Scripts in the repo (`art/blender/*.py`) run headless by a GitHub Actions night job, so the owner's computer is not needed |
| **blender-skills** (#549) | Free, MIT licence | Ready-made agent instructions for modelling, materials, rendering and export in Blender 5.2 or newer | Useful for an agent working on a computer with Blender installed; the night job only needs our own scripts. Review the scripts before use (third-party agent skills can carry harmful instructions) |
| Natural Earth, NOAA ETOPO | Public domain | Shaded relief and elevation for the terrain | Night job |
| Krita, GIMP, Inkscape | Free | Touch-up of pictures, icons and the map frame | Any agent or the owner |
| PixiJS AssetPack | Free | Packs pictures into texture sheets the phone loads fast | Build step |

## 6. AI for every nation

Every nation already plays by itself, but its "AI" is about fifteen small rules spread over seven files (building, budget, recruitment, generals, war, peace, guarantees, stances, navy, reforms). It has no plan, no memory and no character. The stress runs show the result: far too many wars in the 1830s and too few in the 1910s compared with history (24 Nov stress run; CA1 #6 is measuring it again).

Proposal: give every nation a **nation brain**, still under the same rules for all (rule 1), with the differences coming from data:
1. **Goals from history**, as data: Prussia unifies Germany, Sardinia unifies Italy, Russia seeks the Straits, Britain guards the sea lanes and India, the Ottoman Empire reforms and holds the Balkans, Japan modernises.
2. **Character**, as data: bold, cautious, trader, coloniser, reformer.
3. **One decision maker with game theory** (AI1): it scores every option, including waiting, and checks the rival's best reply before acting. The player's adviser uses the same scores.
4. **Memory**: trust and grudges between nations change how they treat each other.
5. **A warning before war**: the player sees relations and threat falling, with the reason, before an AI declares war.
6. Runs in the background worker, so the map stays smooth.

This is AI1–AI6 from the master plan, moved to start alongside the presentation reset (it is engine work, so it does not compete with the art tools).

## 7. Less work for the owner

Today the owner relays prompts between Codex, AI Studio and Kimi, downloads AI Studio's zips, merges code pull requests every day and tests on Fridays. Proposals:

1. **Start agents from GitHub, not from chat.** Codex starts a cloud task when `@codex` is mentioned on an issue or pull request; Jules (Google's coding agent) starts when an issue gets the label `jules`. A night job can post the next Ready ticket to the right agent, so nobody copies prompts. Only the owner's own account may trigger it (issue-triggered jobs can be abused by strangers on a public repository).
2. **Automatic reviews.** Codex can review every pull request automatically; Claude's review runs on a schedule and posts APPROVE or a list of failed checks against the ticket.
3. **Automatic merges for safe changes.** A pull request that is green, approved and leaves the engine hash unchanged (screens, art, docs, tests) merges by itself. The owner merges only engine and balance changes and signs off gates.
4. **Fewer relays.** AI Studio only for pictures the owner makes with its image tool; Kimi only if it can work from GitHub without the owner pasting prompts.
5. **One plain-language digest a day** on the Night report issue: what changed, what the owner must do (at most three items), times in PKT.
6. **Process freeze.** No new CI, test or process tickets until the presentation sign-off; the ones already in review finish.

## 8. Decisions already in force (the list that keeps being forgotten)

Android first, landscape only, Galaxy A56 is the test phone (B20, B67). JavaScript engine, Vite build, Capacitor app, PixiJS map; Godot only if the A56 test fails (B20). Same rules for every nation; game theory on every major decision (B1). Not a text simulator: armies march, fleets sail, buildings and railways appear (B29). 2.5D map with units on it (B56); painted relief close, antique atlas far (29 Nov). About 400 historical provinces (B61). Daily clock, option B: days for movement, construction and the date; monthly economy (B58). Theatre orders, not single armies, with easy map controls (B57). Five hero nations: Britain, Ottoman Empire, Sikh Empire, Prussia, United States (B58). UI at least as good as Devlet-i Âliyye, and its features carried over (B6, A-rows). Few levers: cost → lever → effect budget sheet and headline top bar (B88). Art: own, AI-made with the prompt recorded, or CC0/public domain; era engraving style for event pictures, rendered figures for units and portraits (30 Nov). 1440p art target (B68); iOS in 1.1. Music stereo, high bitrate, layered (B72). Offline first; ads and online extras welcome on top (B41, B43). Cheat adding 100 million in test builds only; nation flags (B51). Loading screen with history, newspaper, progression (B30, B34, B35). Every owner ask goes in the ledger; GitHub is the only record (B23). Times in PKT.

## 9. Owner decisions

- [x] D1: Option A, the presentation reset: map, units and screens first; engine features, CI and process tickets wait until the owner signs it off on the A56.
- [x] D2: Figma for every screen, approved by the owner before code.
- [x] D3: Blender for units, ships, buildings and terrain, rendered by a night job from scripts in the repo.
- [x] D4: Nation brain (AI1–AI6) starts now, in parallel; confirm that "own AI" means goals and character per nation under the same rules.
- [x] D5: Start agents from GitHub (`@codex`, the `jules` label) and stop relaying prompts by hand.
- [x] D6: Automatic merge for green, approved pull requests that leave the engine hash unchanged.
- [x] D7: Process freeze until the presentation sign-off.

Owner answered "Yes to all" on 4 Dec 2026 (B94). Claude rewrote the plan (MASTER_PLAN §3 and ROADMAP §2) in one plan PR and opens the tickets.
