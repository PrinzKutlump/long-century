# Art style guide (B45b, #158)

Status: **Draft**, not approved. Completed with Era-1 sample frames, PixiJS (`#81`) 3-zoom map audit, and the 40-picture hero-nation manifest for owner review.

This guide binds the look of the map, interface, unit tokens, buildings, portraits, and event pictures to [WOW_PLAN.md](WOW_PLAN.md) §§3–4, [ART_MAP_GPT_PLAN.md](ART_MAP_GPT_PLAN.md), [LANDSCAPE.md](LANDSCAPE.md) (`B67`/`B68`), and [ASSETS.md](ASSETS.md).

## 1. Three asset rules (match `docs/ASSETS.md`)

1. **`original`**: made in code (SVG, CSS, PixiJS vector geometry). Preferred for borders, seals, paper grain, flags, icons, and map labels.
2. **`PD` or `CC0`**: museum open-access or public-domain scans (`The Met Open Access`, `Library of Congress Free to Use`, `Wikimedia Commons PD`) with exact source URL, author, rights line, and SHA-256 in `docs/assets.json`.
3. **`AI`** (`B42`): generated via Gemini image generation in AI Studio; tool, model, prompt, created date, and human reviewer recorded in `docs/ASSETS.md` and `docs/assets.json`.
- **Fonts (`OFL`, `B63`):** `EB Garamond`, `IM Fell English SC` (display/headings), system humanist sans (`tabular-nums` telemetry). `OFL.txt` shipped beside every local font file.
- **Strictly prohibited:** `CC BY`, `CC BY-SA`, `CC BY-NC`, `ND`, watermarks, brands, portraits of living people, fake photographs of historical figures, or prompts naming living artists.

## 2. Palette, paper, glass, and typography

### Core tokens
| Role | Token | Light (Day / Ledger) | Dark (Night / Cabinet) | Usage |
|---|---|---|---|---|
| Ground parchment | `--paper` | `#f4ecd8` | `#1c222d` | Cards, Event modals, Atlas sheet base |
| Liquid-glass chrome | `--glass` | `rgba(244, 236, 216, 0.84)` + `blur(12px)` | `rgba(20, 27, 38, 0.82)` + `blur(12px)` | Left 64 px rail, 44 px top strip, right side panel |
| Primary ink | `--ink` | `#2c221e` | `#efe6d0` | Body copy, engraved borders, map text |
| Brass / Gilt accent | `--gold` | `#d4af37` (deep brass `#9b7820`) | `#e0be53` | Selection rings, national capitals, active rail tab |
| War / Hazard | `--crimson` | `#9c2a22` | `#d45b52` | Battle auras, deficit warnings, hostility |
| Slate ocean | `--sea` | `#d8e0db` | `#141b26` | Ocean chart ground + stippled graticule |

### Paper & liquid-glass rules (`915x412`, `640x360`, `1440p`)
- **Old-book inside panels:** subtle CSS/SVG rag-paper grain (`3–5%` opacity), double hairline `1px solid` gilt/ink inner rule, zero heavy drop shadows.
- **Liquid-glass shell around the map (`LANDSCAPE.md`):** 64 px left thumb rail + 44 px top strip (`<= 15%` viewport area); right side panel (`40%` width, `300–420px` on phone, `<= 480px` on tablet) keeps `>= 55%` map visible. On **Low Detail** (`< 6 GB` RAM), disable `backdrop-filter` blur and use solid `#141b26` / `#f4ecd8`.
- **Typography:** Headings in `IM Fell English SC` / `Georgia` serif; every ledger figure, treasury number, casualty count, and year uses crisp sans with `font-variant-numeric: tabular-nums`. Readable at `125%` text scaling on `640x360` with `>= 44 px` touch hitboxes.

