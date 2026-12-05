# Landscape only (owner decision 28 Nov 2026, ledger B67)

The game is played with the phone held sideways, like grand strategy on a PC. Portrait is no longer supported on phones. This file is the layout rule for every interface ticket; it replaces the portrait rules in DESIGN.md P5 and the old CLAUDE.md budgets.

## Target screens

| Device | Screen (CSS px) | Notes |
|---|---|---|
| Galaxy A56 (reference) | 915 x 412 | 1080 x 2400 physical, about 2.6 px per CSS px |
| Small phone | 640 x 360 | smallest supported; everything must still fit |
| 1440p phone (Galaxy S Ultra, Pixel Pro) | about 915 x 412 | 3120 x 1440 physical, about 3.5 px per CSS px: same layout, sharper art |
| iPhone Pro Max | about 932 x 430 | 2796 x 1290 physical, 3 px per CSS px; needs an iOS build (see below) |
| Foldable, inner screen | about 1100 x 920 | nearly square; uses the tablet layout |
| Tablet | 1024 x 768 to 1366 x 1024 | 2048 x 1536 to 2732 x 2048 physical; panels keep their maximum widths, the map gets the rest |

Text at 125% must fit at 640 x 360. Settings also offers 150% text. Touch targets stay at least 44 px.

## 1440p and up (owner, 28 Nov 2026, B68)

The game must look sharp on 1440p phones, iPhones, foldables and tablets, not only on the 1080p Galaxy A56.

- **Layout is in CSS pixels**, so it scales by itself; nothing is laid out in device pixels.
- **Icons, borders, flags and the map's shapes stay vector** (SVG or PixiJS geometry), so they are sharp at any density.
- **Raster art is made for 1440p**: full-screen backgrounds and era map textures 3200 x 1440 (2732 x 2048 for tablet crops); event pictures 1600 x 900; portraits 768 x 1024; unit tokens and building icons drawn at 3x their on-screen size. Ship WebP. The 80 MB art budget in WOW_PLAN.md stays; tablet-size copies go in Play Asset Delivery packs if needed.
- **The PixiJS map renders at the device's pixel ratio**, capped at 3 to protect battery and memory, with a low setting at 2.
- **Tablets and foldables** (landscape, taller than 540 px) use the same rail and side panel as phones, with larger maximum widths: side panel up to 480 px, pages up to 720 px.
- **Test sizes added:** 1440p phone 915 x 412 at 3.5x, tablet 1366 x 1024 at 2x, foldable 1100 x 920 at 2.5x.

**iPhone:** the Capacitor app also builds for iOS, but that needs an Apple Developer account (99 US dollars a year) and a macOS build machine. GitHub gives free macOS runners to public repositories, so the build can run at night. Owner decision, planned for 1.1 (ticket IOS1).

## Layout

```
+------+----------------------------------------------+-----------------+
| rail | top strip: flag  date  treasury  >>  End day  (44 px)          |
| 48px +----------------------------------------------+-----------------+
|  C   |                                              |                 |
|  A   |              MAP (always behind)             |  side panel     |
|  E   |                                              |  (province,     |
|  R   |                                              |  army, build,   |
|  W   |                                              |  review)        |
|  G   |                                              |  max 420px      |
+------+----------------------------------------------+-----------------+
```

- **Left rail (48 px)** has icons for Cabinet, Atlas, Economy, Research, Works and Government. Each icon has an accessible name and a 44 px touch target.
- **Top strip (44 px)** holds the flag, date, treasury, speed and End day. End day is at the top right, under the right thumb.
- **Side panel (right)** replaces the bottom sheet for provinces, armies, building and reviews. Both sheet sizes cap their width at 420 px and leave 55% of the screen for the map after the rail. Panel content scrolls vertically if it exceeds the available height. Its action buttons (Build, Confirm, Close) sit in a footer inside the panel.
- **Pages** (Economy, Research, Government and others) open to the right of the rail, leaving a strip of map visible on the left edge, or full width on screens under 760 px wide.
- **Pop-ups** (events, decisions) are centred, at most 92% of the height, and scroll inside.
- **The map** fills the screen behind everything. When a province is selected, the map moves it into the free area left of the panel.

## Budgets (replace the portrait budgets)

- With no panel open, the map uses the whole screen except the rail and top strip.
- With a panel open, at least 55% of the screen width is map.
- Rail plus top strip at most 15% of the screen area.
- No button may sit under another element; every action is reachable by scrolling inside its own panel.

## Android and web

- Android: `android:screenOrientation="sensorLandscape"` on the main activity (either landscape direction).
- Web app manifest: `orientation: "landscape"`.
- Web in a portrait browser (a phone held upright): show a full-screen card, "Turn your phone sideways", with the map behind it. Desktop browsers are always wide enough and need nothing.

## Tests

Layout and screenshot tools (tools/layout_check.py, tools/shots.py, tools/build_mode_test.py, tools/works_board_test.py, tools/map_probe.py, tools/tap_probe.py) use 915 x 412 and 640 x 360 (125% text) instead of the portrait sizes.

## Tickets

- LAND1: lock the orientation (Android and web), and add the turn-your-phone card.
- LAND2: the landscape shell: left rail, top strip, map behind.
- LAND3: side panel replaces the bottom sheet (province, army, build, review).
- LAND4: pages and pop-ups fit at 640 x 360 and 915 x 412.
- LAND5: test tools move to the landscape sizes.
- LAND6: tablets and foldables use the rail and side panel (landscape, taller than 540 px); 1440p test sizes.
- ART1440: art sizes and export settings for 1440p in docs/ASSETS.md and the art style guide.
- IOS1 (1.1, owner decision): iOS build on GitHub macOS runners.

The portrait fixes merged or open on 28 Nov (#212 sheet height, #213 Research tab, #214 bar hidden under sheets) still help until LAND2 and LAND3 replace the bottom bar and sheet. Research becomes a rail item.
