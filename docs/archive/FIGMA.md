# Figma file: tokens and landscape frames (FIG1, #558, B94)

File: https://www.figma.com/design/tLo35jE5dCcfGmdLxDPT5A (page "Design System").

- **Colour:** collections "Color Day" and "Color Night" with the same 10 names (paper, glass, ink, gold, brass-deep, crimson, sea, good, muted, on-gold), from `docs/ART_STYLE_GUIDE.md`. The free Figma plan allows one mode per collection, so Day and Night are two collections.
- **Layout:** collection "Layout": spacing 4/8/12/16, radius 4/8, rail width 56, strip height 36, tap minimum 44.
- **Components:** Button (Primary, Secondary, Danger), RailTab (Default, Active), StatChip, Panel. Fills and radii are bound to the variables.
- **Frames:** 915x412 and 640x360 with rail, top strip, map area and side panel.
- **Fonts:** EB Garamond for text, Inter for numbers. IM Fell English SC is not in Figma, so headings use EB Garamond Bold for now.

Measured against the rules:

| Frame | Map share with panel open (rule: 55% or more) | Rail plus strip (rule: 15% or less) |
|---|---|---|
| 915x412 | 60% | 14.3% |
| 640x360 | 57% | 17.9% |

At 640x360 the chrome share is over 15%. Fixing it needs a rail under 48 px or a strip under 32 px, which breaks the 44 px tap rule; **owner decided 4 Dec 2026: 18% is allowed at 640x360** (the 15% rule stays for 915x412).

## Icon set FE3 (#598, B99)

