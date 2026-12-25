# Assets

Every shipped asset: file, source, licence, author.

**Godot (owner, 5 Dec 2026, B122):** the rules below stay. Pictures (PNG, WebP), SVG icons, music and sound (OGG, WAV), fonts (OFL) and geodata carry into the Godot project unchanged; Godot imports them from `godot/` paths or the shared `data/` and `art/` folders. Blender models go to Godot as glTF 2.0 (`.glb`); record each one here with its Blender source file. AI-made assets still record their prompt here. An asset converted for Godot (for example a flag drawn by `flags.js` saved as SVG) is listed with the tool that made it. The size limits for the single-file web build no longer apply; the Godot APK budget is set in GD27.

- data/raw/geo/ne_{10m,50m}_{coastline,land,lakes,rivers_lake_centerlines,admin_0_countries,admin_1_states_provinces}.geojson, data/raw/geo/ne_10m_populated_places.geojson | Natural Earth vector, github.com/nvkelso/natural-earth-vector at commit ca96624a56bd078437bca8184e78163e5039ad19 (fetched by the geodata workflow, clipped to lat -60..80) | public domain | Natural Earth contributors
- data/raw/geo/ohm_admin_{1836-01-01,1866-01-01,1900-01-01,1914-01-01}.geojson | OpenHistoricalMap Overpass API, admin_level 2 and 4 boundaries, features with a non-CC0 license tag dropped (see data/raw/geo/SOURCES.md) | CC0 | OpenHistoricalMap contributors
- assets/map/land.geojson | Derived from data/raw/geo/natural_earth ne_10m_land and ne_10m_lakes (Natural Earth, public domain), Miller projection, simplified, by `python3 tools/gis_land.py` (GIS1a, #631) | public domain | Natural Earth contributors
- data/raw/geo/natural_earth/ne1_50m.webp | Natural Earth I 1:50m with shaded relief and water (NE1_50M_SR_W, naciscdn.org, 24 Dec 2026), reduced to 2048x1024; `godot/map/terrain_bake.py` turns it and sr_50m.webp into the map's terrain at bake time | public domain (Natural Earth terms) | Natural Earth contributors

- public/fonts/old-standard-tt-{400,400-italic,700}.woff2, public/fonts/OFL-old-standard-tt.txt | Old Standard TT, npm @fontsource/old-standard-tt 5.3.0 (latin subset) | OFL-1.1 | The Old Standard Project Authors
- public/fonts/libre-caslon-text-{400,400-italic,700}.woff2, public/fonts/OFL-libre-caslon-text.txt | Libre Caslon Text, npm @fontsource/libre-caslon-text 5.3.0 (latin subset) | OFL-1.1 | The Libre Caslon Text Project Authors
- public/fonts/cinzel-{400,700}.woff2, public/fonts/OFL-cinzel.txt | Cinzel, npm @fontsource/cinzel 5.3.0 (latin subset) | OFL-1.1 | The Cinzel Project Authors
- godot/art/fonts/Inter-{Regular,SemiBold,Bold}.otf, OFL-inter.txt | Inter 4.0, Debian/Ubuntu package fonts-inter | OFL-1.1 | The Inter Project Authors
- godot/art/fonts/cinzel-700.woff2, OFL-cinzel.txt | copy of public/fonts/cinzel-700.woff2 | OFL-1.1 | The Cinzel Project Authors

Geodata above is tracked by the geodata workflow; files under assets/ are covered by the checker below.

## Licence manifest (V23a, B392; Q14: AI-made or CC0)

Owner decision Q14 (19 Dec 2026): new pictures and music are AI-made (`AI`) or CC0. Existing entries keep their recorded
licence. One line per shipped asset group; the exact file, source, licence and author follow.

| Asset files | Source / tool | Licence | Author |
|---|---|---|---|
| `assets/samples/era1_map_frame.webp`, `assets/samples/era1_army_token.webp`, `assets/samples/era1_event_picture.webp` | Gemini image generation, AI Studio; prompt/date/reviewed_by below and `docs/assets.json` | AI (commercial terms) | Google AI Studio (`B42`) |
| `assets/map/land.geojson` | Natural Earth 10m land minus lakes, projected by `tools/gis_land.py` | public domain (PD) | Natural Earth contributors |
| `public/fonts/old-standard-tt-{400,400-italic,700}.woff2`, `public/fonts/OFL-old-standard-tt.txt` | npm `@fontsource/old-standard-tt` 5.3.0, latin subset; OFL text shipped beside the fonts | OFL-1.1 | The Old Standard Project Authors |
| `public/fonts/libre-caslon-text-{400,400-italic,700}.woff2`, `public/fonts/OFL-libre-caslon-text.txt` | npm `@fontsource/libre-caslon-text` 5.3.0, latin subset; OFL text shipped beside the fonts | OFL-1.1 | The Libre Caslon Text Project Authors |
| `public/fonts/cinzel-{400,700}.woff2`, `public/fonts/OFL-cinzel.txt` | npm `@fontsource/cinzel` 5.3.0, latin subset; OFL text shipped beside the fonts | OFL-1.1 | The Cinzel Project Authors |
| `public/icon.svg`, `public/apple-touch-icon.png`, `public/pwa-192x192.png`, `public/pwa-512x512.png`, `public/pwa-maskable-512x512.png` | Original compass emblem in `tools/gen_pwa_icons.mjs` | original (dedicated CC0) | Long Century contributors |
| `godot/art/flags/*.svg` (78 flags, tags listed below) | Original project artwork from `src/flags.js`, exported by `node tools/export_flags.mjs` | original (dedicated CC0) | Long Century contributors |
| `godot/art/flags/KOR.svg` | Placeholder drawn by hand for this ticket; not exported from `src/flags.js`; do not re-export | original (dedicated CC0) | Long Century contributors |
| `godot/art/army/line.webp`, `godot/art/army/line_coat.webp` | Figma image generation, model gemini-3.1-flash-image, 24 Dec 2026 (ledger B613); prompt below | AI (commercial terms) | Long Century contributors |
| `godot/art/title/parade_{horse,line,bearer}.webp` | Figma image generation, model gemini-3.1-flash-image, 24 Dec 2026 (ledger B610); prompts below | AI (commercial terms) | Long Century contributors |
| `godot/art/war/{line,horse}{,_coat}.webp` | Resized from the title parade figures by script; coat layers split by script; no new pictures (ledger B610) | AI (commercial terms) | Long Century contributors |
| `godot/audio/war/drums.ogg` | "Horde War Drums (loop)" by William Hector, https://opengameart.org/content/horde-war-drums-loop, retrieved 24 Dec 2026, re-encoded | CC0 | William Hector |
| `godot/audio/war/cannon.ogg` | "Cannon fire" by Thimras, https://opengameart.org/content/cannon-fire, retrieved 24 Dec 2026, re-encoded | CC0 | Thimras |
| `godot/audio/war/boom.ogg` | "Muffled Distant Explosion" by NenadSimic, https://opengameart.org/content/muffled-distant-explosion, retrieved 24 Dec 2026, re-encoded | CC0 | NenadSimic |
| `godot/art/title/map_1836.webp` | The game's own 1836 map, rendered without names by the game (Natural Earth and Cliopatria data, credited below) | original render of PD and CC BY 4.0 data | Long Century contributors |
| `godot/map/relief.png` | Natural Earth 1:50m shaded relief SR_50M 2.0.0, re-projected by `godot/map/relief_bake.py` | public domain (Natural Earth terms) | Natural Earth contributors |
| `data/raw/geo/natural_earth/ne1_50m.webp` | Natural Earth I 1:50m with shaded relief and water, reduced to 2048x1024 (naciscdn.org, 24 Dec 2026) | public domain | Natural Earth contributors |
| `data/raw/geo/natural_earth/ne_10m_{land,lakes,coastline,rivers_lake_centerlines}.zip`, `ne2_50m_sr.webp`, `sr_50m.webp` | Natural Earth downloads (naturalearthdata.com), checksums in that folder | public domain | Natural Earth contributors |
| `data/geo/provinces_1836_km.geojson`, `data/geo/boundaries/*.geojson` | Natural Earth admin-1 and Cliopatria polities by `tools/shapes_1836.py`; credit in `NOTICE.md` | Natural Earth PD; Cliopatria CC BY 4.0 | Natural Earth; Seshat Global History Databank |
| `data/geo/anchors.csv`, `map_to_sim.csv`, `land_classes.csv`, `shapes_1836_report.csv`, `transfers.csv`, `problem_spots_415.json` | Original project tables built and edited in this repository | original (dedicated CC0) | Long Century contributors |
| `src/platform/audio.js`, `src/ui_audio.js`, `godot/audio/*.gd` | Procedural WebAudio/Godot synthesis in code; no recorded audio there (the war scene ships three CC0 recordings, above) | original (dedicated CC0) | Long Century contributors |
| `src/flags.js`, `tools/export_flags.mjs`, `tools/gen_pwa_icons.mjs`, `tools/gis_land.py`, `tools/shapes_1836.py` | Source and generator scripts for the original/derived assets above | original (dedicated CC0) | Long Century contributors |

Not assets: code, tests, plans and CI files not listed above. No third-party AI music or pictures are recorded yet;
when added they need an `AI` row with tool, model, prompt, created and reviewed_by, or a `CC0` row with source,
author and retrieved date.

## Army miniature (B613)

Trial picture, chosen by the owner on a card (round 7a); final nation variants are not made. Cut out and split into a
coat layer by script. Prompt: "A premium strategy game army piece: a single museum-quality hand-painted military
miniature of an 1836 line infantryman advancing with musket and fixed bayonet, tall black shako with plume, dark blue
tailcoat, white crossbelts, standing on a small round bronze-rimmed base. Realistic sculpted figure with natural
proportions, rich brushwork, strong warm key light from upper left, crisp silhouette, seen from slightly above,
three-quarter view, centred on a flat solid pure green (#00ff00) background with no shadow. No text, letters, numbers
or watermark."

## Title parade (B610, round 9)

Three painted soldiers on the title page, chosen by the owner on a card (round 9, B). Background keyed out and resized by
script; no new pictures were generated. Shared wording: "A premium strategy game army piece: a single museum-quality
hand-painted military miniature of ... standing on a small round bronze-rimmed base. Realistic sculpted figure with
natural proportions, rich brushwork, strong warm key light from upper left, crisp silhouette, seen from slightly above,
three-quarter view, centred on a flat solid pure green (#00ff00) background with no shadow. No text, letters, numbers or
watermark." Subjects: horse, "an 1836 hussar officer on a brown horse with raised sabre, shako with plume, dark blue
jacket with gold braid"; line, "an 1836 line infantryman advancing with musket and fixed bayonet, tall black shako with
plume, dark blue tailcoat, white crossbelts"; bearer, "an 1836 line infantry standard-bearer, tall black shako with
plume, dark blue tailcoat, white crossbelts, plain deep red silk flag with gold fringe (no emblem)".

## Free-licence rules for pictures, audio and other assets (2026-11-25, AI art added 2026-11-27)

Owner rule (2026-11-25): pictures, audio and other assets must be free of licence strings. Only these kinds are allowed in this repo:

| Kind | Meaning | Needs |
|---|---|---|
| `original` | Made by us in code or by hand (SVG borders, CSS paper, WebAudio sounds, tunes played by our synth from public-domain notes). Dedicated CC0. | nothing |
| `CC0` | Creator or museum waived rights (Creative Commons Zero). | source URL, author, retrieved date |
| `PD` | Public domain by age or by government author. | source URL, rights line, retrieved date |
| `OFL` | Fonts only, under the SIL Open Font License 1.1 (owner decision 28 Nov 2026, ledger B63), for example IM Fell, Playfair, Cormorant or Libre Caslon from Google Fonts. Ship the font's OFL.txt beside it; never sell the font file alone; keep the original font name only if unmodified. | source URL, author, retrieved date, OFL.txt in the same folder |
| `AI` | Made with an AI tool (owner decision 27 Nov 2026, ledger B42), for example Gemini image, video or music generation in AI Studio. A person reviews each file before it ships. | tool and model, prompt, created date, reviewed_by; the tool's terms must allow commercial use |

Never allowed (OFL is allowed for font files only, nothing else): CC BY, CC BY-SA, CC BY-NC, ND, "free for personal use", AI output from a tool whose terms forbid commercial use, prompts that name a living artist or copy a known artwork, character or brand, anything with a visible brand, and portraits of living people. Historical figures may be shown, as period-style illustration, never as a fake photograph. If an item needs credit, it is out.

AI art notes: AI-made pictures and music may not be protected by copyright, so others could reuse them; keep the prompt and the date so their origin is on record, and prefer AI output that a person has edited or composed into a larger piece. Google Play asks about AI-generated content in its policy forms (REL1 #95).

## Resolution (owner, 28 Nov 2026, B68; ART1440, #228)

Raster art is made for 1440p screens and tablets: backgrounds and map textures 3200 x 1440, event pictures 1600 x 900, portraits 768 x 1024, tokens and icons at 3x their on-screen size (or SVG). Ship WebP. Full layout rules in docs/LANDSCAPE.md; full visual guide in docs/ART_STYLE_GUIDE.md.

### Export sizes and WebP settings (ART1440, #228, B68 + B72)

| Asset class | Pixel size | Tablet / crop rule | WebP export setting | Tickets |
|---|---|---|---|---|
| **Backgrounds & era map textures** | `3200 x 1440` (`>= 2560x1440`) | Optional `2732 x 2048` tablet; focal art in inner `60%` | Lossy WebP `q >= 90` (`92`), sRGB, no EXIF; RGBA if parallax | `#130`, `#187` |
| **Event pictures** | `1600 x 900`; or `1920x1080` 3-layer + `2560x1440` back | Centered inside modal (`<= 92%` height) | Lossy WebP `q >= 90` (`90–92`), sRGB; RGBA parallax layers | `#130`, `#192`, `#56`, `#299` |
| **Portraits** | `768 x 1024` (`3:4`) | `12%` headroom; face centered in upper `60%` | Lossy WebP `q >= 90` (`92`; lossless for cutouts), sRGB | `#192`, `#130` |
| **Unit tokens & building icons** | **SVG** preferred, or **`3x` CSS px**: `78x54`, `144x144`, `192x192`, UI `72x72` | Transparent RGBA (`1 px` margin); crisp at `1x` (`640x360`) | **Lossless WebP** (`-lossless -z 9`) or **SVG** | `#130`, `#187`, `#93` |

**CLI / pipeline export commands (sRGB colour space, metadata stripped):**
- Resize from master (`>= 1x–2x` target) via Lanczos3 (`sharp`: `.resize(w, h, { kernel: 'lanczos3' }).webp({ quality: 92, effort: 6 })`; `{ lossless: true }` for `3x` tokens).
- Plates, backgrounds, portraits: `cwebp -q 92 -m 6 -mt -sharp_yuv -metadata none master.png -o out.webp`
- Parallax transparent layers & `3x` tokens/icons: `cwebp -lossless -z 9 -metadata none master.png -o out.webp` (or `ffmpeg -y -i master.png -c:v libwebp -lossless 1 -compression_level 6 out.webp`)

### AI prompt templates (ART1440, B42 + B68 + B72)

**Required rules for every prompt:** include 3D foreground/midground/background depth with directional lighting/shading; forbid baked text, letters, numbers, watermarks, brands, modern objects, living people, named living artists, and fake photos.

- **Backgrounds (`3200 x 1440` WebP `q >= 90`, `2732 x 2048` safe center):** "Wide 20:9 panoramic [YEAR] [ERA_MEDIUM] of [SUBJECT], `#f4ecd8` paper & `#2c221e` sepia ink with [ACCENT] wash; focal building in centered 60% safe zone, atmospheric margins, 3D depth."
- **Era map textures (`3200 x 1440` WebP `q >= 90`, `#187`):** "Seamless 20:9 top-down [ERA_MEDIUM] cartographic paper & shaded relief texture, `#f4ecd8` grain and fine hachures, low-contrast center for vector borders/pins, zero labels or coastlines baked in."
- **Event pictures (`1600 x 900` WebP `q >= 90`; or `1920 x 1080` + `2560 x 1440`):** "Wide 16:9 [YEAR] [ERA_MEDIUM] scene of [EVENT], dark foreground framing, lit architectural midground, hazy distant horizon, `#f4ecd8` paper & `#2c221e` ink with [ERA_WASH], 3D shading."
- **Portraits (`768 x 1024` `3:4` WebP `q >= 90`, `#192`):** "Vertical 3:4 [DECADE] [ERA_MEDIUM] painterly bust portrait of [OFFICEHOLDER, role, period dress], warm directional studio light over muted [TONE] ground, 12% headroom above hat/turban, painted archival style."
- **Tokens & icons (`3x` lossless WebP `78x54`/`144x144`/`192x192` or SVG):** "Isolated centered [ERA] [UNIT_OR_BUILDING] game counter in burnished brass (`#d4af37`) and navy (`#141b26`) trim, 2.5D bevel relief and crisp dark ink contour on flat `#f4ecd8` or clean alpha ground."

## Order of preference
1. **Make it ourselves** (kind `original`). Old-book borders, paper grain, seals, rules and flourishes are SVG and CSS. Cues and music are WebAudio. This costs no bytes of licence risk and almost no file size.
2. **Public-domain tunes, our own playing.** A composition whose composer died more than 70 years ago is free; our synthesized performance is ours. Candidates (check the composer's death year and use a public-domain score, never a modern recording): La Marseillaise, Ode to Joy, Radetzky March, Rule, Britannia!, God Save the Tsar, Mazurek Dabrowskiego. Anthems with live political weight stay out unless the nation is playable and the tune is period-correct.
3. **Museum and library images** (kind `CC0` or `PD`), chosen per item.

## Vetted sources (what the owner or an agent with network access may download from)
- **The Met, Open Access.** Images with the Open Access icon are CC0: any use, including commercial, no credit needed. Check the icon on each item; works without it are not covered.
- **Library of Congress, Free to Use and Reuse sets.** Curated prints and photographs the Library believes are public domain, with no known copyright, or cleared for public use. Privacy and publicity rights can still apply; keep the credit line in the manifest.
- **Freesound with the licence filter set to Creative Commons 0.** CC0 sounds need no credit. Skip any item whose description asks for credit anyway.
- **Also commonly CC0 or public domain, but not yet checked by us:** Smithsonian Open Access, Rijksmuseum, NYPL digital collections, Wikimedia Commons (each file page names its own licence), OpenGameArt and Kenney (CC0 filter). Read the rights line on every item before adding it.

The build workspace cannot reach these sites (network is limited to package registries and GitHub), so the owner or a networked agent downloads, resizes and commits the files; the checker below decides whether they may stay.

## Quality rules for music and pictures (owner, 29 Nov 2026, B72)

Owner words: "from now on add a rule for music to be stereo and have high bitrate and layers to make it better. picture must be high resolution and look 3d with depth." The numbers below are proposed by Claude; the owner may change them.

**Music.** Stereo only (no mono). Shipped as Opus or OGG at 48 kHz and at least 160 kbps (target 192 kbps VBR); masters kept at 48 kHz 24-bit WAV or FLAC outside git (release asset). Every launch track is layered: separate stems of equal length and tempo, at least three (base, melody, tension or war), looped without a gap and mixed live in WebAudio by mood and era (see docs/MUSIC_PLAN.md section 5). The game still plays with sound off.

**Pictures.** High resolution: at least the sizes in "Resolution" above, and full-screen art and map frames at 2560 x 1440 or more; WebP quality 90 or higher (lossless for tokens and icons). A 3D look with depth: lit and shaded like a rendered scene, with a clear foreground, middle ground and background and atmospheric perspective. Where the screen needs it, deliver the scene as separate transparent layers so the game can add parallax. Flat or low-resolution art is not accepted.

**Existing items.** The three Era 1 samples (854 x 480 and 512 x 512, flat engraving look) stay as style samples, approved by the owner 29 Nov; the final Era 1 art is made to these rules. The six launch tracks in the list below are score editions only; the recordings are made to these rules.

## Size budget
`dist/long-century.html` is capped at 1.8 MB by `test_art_budget.js`. Pictures and music are never inline: they ship as separate files in the app (Capacitor assets) and load on demand. The old limits (images 60 KB each and 400 KB in total, audio 80 KB mono) are replaced by the quality rules above. Open for the owner: the APK size and the phone load time with this art and audio; Claude proposes a total media budget once the first real set exists (M2) and will update tools/assets_check.py then.

## How an asset gets in
1. Put the file under `assets/` (for example `assets/img/great-works/pantheon.webp`).
2. Add a row to `docs/assets.json`: `path`, `kind`, `license`, `author`, `source_url`, `retrieved`, `sha256`, `note` (what it is used for, ticket number).
3. Run `python3 tools/assets_check.py`. It fails on a file with no row, a row with no file, a wrong hash, a disallowed licence, a missing source for CC0 or PD items, or a total above the budget. CI runs it in the quick tier.
4. `original` items made in code (`src/*.js`) need no file; list them in the manifest with `path: "src/ui_audio.js"` so they are counted as ours.

## Where the assets are wanted (sizes per ART1440, #228)
- Ticket #130 (`AIS6`): era loading backgrounds (`3200 x 1440`, `q >= 90`), event pictures (`1600 x 900`, `q >= 90`), portraits (`768 x 1024`, `q >= 90`), unit sprites (`78 x 54` `3x` / `192 x 192` `3x`, lossless WebP) and building icons (`144 x 144` `3x` lossless WebP or SVG).
- Ticket #187 (`WOW1`): four era map paper/relief textures (`3200 x 1440`, WebP `q >= 90`), pooled unit tokens (`78 x 54` / `192 x 192` `3x` lossless WebP or SVG), and zoom-tiered landmark icons (`144 x 144` `3x` lossless WebP or SVG).
- Ticket #192 (`WOW6`) & #43 (`A25`): hero-nation portraits (`768 x 1024`, `3:4`, WebP `q >= 90`), event pictures (`1600 x 900`, `16:9`, WebP `q >= 90`), and city/great-work backdrops (`3200 x 1440`, WebP `q >= 90`).
- Ticket #299 (`AQ2`): Galaxy A56 quality-rule benchmark using one 3-layer parallax scene (`1920 x 1080` transparent layers over `2560 x 1440` backdrop, WebP `q >= 90`).
- Ticket #41 (`A18`): old-book borders, paper grain, seals (`original` SVG/CSS).
- Ticket #44 / #157 / #190 (`MUS1` / `WOW4`): era music (48 kHz >= 160 kbps stereo Opus stems) and UI/map SFX (WebAudio synthesis + PD score renders).

## Planned 1.0 launch score editions and code SFX (B45a, #157 — pending #190 Opus export)

- `src/platform/audio.js`, `src/ui_audio.js` | original | WebAudio UI taps, anvil pulse, bell, snare-and-brass cue synthesized in code | dedicated CC0 | Long Century contributors
- *Marche favorite du Sultan Mahmud* (`menu`, Giuseppe Donizetti, 1788–1856) | PD score (`https://imslp.org/wiki/Marche_favorite_du_Sultan_Mahmud_(Donizetti,_Giuseppe)`) | Public Domain; Ed. Ricordi print `PMLP410555-Donizetti_Gius._-_Marche_favorite_du_Sultan_Mahmoud_ed.Ricordi_.pdf` (verified 2026-11-28); game audio to be rendered by us in `#190` | Public Domain | Giuseppe Donizetti
- *Nocturnes, Op. 9* (`peace` Era 1, Frédéric Chopin, 1810–1849) | PD score (`https://imslp.org/wiki/Nocturnes,_Op.9_(Chopin,_Frédéric)`) | Public Domain; Leipzig: Fr. Kistner First Edition 1832 `PMLP02312-Chopin_Nocturnes_Op_9_Kistner_995_First_Edition_1832.pdf` (verified 2026-11-28); game audio to be rendered by us in `#190` | Public Domain | Frédéric Chopin
- *An der schönen blauen Donau, Op. 314* (`peace` Era 2/3, Johann Strauss II, 1825–1899) | PD score (`https://imslp.org/wiki/The_Blue_Danube,_Op.314_(Strauss_Jr.,_Johann)`) | Public Domain; Vienna full score `Strauss_Jr_Op.314_Full_Score.pdf` (verified 2026-11-28); game audio to be rendered by us in `#190` | Public Domain | Johann Strauss II
- *The Stars and Stripes Forever* (`war`, John Philip Sousa, 1854–1932) | PD score (`https://imslp.org/wiki/The_Stars_and_Stripes_Forever_(Sousa,_John_Philip)`) | Public Domain; Sousa manuscript & 1897 John Church / US Marine Band score `PMLP03235-Stars_and_Stripes_score.pdf` (verified 2026-11-28); game audio to be rendered by us in `#190` | Public Domain | John Philip Sousa
- *3 Gymnopédies* (`crisis`, Erik Satie, 1866–1925) | PD score (`https://imslp.org/wiki/3_Gymnop%C3%A9dies_(Satie,_Erik)`) | Public Domain; BnF MS-8537 / 1895 first edition `TroisGymnopediesMSS.pdf` (verified 2026-11-28); game audio to be rendered by us in `#190` | Public Domain | Erik Satie
- *Rule, Britannia!* (`victory`, Thomas Arne, 1710–1778) | PD score (`https://imslp.org/wiki/Rule_Britannia_(Arne,_Thomas_Augustine)`) | Public Domain; London: Henry Waylett First Edition c. 1740 `PMLP146712-Arne_Rule_Britannia.pdf` (verified 2026-11-28; Bundies CC-BY-NC-SA edition excluded); game audio to be rendered by us in `#190` | Public Domain | Thomas Arne
### Music track licence lines (AUD1a, B405)

| Slot | Work or source | Licence line | Shipped media |
|---|---|---|---|
| `menu` | Marche favorite du Sultan Mahmud, Giuseppe Donizetti (1788-1856), IMSLP PMLP410555 | Public Domain score | none yet; procedural fallback |
| `peace_1836` | Nocturnes Op. 9, Frederic Chopin (1810-1849), Kistner 1832 PMLP02312 | Public Domain score | none yet; procedural fallback |
| `peace_1848` | The Blue Danube Op. 314, Johann Strauss II (1825-1899), pre-1900 full score | Public Domain score | none yet; procedural fallback |
| `war` | The Stars and Stripes Forever, John Philip Sousa (1854-1932), 1897 PMLP03235 | Public Domain score | none yet; procedural fallback |
| `crisis` | 3 Gymnopedies No. 1, Erik Satie (1866-1925), BnF MS-8537 / 1895 | Public Domain score | none yet; procedural fallback |
| `victory` | Rule, Britannia!, Thomas Arne (1710-1778), Waylett c.1740 PMLP146712 (not Bundies) | Public Domain score | none yet; procedural fallback |
| `procedural` | `godot/audio/music_player.gd` synth loops and `godot/audio/sound_cues.gd` cues | original (dedicated CC0) | no files; generated in code |

`godot/audio/audio_manager.gd` keeps the same lines in `TRACK_LICENCES` and returns them through `track_licence(slot)`.

- Ticket #158 (B45b Era-1 visual samples):
  - `assets/samples/era1_map_frame.webp` | AI | tool: Gemini image generation in AI Studio; model: image generator; prompt: "1836 copper-plate engraved historical atlas map of Western Europe and the Mediterranean on warm cream parchment (#f4ecd8) with fine dark sepia ink (#2c221e) coastlines, hachured mountain ranges, hand-tinted muted washes for borders (#8b2635 crimson, #2d5a7b indigo, #4a6b53 sage), delicate latitude graticule lines, stippled ocean water-lining, thin dotted railway lines, and crisp serif cartography aesthetic. No modern UI, no text labels, no watermarks, flat top-down museum atlas plate."; created: 2026-11-28; reviewed_by: aistudio (owner review pending) | AI (commercial terms via Google AI Studio; no living artists/watermarks; note live map text comes from vector `labelLayer`, not raster) | Google AI Studio (`B42`)
  - `assets/samples/era1_army_token.webp` | AI | tool: Gemini image generation in AI Studio; model: image generator; prompt: "Single 1836 military army unit counter token for a historical strategy board game, centered on warm cream parchment (#f4ecd8) background: antique burnished brass shield frame (#d4af37) with navy (#141b26) enamel inner rim, hand-painted copper-plate engraving illustration of a 19th-century line infantry soldier in shako hat and tunic standing at attention, clean silhouette readable at small sizes, no text, no numbers, no drop shadow clutter, no watermark."; created: 2026-11-28; reviewed_by: aistudio (owner review pending) | AI (commercial terms via Google AI Studio) | Google AI Studio (`B42`)
  - `assets/samples/era1_event_picture.webp` | AI | tool: Gemini image generation in AI Studio; model: image generator; prompt: "1839 historical steel engraving illustration in the style of an 1840s illustrated London chronicle, wide 16:9 composition: statesmen and delegates in early Victorian frock coats and ottomans/coats gathered inside a grand neoclassical hall under tall arched windows, parchment scrolls on a mahogany table, fine cross-hatched sepia ink (#2c221e) linework on warm ivory-cream rag paper (#f4ecd8) with faint muted amber and slate washes. Period-accurate historical illustration, no text, no modern objects, no watermarks."; created: 2026-11-28; reviewed_by: aistudio (owner review pending) | AI (commercial terms via Google AI Studio) | Google AI Studio (`B42`)


## Blender sample unit

The nightly Blender job renders an original 144 × 144 infantry counter from `tools/blender/sample_unit.py`. The design is a brass base, navy uniform and shako, modeled with simple shapes and lit against a transparent background. The source is procedural and uses no external models or prompts. The output is dedicated CC0 under the repository's `original` asset rule.

## Naming rule and Blender render path (BLN6, #660, ledger B110)

Every sprite-like picture lives in `public/assets/<folder>/` and is named `<type>_<name>[_<era>].<webp|png|svg>` in lowercase letters and digits. Folders and types: `ships/ship_`, `units/unit_`, `buildings/bld_`, `flags/flag_`, `icons/icon_`, `terrain/terrain_`. Ships, units and buildings end with an era: `_1836`, `_1870` or `_1914` (for example `unit_infantry_1836`). `tools/assets_check.py` fails any other name. The list of record stays `docs/assets.json` (one row per file: path, kind, licence, sha256); there is no second manifest.

Blender path: `python3 tools/blender/build_master.py` (or `blender -b -P ...`) builds `art/blender/master.blend` (camera, two lights, collections `ships`, `units`, `buildings`, `icons`; the file is generated and git-ignored). Model scripts add objects to the collections with these names; `blender -b art/blender/master.blend -P tools/blender/render_collections.py -- /tmp/renders` writes one transparent PNG each; `python3 tools/assets_register.py /tmp/renders` makes the WebP and the `docs/assets.json` row (licence `original`, tool Blender). Flags and Figma icons skip Blender and use the same names and rows. Tested with the `bpy` module (Blender 5.3 Python): two cube test objects rendered to transparent 144 px and 192 px PNGs and registered; real models still need framing checked by eye (`VIEW` in `render_collections.py`).

## Godot nation flags

Each tag below ships as `godot/art/flags/<TAG>.svg`. Source and author are the original
Long Century project artwork in `src/flags.js`, under the repository licence. Tags
without a drawn design use their existing nation colour, as in the JavaScript game.
Regenerate with `node tools/export_flags.mjs` or verify with `node tools/export_flags.mjs --check`.
`KOR` is a hand-drawn placeholder. Do not re-export it: `node tools/export_flags.mjs` would overwrite it with the old Japan-like picture (and `--check` now reports `KOR.svg` as stale; that is expected).

- `AFG`, `ALB`, `ARG`, `ARM`, `AUS`, `BAV`, `BEL`, `BOL`, `BRA`, `BUK`, `BUL`, `BUR`, `CHI`, `CHL`, `CLM`
- `CRO`, `CSA`, `CUB`, `CZE`, `DAI`, `DEN`, `ECU`, `EGY`, `ETH`, `FIN`, `FRA`, `GBR`, `GER`, `GRE`, `HAI`
- `HAN`, `HUN`, `IRL`, `ITA`, `JAP`, `KOR`, `MDG`, `MEX`, `MOR`, `NED`, `NEJ`, `NEP`, `NOR`, `OMA`, `OTT`
- `PAP`, `PER`, `PEU`, `PHI`, `POL`, `POR`, `PRG`, `PRU`, `PUN`, `RMN`, `RUS`, `SAR`, `SAX`, `SER`, `SIA`
- `SIC`, `SND`, `SOK`, `SPA`, `SWE`, `SWI`, `TEX`, `TRN`, `TUN`, `TUS`, `UCA`, `UKR`, `URU`, `USA`, `VNZ`
- `WUR`, `YEM`, `ZUL`

## Province boundary data (GIS1d, 6 Dec 2026)

| Source | Licence | Reachable from the build environment | Used for | Period |
|---|---|---|---|---|
| Natural Earth 10m admin-1 states and provinces (`data/geo/boundaries/ne_10m_admin1_simplified.geojson`, simplified to about 1 km, properties reduced) | Public domain ([LICENSE.md](https://github.com/nvkelso/natural-earth-vector/blob/master/LICENSE.md)) | Yes (raw.githubusercontent.com, 4,596 features, 251 countries) | Modern admin-1 boundaries; approximation only for 1836–1936 | Modern (about 2020) |
| Cliopatria (Seshat, Zenodo 13363121) | CC BY 4.0 (credit required) | **No**: zenodo.org blocked | Would give historical polity boundaries | 3400 BCE–2024 CE |
| OpenHistoricalMap | CC0 (copyright page); feature tags vary | **No**: openhistoricalmap.org and overpass blocked | Historical boundaries | Any |
| CShapes 2.0 | Excluded: cshapes package is GPL (>= 2) | Not used | — | — |
| aourednik/historical-basemaps | GPL; excluded by project rule | Not used | — | — |

Result: no license-clean historical boundary set could be downloaded here. Natural Earth is the only one reached.
## Cliopatria polity boundaries (GIS1e, 6 Dec 2026)
- Source: Cliopatria (Seshat Global History Databank, Zenodo 13363121), CC BY 4.0. Credit in NOTICE.md. Read from `/mnt/project-files/data/cliopatria/` (uploaded by the owner).
- Used: 149 polities active in 1836 (`data/geo/boundaries/cliopatria_1836_polities.geojson`), and the province shapes derived from them (`provinces_1836_cliopatria.geojson`, 402 features).
- Method (v2, replaces the Voronoi split): a province takes the smallest polity whose polygon contains its anchor (nearest within 0.7° otherwise). Inside each polity, Natural Earth admin-1 units are assigned to the nearest anchor of that polity; the part of the polity with no admin-1 coverage goes to the nearest anchor. Shapes are smoothed (Chaikin, 2 passes). Provinces with no 1836 polity use the Natural Earth admin-1 unit at their anchor and are marked `modern_...`.
- Result (v2): 413 province shapes drawn. 355 split by admin-1, 43 single-polity, 2 Voronoi fallback (no admin-1 inside the polity), 13 modern placements (marked). Not drawn: NAG (Nagpur) and BRR (Berar), whose anchors lie outside their Cliopatria polity polygon. 1936 snapshot not yet built.
