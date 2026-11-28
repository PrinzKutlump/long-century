# Landscape only (owner decision 28 Nov 2026, ledger B67)

The game is played with the phone held sideways, like grand strategy on a PC. Portrait is no longer supported on phones. This file is the layout rule for every interface ticket; it replaces the portrait rules in DESIGN.md P5 and the old CLAUDE.md budgets.

## Target screens

| Device | Screen (CSS px) | Notes |
|---|---|---|
| Galaxy A56 (reference) | 915 x 412 | 1080 x 2400 physical, about 2.6 px per CSS px |
| Small phone | 640 x 360 | smallest supported; everything must still fit |
| Large phone, tablet | up to 1280 x 800 | panels keep their maximum widths; the map gets the rest |

Text at 125% must fit at 640 x 360. Touch targets stay at least 44 px.

## Layout

```
+------+----------------------------------------------+-----------------+
| rail | top strip: flag  date  treasury  >>  End day  (44 px)          |
| 64px +----------------------------------------------+-----------------+
|  C   |                                              |                 |
|  A   |              MAP (always behind)             |  side panel     |
|  E   |                                              |  (province,     |
|  R   |                                              |  army, build,   |
|  W   |                                              |  review)        |
|  G   |                                              |  40%, max 420px |
+------+----------------------------------------------+-----------------+
```

- **Left rail (64 px)** replaces the bottom bar: Cabinet, Atlas, Economy, Research, Works, Government, with icon and short label. It sits on the side your left thumb reaches.
- **Top strip (44 px)** holds the flag, date, treasury, speed and End day. End day is at the top right, under the right thumb.
- **Side panel (right)** replaces the bottom sheet for provinces, armies, building and reviews. It is 40% of the width, at most 420 px, at least 300 px. It has two sizes: panel (40%) and wide (65%); there is no full-screen sheet. Its action buttons (Build, Confirm, Close) sit in a footer inside the panel.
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

The portrait fixes merged or open on 28 Nov (#212 sheet height, #213 Research tab, #214 bar hidden under sheets) still help until LAND2 and LAND3 replace the bottom bar and sheet. Research becomes a rail item.