Frame "Icon set FE3" on page "Design System", node id `43:10` (https://www.figma.com/design/tLo35jE5dCcfGmdLxDPT5A?node-id=43-10). 40 original line icons, each a 24x24 component named `Icon/<name>`: 1.8 px round stroke, single colour ink `#2c221e` (bound to the Color Day "ink" variable), small solid accents only. Tint on walnut with `#f0dc8c` by overriding the stroke; the frame has a 20 px walnut preview band. Drawn by hand as SVG, no third-party set. Owner approval pending in Figma.

- Rail (6): map-globe, nation-crown, trade-scales, army-sabres, envoys-letter, study-book
- Goods (12): grain, cotton, cloth, coal, iron, steel, timber, wine, tea, machinery, arms, luxury
- Units (6): infantry, cavalry, artillery, ironclad, sailship, transport
- Buildings (8): factory, mine, farm, port, fort, railway-station, university, barracks
- Alerts and states (8): war, unrest, famine, debt, trend-up, trend-down, warning, locked

Weakest at 20 px: army-sabres, cavalry, railway-station.

## Screens (FIG2 #559 and FIG3 #560, drafted 4 Dec 2026)

Page "Screens" in the same file: https://www.figma.com/design/tLo35jE5dCcfGmdLxDPT5A?node-id=5-46. All frames are 915x412, built from the FIG1 components and variables (sample numbers, not real game data).

| Frame | Ticket | What it shows |
|---|---|---|
| FIG2-1 Map HUD | #559 | Map, army tokens, selected province outline, speed controls, war-warning card |
| FIG2-2 Province panel | #559 | Map 60% of width, panel with owner, population, buildings, Build and Recruit |
| FIG2-3 Nation | #559 | Summary with stability meter, monthly budget, objectives |
| FIG3-1 Economy | #560 | Goods prices, 12-month treasury bars, taxes |
| FIG3-2 Military | #560 | Armies, theatre orders (Advance, Hold, Retreat), recruitment |
| FIG3-3 Diplomacy | #560 | Relations, actions, war-warning meter with reasons (NB2 #570) |
| FIG3-4 Research | #560 | Current research with progress, two tech lists |

Map shapes are placeholders; the real map look comes from MAPLOOK1 #374 and the Blender art (BLN2). Not approved yet: the owner approves each frame in Figma before Codex builds it. The tickets stay open until then.

## Mobile refinement (4 Dec 2026, after owner request)

Audit of the seven 915x412 screens found 91 texts under 14 px and list rows only 18 px high. Fixed in Figma:

- **Text:** body and labels at least 14 px (rail tab labels stay at 12 px because the rail is 56 px wide).
- **Touch:** buttons at least 44 px; tappable list rows 44 px high with a chevron; read-only rows 32 px.
- **Fit:** every panel checked so its content fits the 360 px content height (province panel trimmed to 5 rows).
- **Compact 640x360 frames:** FIG-M1 Map HUD, FIG-M2 Province panel, FIG-M3 Nation. Rules they follow: show only 3 top-strip chips; war alert is one line plus a tap; a panel shows summary rows and a "(3) ›" row for drill-down; at most 4 rows per panel in a 3-column layout; map shapes scale with the frame.
- **Not yet done:** compact versions of Economy, Military, Diplomacy and Research. They follow the same rules; build them after the owner approves the 915x412 versions.
- **Assumption:** Capacitor reports the usable width, so the camera cutout is already excluded from the 915 px. To be confirmed on the A56.

## Direction v2: map first, Victorian (owner feedback, 4 Dec 2026)

Owner: "game is map first" and the look must be Victorian. New page "Screens v2" (https://www.figma.com/design/tLo35jE5dCcfGmdLxDPT5A?node-id=14-46). It replaces the first set as the direction; the first set stays on page "Screens" for the layout rules.

- **Map first:** the map is always visible. Every management view is a right-hand sheet (300 to 330 px) over the map, never a full screen. Map share with a sheet open: 57 to 60%.
- **Atlas map:** graticule lines, water-lining along coasts, province outlines with an inner engraved line, compass rose, title cartouche, army tokens as brass and crimson seals.
- **Victorian chrome:** walnut rail with brass ring buttons, dark baize top bar with brass-lettered gauges, "The Times" dispatch line for news and war warnings.
- **Sheets:** parchment with a double border (brass outside, ink hairline inside), corner ornaments, ruled title, ledger tabs, dotted leader lines between label and value, brass plate buttons (crimson for war).
- **Type (all OFL):** Old Standard TT (headings and numerals), Libre Caslon Text (body), Cinzel (small-caps labels and buttons). Replaces EB Garamond and the missing IM Fell.
- **Frames:** V1 Map HUD, V2 Province sheet, V3 Nation sheet, V4 Diplomacy sheet (915x412).
- **Still to do:** Economy, Military and Research as sheets; 640x360 compact versions; update the Design System page components to the new style. Small caps labels are 11 to 13 px (engraved capitals); everything else keeps the 14 px minimum.

## Design philosophy (owner, 4 Dec 2026, ledger B97)

Owner: the v2 design is a good start; the design should give the most information without clutter and without confusing the player.

Rules for every screen:
1. **Three layers.** Always visible: at most 5 top-bar gauges and one ranked alert. One tap: a sheet with at most 6 rows. Two taps: details (a row with a chevron).
2. **Every number carries a verdict:** a trend arrow plus colour, never colour alone (done on the top bar: Treasury and Prestige up, Army flat, Order down).
3. **One alert at a time**, most serious first, with a "+N" count. A modal appears only when the player must decide something (an event).
4. **Map lenses instead of more panels:** Realm, Trade, War, Order show different facts on the same map.
5. **Facts at the point of attention:** tap a province and a small tooltip gives name, owner, people and income trend before any sheet opens.
6. **One primary action per sheet.** War and other irreversible actions look different (crimson) and ask to confirm.
7. **Explain why.** Every warning gives its reasons in plain words (war warning meter, NB2 #570).
8. **Ornament only on frames.** Decoration never sits between the player and a number.
9. **Tests:** a new player finds treasury, a threat and a province's owner in five seconds; any action takes at most two taps.

## v3: soul and lessons from the competition (owner, 4 Dec 2026, ledger B98)

Owner: buttons and menus were "boxy and without soul"; recheck the Figma work against strategy-game competition. Frames V3-1 to V3-4 sit in the lower row of page "Screens v2" (the free Figma plan allows only 3 pages); the v2 row above is superseded.

**What changed (soul):** brass medallion rail buttons with drawn icons (globe, crown, scales, crossed sabres, letter, book); pill-shaped brass plates with rivets and bevel; ribbon banners with swallowtail ends for titles and the dispatch line; rounded parchment sheets with curled corner flourishes and a soft shadow; arched index tabs; a brass dial for war risk; armies as shield seals and fleets as hull seals (different silhouettes).

**Lessons taken from the competition:**
- **Victoria 3 (Paradox UX dev diaries 29, 30, 74):** three pillars: the right information at the right time; clear cause and effect; actions kept apart from information. Nested tooltips explain numbers layer by layer. Each lens has its own map mode, and opening a panel switches the map mode. Ornament is used sparingly so it does not distract from the information. Navigation buttons and action buttons look different. Colour-blind modes.
- **Civilization VI (Firaxis interviews):** keep the game on the map and pull gameplay out of panels into the map; distinct silhouettes make units readable.
- **Mobile strategy (EasyTech European War, Call of War, mobile RTS write-ups):** a phone cannot hold a PC interface; fewer, larger controls, and the map stays the main surface.

**Rules added to the design philosophy (B97):**
1. **Rail buttons are the lenses.** Each one opens its sheet and switches the map mode (V3-3: Envoys shows relations with a legend; V3-4: Nation shows income). No separate lens bar.
2. **Navigation looks different from action.** Navigation: a row with a brass chevron seal or an underlined line. Action: a pill plate (brass, parchment, or crimson for war).
3. **Nested breakdowns.** Every number can be tapped for its causes; underlined lines open the next level (V3-4: Upkeep → army, navy, railways).
4. **Silhouette before colour.** Unit types differ by shape (shield, hull); nations by colour; trends by arrow and colour.
5. **Ornament budget.** Flourishes only on frames, ribbons and corners; never inside a list or behind a number.
6. **Colour-blind mode** to be added (relations and trends must stay readable).

## Cleanup (owner, 4 Dec 2026)

Deleted to free Figma page slots: the first "Screens" page (v1 frames and the 640x360 compact tests) and the superseded v2 row. The page "Screens v2" is renamed "Screens" and holds only V3-1 to V3-4 (https://www.figma.com/design/tLo35jE5dCcfGmdLxDPT5A?node-id=14-46). The rules learned from v1 (14 px text, 44 px taps, compact-frame rules) stay in this document. Figma version history can restore anything deleted. The file now uses 2 of 3 pages.

## Design System page rebuilt in v3 (owner: "remove boxy", 4 Dec 2026)

The v1 components (Button, RailTab, StatChip, Panel) and the two v1 layout frames are deleted. New components: **Plate** (Primary, Secondary, Danger; Label text property), **Medallion** (Default, Active), **Index tab** (Default, Active), **Gauge** (label, value, trend), **Ribbon**, **Unit seal** (Army or Fleet, Own or Other), **Sheet** (ribbon title, leader row, plate). The colour and layout variables are kept.

Also deleted by mistake in the same step: the older frame "Budget sheet UIR2 (915x412)" from an earlier session. It can be restored from Figma version history (File, Show version history, pick a version from 4 Dec before the cleanup). The v3 Nation sheet (Budget tab) covers the same content.