### Four-era visual progression (`WOW_PLAN` §4)
| Era | Years | Map finish | Panels & Chrome | Event pictures |
|---|---|---|---|---|
| **1. Age of Revolutions** | `1836–1847` | Copper-plate engraving, warm ivory paper, delicate hand-tinted borders | Brass hardware, sepia ink rules | Finely cross-hatched steel engravings |
| **2. Age of Steam** | `1848–1870` | Hand-coloured lithograph, hatched railway ties | Brass & dark green baize | Tinted stone lithographs (2–3 washes) |
| **3. Age of Empire** | `1871–1913` | Rich chromolithograph, bold national tints, ornamental corner cartouches | Gilt trim & tinted frosted glass | Full-colour historical lithograph posters |
| **4. Age of Crisis** | `1914–1936` | Modernist chart, flat tonal contrast, crisp geometric markers | Art-deco chrome hairlines | Photogravure sepia plates & Constructivist/Art-Deco posters |

## 3. Era 1 sample frames (generated & verified under 60 KB WebP)

Three real Era-1 reference frames sit in `assets/samples/` (logged in `docs/ASSETS.md` and `docs/assets.json`, passing `tools/assets_check.py`):

1. **Map sample frame (`assets/samples/era1_map_frame.webp`, `854x480`, `46 KB`, AI):** demonstrates 1836 copper-plate coastlines (`#2c221e`), hachured alpine ridges, faint ocean graticules, stippled water-lining, thin dotted transport lines, and hand-tinted coastal washes (`#8b2635`, `#2d5a7b`, `#4a6b53`). *Implementation rule:* live cartographic text is always drawn by `pixiMap.js` `labelLayer` vectors — raster background/relief textures must never bake text.
2. **Army token sample (`assets/samples/era1_army_token.webp`, `512x512`, `17 KB`, AI):** antique burnished brass shield (`#d4af37`) + navy enamel rim (`#141b26`) framing an 1836–48 shako line infantry figure with clean silhouette clarity at `26x18 px` screen scale (`unitLayer`).
3. **Event picture sample (`assets/samples/era1_event_picture.webp`, `854x480`, `57 KB`, AI):** wide `16:9` 1840s steel engraving of a reform/treaty hall with warm ivory rag paper (`#f4ecd8`), sepia ink hatching (`#2c221e`), and faint amber/slate washes. Matches `1600x900` production framing (`B68`).

*Production target (`B68`, `docs/ASSETS.md`):* when shipping M2 art packs, scale backgrounds to `3200x1440`, event cards to `1600x900` (`<= 60 KB` WebP or on-demand pack), portraits to `768x1024`, and tokens at `3x` display size (`78x54 px` for `26x18 px` counters).

## 4. Map art plan across three zoom levels (checked against `#81` `src/ui/pixiMap.js`)

Checked line-by-line against `src/ui/pixiMap.js` (`worldRoot` layers: `oceanGfx` → `provGfx` → `overlayGfx` → `railGfx` → `moveGfx` → `unitLayer` → `labelLayer`) and `src/ui5.js` (`WORLD = { w: 3000, h: 1549 }`, view width clamped `UI.view.w ∈ [140, 3300]`, scale `sc = canvasWidth / UI.view.w`):

| Layer / Feature | **Z1: Strategic Atlas** (`UI.view.w >= 1200`, `sc <= 0.76` on `915px`) | **Z2: Operational Theatre** (`580 <= UI.view.w < 1200`, `sc ~ 0.76–1.58`) | **Z3: Tactical Diorama** (`140 <= UI.view.w < 580`, `sc >= 1.58`) |
|---|---|---|---|
| **Terrain & Relief** | Flat era paper fill (`provGfx`), subtle coastline wash (`oceanGfx` graticule `180x140` + water-lining) | Shaded greyscale relief sprite (`reliefSprite`, `18–22%` alpha) + subtle biome wash (hills/desert/forest) | Seeded vector/sprite terrain scatter (hachured peaks, pine clusters, dunes); skipped on `< 6 GB` Low Detail |
| **Coasts & Borders** | Nation borders dark ink + outer faint colour wash (`width 1.4`); province lines suppressed to keep macro silhouette clean | Coastlines dark ink (`1.0 px`) + internal province hairlines (`0.5 px`, dotted); occupation stripes via `overlayGfx` | Crisp coast bevels, river ribbons (`Natural Earth 1:50m`), harbour buoys at port arcs |
| **Cities & Landmarks** | Capital stars only (`> 1M` metropolises faintly marked) | 4 population-tier city discs + capital star; compact fort/factory glyphs (replacing raw `railGfx.rect` boxes) | 2.5D landmark cluster sprites (period spires/domes by culture, factory smokestacks with gentle particle puff, stone star forts) |
| **Railways (`railGfx`)** | Suppressed or faint hairline (`alpha 0.22`) for transcontinental trunks only | Dark sepia line (`width 1.1`, `alpha 0.55`, Era 2+ hatched sleeper ticks) | Double-gauge track along shared topology arcs (`lvl 2+` thicker) + animated miniature steam train sprite on active connected provinces |
| **Labels & Tokens** | `updatePixiLabels`: `nat = true` (`<= 42` country serif caps, Georgia / IM Fell); grouped corps badges (`unitLayer`) | `nat = true` or regional capitals unlocked at `< 750`; non-overlapping token shields + dashed march vectors (`moveGfx`) | `nat = false` (`<= 55` province sans labels, short `.ab` fallback); expanded uniformed infantry/cavalry/steamship sprites + active battle smoke aura |

