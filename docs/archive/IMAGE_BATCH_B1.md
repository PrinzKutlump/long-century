# Batch card B1: trial of 12 event pictures

Ticket ASSETCARD1 #400, trial ticket IMGB1 #402, ledger B82. Plan: docs/IMAGE_PRODUCTION.md. Tool: AI Studio image tool (owner decision 30 Nov 2026). Format: 16:9 landscape, largest size offered; Codex's tool makes the 1600x900 WebP afterwards.

## Step 1. The style card (paste this first in every new chat)

> You are making a series of period illustrations for a Victorian-era strategy game. Keep every picture in the same style.
> STYLE: an antique printed illustration of its era, ink linework with hand-tinted washes on warm ivory rag paper (#f4ecd8). Ink colour dark sepia (#2c221e). Accents: brass gold (#d4af37), crimson (#9c2a22), slate blue (#141b26). Light comes from the top left.
> DEPTH: always three planes: a darker foreground framing element, a clear middle subject, a hazy lighter background. Soft atmospheric haze, gentle vignette at the corners, fine paper grain. The picture should feel dimensional, like a lit diorama, not flat.
> COMPOSITION: wide 16:9, the subject slightly off centre, space at the top for a title bar.
> NEVER: any text, letters, numbers, signs, banners with writing, logos, watermarks, modern objects, photographs of real living people, famous copyrighted characters, gore. People are generic period figures with sensible hands and faces. Any papers, scrolls or petitions show only blank paper or faint wavy ruled lines, never readable or letter-like writing. Ships and buildings carry no lettering or names.

## Step 2. The prompts (one per picture; paste after the style card)

Era wording: engraving = Era 1 (1836 to 1847); lithograph = Era 2; chromolithograph = Era 3.

| File name | Prompt |
|---|---|
| `ott_01_gulhane.png` | 1839 fine copper-plate engraving of an imperial pavilion overlooking the Bosphorus gardens of Topkapi, Ottoman officials in fezzes and long dark frock coats reading an imperial decree under plane trees, sepia ink on cream parchment, faint gold wash. |
| `ott_02_bosphorus_fleet.png` | 1845 steel engraving of twin-funnel Ottoman wooden paddle steamers and tall-rigged frigates anchored off Istanbul minarets at dawn, delicate wave cross-hatching on warm ivory paper. |
| `ott_03_crimea.png` | 1854 hand-tinted lithograph of coastal earthworks and field artillery batteries overlooking misty Black Sea cliffs at Sebastopol winter dawn, muted slate-blue and earth washes, archival war-artist style. |
| `ott_04_rail_anatolia.png` | 1865 tinted lithograph of a stone viaduct bridge carrying a steaming locomotive across a rugged Anatolian gorge, cypresses and telegraph wires, muted sepia and sage wash. |
| `ott_05_ottoman_debt.png` | 1875 chromolithograph interior of a Galata counting-house in Constantinople, arched iron grille windows overlooking the Golden Horn, ledgers and brass scales on a cedar desk, rich umber and gilt tones. |
| `ott_06_constitution1876.png` | 1876 chromolithograph view of the marble chamber of the First Ottoman Parliament in Istanbul, delegates in fezzes seated on semicircular benches beneath tall arched windows, rich crimson and gold tones. |
| `ott_07_young_turks.png` | 1908 colour lithograph of crowded sunlit Salonica waterfront square with railway officers, citizens in fezzes and straw boaters celebrating beside tramlines and harbour ships, lively poster colour washes. |
| `ott_08_tripoli_crisis.png` | 1911 early photogravure monochrome-warm plate of whitewashed Mediterranean harbour ramparts at dawn with distant ironclad cruiser silhouettes on the horizon, high contrast editorial illustration. |
| `gbr_01_chartism.png` | 1838 English steel engraving, rain-swept Manchester square with thousands of nineteenth-century workers carrying rolled parchment petitions in frock coats and top hats, sepia cross-hatching on cream rag paper, faint slate wash. |
| `gbr_03_corn_laws.png` | 1846 steel engraving of tall-masted grain clippers unloading sacks onto cobbled Thames London Docks under brick warehouses and coal smoke, sepia linework on ivory paper, muted ochre wash. |
| `gbr_04_bombay_rail.png` | 1853 hand-coloured stone lithograph of the first ornate broad-gauge steam locomotive departing a Bombay masonry terminus past palms and uniformed railway clerks, warm buff and crimson wash, period lithograph grain. |
| `gbr_06_suez_shares.png` | 1875 chromolithograph maritime illustration of steamships gliding through the sunlit Suez desert canal flanked by telegraph poles and granite quays, rich Prussian blue and warm sand tones, gilded atlas border feel. |

(Prompts come from docs/ART_STYLE_GUIDE.md section 5 with "no text" now in the style card. gbr_02 already exists as a sample, gbr_05, gbr_07 and gbr_08 wait for B2.)

## Step 3. How to run it
1. New chat, paste the style card, then one prompt. Ask for 2 variants.
2. Make the first 5 in this order: `ott_01`, `ott_02`, `gbr_01`, `gbr_04`, `ott_06` (they cover engraving, lithograph and chromolithograph). Send them to Claude. Do not make the other 7 yet.
3. If the style drifts, attach the best picture and say "same style as this picture".
4. Save with the exact file names. Send the other 7 after the first review.
5. Check each original at full size for any visible mark in a corner. Tell Claude if you see one.

## Step 4. Accept rules (Claude)
Reject codes TEXT, MARK, ANAT, ERA, STYLE, SIZE, LOOKALIKE (docs/IMAGE_PRODUCTION.md section 5). Pass: 12 of 12 within two rounds.

## Step 5. Record for each accepted picture
Tool and model name, the exact prompt (style card plus the line above), date, reviewer Claude, owner approval. Claude writes the rows in `docs/assets.json` and a line in docs/ASSETS.md.
