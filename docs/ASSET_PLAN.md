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
- [ ] Approve a trial of Option B in M2 (needs you to create a Gemini API key with billing and store it as a repository secret, never in chat; I will give the steps).
- [ ] Budget: none, a small monthly amount (say how much), or decide later.
- [ ] Ask Google about commercial use of Lyria and Veo output, or leave music on public-domain tunes.

## 8. Tickets this changes (after approval)
- Add: ASSETACT1 (the picture-generation Action, Codex, M2), ASSETCARD1 (style card and batch cards, Claude, M2), MUSICLIC1 (licence answer, owner).
- Re-label from `for:aistudio` to `for:codex` or `for:claude`: #130 (AIS6), #192 (WOW6) after the trial, #131 (AIS7), #132 (AIS8) stay parked.
- Keep with AI Studio: #126, #150, #195 (data), #127 (design), #165 (test kit text).
