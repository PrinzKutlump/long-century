# Frontend plan: map, menus, icons, graphics (UIPLAN1, ledger B99)

> **Godot (owner, 5 Dec 2026, ledger B122 and B123, #730; reworked by GD31 #733).** The look, the principles (§2) and the work packages (§5) stand; they are now built as Godot scenes in GDScript on one Theme, in phase G4 of [GODOT_PLAN.md](GODOT_PLAN.md). §3 is the Godot architecture. Each FE package names its Godot ticket in §5; the FE issues stay paused until that ticket opens ([GODOT_TICKET_MAP.md](GODOT_TICKET_MAP.md)).

Status: **approved by the owner, 4 Dec 2026 (ledger B100)**; written by Claude Opus. To be carried out by a **Sonnet lead** that hands work packages to **Haiku and Sonnet agents**.
Read with `docs/FIGMA.md` (design rules and v3 look), `docs/MAP_STANDARD.md` (16 map checks), `docs/LANDSCAPE.md` (layout budgets) and `CLAUDE.md` (coding rules).

Goal: the player opens the game on the Galaxy A56 and sees a living Victorian atlas with a calm, beautiful, readable interface that gives the most information without clutter (owner, B97, B98).

---

## 1. Research findings (what the genre does, and what we take)

| Source | Finding | What we take |
|---|---|---|
| Victoria 3 UX dev diary 29 | Three pillars: right information at the right time; clear cause and effect; actions apart from information. Nested tooltips. Five lenses, each with a map mode. | Rail buttons are lenses; nested breakdowns. |
| Victoria 3 UI dev diary 30 | Art Nouveau ornament on panels and buttons, used with care so it never hides the information. Navigation buttons and action buttons are styled differently. | Ornament only on frames and corners (the "ornament budget"). |
| Victoria 3 graphics dev diaries 49, 50, 85 | Far zoom is a paper map with drawn mountains, forests, rivers; near zoom is living terrain with trains and cities. | Paper atlas far, relief near, fade between. |
| Victoria 3 dev diary 74 | Map mode transitions fade; colour-blind modes; more information exposed in lists. | 200 ms fade between lenses; three colour-blind palettes. |
| Civilization VI interviews (Firaxis) | Keep the game on the map; pull gameplay out of panels into the map; distinct silhouettes keep units readable. | Units as shaped seals; map-first sheets. |
| Imperator: Rome border work (Intel paper) and hobby renderers | Smooth borders from distance fields need very large textures and can stutter when a province changes owner. | We have vector shapes: precomputed polylines, no 8k textures. |
| PixiJS v8 docs (JS reference) and Godot 2D docs | Culling, few texture swaps and cheap text decide frame time on a phone; full-screen post effects are expensive. | Godot: one province shader instead of many meshes, visibility culling, MSDF fonts for map labels, one atlas per layer, no full-screen post effects on the map. |
| Mobile HUD guidance (Epic, thumb-zone research) | About 5 to 6 active controls; primary actions where thumbs reach; in landscape that is the side edges and the bottom. | Rail left, speed and dispatch bottom, sheet actions at the sheet bottom; at most 6 map controls. |

Sources: see section 9.

---

## 2. Principles (binding for every package)

1. **Map first.** The map always fills the screen. Every view is a sheet over the right side (300 to 330 px at 915 px width), never a full screen. Map at least 55% of width with a sheet open.
2. **Three layers.** Always visible: top bar (at most 5 gauges), rail, speed, one dispatch. One tap: a sheet (at most 6 rows plus one primary action). Two taps: details or a nested breakdown.
3. **Rail button = lens.** Opening Nation, Trade, Army, Envoys or Study opens its sheet and switches the map mode at the same time.
4. **Every number has a verdict.** Value plus trend arrow plus colour; tap the number for its causes.
5. **Navigation is not action.** Navigation: a row with a brass chevron seal or an underlined term. Action: a pill plate. War and other irreversible actions are crimson and ask to confirm.
6. **Silhouette before colour.** Unit type by shape, nation by colour, state by icon. Nothing depends on colour alone.
7. **Ornament budget.** Flourishes only on frames, ribbons, corners and seals; never inside a list or behind a number.
8. **Touch.** Every target at least 44 by 44 px; text at least 14 px (engraved small capitals 11 to 13 px allowed for labels only).
9. **Same rules for every nation.** No screen, colour or icon is special-cased for one nation.
10. **Offline.** Every font, icon and picture ships in the app.

---

## 3. Target architecture in Godot (what the code will look like)

- **Theme:** one Godot `Theme` resource (`godot/ui/theme/long_century.tres`) holds every colour, style box, radius, spacing and font, with Day and Night variants generated from the Figma variables by a tool in `tools/`. No colour literal in a scene or script outside the theme (a CI grep check). JS reference: `tokens.css`.
- **UI kit:** the 12 Figma v3 components as small reusable scenes in `godot/ui/kit/`: `Plate`, `Medallion`, `IndexTabs`, `Gauge`, `Ribbon`, `Sheet`, `Row`, `ChevronSeal`, `Dial`, `Tooltip`, `Dispatch`, `Legend`. Screens are composed only from these.
- **Shell:** one scene `godot/ui/shell.tscn` (rail, top bar, map viewport, sheet host, dispatch line, speed) with safe-area margins from `DisplayServer`. There are no old pages to replace.
- **Map:** `godot/map/`: one shader draws the 16-bit province-ID texture with a palette texture (a map-mode change is one palette update); then layers as `CanvasLayer`/`Node2D` children in a fixed order: relief (near), paper symbols (far), borders, rail and roads, labels, buildings, units, selection, paths. Each layer states which zoom levels draw it. The gentle tilt is a camera over a flat plane (GODOT_PLAN §3.2).
- **Icons:** original SVGs drawn in Figma, stored in `assets/icons/*.svg`, imported by Godot at fixed sizes into one atlas.
- **Text:** every string through the string table, exported to Godot translation CSV (GD18); fonts as `FontFile` with OFL licences.
- **Data in, orders out:** screens read only the `CampaignView` snapshot and send orders only through `ExecCommand` (GODOT_PLAN §3.1). Explanations for tooltips come from read-only C# functions; if one is missing, the package stops and asks for a simulation ticket.
- Files under 600 lines, lines under 300 characters. A new scene needs no build list: Godot finds it.
- **Simulation untouched.** All packages are presentation only: the lockstep parity result and the JS hash pins stay unchanged.

## 4. Agents and how work is split

**Sonnet lead (one session):** owns this plan, claims tickets, writes each brief (about 300 words, pointing at the ticket),
starts agents, reviews every PR against the acceptance checks, runs the touched tests and the Godot layout scene test (GD18; JS reference: `tools/layout_check.py`), takes at most one screenshot per review, merges nothing (the owner merges).

**Haiku agents (H):** mechanical, fully specified work: token conversion, file moves, wiring rows to existing components, probes and tests from a spec, build scripts, docs. Rule for Haiku: never invent a design or a value; if the spec does not say, stop and report.

**Sonnet agents (S):** judgement work: renderer layers, gestures, layout architecture, component behaviour, the hard sheets, performance.

**Design (D):** a Sonnet agent with the Figma tools draws missing frames and icons first; the owner approves in Figma; only then code starts.

**Concurrency:** at most 3 agents at once, each in its own worktree and `t/gd<n>-<slug>` branch (FE packages are done inside their GD ticket). Map packages never run two at a time (same files).

**Escalate to the owner** (plain words, options with pros and cons): any change to how the game plays, any new screen not in Figma, any licence question, any budget miss on the A56.

**Map ownership (owner, 4 Dec 2026, B100):** the owner is not satisfied with Codex's map work. The map tickets MAPDATA1 #144, MAP1 #114, MAPLOOK1 #374, MAPFEEL1 #373 and UNIT1 #566 move to the FE lead and its Claude agents. Codex's open map PRs (#581, #583, #591) are not merged as they stand; the FE agents may reuse any part that passes the FE checks, and credit it in their PR. Codex keeps non-map tickets.

**Brief template (lead to agent):**
```
Ticket #<n> GD<m> (FE<k>) <title>. Branch t/gd<m>-<slug> in your own worktree.
Read: docs/FRONTEND_PLAN.md section 3 and section 5, row FE<k>; docs/FIGMA.md; GODOT_PLAN.md section 7.
Figma frame: <link or "none">. Files you may change: <list under godot/>.
Do: <3-6 steps>. Do not: change sim/ or the JS reference, invent colours or sizes.
Done when: <acceptance checks from the row>. Tests: the Godot scene test for the screen, layout test at both sizes.
PR: Closes #<n>, Ledger: B99, JS hash unchanged, parity unchanged, one screenshot at 915x412.
```

---

## 5. Work packages

Size: S (under a day of agent work), M (one to two days), L (split before starting). Agent: H Haiku, S Sonnet, D design in Figma.

**Godot tickets:** FE0–FE8 in GD18 (UI foundation and shell); FE11 in GD3, FE12–FE14 and FE16 in GD4 (map); FE15 in GD28 (markers); FE9, FE17, FE18 in GD19; FE20, FE22 in GD20; FE19, FE21 in GD21; FE10, FE23 in GD23; FE24 in GD24; FE28 in GD5 and GD30; after parity FE25 and FE26 accessibility (GD112) and FE27 motion (GD109); FE29 is not needed (no old pages in Godot). **JS reference note:** cells below that name CSS, DOM, `ui_kit.js`, BitmapText, the PixiJS atlas, `ui_audio.js`, `execCommand` or `tools/layout_check.py` read in Godot as the Theme, kit scenes, MSDF fonts, the Godot icon atlas, the Godot audio bus, `ExecCommand` and the Godot layout scene test (§3).

### Phase A: foundations
| ID | Package | Agent | Size | Needs | Done when |
|---|---|---|---|---|---|
| FE0 | Lead set-up: open tickets FE1-FE29 from this table (label `ticket`, `Ledger: B99`, p1-p3), link existing map tickets | S | S | - | `tools/coord.py audit` shows no gap for FE tickets |
| FE1 | Tokens: Figma variables to `src/styles/tokens.css` (Day, Night, gradients, radii, spacing); replace hex colours in `ui.css` and `ui3.css` with tokens | H | M | FE0 | No hex colour outside tokens.css (grep check); screenshots unchanged except colours |
| FE2 | Fonts: ship Old Standard TT, Libre Caslon Text, Cinzel as woff2 with OFL.txt; @font-face, preload; numeral BitmapText atlas for the map | H | S | FE0 | Works offline; first text paint under 300 ms extra on the A56; licence files present |
| FE3 | Icon set, design: 40 original icons in Figma (6 rail, 12 goods, 6 units, 8 buildings, 8 alerts and states), one stroke style | D | M | FE0 | Owner approves the sheet in Figma; readable at 20 px |
| FE4 | Icon build: export SVGs to `assets/icons/`, `tools/icons_build.mjs` makes a DOM sprite and a PixiJS atlas | H | S | FE3 | One sprite, one atlas, under 120 KB total; `docs/ASSETS.md` rows added |
| FE5 | UI kit: `ui_kit.js` and `ui_kit.css` with the 12 components of section 3, matching Figma Design System page | S | M | FE1, FE2 | Each component renders in the gallery; tap targets 44 px; no line over 300 characters |
| FE6 | Component gallery (dev build only) and a layout test at 915x412 and 640x360 | H | S | FE5 | `tools/layout_check.py` covers the gallery; no overflow |

### Phase B: shell
| ID | Package | Agent | Size | Needs | Done when |
|---|---|---|---|---|---|
| FE7 | Shell: rail, top bar with 5 gauges, map viewport, sheet host (slides over, 180 ms), dispatch line, speed seals; safe-area insets | S | M | FE5 | Map 100% with no sheet, at least 55% with a sheet; chrome 15% at 915x412, 18% at 640x360 |
| FE8 | Lens system: rail button opens its sheet and sets the map mode; `map.setMode(name)`; legend component; 200 ms fade | S | M | FE7, FE11 | 5 lenses switch in under 100 ms on the A56; legend always matches the mode |
| FE9 | Tooltips and nested breakdowns: tap a number for its causes, tap an underlined term for the next level, tap outside to close; read-only explain functions | S | M | FE5 | Treasury, prestige, order, upkeep break down at least two levels; hash unchanged |
| FE10 | Alerts: one dispatch at a time ranked by severity, "+N" count, list on tap; a modal only when the player must choose | S | S | FE7 | Probe: 5 alerts show one line and "+4"; events still open as decisions |

### Phase C: the map (specs for #144, #114, #374, #373, #566)
| ID | Package | Agent | Size | Needs | Done when |
|---|---|---|---|---|---|
| FE11 | Province palette: land fill by lookup so a mode change is one buffer update; parchment land, sea tone, coast water-lining | S | M | MAPDATA1 #144 | Mode switch without rebuilding meshes; MAP_STANDARD lines 1 and 3 hold |
| FE12 | Borders: polylines precomputed from geometry; country borders heavy with an inner colour band; province borders thin; gold selection outline | S | M | FE11 | No straight Voronoi edges visible; 60 fps pan target, never under 30 at speed 3 |
| FE13 | Far zoom paper atlas: drawn mountain, forest and river symbols, graticule, compass, cartouche; fade to near relief (BLN2 #562) | S+D | L | FE12, BLN2 | Split into FE13a symbols and FE13b fade before starting; owner approves the look |
| FE14 | Labels: curved nation names, province names only when they fit, collision, 200 ms fade, BitmapText numerals | S | M | FE12, FE2 | `tools/map_probe.py`: no overlaps, no label under a sheet or seal |
| FE15 | Markers: unit seals (shield army, hull fleet, colour by side), stacks, movement paths, building icons by zoom, culling | S | M | FE4, FE12 | MAP_STANDARD lines 6 to 8; fleets never on land; tap target 44 px |
| FE16 | Feel: inertia, pinch about the fingers, double tap, soft limits (MAPFEEL1 #373 spec) | S | M | FE12 | MAP_STANDARD line 10 on the A56 |

### Phase D: sheets (each starts only after its Figma frame is approved)
| ID | Package | Agent | Size | Needs | Done when |
|---|---|---|---|---|---|
| FE17 | Province sheet (V3-2) and province tooltip | S | S | FE7 | Matches frame; at most 6 rows |
| FE18 | Nation sheet: Summary, Budget, Aims tabs (V3-4) | H | M | FE9, FE17 | Budget rows break down; one primary action |
| FE19 | Diplomacy sheet with war-risk dial and reasons (V3-3, NB2 #570) | S | M | FE9 | Dial value and reasons come from the evaluator; relations map mode |
| FE20 | Economy sheet: goods with trends, treasury chart, taxes; Trade map mode | D then H | M | FE18 | Owner approves frame; chart readable at 640x360 |
| FE21 | Military sheet: theatres, armies, orders, recruitment; War map mode | D then S | M | FE15 | Owner approves frame; orders reach `execCommand` unchanged |
| FE22 | Research sheet and tech list; Study map mode | D then H | S | FE18 | Owner approves frame |
| FE23 | Event card: engraving picture, text, two to three choices with effects shown before choosing | D then S | M | FE9 | Effects listed for every choice; ribbon title |
| FE24 | Title and loading screen: history line, newspaper, progress (B30, B34, B35) | D then H | S | FE5 | Atlas visible within 3 s of New game |

### Phase E: polish, access, performance, clean-up
| ID | Package | Agent | Size | Needs | Done when |
|---|---|---|---|---|---|
| FE25 | Colour-blind modes (three palettes plus hatching for hostile and occupied) | S | S | FE11 | Relations and trends readable in all three; setting in Options |
| FE26 | Text scale 125% and automatic contrast check 4.5:1 | H | S | FE5 | layout_check passes at 125%; contrast probe in CI |
| FE27 | Motion and feedback: plate press 90 ms, sheet slide 180 ms, medallion glow, map fades; reduce-motion setting; tap sounds via `ui_audio.js` | H | S | FE7 | Reduce motion turns every animation off |
| FE28 | Performance pass on the A56: draw calls, atlas count, memory, fps overlay results | S | M | Phase C | MAP_STANDARD lines 9 and 12 hold; numbers in the PR |
| FE29 | Remove the old pages and jump bar once every view has its sheet; keep every done ledger feature reachable | S | M | Phase D | CI probe for done features passes; files removed from build lists |

---

## 6. Order and gates

1. **Phase A** (FE0 to FE6). FE1, FE2 and FE3 can run together.
2. **Phase B** (FE7 to FE10).
3. **Phase C** one package at a time, coordinated with Codex claims.
4. **Phase D** in the order 17, 18, 19, then 20 to 24 as frames are approved.
5. **Phase E.**

**Gate P (presentation sign-off):** in Godot this is Gate 1 for the map (GD5) and the G4 screen check for the sheets: a Godot APK on the A56;
 the owner plays 30 minutes and answers yes or no to: map looks like a Victorian atlas; pan and zoom feel smooth; a new player finds treasury, a threat and a province owner in five seconds; any action within two taps.
No Phase E work before the yes.

---

## 7. Checks every PR must pass

- JS hash pins and the lockstep parity result unchanged (presentation only). Report format of CLAUDE.md.
- The Godot layout scene test (GD18) at 915x412 and 640x360.
- Tap targets 44 px, text 14 px (labels 11 px minimum), map share and chrome share rules.
- No colour literal outside the Theme; no font outside the three OFL families; no icon not in `assets/icons/`.
- One screenshot at 915x412 in the PR; the lead compares it with the Figma frame.
- Assets: only original, AI with prompt recorded, CC0 or public domain (`docs/ASSETS.md`). Icon sets under CC BY (for example game-icons.net) are not allowed; draw our own.

---

## 8. Risks

| Risk | Answer |
|---|---|
| Two agents build the same map code | Lead checks claims first; FE map rows are specs inside GD3, GD4 and GD28 |
| Haiku makes subtle layout mistakes | Haiku gets only fully specified rows; lead reviews every PR with one screenshot |
| Godot map too slow on the A56 with relief, symbols and labels | One shader, culling, atlases, MSDF labels, no post effects; GD5 measures at Gate 1 and the renderer is fixed before anything else |
| Free Figma plan: 3 pages, one colour mode per collection | Keep 2 pages (Design System, Screens); Day and Night as two collections |
| Ornament creeps into lists and slows reading | Ornament budget in every review |
| A done JS feature is missing in Godot | GD29 audits every done ledger row before the switch (Gate 3) |

---

## 9. Sources

- Victoria 3 dev diary 29, User Experience: https://forum.paradoxplaza.com/forum/developer-diary/victoria-3-dev-diary-29-user-experience.1506484/
- Victoria 3 dev diary 30, User Interface Overview: https://forum.paradoxplaza.com/forum/developer-diary/victoria-3-dev-diary-30-user-interface-overview.1507166/
- Victoria 3 dev diary 49, Graphics Overview: https://www.paradoxinteractive.com/games/victoria-3/news/dev-diary-49-graphic-overview
- Victoria 3 dev diary 50, Living Map: https://forum.paradoxplaza.com/forum/developer-diary/victoria-3-dev-diary-50-living-map.1531318
- Victoria 3 dev diary 74, UX Improvements: https://www.paradoxinteractive.com/games/victoria-3/news/dev-diary-74-ux-improvements
- Victoria 3 dev diary 85, paper map art: https://forum.paradoxplaza.com/forum/developer-diary/victoria-3-dev-diary-85-voice-of-the-people-art-content.1583050
- Civilization VI, keeping gameplay on the map: https://www.thesixthaxis.com/2016/08/03/interview-dennis-shirk-on-civilization-vi-and-finding-new-ways-to-play/
- Civilization VI, readable silhouettes: https://www.gamedeveloper.com/art/making-i-civilization-vi-i-both-playable-and-beautiful
- Optimized gradient border rendering in Imperator: Rome (Intel): https://www.intel.com/content/www/us/en/developer/articles/technical/optimized-gradient-border-rendering-in-imperator-rome.html
- Distance-field borders and their texture cost: https://discussions.unity.com/t/how-to-optimize-and-improve-this-jump-flood-and-distance-field-shader-grand-strategy-faction-borders-shader/1694427
- PixiJS v8 performance tips: https://pixijs.com/8.x/guides/concepts/performance-tips
- PixiJS v8 culler: https://pixijs.com/8.x/guides/components/application/culler-plugin
- Designing for mobile (Epic): https://dev.epicgames.com/documentation/fortnite/designing-for-mobile-in-fortnite
- Thumb zone in landscape: https://parachutedesign.ca/blog/thumb-zone-ux/
