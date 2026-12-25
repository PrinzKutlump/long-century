# IMAGE PRODUCTION PLAN: about 105 pictures for 1.0, made with Gemini

Ticket ASSETPLAN1 #398, ledger B82. Status: Draft until the owner approves. Owner (30 Nov 2026): no budget, trial approved, "Let's make a plan to build them". Rules of use: docs/ASSET_PLAN.md sections 10 and 11, docs/ASSETS.md, docs/ART_STYLE_GUIDE.md. Phases follow progress, not dates.

## 1. What we make (about 105 final pictures)

| Batch | Pictures | Size (final) | Source of the list |
|---|---|---|---|
| B1 Trial: Ottoman 8 + Britain 4 | 12 | 1600x900 | ART_STYLE_GUIDE section 5 (prompts already written) |
| B2 Rest of the event pictures (Sikh Empire, Prussia, United States, rest of Britain) | 28 | 1600x900 | same list |
| B3 Loading and title backgrounds | 8 | 3200x1440 or 2560x1440 | to be listed in B0 |
| B4 Unit pictures (infantry, cavalry, artillery, ship; 5 nations) | 20 | 1024x1024 cut-out | to be listed in B0; owner's Ottoman soldier is the first sample |
| B5 Portraits, 3 leaders for each hero nation | 15 | 768x1024 | to be listed in B0 |
| B6 Great works and city backgrounds | 12 | 1600x900 | #43, GW2 list |
| Redo allowance | about 10 | | |

Map textures, borders, icons and flags are made by code, not here.

Prompts for every batch (Flow, 30 Nov 2026): docs/IMAGE_PROMPTS_EVENTS.md (B1 rest, B2, Memory v3), docs/IMAGE_PROMPTS_WORKS.md (B6, B3), docs/IMAGE_PROMPTS_UNITS.md (B4, B5). B5 portraits (owner, 30 Nov 2026): real leaders use public-domain
portraits that the owner downloads (paintings, engravings or photographs made before about 1900, from collections that mark them public domain); AI portraits only for an invented role figure when no public-domain portrait exists. Leaders: GBR
Victoria, Palmerston, Gladstone; OTT Mahmud II, Mustafa Resid Pasha, Abdulhamid II; PUN Ranjit Singh, Hari Singh Nalwa, Duleep Singh; PRU Wilhelm I, Bismarck, Moltke the Elder; USA Lincoln, Grant, Theodore Roosevelt. Each file's source page and
licence go in docs/ASSETS.md.

## 2. Who does what

| Who | Work | Time |
|---|---|---|
| Owner | Makes the pictures in AI Studio (image tool) or the Gemini app from the batch card, picks the best, sends them to Claude in this chat or as a zip | about 20 to 30 minutes per batch of 12 |
| Claude | Writes the style card and batch cards; reviews every picture against the card; names rejects by file; fills the manifest rows; opens the PR | per batch |
| Codex | Builds `tools/img_prep.py`: resize or upscale, WebP q90, strip metadata, sha256, cut-out for units, writes `docs/assets.json` rows; `tools/assets_check.py` must pass | once, then reused |

No automatic API script (the free API has no image models; docs/ASSET_PLAN.md section 11).

## 3. Phases

**B0 Setup (before any picture)**
1. Style card: one page, pasted at the start of every prompt (palette from the style guide, line weight, light from top left, paper grain, depth: foreground, middle, background, haze, soft vignette; never: text or letters, logos, watermarks, living people, copyright characters, modern objects). Claude writes it.
2. Batch card for B1 (12 prompts, file names, sizes). Claude writes it.
3. `tools/img_prep.py` (Codex). Acceptance: takes a folder of PNG or JPG, outputs WebP q90 at the target size, adds manifest rows, fails on wrong aspect ratio.
4. Unit and portrait style decision (section 6).

**B1 Trial (12 pictures).** Pass rule: at least 12 of 12 accepted within two rounds, first 5 reviewed before the rest are made, no visible mark on any file. If it fails, stop and use the fallback (section 7).