### Specific updates needed in `#187 WOW1` on `src/ui/pixiMap.js`
1. **DPR Cap (`B68`):** `pixiMap.js:94` currently clamps `resolution: Math.min(window.devicePixelRatio || 1, 2)`. Raise to `3` on High Detail for `1440p` phones (`3.5x` devices), keeping `2` on Low Detail.
2. **Pool `unitLayer` children (`pixiMap.js:288–291`):** Currently `drawDynamicMovesAndUnits()` destroys and recreates `Container` + `Graphics` + `Text` every `90 ms` tick (`startAnimLoop`). Cache unit `Sprite` textures by `(type, era, colour)` in `#187` so 60 fps holds on the Galaxy A56 without GC churn.
3. **Insert `reliefSprite` & `landmarkLayer`:** Add `reliefSprite` / `terrainLayer` between `oceanGfx` and `provGfx` (or blend over `provGfx` with `MULTIPLY`), and promote `railGfx.rect` city markers (`pixiMap.js:249–254`) into a zoom-culled `landmarkLayer` only drawn when `UI.view.w < 1200`.
4. **Animations (`B45b` / `WOW2`):**
   - *March:* 2-frame step bob (`sin(animPhase * 2)`) + animated dashed arrow along `moveGfx` waypoints.
   - *Sail:* gentle wave bob (`sin(animPhase)`) + trailing wake chevron behind steam hulls in `SEA` zones.
   - *Battle:* crimson pulse halo (`9 + pulse*4 px`, `pixiMap.js:338`) + tiny drifting cannon-smoke puffs in `Z2/Z3`.
   - *Build:* 300 ms scale-in pop on new factory/railway/fort sprites (`WOW7`).

## 5. List of 40 event pictures for the five hero nations (1.0)

Eight scenes per hero nation (`8 × 5 = 40`: **Britain `GBR`**, **Ottoman Empire `OTT`**, **Sikh Empire `PUN`**, **Prussia `PRU`**, **United States `USA`**). Every picture matches its era's engraving/lithograph/poster look (`16:9` `1600x900` target, **no living people, no text overlays, no watermarks**). Source is either a `PD/CC0` museum search target to fetch & verify SHA-256, or an explicit `AI` prompt (tool: Gemini image generation):

