# Screen map C: title, settings, cheat, flags, saves, sound and Android

Read-only audit for B297 (#1392), owner request #1281, hardening plan H1.1. Files read:
`src/ui*.js` (named screens, line ranges only), `src/flags.js`, `godot/ui/title.gd`,
`godot/ui/settings.gd`, `godot/ui/save_menu.gd`, `godot/ui/shell.gd`,
`godot/audio/*.gd`, `godot/app/android_lifecycle.gd`, `godot/art/flags/`,
`godot/tests/{cheat_test,title_settings_test,audio_test,android_lifecycle_test}.gd`.
No game code or data changed. Audit date: 21 Dec 2026, main `fc0b3c4` plus local tree.

Counts at the top:
- JS flag keys in `FLAGS`: **78** (`src/flags.js:4-13`).
- Godot flag assets: **78** SVGs in `godot/art/flags/` (the ticket's `assets/flags` path does not exist; set diff: 0 missing, 0 extra).
- JS option keys found by `OPT|OPTS|swHTML` extraction in `src/ui*.js`: **24**.
- Settings controls also read directly: 2 (`theme` via `vic.theme`, text size via `UI.tz`).
- Screen/function findings: 11 rows below; **Ported 4, Partly 6, Missing 1, Dropped 0**.

## Screen and function table

| JS screen / function | Godot screen / function | Status | Evidence |
|---|---|---|---|
| Title `showStart` (`src/ui5.js:13-23`), `pick`/`cont`/`newgame` (`src/ui.js:309-311`) | `title.gd:22-50,73-85`; `title_settings_test.gd:15-50` | Partly | Labels, New game and Settings exist; Missing skyline, era copy, Continue/slots, difficulty and nation picker (`src/ui5.js:14-23`). |
| Settings `openSettings` (`src/ui5.js:417-437`), `performanceSettings`/`errorListSettings`/`pauseSettings` (`373-416`) | `settings.gd:28-69,71-85,87-109,111-120` | Partly | Sound, text size and modal exist; saved games, diagnostics, pause rows, option switches and theme Missing. |
| Cheat `cheat` (`src/ui.js:300`), row (`src/ui5.js:435-436`) | `settings.gd:122-150`; `title.gd:87-101`; `cheat_test.gd:39-100` | Ported | Test build shows row and sends one command per press; release, bare scene and layouts tested. |
| Flags `FLAGS`/`flagSVG`/`flagOf` (`src/flags.js:4-30`) | `nation_flag.gd:11-21`; `shell.gd:8,70`; `godot/art/flags/` | Ported | 78 JS keys = 78 SVGs (0 missing, 0 extra); formed tag wins (`nation_flag.gd:13-14`). |
| Saves `SAVES` (`src/ui5.js:159-182`), `autosave` (`237-275`), `slotSave`/`slotLoad`/`slotRow` (`284-300`), export/import (`193-202,423-428`) | `save_menu.gd:6-9,20-104` | Partly | Slots/autosave component exists; no production caller; export, import, copy-save and diagnostics Missing. |
| Sound cues `SND`/`play`/`sndRow` (`src/ui_audio.js:3-30`) | `sound_cues.gd:8,36-47,72-97`; `audio_test.gd:20-41` | Ported | All 6 cues exist as 48 kHz stereo streams; stereo, rate, PCM and gating tested. |
| Music `MUSIC` (`src/ui_music.js:3-46`) | `music_player.gd:7-141`; `audio_test.gd:41-60` | Ported | Same 4 eras, 3 layers, 4 moods; 1836 peace, 1848 tension, 1871 war, 1914 crisis and B72 validation tested. |
| Audio level/focus `SND.paused` (`src/ui_audio.js:4`), `level` (`10`), visibility (`49`) | `audio_manager.gd:9-56`; `audio_test.gd:64-75` | Partly | Manager has Off/Low/Medium and focus handling, but no production preload; Settings toggle only mutes Master (`settings.gd:158-162`). |
| Android lifecycle: web hooks (`src/ui5.js:269-270`), `SND.paused` (`src/ui_audio.js:4`) | `android_lifecycle.gd:14-44`; test `android_lifecycle_test.gd:11-56`; `shell.gd:158` | Partly | Safe margins wired; back/pause/resume signals have no production listener; test covers notifications. |
| Text size `tz` (`src/ui5.js:433`, `src/ui.js:430`) | `settings.gd:11-12,87-109,169-171` | Partly | Same five values (0.9..1.5), 44 px buttons; resets each screen instance and is not persisted. |
| Theme `dark`/`theme` (`src/ui5.js:417,433`; `src/ui.js:308,434`) | none in `settings.gd:28-69` | Missing | No light/dark segment or `vic.theme` equivalent in Godot settings. |

## JS option keys and Godot match

Extraction command: Python regex `(?:OPT|OPTS|swHTML)\(\s*"([A-Za-z0-9_]+)"` over `src/ui*.js`
(plus `src/ui_audio.js`); direct `vic.theme`/`tz` controls added from `src/ui5.js:433`.
Each key is listed; Godot means a present control/state in this screen's Godot files, not a bare constant.

| JS key | JS evidence | Godot match | Status |
|---|---|---|---|
| `sound` | `src/ui_audio.js:10,28-30` | `settings.gd:14,71-85` (`SoundToggle`); `audio_manager.gd:9-11` has Off/Low/Medium | Partly (toggle only, not persisted) |
| `music` | `src/ui_audio.js:10` (fallback level) | Same as sound: `settings.gd:71-85`; `audio_manager.gd:37-43` | Partly (no separate level UI) |
| `theme` (direct) | `src/ui5.js:417,433`; `src/ui.js:308,434` | none in `settings.gd` | Missing |
| `tz` (direct text size) | `src/ui5.js:433`; `src/ui.js:430` | `settings.gd:11-12,87-109` | Partly (same values, not persisted) |
| `sum` | `src/ui5.js:430` | no row in `settings.gd` | Missing |
| `moments` | `src/ui5.js:432` | no row in `settings.gd` | Missing |
| `opening` | `src/ui5.js:432` | no row in `settings.gd` | Missing |
| `eraMap` | `src/ui5.js:432` | no row in `settings.gd` | Missing |
| `haptic` | `src/ui5.js:432` | no row in `settings.gd` | Missing |
| `anim` | `src/ui5.js:432`; `src/ui_motion.js:3,10` | no row in `settings.gd` | Missing |
| `pixiAtlas` | `src/ui5.js:101,432` | not applicable: Godot replaces the Pixi map | Dropped (owner engine switch B122/B123, `docs/GODOT_PLAN.md`) |
| `stopWar` | `src/ui5.js:410-416,516` | no row in `settings.gd` | Missing |
| `stopDefault` | `src/ui5.js:410-416,516` | no row in `settings.gd` | Missing |
| `stopProjects` | `src/ui5.js:410-416,516` | no row in `settings.gd` | Missing |
| `stopReport` | `src/ui5.js:410-416,516` | no row in `settings.gd` | Missing |
| `stopMajor` | `src/ui5.js:410-416,516` | no row in `settings.gd` | Missing |
| `lgmin` | `src/ui5.js:33` | no match in `settings.gd` | Missing |
| `bm` | `src/ui8.js:17` | no match in `settings.gd` | Missing |
| `shh` | `src/ui7.js:80` | no match in `settings.gd` | Missing |
| `openingSeen` | `src/ui_opening.js:8` | no match in `settings.gd` | Missing |
| `wbc` | `src/ui9.js:8` | no match in `settings.gd` | Missing |
| `wbf` | `src/ui9.js:8` | no match in `settings.gd` | Missing |
| `wbg` | `src/ui9.js:8` | no match in `settings.gd` | Missing |
| `wbm` | `src/ui9.js:8` | no match in `settings.gd` | Missing |
| `wbs` | `src/ui9.js:8` | no match in `settings.gd` | Missing |
| `wbv` | `src/ui9.js:8` | no match in `settings.gd` | Missing |

Settings key summary: 24 extracted keys plus 2 direct controls = 26; Godot has a match
for 4 (`sound`, `music`, text size, with 3 Partly) and none for 20 (19 Missing, 1 Dropped).

## Flags count

- JS: `FLAGS` object has 78 tag keys (`src/flags.js:4-13`), rendered by `flagSVG`
  (`src/flags.js:14-29`) and `flagOf` (`30`).
- Godot: `godot/art/flags/*.svg` = 78 files; `nation_flag.gd:5` uses `res://art/flags/`,
  `texture_for` (`11-21`) resolves `formed` first, and `shell.gd:70` draws the crest.
- Mismatch: 0 missing in Godot, 0 extra in Godot (checked by set difference on the
  keys and file stems). Status: Ported.

## Findings that need a fix (proposed tickets, not filed)

1. **Title page parity (Partly).** Port missing title content and shortcuts from
   `src/ui5.js:13-23` into `godot/ui/title.gd`: skyline/era copy, saved-game Continue
   and slots, difficulty filter and nation picker; keep the existing Settings overlay.
2. **Settings sheet remaining keys (Partly).** Add Godot rows and persistence for the
   Missing keys above (sound/music three levels, text scale persistence, `theme`,
   `sum`, `moments`, `opening`, `eraMap`, `haptic`, `anim`, pause options, and the
   UI-only `lgmin`/`bm`/`shh`/`openingSeen`/`wb*` preferences). Dropped: `pixiAtlas`.
3. **Save menu wiring and file actions (Partly).** Connect `SaveMenu` signals
   (`godot/ui/save_menu.gd:6-9`) to `SaveStore`/host code that calls it; add export,
   import, copy-save, status/diagnostics and the autosave/slot metadata from
   `src/ui5.js:193-202,271-280,420-429`.
4. **Audio manager hookup (Partly).** Instantiate `audio_manager.gd` in the game
   shell/title and make the Settings sound row drive its Off/Low/Medium levels and
   persist the choice; keep the 6 cues and adaptive music already tested.
5. **Android lifecycle hookup (Partly).** Add an `AndroidLifecycle` node/listener in
   the shell and handle `back_requested`/`app_paused`/`app_resumed` in production
   (currently only `compute_safe_margins` is called at `shell.gd:158`).

Anything not checked: exact visual match of the Godot title colours/skyline against
the JS screenshot (not checked); production wiring of `SaveMenu` and `AudioManager`
outside the listed files (not checked).
