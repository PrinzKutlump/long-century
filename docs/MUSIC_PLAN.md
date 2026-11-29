# Music lead plan (B45a, #157)

Status: **Draft**, not approved. First draft corrected by Claude; updated with the 6 launch tracks, regional 1836–1936 styles, and verified IMSLP Public Domain score editions for owner review.

This plan completes [WOW_PLAN.md](WOW_PLAN.md) section 5 and pairs with the licence-checked list in [MUSIC_SOURCES.md](MUSIC_SOURCES.md). It covers: 1836–1936 styles by region, the 6 launch tracks (`menu`, `peace` × 2 eras, `war`, `crisis`, `victory`) with exact IMSLP score editions and licences, synthesized/code sound effects, when music changes, and Settings controls.

## 1. Two sources of sound (zero recordings, zero NC/CC-BY)

1. **Made in code (`original`):** WebAudio interface SFX and rhythmic beds in `src/platform/audio.js` / `src/ui_audio.js` (no external binary files, zero licence risk).
2. **Public-domain scores rendered by us (`PD` score → `original` MuseScore / MIT SoundFont render):** every composition must have a composer who died before 1956 (life+70 clear). **A MIDI, typeset, or modern engraved edition can carry its own copyright**, so each launch track below names a specific verified Public Domain score file from IMSLP (first edition, manuscript, or pre-1925 print) rather than a generic work title or modern arrangement.

Exclusions kept strictly in force:
- No third-party audio recordings (even historical cylinders unless explicitly verified `PD` audio — we render all launch music offline ourselves).
- No sacred or devotional music as background (no hymns, requiems, Mevlevi ritual *ayin/samah*, kirtan, or gurbani).
- No composers dying in or after 1956 (e.g. Sibelius 1957, Grainger 1961), no CC-BY, CC-BY-NC, or ND editions (such as Hudson or Bundies typesets).

## 2. 1836–1936 styles by era and region (summary of WOW_PLAN §5 & MUSIC_SOURCES.md)

| Axis | 1836–1847 (Era 1) | 1848–1870 (Era 2) | 1871–1913 (Era 3) | 1914–1936 (Era 4) | Verified source pool |
|---|---|---|---|---|---|
| **Ensemble palette** | Chamber strings & solo piano | Romantic orchestra | Brass band & concert marches | Ragtime, dance band & brass | `MUSIC_SOURCES.md` rows 1–38 |
| **Britain & W. Europe** | Parlour piano, lyric pieces (`Mendelssohn Op. 19b`, `Chopin Op. 9`) | Romantic waltz & lyric symphony (`Strauss II Op. 314`, `Brahms Op. 49/4`) | Ceremonial brass marches (`Elgar Op. 32/39`, `Sullivan`) | Modernist concertante / brass | IMSLP `F`/`S` PD editions |
| **Prussia / Germany** | Military brass & royal anthem (`Heil dir im Siegerkranz`) | 1866 victory marches (`Königgrätzer Marsch`) | Imperial wind/brass marches (`Preußens Gloria`, Piefke 1871) | Post-war cabaret / brass | IMSLP PD marches (`F` rows 8, 23) |
| **Ottoman & Middle East** | Westernised Mecidiye/Mahmudiye band marches (`Donizetti Pasha`, c. 1831) + secular *şarkı* (`ney` / `kanun`) | Romantic paraphrases (`Liszt S.403`) & palace marches | Secular makam colour over band harmony (*Aziziye/Hamidiye* score gap noted below) | Early republican secular folk/band stems | IMSLP `F` row 4 + secular makam gap note |
| **United States & Americas** | Early federal march (`Hail Columbia`, 1789 PD solo print) & parlour song | Frontier folk & Civil War camp songs (`Foster`, `Kittredge`) | Marine/military band & ragtime (`Sousa 1897`, `Joplin 1899`) | Early jazz / syncopated concert band (`Gershwin 1924`) | IMSLP `F` rows 10, 27 |
| **Punjab / South Asia** | `sarangi`, `harmonium`, `dhol` rhythmic bed (code synth) | Same regional timbre layer | Same regional timbre layer | Same regional timbre layer | **Gap confirmed:** no PD notated Punjabi folk score in `MUSIC_SOURCES.md` yet; keep original modal drone/rhythm synth until a vetted PD score is found |
| **East Asia** | `erhu` and `koto` pentatonic accent stems (code synth) | Same regional accent layer | Same regional accent layer | Same regional accent layer | `original` WebAudio pentatonic accent until PD notation added |