### A. Britain (`GBR` — 8 pictures)
1. **`gbr_01_chartism` (1838, Era 1):** *AI prompt:* "1838 English steel engraving illustration, Kennington Common / Manchester rain-swept square with thousands of nineteenth-century workers carrying rolled parchment petitions in frock coats and top hats, sepia cross-hatching on cream rag paper `#f4ecd8`, faint slate wash, no text."
2. **`gbr_02_london_treaty` (1839, Era 1):** *Sample / AI ref (`assets/samples/era1_event_picture.webp`):* steel engraving of delegates in an arched Westminster hall around mahogany treaty scrolls.
3. **`gbr_03_corn_laws` (1846, Era 1):** *AI prompt:* "1846 steel engraving of tall-masted grain clippers unloading sacks onto cobbled Thames London Docks under brick warehouses and coal smoke, sepia linework `#2c221e` on ivory paper, muted ochre wash, no text."
4. **`gbr_04_bombay_rail` (1853, Era 2):** *AI prompt:* "1853 hand-coloured stone lithograph of the first ornate broad-gauge steam locomotive departing Bombay masonry terminus past palms and uniformed railway clerks, warm buff and crimson wash, period lithograph grain, no text."
5. **`gbr_05_india_1857` (1857–58, Era 2):** *AI prompt:* "1858 sombre hand-tinted historical lithograph of walled northern Indian sandstone ramparts at dusk with distant campfires and silent watchtowers, dignified sober archival tone, sepia ink and muted ash wash, no text or sensational violence."
6. **`gbr_06_suez_shares` (1875, Era 3):** *AI prompt:* "1875 chromolithograph maritime illustration of steamships gliding through the sunlit Suez desert canal flanked by telegraph poles and granite quays, rich Prussian blue and warm sand tones, gilded atlas border feel, no text."
7. **`gbr_07_suffrage` (1918, Era 4):** *PD source / fallback AI:* Library of Congress Free to Use PD Suffrage / Westminster march print, OR *AI prompt:* "1918 photogravure sepia plate of determined British women in tailored wool coats assembling calmly outside stone parliamentary gates in London mist, authentic historical illustration style, no readable banners or text."
8. **`gbr_08_gold1931` (1931, Era 4):** *AI prompt:* "1931 modernist Art-Deco editorial lithograph of Threadneedle Street neoclassical stone pillars in London rain with queues of top-hatted and cloth-capped bankers at dusk, flat slate, brass, and obsidian contrast, no text."

### B. Ottoman Empire (`OTT` — 8 pictures)
9. **`ott_01_gulhane` (1839, Era 1):** *AI prompt:* "1839 fine copper-plate engraving of an imperial pavilion overlooking the Bosphorus gardens of Topkapi, Ottoman officials in fezzes and long dark frock coats reading an imperial decree under plane trees, sepia ink on cream parchment, faint gold wash, no text."
10. **`ott_02_bosphorus_fleet` (1845, Era 1):** *AI prompt:* "1845 steel engraving of twin-funnel Ottoman wooden paddle steamers and tall-rigged frigates anchored off Istanbul minarets at dawn, delicate wave cross-hatching on warm ivory paper, no text."
11. **`ott_03_crimea` (1853, Era 2):** *AI prompt:* "1854 hand-tinted lithograph of coastal earthworks and field artillery batteries overlooking misty Black Sea cliffs at Sebastopol winter dawn, muted slate-blue and earth washes, archival war-artist style, no text."
12. **`ott_04_rail_anatolia` (1865, Era 2):** *AI prompt:* "1865 tinted lithograph of a stone viaduct bridge carrying a steaming locomotive across a rugged Anatolian gorge, cypresses and telegraph wires, muted sepia and sage wash, no text."
13. **`ott_05_ottoman_debt` (1875, Era 3):** *AI prompt:* "1875 chromolithograph interior of a Galata counting-house in Constantinople, arched iron grille windows overlooking the Golden Horn, ledgers and brass scales on a cedar desk, rich umber and gilt tones, no text."
14. **`ott_06_constitution1876` (1876, Era 3):** *AI prompt:* "1876 chromolithograph view of the marble chamber of the First Ottoman Parliament in Istanbul, delegates in fezzes seated on semicircular benches beneath tall arched windows, rich crimson and gold tones, no text."
15. **`ott_07_young_turks` (1908, Era 3):** *AI prompt:* "1908 colour lithograph of crowded sunlit Salonica waterfront square with railway officers, citizens in fezzes and straw boaters celebrating beside tramlines and harbour ships, lively poster colour washes, no text."
16. **`ott_08_tripoli_crisis` (1911, Era 4):** *AI prompt:* "1911 early photogravure monochrome-warm plate of whitewashed Mediterranean harbour ramparts at dawn with distant ironclad cruiser silhouettes on the horizon, high contrast editorial illustration, no text."

