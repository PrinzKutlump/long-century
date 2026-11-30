# ASSET PLAN: how art, music, portraits, maps and models get made

Ticket ASSETPLAN1 #398, ledger B82, owner request #397 (30 Nov 2026). Status: Draft until the owner picks a route (section 6).

Owner words: "Why ai studio not delivering work continuously and reliably. Create a comprehensive plan ... Review and recommend whether I use it in future for this or find a replacement plan."

## 1. What AI Studio has actually delivered (checked on GitHub, 30 Nov 2026)

| Kind | Delivered and merged | Open or not started |
|---|---|---|
| Plans and data | AIS1 research assistant with 100 sourced entries (#280); province data for Europe, South Asia, North America and the rest (#281, #282, #173); music, art and history lead plans (#291, #292, #293) | 3 PRs waiting: ART1440 sizes (#392, ready), newspaper templates (#394, changes requested), great projects (#395, changes requested) |
| Pictures | Three small style samples (`assets/samples`, 854x480 and 512x512, flat engraving look) | No final art: backgrounds, event pictures, portraits, map textures, tokens, icons (#130, #192, #43) |
| Music and sound | A plan with six launch tracks | No track exists (#131, #190, #94, #299) |
| Video, voice, cloud | Nothing | #132, #128, #129 (all p3) |

Count: 23 open tickets carry `for:aistudio`; none is claimed and in progress. In all, 3 image files and 0 audio files have been delivered.

## 2. Why it feels unreliable (causes, in order of weight)

1. **It cannot reach GitHub.** It works in a chat and hands over a zip. The owner has to carry the zip to Claude or Codex, who open the PR. Every delivery needs a person in the middle.
2. **It has no memory and no schedule.** A new chat starts blank. It does nothing between sessions, so "continuous" work is impossible unless the owner opens it and pastes the rules each time.
3. **It drifted from the rules when it did work.** Recorded cases: a rewrite pushed straight to `main` (27 Nov, the reason for COORDINATION.md); a zip from an old snapshot that carried an engine output multiplier nobody asked for (28 Nov); plans marked "Approved" by itself; estimates cited as census numbers. Each cost review time and trust.
4. **Our side was weak too.** 23 tickets sit with it, mostly p2 or p3 and M2 or later; none says "start now, in this order". Briefs were long, the first useful art task (ART1440) only reached a PR on 29 Nov. A tool that waits to be told gets nothing done.
5. **Licence risk on the best Google media tools.** Google's published terms list Lyria 3 (music), Veo (video) and the newest Nano Banana image models as "Generative AI Preview Products" on Google Cloud, where preview terms forbid commercial or production use and sharing the output (cloud.google.com/terms/genai-preview-products). The AI Studio and Gemini API terms are separate, and a developer forum thread (discuss.ai.google.dev) shows even users unsure whether generated music may be distributed. Our own rule in ASSETS.md says output from a tool whose terms forbid commercial use is never allowed. So for the music and video it is meant to make, it is not yet safe to ship. This must be answered in writing before any paid release.
6. **It is a chat tool, not a production line.** Art needs the same style across hundreds of files. A chat gives one picture at a time with drifting style, and nobody checks size, format or background transparency until we receive the files.

Short answer: AI Studio is good at research, data and plans, and weak at being a dependable factory for media. The failure is mostly the setup (courier, memory, licence), not effort.

## 3. What the game really needs (so we do not buy what we do not use)

The game is 2D and played on the map. Landscape only, 1440p. Needs, in order of value:
1. **Map look** (terrain, relief, sea, paper edge): the biggest asset. Mostly data and code (real geodata, shading in the renderer), with textures at 3200x1440. See MAP_STANDARD.md.
2. **UI art** (borders, seals, icons, tokens): made in SVG and CSS by Codex, free of licence strings.
3. **Event pictures and loading art** (about 60 to 100 at 1600x900).
4. **Portraits** for hero nations (768x1024), cosmetic in 1.0 (#192).
5. **Music and sound**: 12 tracks, 5 nation themes, stingers (#190); sound effects.
6. **3D models**: not needed. The map is 2D. A 3D look comes from shading and depth (B72). Park this.
7. **Video** (intro, cinematics): p3, after launch.

## 4. The plan if AI Studio stays (a fixed way of working)

Goal: make every AI Studio session end in a PR-ready zip, with no argument at review.

1. **One asset ticket at a time.** Each ticket is a "batch card": style code, size, count, file names, the prompt template, and a checklist. Order: map textures, 12 event pictures, loading art, then portraits. No second batch starts before the first passes review.
2. **Style locked first.** AI Studio receives the approved style frames and a short "style card" (palette, line weight, light direction, what never to draw). Every prompt starts with the same card. Claude checks the first 5 pictures against the card before the rest are made.
3. **Fresh start every session.** The owner gives it the current `main` zip, BASE.txt rule and the one batch card. Nothing else.
4. **Delivery format fixed.** Zip contains only `assets/...` files, `docs/assets.json` rows (path, tool, model, prompt, date, sha256, reviewed by) and MANIFEST.txt. Codex runs `tools/assets_check.py` and opens the PR. A script makes the zip check one command.
5. **Review rule.** Claude reviews every batch against the card within one day: size, format (WebP q90+), style, no logos, no real faces of living people, no copyright characters. Rejected pictures are listed by name, not "redo all".
6. **Licence gate before music or video.** Ask Google in writing (or read the exact Gemini API and AI Studio terms for Lyria and Veo) whether output may ship in a paid commercial game. Until yes, music stays on public-domain tunes played by our own synth (already allowed) and AI Studio makes none.
7. **Stop rule.** If two batches in a row fail review for the same reason, work moves to the alternative below.

Cost: owner's time as courier, about 15 minutes per batch. Money: possibly none for the free tier; check limits.

## 5. Options compared

| | A. Keep AI Studio, fixed rules (section 4) | B. Make AI Studio a script, not a chat | C. Paid art tool with style training | D. Mostly make it ourselves, buy little |
|---|---|---|---|---|
| What | Same chat, stricter batches | A GitHub Action calls the Gemini or Imagen API with prompt files in the repo, saves pictures, opens a PR | A tool trained on our style frames, for example Scenario or Leonardo (check each for commercial rights and plan price) | SVG, CSS, code, public-domain and CC0 art, own synth music; AI only for a few key pictures |
| Pictures | Good, style drifts | Good, same prompt template every time, repeatable | Best style consistency across hundreds of files | Limited, period "engraving" look suits our theme |
| Music | Blocked by licence question | Same licence question | Not their strength; use a music tool with a clear commercial licence | Safe: public-domain tunes on our synth; quality is limited |
| Reliability | Low to medium; needs courier | High once built; no courier; owner stores API key as a repository secret | High; web tool, owner or Codex runs it | High; no outside dependency |
| Cost | Little | Pay per image (small), a few hours of Codex work | Monthly plan | Lowest money, highest code time |
| Main risk | Same failures return | Licence terms of the API; key handling | Cost; vendor terms and lock-in; owner time | Looks plainer than competitors |
| Best for | Research, data, plans | Event pictures, loading art, map textures in bulk | Portraits and a consistent set of tokens | UI, icons, borders, sound effects, launch music |

Note: I have not tested any paid tool. Prices and commercial terms change; the owner (or I, on request) must read each vendor's current licence page before paying.

## 6. Recommendation

1. **Stop treating AI Studio as the asset factory.** Keep it for what it does well: research, historical data, plans and drafts, always with the delivery rules. This is a role change, not a firing.
2. **Make Option D the base** because it is safe, free of licence strings and already allowed: Codex builds borders, seals, icons, tokens and sound effects in SVG, CSS and WebAudio; the map look comes from real geodata and the renderer (M1 Step 2).
3. **Add Option B for pictures**, in M2: Codex builds one GitHub Action that turns a prompt file plus our style card into WebP files and opens a PR. Claude reviews. This removes the zip and the courier, and makes style repeatable. Start with 12 event pictures as a trial; success means 12 of 12 pass review in one round.
4. **Add Option C only if B fails the portrait test.** Portraits are cosmetic in 1.0, so they can wait.
5. **Music:** launch with six public-domain tracks on our synth (B45a). Pursue AI music only after the licence answer in writing. Do not pay for a music tool yet.
6. **No 3D models and no video before launch.**

This keeps the map and the playable game ahead of the art, matching your instruction that the map comes first.

## 7. Owner decisions
- [ ] Approve the new role for AI Studio (research, data, plans; not the asset factory).
- [x] Trial approved, no budget (owner, 30 Nov 2026): free route only, see section 11.
- [ ] Approve a trial of Option B in M2 (needs you to create a Gemini API key with billing and store it as a repository secret, never in chat; I will give the steps).
- [x] Budget: none (owner, 30 Nov 2026). Option B (script on the paid API) is parked; see section 11.
- [ ] Ask Google about commercial use of Lyria and Veo output, or leave music on public-domain tunes.

## 8. Tickets this changes (after approval)
- Add: ASSETACT1 (the picture-generation Action, Codex, M2), ASSETCARD1 (style card and batch cards, Claude, M2), MUSICLIC1 (licence answer, owner).
- Re-label from `for:aistudio` to `for:codex` or `for:claude`: #130 (AIS6), #192 (WOW6) after the trial, #131 (AIS7), #132 (AIS8) stay parked.
- Keep with AI Studio: #126, #150, #195 (data), #127 (design), #165 (test kit text).

## 9. Free sources (public domain or CC0 only)
Everything needs a row in `docs/assets.json` (source URL, author, licence, retrieved date) and a pass of `tools/assets_check.py`. Never use CC BY, non-commercial, no-derivatives or "free for personal use".

| Kind | Sources | Check before use |
|---|---|---|
| Pictures | The Met Open Access, Library of Congress "free to use" sets, Smithsonian Open Access, Rijksmuseum, NYPL digital collections, Wikimedia Commons | Open Access or CC0 mark on that item; each Wikimedia file page names its own licence |
| Portraits | Wikimedia Commons and the museums above, for people who died long ago | Photo rights of the photographer, not only the sitter; no living people |
| Maps | Natural Earth (public domain, our base), Library of Congress maps, Wikimedia old maps | David Rumsey is mostly non-commercial, so it is out; OpenHistoricalMap has mixed licences, so keep only features with a CC0 tag |
| Music | Public-domain compositions (composer died over 70 years ago) played by our synth; IMSLP for scores; Musopen and Internet Archive for recordings | A recording has its own rights even if the tune is free; use only CC0 or PD recordings. "Free with credit" libraries are out |
| Sound effects | Freesound filtered to CC0, Kenney audio packs | Skip items that ask for credit anyway |
| 3D models, textures | Kenney, Quaternius, Poly Haven, ambientCG (all CC0) | Not needed now; the map is 2D. Park |
| Fonts | Google Fonts under OFL (IM Fell, Playfair, Cormorant, Libre Caslon) | Ship the OFL.txt |

## 10. Who makes what, and how to get the best result
Quality targets are the owner's: pictures high resolution with depth and a 3D look, music stereo, high bitrate and layered (B72), the style mix B near and A far (MAP_STANDARD.md), 1440p sizes, landscape only.

### 10.1 Claude or Codex (code-made, licence-free)
Best for: borders, seals, rules, icons, tokens, flags, paper texture, sound effects, music played from notes, the map.
1. **Draw in SVG with depth.** Use layered shapes: base fill, inner shadow, rim light from the top left, soft drop shadow. One light direction everywhere. Keep strokes 1.5 to 2 px at 1x and scale.
2. **Palette.** Use the ART_STYLE_GUIDE colours only (ink, parchment, brass, oxblood, sea blue). No pure black or pure white.
3. **Icons.** 3x the on-screen size, or SVG; transparent background; check at 44 px and at 24 px.
4. **Music from notes.** Write each track as notes for 3 to 5 layers (melody, harmony, bass, pad, light percussion) so the game can fade layers in with the mood. Render in stereo (pan each layer), 48 kHz, 24-bit master, ship OGG or Opus at 192 kbps VBR. Keep masters outside git.
5. **Map.** Real geodata, shaded relief under flat political colours, curved wide-spaced nation names, thin dark coast outline, light borders (MAP_STANDARD.md). Textures 3200x1440.
6. **Review.** Look at it on the A56 at 915x412 before calling it done.

### 10.2 An image generator (Gemini, ChatGPT images, or a style-trained tool)
Best for: event pictures (1600x900), loading art, portraits (768x1024), map textures (3200x1440 at least 2560x1440).
1. **Style card first.** One page: palette, line weight, light direction, paper grain, what never to draw (logos, copyright characters, living people, modern objects, text inside the picture). Paste it at the start of every prompt.
2. **Prompt template.** Subject and date, place, composition (foreground, middle, background for depth), light (low side light, atmospheric haze), medium (engraved ink with soft watercolour wash), mood, aspect ratio, "no text, no letters, no watermark".
3. **Depth.** Ask for foreground framing, a clear middle subject and a hazy background; request soft shadows and a gentle vignette. This gives the 3D look without 3D.
4. **Test five, then batch.** Make five pictures, Claude checks them against the card, then make the rest. Fix the prompt, not each picture.
5. **Same seed or reference image** for a series, so the style does not drift.
6. **Export.** WebP quality 90 or higher at the sizes above; transparent PNG or WebP for tokens; keep the original PNG outside git.
7. **Record.** Tool, model, exact prompt, date, reviewer in `docs/assets.json`; AI kind per ASSETS.md.
8. **Reject on sight:** garbled text, extra fingers or limbs, modern clothes or buildings, real people's faces, anything that looks like a known character or logo.

### 10.3 Portraits
1. Hero nations only in 1.0 (#192). Historical figures long dead: base on public-domain portraits (Wikimedia) for likeness, then repaint in our style; or generate a "typical statesman of the era" without a real face.
2. Same pose, crop and light for every portrait: bust, three-quarter view, soft top-left light, plain parchment background.
3. 768x1024, WebP q90, a cut-out version with transparent background.

### 10.4 Music, step by step
1. Pick a public-domain tune and check the composer's death year.
2. Arrange in 3 to 5 layers as in 10.1.
3. Render stereo, 48 kHz; check loops are seamless (end matches start) and levels sit around -14 LUFS.
4. Ship Opus or OGG at 192 kbps; log it in `docs/assets.json`.
5. Test on the A56 speaker and on headphones; the phone check form (#365) records the result.

### 10.5 Maps and models
Maps follow MAP_STANDARD.md. 3D models: none until a ticket says a 3D feature is wanted; then Kenney, Quaternius or Poly Haven CC0 first.

### 10.6 What goes wrong most and how to avoid it
- **Style drift:** lock the style card and use references.
- **Wrong size:** state size and format in the batch card; `assets_check.py` fails the PR otherwise.
- **Licence doubt:** if a source's licence is unclear, do not use it.
- **Courier delay:** use the picture Action (Option B) so no zip is carried by hand.

## 11. Gemini and the free route (owner, 30 Nov 2026: "Consider gemini instead of ai studio. I dont have budget, trial approved, check license")
AI Studio and the Gemini app run the same Google image models; the difference is the tool. Checked 30 Nov 2026 (sources in the PR comment):
1. **Ownership.** Google's Gemini API terms say Google does not claim ownership of generated content, and that it may generate the same or similar content for others. Commercial use is allowed on paper; Google gives no indemnity and copyright in AI output is unsettled. Keep prompt, model, date and reviewer in `docs/assets.json` (kind `AI`).
2. **Free tier of the API has no image models** (as of 30 Sep 2026), so a script on the API needs billing. With no budget, Option B is parked.
3. **Free route that works:** make pictures by hand in the AI Studio image tool or the Gemini app, one batch at a time. Free app output is 1K, and 2K and the Pro model need a paid plan; daily limits apply and change.
4. **Visible mark.** Reported: the visible mark stays on free and AI Pro app images and is removed in AI Studio. Rule: no picture with a visible mark ships. Check the first batch.
5. **Data.** Free use lets Google use prompts for training and review. Prompts hold no secrets or personal details.
6. **Preview models.** Google forbids production use of anything marked Preview. Use only models not marked Preview. Music (Lyria) and video (Veo) are Preview: no AI music or video ships. Images: Nano Banana Pro (Gemini 3 Pro Image) is GA since 28 May 2026 (Google Cloud model page), so its output may ship once Flow shows no Preview label; record the model name in docs/assets.json.
7. **Size.** 1K pictures are upscaled to 1600x900 with an open-source upscaler by Codex (licence to be checked first). Map textures at 3200x1440 are made by code from geodata, not by AI.
8. **Trial:** 12 event pictures, 12 of 12 must pass review; Claude checks the first 5.
