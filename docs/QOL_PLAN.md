# Quality-of-Life Lead Plan (B45d, #160)

Status: **Approved** by the owner on 29 Nov 2026 after Claude review. Author: AI Studio (Gemini). Follows `docs/LANDSCAPE.md` (B67: landscape-only phone play at `915x412` reference and `640x360` small phone at 125% text) and `docs/PLAN_1_0.md` milestones M1–M2.

## 1. Landscape Ergonomics Rules (`docs/LANDSCAPE.md`)

- **Shell:** Left rail (`64 px`, thumb reach) + top strip (`44 px`: flag, date, treasury, speed, `End day`) + map behind (`>= 55%` width when any panel is open; rail + strip `<= 15%` screen area).
- **Right side panel:** Replaces all portrait bottom sheets (`40%` width, `300–420 px` on phones, `<= 480 px` on tablets; `65%` wide variant for tables; action footer inside panel).
- **Touch & legibility:** Every control `>= 44x44` CSS px; zero overflow at `640x360` with `125%` text scale; `1440p` vector crispness (B68).
- **No silent errors:** Disabled buttons explain why in plain English; costly or irreversible orders ask confirmation.

## 2. Features, Screens, Tap Counts & Acceptance Checks

| Feature | Landscape Screen / Slot | Taps Before | Taps After | Owner-Visible Acceptance Check |
|---|---|---:|---:|---|
| **1. Date controls & End Day** | Top strip (`44 px`, top-right) | 2–3 | 1 | Tap `End day`, pause, or speed `1–5` with right thumb at `915x412`; month bar advances smoothly. |
| **2. Autosave & quick save** | Top strip menu / Settings pop-up | 4 | 1–2 | Background Worker + IndexedDB autosave has zero frame drop; `Quick Save` writes slot in 1 tap; reload resumes exact state. |
| **3. Any province in 3 taps** | Map search icon + micro-chooser right panel | 5+ (pan/zoom miss) | <= 3 | Search `"Belfast"` or tap dense European cluster at `915x412`: chooser lists nearby provinces (`>= 44 px` rows) and pans map left of panel. |
| **4. Undo before End Day** | Right side panel action footer + top-strip badge | Impossible | 1 | Queue building/factory or adjust tax, tap `Undo` before `End day`, verify 100% treasury refund and queue cleared. |
| **5. Confirm costly orders** | Centered pop-up (`<= 92%` height) | 1 (accidental) | 2 | Declare war, mobilise, default, or start Great Work shows cost/risk summary before commit; `Cancel` changes nothing. |
| **6. Why-breakdowns** | Right side panel (`40%` / `65%` wide) | 3–4 tabs | 1 | Tap Treasury, Unrest, Market Price, or Readiness to open causal breakdown sheet with plain-English drivers. |
| **7. Alerts inbox & auto-assist** | Left-rail badge -> right side panel (`65%`) | 4–6 | 1–2 | Critical alerts open directly; ambient news goes to inbox with `Dismiss read`; opt-in `Auto-build` / `Auto-trade` off by default. |
| **8. Settings (text, speed, sound)** | Left rail / top strip -> Settings pop-up | 3 | 2 | Set text `100%–125%`, speed `1–5`, separate Music/SFX sliders & mute; persists across reload; passes `640x360` at `125%`. |

## 3. Ticket Split & Milestone Order (S = <=1 day, M = 1–3 days)

### Milestone M1 (Living Map — Date controls, Autosave, Navigation)
| Order | Ticket | Size | Scope | Depends On |
|---|---|---|---|---|
| 1 | `QOL-M1a` (link `DAY8 #112`) | S | Top-strip `End day`, pause, speed `1–5` (`>= 44 px`) at `915x412` & `640x360`. | `LAND2` |
| 2 | `QOL-M1b` (link `AND7 #91`, `SV4 #98`) | S | 1-tap `Quick Save` + Worker IndexedDB autosave indicator; verify exact resume. | `FX1` |
| 3 | `QOL-M1c` (link `A11 #85`) | M | Province search input + dense-cluster micro-chooser in right side panel (`<= 3` taps). | `LAND3`, `MAP1` |
| 4 | `QOL-M1d` (#289, link `B14`) | M | Staged-order buffer + 1-tap `Undo` before `End day` for construction and tax orders. | `DAY1`, `LAND3` |

### Milestone M2 (Vertical Slice — Clarity, Safeguards, Alerts, Settings)
| Order | Ticket | Size | Scope | Depends On |
|---|---|---|---|---|
| 5 | `QOL-M2a` (#290) | S | Confirmation pop-up for costly/irreversible orders (war, default, mobilisation, Great Works). | `LAND4` |
| 6 | `QOL-M2b` (link `CAUSE1 #122`) | M | Tap-to-explain causal breakdowns on Treasury, Unrest, Prices, and Supply in side panel. | `LAND3` |
| 7 | `QOL-M2c` (link `NEWS1 #119`) | M | 3-tier Alerts inbox in side panel + `Dismiss read` + opt-in `Auto-build`/`Auto-trade` switches. | `QOL-M2a` |
| 8 | `QOL-M2d` (link `AUD3 #143`) | S | Settings pop-up: `100%–125%` text scale, default speed, separate Music/SFX volume & mute. | `LAND4` |

## 4. Assets & Licences

- UI icons, borders, and panel frames stay **`original`** vector SVG/CSS (sharp at `1440p`, zero licence risk).
- Audio feedback clicks use **`original`** WebAudio synthesis (`src/ui_audio.js`).
- Any outside icon, font (`OFL`), or media added later must be public domain, `CC0`, or logged `AI` (with tool, prompt, date, reviewer) in `docs/ASSETS.md` and `docs/assets.json` before `assets_check.py` runs.

## 5. Still open for #160

- [x] Claude review (29 Nov 2026)
- [x] Child tickets: existing #112, #91, #98, #85, #122, #119, #143; new #289 (M1d) and #290 (M2a)
- [x] Owner approval (29 Nov 2026)

## 6. AND5d confirmation review

| Action | Current route | Remaining acceptance |
|---|---|---|
| Settings → New game | `src/ui5.js` routes `newgame` through `askSheet`. Only confirming dispatches `newgo` and opens the title page. The sheet explains when autosave is replaced and that slot saves are kept. | Covered by the existing Settings route. |
| Declare war | `src/ui4.js` routes `declareask` through `declareSheet`. It shows the projected infamy, coalition risk, and military comparison. Closing the modal does not dispatch `declare`. | [#290](https://github.com/PrinzKutlump/long-century/issues/290) owns cancellation-state and compact landscape verification. |
| Default, mobilization, and Great Works | `src/ui4.js` routes `dfltask`, `mobask`, and `gwask` through confirmation sheets before dispatching the corresponding order. | The same [#290](https://github.com/PrinzKutlump/long-century/issues/290) checks cover these orders. |

The earlier native confirmation handlers in `src/ui.js` are superseded by the later action registrations when the game loads. The old-save download prompt and the platform back/exit prompt serve separate flows. This review changes documentation only and records existing coverage for [AND5d #531](https://github.com/PrinzKutlump/long-century/issues/531).