### C. Sikh Empire / Punjab (`PUN` — 8 pictures)
17. **`pun_01_lahore_durbar` (1836, Era 1):** *PD source target (Met Open Access CC0 Lahore/Punjab court watercolour) or AI prompt:* "1838 copper-plate and hand-tinted watercolour illustration of the sunlit courtyard of Lahore Fort, Sikh sardars and ministers in fine white and saffron turbans seated on crimson carpets beneath carved marble arches, dignified period engraving style, no text."
18. **`pun_02_fauj_i_khas` (1838, Era 1):** *AI prompt:* "1838 steel engraving with delicate crimson wash of disciplined Fauj-i-Khas Sikh regular infantry and horse artillery drilling on the dusty plain outside Amritsar brick walls, bayonets catching morning light, no text."
19. **`pun_03_lahore_treaty` (1846, Era 1):** *AI prompt:* "1846 copper-plate engraving of two diplomatic encampments pitched in a Sutlej river meadow beneath banyan trees, embroidered silk shamiana tent and brass cannons in quiet stalemate, warm cream paper, no text."
20. **`pun_04_punjab_canal` (1852, Era 2):** *AI prompt:* "1852 hand-tinted stone lithograph of broad stone irrigation headworks and sluice gates spanning a wide Punjab river into emerald wheat fields and ox-carts, ochre and sage washes, no text."
21. **`pun_05_amritsar_bazaar` (1862, Era 2):** *AI prompt:* "1862 tinted lithograph of a bustling sandstone commercial gate and covered silk-and-grain caravanserai in nineteenth-century Punjab, loaded camels and wooden-wheeled bullock carts, warm amber and terracotta wash, no text."
22. **`pun_06_punjab_foundry` (1878, Era 3):** *AI prompt:* "1878 chromolithograph of an arched brick ironworks and railway carriage depot in Lahore, uniformed artisans beside glowing forges and brass boilers, rich soot-umber and molten gold accents, no text."
23. **`pun_07_karachi_steamers` (1895, Era 3):** *AI prompt:* "1895 colour lithograph of wide deepwater stone wharves at Karachi port with steamships loading grain sacks beneath harbour cranes at golden hour, Prussian blue sea and buff sandstone, no text."
24. **`pun_08_modern_punjab` (1922, Era 4):** *AI prompt:* "1922 photogravure and Art-Deco poster illustration of an electric clock-towered university and municipal hall in Lahore framed by avenues and early tramcars, warm sepia photogravure tone, no text."

### D. Prussia / Germany (`PRU` — 8 pictures)
25. **`pru_01_zollverein` (1836, Era 1):** *AI prompt:* "1836 German steel engraving of wooden river barges and covered merchant wagons crossing a dismantled toll-gate barrier beside a stone Rhine customs house, delicate sepia hatching on ivory paper, no text."
26. **`pru_02_berlin_stettin_rail` (1842, Era 1):** *AI prompt:* "1842 copper-plate engraving of an early brass-chimneyed Prussian steam locomotive pulling open passenger carriages across flat pine heathland outside Brandenburg Gate, fine sepia ink, no text."
27. **`pru_03_year1848_berlin` (1848, Era 2):** *AI prompt:* "1848 hand-tinted lithograph of cobbled Berlin boulevard barricades beneath tall neoclassical colonnades at twilight, citizens holding tricolour flags on carts, muted slate and crimson wash, no text."
28. **`pru_04_krupp_ruhr` (1860, Era 2):** *AI prompt:* "1860 hand-coloured lithograph of immense brick Ruhr steel foundry halls illuminated by Bessemer converter sparks at dusk beside rail sidings, deep iron-grey and ember amber wash, no text."
29. **`pru_05_koniggratz_telegraph` (1866, Era 2):** *AI prompt:* "1866 tinted lithograph of Prussian general staff officers in spiked pickelhaube helmets studying folded terrain maps inside a field railway telegraph wagon by lantern light, muted Prussian blue wash, no text."
30. **`pru_06_versailles_1871` (1871, Era 3):** *AI prompt:* "1871 grand chromolithograph scene of arched mirrored palace gallery lined with nineteenth-century uniformed statesmen and white-plumed cuirassiers beneath crystal chandeliers, rich gold and Prussian blue, no text."
31. **`pru_07_kiel_canal` (1895, Era 3):** *AI prompt:* "1895 chromolithograph of steel pre-dreadnought steam cruisers steaming in line through a newly cut granite sea canal crossed by a high steel lattice railway bridge, crisp navy and brass tones, no text."
32. **`pru_08_weimar_crisis` (1923, Era 4):** *AI prompt:* "1923 German modernist woodcut and photogravure style illustration of towering Ruhr factory chimneys against overcast winter sky and silent tramlines at street corner, stark ink and slate contrast, no text."