## 3. Six 1.0 launch tracks (chosen & edition-verified)

Note on `MUSIC_SOURCES.md` verification status (`F` vs `S`): In `docs/MUSIC_SOURCES.md`, all six existing `F`-marked rows (`#4`, `#7`, `#8`, `#10`, `#23`, `#27`) are military marches or anthems. To avoid forcing marches into calm or crisis scenes, we fetched and verified three additional non-march `S` rows (`#3`, `#19`, `#30`) via IMSLP's MediaWiki API on `2026-11-28` so all six launch slots have an explicit **Public Domain** score file and copyright line:

| Launch slot | Chosen work (row in `MUSIC_SOURCES.md`) | Composer (died) | IMSLP score file & edition | Licence line |
|---|---|---|---|---|
| **1. `menu`** (Title & 1836 opening) | *Marche favorite du Sultan Mahmud* (row 4, `F`) | Giuseppe Donizetti (1788–1856) | `PMLP410555-Donizetti_Gius._-_Marche_favorite_du_Sultan_Mahmoud_ed.Ricordi_.pdf` (Milan: Ed. Ricordi; arranged at gentle salon tempo for Era-1 strings/winds) | `Public Domain` |
| **2. `peace` (Era 1: 1836–1847)** | *Nocturnes, Op. 9* (No. 1 / No. 2 theme; row 3, fetched 2026-11-28) | Frédéric Chopin (1810–1849) | `PMLP02312-Chopin_Nocturnes_Op_9_Kistner_995_First_Edition_1832.pdf` (Leipzig: Fr. Kistner First Edition, 1832, plate 995) | `Public Domain` |
| **3. `peace` (Era 2/3: 1848–1913)** | *An der schönen blauen Donau (The Blue Danube), Op. 314* (row 19, fetched 2026-11-28) | Johann Strauss II (1825–1899) | `Strauss_Jr_Op.314_Full_Score.pdf` (Vienna full orchestral score, pre-1900 print) | `Public Domain` |
| **4. `war`** (Active war layer) | *The Stars and Stripes Forever* (row 27, `F`) | John Philip Sousa (1854–1932) | `Sousa_Stars_Manuscript.pdf` & `PMLP03235-Stars_and_Stripes_score.pdf` (1897 John Church Co. / US Marine Band score) | `Public Domain` |
| **5. `crisis`** (Great-power crisis / famine / tension) | *3 Gymnopédies* (No. 1; row 30, fetched 2026-11-28) | Erik Satie (1866–1925) | `TroisGymnopediesMSS.pdf` & `PMLP4215-1e-re_gymnope-die_Erik_Satie_-...-Satie_Erik_btv1b520000770.pdf` (BnF MS-8537 / 1895 composer-deposited Paris print; solo cello & soft strings arrangement) | `Public Domain` |
| **6. `victory`** (Triumph / Nation formed / Peace treaty win) | *Rule, Britannia!* (row 7, `F`) | Thomas Arne (1710–1778) | `PMLP146712-Arne_Rule_Britannia.pdf` (London: Henry Waylett First Edition, c. 1740 — never the CC-BY-NC-SA Bundies edition) | `Public Domain` |

Verified `F` reserve tracks for M2 (`#190 WOW4` 5-nation expansion):
- *God Save the King* melody (row 8, `F`, Public Domain melody shared by Britain & Prussia).
- *Hail Columbia* (row 10, `F` — use strictly `PMLP166848-Columbia_Einzel_v_p.pdf` marked `Public Domain`, never Aetzkorn CC-BY 3.0 or Hudson CC-BY 4.0).
- *Preußens Gloria* (row 23, `F` — check/replace Cameron Layman 2024 `Public Domain (dedicated)` modern wind-band re-scoring with an original 1871/pre-1925 print before M2 shipping).
- Recommended follow-up in `#190` (`WOW4`): promote rows `3`, `19`, `28` (*Pomp and Circumstance* `PMLP23738` FE reprint `Public Domain`), and `30` from `S` to `F` in `docs/MUSIC_SOURCES.md`.

## 4. Sound effects made in code (`original`)

