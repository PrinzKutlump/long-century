# MAP STANDARD: what a good map is in The Long Century

Ticket MAPSTD1 #389, ledger B81, owner request #388. The owner said (29 Nov 2026): the game is played on the map, everything else comes later, and the current map is "bare bone and not up to standards". This page says in numbers what "good" means, so the map tickets can be built and checked against it. Anything not on the map waits behind it in M1.

> **Godot (owner, 5 Dec 2026, ledger B122 and B123, #730; reworked by GD31 #733).** The 16 checks in §2 are the acceptance standard for the Godot map (GD3, GD4, GD28) and Gate 1 (GD5). §1 describes the JS map and is a **JS reference** record; §5 gives the Godot order.

## 1. Why the map looks cartoonish today (the real causes)

| What the owner sees | Real cause | Fix (ticket) |
|---|---|---|
| Provinces look like cartoon polygons, borders are straight lines | The 184 provinces are Voronoi cells around a point per province, not real shapes (world.js holds SVG paths) | Real shapes from the geodata run: 1836 has 205 countries and 378 provinces in the private run. PB4 #14 reruns it in the public repo; MAPDATA1 #144 turns it into a map asset |
| Coasts and seas are blocky | Coast comes from the same cells | Coastline from Natural Earth data, smoothed (MAPDATA1) |
| No terrain | No terrain layer exists | Terrain layer: relief, mountains, desert, forest, plains, rivers (MAPLOOK1 #374) |
| Zoom and drag feel stiff | No inertia or easing; map redrawn every frame (22 to 46 fps on the A56 with days running) | MAPFEEL1 #373, MAPPERF1 #349, MAPPERF2 #350 |
| Labels clipped ("St", "OTTOMAN EMPIRE" crossing a sign) | Labels placed by cell centre, no collision | Label rules below (MAP1 #114) |
| Ships on land, railways across the Caspian | Fleet positions use province points; rail links are not checked against water | NAVBUG1 #379, RAILBUG1 #380 |
| Map is a thin strip beside panels | Panels cover about 87% of the width | UIDENSITY1 #375 |

## 2. The standard (every line is a check; numbers are for the Galaxy A56, landscape)

### Look
1. **Real shapes.** Coastlines and borders come from real geodata; no visible straight Voronoi edges at any zoom. Country borders drawn heavier than province borders; borders slightly curved, not ruler-straight.
2. **Terrain.** Shaded relief under the political colours; mountains, deserts, forests, plains and major rivers readable at close zoom; sea has depth shading near coasts. A Terrain lens shows it without colours.
3. **Colours.** Political colours stay readable over relief (text contrast at least 4.5 to 1); nation colours and flags unchanged.
4. **Era look.** The look is one style at launch; later eras restyle it (WOW1 #187, M2).
5. **Labels.** Nation names curve along their land; province names show only when they fit; no label overlaps another or sits on a unit badge; labels never cut off by a panel. Font is the game's serif at every zoom.
6. **Level of detail.** Far zoom: nations, coasts, big rivers, capitals. Middle: provinces, borders, cities, rail. Close: relief texture, buildings, armies as figures. Each level has a stated list of what it draws.
7. **Units.** Armies and fleets are drawn as small figures or flags with a strength number; fleets only on sea or in a port; armies only on land; a moving unit shows its path.
8. **Infrastructure.** Railways drawn as lines that grow as they are built; none cross water unless marked as ferry; cities sized by population; buildings as small icons close up.

### Feel
9. **Frame rate.** At least 30 fps while panning and while days run at speed 3, never below 24 in any 5 second window; target 60. Measured with the FPS1 overlay on the A56, Atlas open, Europe at middle zoom.
10. **Touch.** One finger drags with inertia that fades in about 600 ms; pinch zooms around the fingers; double tap zooms in one step; zoom steps ease in 150 ms; limits bounce softly. The first tap on a province selects it (A11 #85).
11. **No flicker.** Labels and badges stay still while the map moves; nothing pops in or out at a fixed zoom edge (they fade over 200 ms).
12. **Start time.** Atlas visible within 3 seconds of tapping New game on the A56.

### Space
13. **Share of screen.** Map at least 55% of the screen width with a panel open, and 100% with none (landscape rule); the panel slides over, never shrinks the map to a strip.
14. **Controls.** Zoom, locate and Lens buttons are at most 44 px, on one side, and fade after 3 seconds idle. The date, money and speed sit in one thin top strip.

### Data
15. **Province count.** Provinces move towards the historical count (about 400); the map must still meet lines 9 to 12 at that count (HP2 #148 tests it). Old saves load (SAVEMIG1 #353).
16. **Probes.** Godot scene tests for the map (GD3, GD4; JS reference: `tools/map_probe.py` and `tools/tap_probe.py`) run in CI and check: no label overlaps, no fleet on land, no rail across water, tap hits the right province.

## 3. What to copy from other games (research, 29 Nov 2026 and earlier reviews)
- **Victoria 3** draws the world with shaded terrain and soft, thin borders, and gives every Lens its own map mode with a list twin (Paradox dev diary 29). We copy the terrain-under-colour look and the lens-with-list idea.
- **Europa Universalis IV** colours provinces by effectiveness of an investment and builds from the map (EU4 macrobuilder dev diaries). Already in BUILD2.
- **Civilization VI** shows good and blocked spots before you choose (Civilopedia on district placement). Used by the Build lens.
- **Godot on mid-range Android:** one shader for the province fill, few draw calls, reused nodes for pieces and labels, static layers baked to textures, a lower render scale on weak phones. Measured at Gate 1 (GD5). JS reference: the same advice for PixiJS was MAPPERF1 and MAPPERF2.
- **Still to check in detail before MAP1 is reviewed:** how Victoria 3 and Humankind label nations on curves, and one phone strategy game's map at middle zoom.

## 3b. Owner's reference pictures (29 Nov 2026)
The owner sent 18 pictures: Victoria 2 screens (panels, regional maps of Europe, Asia, Americas, Oceania, Africa and Arabia, the 1836 world map) and two antique maps (a double-hemisphere world map and the 1539 Carta Marina). They are references only. They are not copied into the repository (Victoria 2 art belongs to Paradox; the antique maps need their licence checked first), and nothing is traced from them. What they show, turned into checks for MAPLOOK1 and MAP1:
- **Nation names** are large, widely spaced capitals that follow the shape of the land (curved), with small names for provinces and small states. Standard line 5.
- **Terrain** is soft shaded relief under flat political colours; sea is a darker blue with a faint grid and depth near coasts. Lines 2 and 3.
- **Coast** is a thin dark outline, with every island and lake drawn; **borders** are thin and light, with country borders a little heavier. Line 1.
- **Paper feel:** fold creases and a parchment minimap. This is the A direction and fits the UI.
- **Map modes** (political, terrain and others) switch from a small icon bar by the minimap; sea and ocean names show on the water. This matches the Lens idea in BUILD2.
- **Antique maps** give the far-zoom look of A: ink lines, hatched mountains, sea-lanes and cartouches. Used for the style samples only.
- **One thing not to copy:** Victoria 2 shows the 1836 world on a flat 2D map with about 2,000 provinces. We aim at about 400, so labels and detail must stay light for a phone.

## 4. Three style samples (owner picks one before the full change)
All three use the same real shapes and terrain data; only the look differs. AI Studio makes one far-zoom and one close-zoom picture of each, with the prompt logged in docs/ASSETS.md. The owner picks in #374.

| | Direction | Feels like | Good | Risk |
|---|---|---|---|---|
| A | Antique atlas | Engraved paper map, hatched mountains, soft ink borders, parchment sea | Fits the 1836 to 1936 chronicle look of the rest of the UI; easy to age by era | Busy at far zoom; less readable colours |
| B | Painted relief | Soft shaded relief like a modern strategy game, thin clean borders, muted colours | Most readable, closest to what players expect | Less period charm; heaviest on the phone |
| C | Clean modern cartography | Flat colours, light relief, thick country borders, sharp labels | Fastest on weak phones; clearest labels | Can feel plain, which is today's complaint |

Recommendation: **B at middle and close zoom, with A's paper edge and sea at far zoom** (a mix of B and A), because the owner asked for terrain and a natural feel, and the UI is already paper and ink.

## 5. Order of work (map first)

In Godot: GD3 (province map, taps), GD4 (borders, labels, relief, tilt), GD5 (A56 test), then GD28 (pieces, railways, buildings) after the war and building modules are ported. The list below is the JS order (**JS reference**).

1. Save fixed (SAVEBUG1 #372) and the measure tools (FPS1 #364), because nothing can be judged without them.
2. The real map: PB4 #14, MAPDATA1 #144, MAP1 #114, MAPLOOK1 #374, MAPFEEL1 #373, MAPPERF1 #349, MAPPERF2 #350, NAVBUG1 #379, RAILBUG1 #380.
3. Calm screen: UIDENSITY1 #375, so the map has the room.
4. Daily clock and speed, then armies that move.
5. Build menu (BUILD2), details (DETAIL1), anything else.

## 6. Owner decisions
- [x] Standard approved, all 16 checks and numbers (owner, 29 Nov 2026: "Approve 1").
- [x] Style direction: my mix, B near and A far (owner, 29 Nov 2026: "your recommend"). AI Studio makes the samples in #374.
- [x] Province count: go towards about 400 now (owner, 29 Nov 2026). The map must meet lines 9 to 12 at that count.
