# Art style guide (B45b, #158)

Status: **Draft**, not approved. First draft by AI Studio as `ART_PLAN.md`, renamed to the file the ticket asks for and corrected by Claude (#248). Owner approval is still needed.

The look, era by era, and the list of event pictures are in [WOW_PLAN.md](WOW_PLAN.md) sections 3 and 4. The map art plan is [ART_MAP_GPT_PLAN.md](ART_MAP_GPT_PLAN.md). This file holds the rules every picture must follow.

## 1. Three asset rules (match `docs/ASSETS.md`)

1. **`original`**: made in code (SVG, CSS, canvas). Preferred for borders, paper textures, seals, flags and map linework.
2. **Public domain or CC0**, from a source with a recorded URL and author in `docs/assets.json` (for example museum open-access sets).
3. **AI-made**, allowed since 27 Nov (ledger B42): the prompt, tool, date and reviewer are recorded as kind `AI` in `docs/ASSETS.md`.

Not allowed: CC-BY, non-commercial, stock art, portraits of living people, watermarks or brands.

## 2. Look

- Old-book and liquid-glass (ask A18): parchment panels with glass controls. Colours: navy `#141b26`, parchment `#f4ecd8`, ink `#2c221e`, gold `#d4af37`, plus a faint wash per nation.
- Type: serif headings and plain sans numbers. Fonts under the SIL Open Font Licence are allowed for font files only (B63); each font needs its licence line in `docs/ASSETS.md`.
- Landscape only (B67, [LANDSCAPE.md](LANDSCAPE.md)): every picture and panel must read at 915x412 and 640x360, and at 1440p (B68). The map keeps at least 55% of the screen width when a panel is open; the rail plus top strip take at most 15%.

## 3. Still open for #158

- [ ] Sample frames: map, army token and one event picture, in the era 1 style
- [ ] Map art at three zoom levels, checked on the PixiJS map (#81)
- [ ] The list of 40 event pictures for the five hero nations, each with a prompt or a public-domain source
- [ ] Owner approval of this guide