Implemented/planned in `src/platform/audio.js` and `src/ui_audio.js` using WebAudio oscillators and filtered noise (0 KB audio asset weight):

| Moment | Sound synthesis | Duration |
|---|---|---|
| Button tap, panel open/close | Band-passed pink noise + short wood/paper transient envelope | 35–60 ms |
| Construction starts (`build.js`) | Metallic FM anvil strike + low thud pulse | 180 ms |
| Treaty signed, dispatch/event opens | Pure harmonic brass/handbell partial decay | 450 ms |
| War declared, battle result | Snare noise-burst roll followed by low brass triad (`E2–B2–E3`) | 900 ms |
| Stingers (WOW4) | 3–8 s score excerpts cut from rows 4, 7, 10 (PD print), 27 | 3–8 s |

## 5. Rules for when music changes

Music reacts smoothly to world state without jarring cuts (`WOW_PLAN` §5, `#189 WOW3`):
1. **Era boundaries (1848, 1871, 1890/1914):** equal-power crossfade to the new era's orchestration stems over **4.0 seconds** (`ambientGain` ramp).
2. **Mood layer (`peace` / `tension` / `war`):** evaluated **at most once per game month** (`state.mood`) from player state — `war` if the player has an active war (`G.wars`), `tension` if a great-power crisis / truce expiry warning is open, else `peace`.
3. **Region & Nation flavour:** the nation theme / four-bar preview plays **only on the title screen, when picking a nation, or when centred on the player's capital province**; moving the viewport over another theatre crossfades only the **regional percussion/instrument accent layer** (`sarangi/dhol`, `ney/kanun`, `banjo/fiddle`, `erhu/koto`) without cutting the main harmonic bed.
4. **Quiet moments (`WOW2`):** opening a famine or flood crisis drops harmony and rhythm layers over 1.5 seconds, leaving solo `crisis` cello (`Gymnopédie No. 1` / code synth).
5. **Victory / Nation formed:** plays `victory` stinger once, ducks active track by `-9 dB` during the 6-second scene, then restores the current mood stem.

## 6. Settings & mobile behaviour

In the Settings drawer/panel (saved in `localStorage` with user preferences):
- **Music volume slider (`0–100%`)** + independent **Music mute/off toggle** (defaults `70%`, ON; sets gain to `0` and suspends decode/streaming when OFF).
- **Effects volume slider (`0–100%`)** + independent **Effects mute/off toggle** (defaults `80%`, ON).
- **App lifecycle (`#90 AND6`):** `visibilitychange` and Capacitor `appStateChange` pause all audio contexts cleanly when backgrounded and resume only if not muted.
- **Full offline guarantee:** 100% of SFX run via WebAudio offline, and shipped Opus stems (`<= 25 MB` total for 1.0, `<= 80 KB` for inline/critical stems) bundle offline with zero streaming URLs. The game remains 100% playable with sound OFF.

## 7. M2 deliverables (split after review)

1. **`#189 WOW3` (Codex):** Adaptive stem player, monthly mood hysteresis, 4 s era crossfade, pause on background, Settings volume & mute sliders.
2. **`#190 WOW4` (AI Studio):** MuseScore + MIT SoundFont offline rendering of the 6 chosen PD score editions (plus 1.0 expansion to 12 tracks / 5 nation themes / 10 stingers), exported as mono/stereo Opus and logged with SHA-256 in `docs/assets.json` & `docs/ASSETS.md`.

## 8. Still open for #157

- [x] Choose the 6 launch tracks (`menu`, `peace` × 2 eras, `war`, `crisis`, `victory`) from verified IMSLP Public Domain score editions (3 from existing `F` rows `#4`, `#7`, `#27`, plus 3 non-march `S` rows `#3`, `#19`, `#30` fetched and verified from IMSLP on 2026-11-28)
- [x] Record each chosen score edition and Public Domain licence line in `docs/ASSETS.md`
- [ ] Owner approval of this plan

## 9. Quality rule (owner, 29 Nov 2026, B72)
All music is stereo, high bitrate (Opus or OGG, 48 kHz, at least 160 kbps) and layered: each track has at least three stems (base, melody, tension or war) mixed live by the rules in section 5. Full rule and masters policy: docs/ASSETS.md "Quality rules for music and pictures". Section 6 sizes and any mono or 80 KB limit are replaced by it.
