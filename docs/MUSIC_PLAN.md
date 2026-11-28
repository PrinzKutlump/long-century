# Music lead plan (B45a, #157)

Status: **Draft**, not approved. Author of the first draft: AI Studio; corrected by Claude (#248). Owner approval is still needed.

This plan does not repeat the score. The score, its 12 tracks, 5 nation themes and stingers are in [WOW_PLAN.md](WOW_PLAN.md) section 5, and the licence-checked source list is [MUSIC_SOURCES.md](MUSIC_SOURCES.md). This file adds the parts they lack: sound effects made in code, when music changes, and the Settings controls.

## 1. Two sources of sound

1. **Made in code** (`src/platform/audio.js`, WebAudio): interface sounds, drum rolls, anvil hits, bells. Asset kind `original`, no files, no licence risk.
2. **Public-domain scores** from MUSIC_SOURCES.md, played by our own offline synth or a sampler we can license. Recordings are never a source.

Rule from MUSIC_SOURCES.md that this plan keeps: a **MIDI or engraved edition can carry its own copyright** even when the composition is public domain. Name the edition and its licence line for every file in `docs/ASSETS.md` before it ships.

## 2. Sound effects made in code

| Moment | Sound |
|---|---|
| Button, sheet open or close | Short paper or wood tap from filtered noise and a fast envelope |
| War declared, battle result | Snare roll, then a brass chord |
| Construction starts | Hammer on anvil, one pulse per start |
| Treaty signed, event opens | Single bell |

## 3. When the music changes

Music follows the world, as in WOW_PLAN section 5. Rules to build:

1. **Era change** (boundaries in WOW_PLAN section 4): crossfade to the new era's band over 4 seconds.
2. **Mood layer** (peace, tension, war): chosen from the player's state: at war, a great-power crisis open, or neither. Changes at most once per game month, to avoid flicker.
3. **Region**: the nation theme plays only on the title page and in the player's capital view.
4. **Quiet**: a famine or flood event drops the music to one instrument (WOW_PLAN section 3).

## 4. Settings

Music volume, effects volume and an off switch for each, saved with the other settings. Sound pauses when the app goes to the background (AND6 #90). The game must play fully with sound off.

## 5. Still open for #157

- [ ] Choose the 6 launch tracks (menu, peace for two eras, war, crisis, victory) from MUSIC_SOURCES.md rows marked F (fetched and verified)
- [ ] Record each chosen file's score edition and licence line in `docs/ASSETS.md`
- [ ] Owner approval of this plan
EOF