**B2 to B6.** One batch at a time; the next starts only when the last is merged. Order: B2, B3, B4, B6, B5 (portraits last, cosmetic in 1.0).

## 4. The routine for every batch (owner)
1. Open AI Studio's image tool (or the Gemini app) in a new chat.
2. Paste the style card, then one prompt from the batch card. Generate. Ask for 2 to 4 variants.
3. Pick the best; if the style drifts, attach the approved sample as a reference image and say "same style as this picture".
4. Save with the exact file name from the card, for example `ott_01_gulhane.png`. Download the largest size offered.
5. After 5 pictures, send them to Claude for the first review. Fix the prompt, not each picture.
6. Send the rest. Keep the prompt that worked for each (copy it into a note, or the chat history).
7. Reply to Claude's review with the redo list.

## 5. Review checklist (Claude, each picture)
- Matches the style card, era and the batch card subject.
- No text, letters, logos, watermark or visible mark; no garbled lettering (reject).
- Anatomy and objects sensible; no extra fingers or limbs; period correct (no modern objects).
- Uniforms and buildings plausible for the date and nation (check against a museum or period source; flag if unsure).
- No real living person or known copyrighted character.
- Size at least the target (after prep); sharp at the size shown on the A56.
- Reject codes: TEXT, MARK, ANAT, ERA, STYLE, SIZE, LOOKALIKE. Rejects are listed by file name with the code.

## 6. Decisions for the owner
- [x] (owner yes, 30 Nov 2026) **Style of unit pictures.** The owner's Ottoman soldier is a rendered 3D-figure look with depth. The style guide asks for era engravings for event pictures. Recommendation: events stay in era engraving or lithograph style (they carry the period feel); unit and portrait pictures use the rendered figure look, because the owner asked for depth and 3D feel. Say yes or change.
- [x] (owner yes, 30 Nov 2026) **First batch nation.** Recommendation: the Ottoman Empire (8 prompts exist) plus 4 for Britain.
- [x] (owner yes, 30 Nov 2026) **Which tool.** Recommendation: AI Studio's image tool, because Google's launch note reports the visible mark is removed there; the Gemini app keeps it on free images.

## 7. Fallback if B1 fails
Fewer pictures (the gate can ship with 40 events and 8 loading backgrounds), more public-domain art from museum collections (docs/ASSET_PLAN.md section 9), or a paid tool later if a budget appears.

## 8. Tracking
- One ticket per batch, each with a checklist of file names; tick as pictures pass.
- `docs/assets.json` row per picture: path, kind `AI`, tool, model, prompt, date, reviewer, sha256, ticket.
- `python3 tools/assets_check.py` must pass in the PR; dist size budget stays under test_art_budget.js (pictures ship as separate files, loaded on demand).
- Tickets: ASSETCARD1 (style card and batch card B1, Claude), IMGPREP1 (`tools/img_prep.py`, Codex), IMGB1 (trial batch, owner and Claude). B2 to B6 are opened when B1 passes.

### Preparing a batch

Install Pillow in the Python environment used for asset work (`python3 -m pip install Pillow`).
Pillow uses the [MIT-CMU licence](https://github.com/python-pillow/Pillow/blob/main/LICENSE).
The tool uses Pillow's Lanczos resampling for both shrinking and enlarging images.
For a unit cut-out, supply an alpha PNG or pass `--masks` with grayscale PNGs
named like the input stems. Black is transparent and white is opaque. Masks must
match the oriented source dimensions. The tool uses no segmentation model.

Run from the repository root with the source folder, an output folder inside
`assets/` or `public/assets/`, and the batch's exact target size.

```sh
python3 tools/img_prep.py incoming assets/batch --size 1024 1024 --metadata provenance.json
python3 tools/assets_check.py
```

Key the metadata JSON by source filename. Each entry supplies `kind`, `license`,
and the provenance required by the asset manifest. For example, the entry for an
original illustration could be `{"unit.png":{"kind":"unit","license":"original"}}`.
AI entries also need `tool`, `prompt`, `created`, and `reviewed_by`.