### E. United States (`USA` — 8 pictures)
33. **`usa_01_panic1837` (1837, Era 1):** *AI prompt:* "1837 American steel engraving of crowded Wall Street brick counting-houses with top-hatted depositors gathered before closed iron bank doors, crisp sepia cross-hatching on cream parchment, no text."
34. **`usa_02_oregon_trail` (1846, Era 1):** *PD source / AI:* LOC Free-to-Use 19th-c. westward survey engraving, OR *AI prompt:* "1846 fine steel engraving of canvas-topped covered wagons winding across wide grassy Great Plains river ford toward distant rocky bluffs, delicate sepia ink, no text."
35. **`usa_03_california_gold` (1849, Era 2):** *PD source (LOC California gold rush prints) or AI prompt:* "1849 hand-tinted lithograph of rugged Sierra river valley camps with timber sluice boxes, canvas tents, and wooden paddle wheelers at a Sacramento landing, warm ochre wash, no text."
36. **`usa_04_civil_war_iron` (1862, Era 2):** *PD source (LOC Civil War engravings) or AI prompt:* "1862 tinted stone lithograph of two low-slung ironclad steam warships exchanging cannon smoke across a misty tidewater estuary, archival historical print look, no text."
37. **`usa_05_transcontinental` (1869, Era 2):** *PD source (LOC Promontory 1869 PD views) or AI prompt:* "1869 hand-tinted lithograph of two ornate American wood-and-coal locomotives facing nose-to-nose across newly spiked desert railway tracks beneath wide western skies, sepia and gold wash, no text."
38. **`usa_06_chicago_fair` (1893, Era 3):** *AI prompt:* "1893 chromolithograph vista of gleaming white neoclassical exhibition pavilions reflected in a grand lagoon illuminated by early electric arc lamps at twilight, rich gold and indigo tones, no text."
39. **`usa_07_panama_canal` (1914, Era 4):** *AI prompt:* "1914 editorial photogravure-tinted lithograph of giant concrete lock gates and electric towing mules guiding an ocean steamer through jungle-rimmed hills, crisp art-deco linework, no text."
40. **`usa_08_new_deal` (1933, Era 4):** *PD source (LOC WPA/FSA PD murals/prints, 1933–36) or AI prompt:* "1933 American WPA-style lithograph poster of a monumental curved concrete hydroelectric dam rising across a stone river canyon with transmission pylons against golden clouds, flat geometric warmth, no text."

## 6. M2 & M3 delivery tickets (split for Codex and AI Studio)

1. **`#187 WOW1` (Codex):** Upgrade `src/ui/pixiMap.js` for DPR `3`, pooled `unitLayer` textures, zoom-tiered `landmarkLayer`, and `Z1`/`Z2`/`Z3` style switching.
2. **`#192 WOW6` (AI Studio):** Leader & minister portraits (`768x1024`, decade ageing) + core 40 hero-nation event WebP generation (`1600x900`), logged in `docs/ASSETS.md` & `docs/assets.json`.
3. **`ART1440` (`LANDSCAPE.md`):** Update `sharp`/`vite` export sizes for `3200x1440` and tablet crops.

## 7. Still open for #158

- [x] Sample frames: map, army token, and one event picture in the Era 1 style (`assets/samples/era1_*.webp`, logged in `docs/ASSETS.md` and `docs/assets.json`)
- [x] Map art at three zoom levels (`Z1`, `Z2`, `Z3`), checked line-by-line against `src/ui/pixiMap.js` (`#81`)
- [x] List of 40 event pictures for the five hero nations (`8 × 5`), each with an AI prompt or PD museum source
- [ ] Owner approval of this guide

## 8. Quality rule (owner, 29 Nov 2026, B72)
Pictures are high resolution (full-screen art 2560 x 1440 or more, WebP quality 90 or higher) and look 3D with depth: lit and shaded, clear foreground, middle ground and background, delivered as separate transparent layers where parallax helps. The Era 1 samples in section 3 stay as approved style samples; final art follows this rule. The "under 60 KB" limit in section 3 no longer applies. Full rule: docs/ASSETS.md "Quality rules for music and pictures".
