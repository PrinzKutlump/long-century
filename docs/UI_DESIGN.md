# Interface design: Night atlas (finished 24 Dec 2026)

Ledger B610. The owner chose "A. Night atlas" on 23 Dec 2026 and then settled every detail in a ten-round review on
23 and 24 Dec. This file says how every screen and the map **look, move and sound**. The old JS game still says what each
screen must **do**. `docs/LANDSCAPE.md` and the screen proof rule in `docs/COORDINATION.md` §4 still apply.

Units are points at 915x412 (the Godot base viewport). Pictures are mock-ups with sample data: build each screen from real
game data and leave out what the game does not have. Where a picture and this text differ, the text wins.
Older pictures show a flat map; the map is now the terrain map in §6.

## 1. Rules

1. The map stays on screen on every page except the title and the nation choice. There are no full-screen text pages.
2. One shell: everything that opens, opens in the same right-hand panel. Only a decision uses a centred card.
3. One set of parts (§5). A screen never draws its own button, slider, card, tab or header.
4. Show numbers as tiles and bars with one short line of meaning. Never a list of plain text lines.
5. A choice shows what it costs, what it wins and, where the game knows it, what the other side will do.
6. Every control is at least 48 high and wide. Where a picture shows a smaller one, build it at 48.
7. No developer text on screen. All screen text goes through the string table.
8. Army markers never look like buttons, and no flat person icon stands for an army (it reads as population).

## 2. Colours and lettering

Navy and gold. Titles and nation names use Cinzel 700. Everything else uses Inter with tabular figures. Compact sizes:
title 17, body 13 to 15, labels 12 (never smaller), big figure 18 to 22. Fonts and licences are in `public/fonts/`.

| Token | Value | Use |
|---|---|---|
| `ink` | `#f6efdc` | main text |
| `mut` | `#aab6c4` | labels and explanations |
| `acc` | `#e8b14c` | slider fill, selected marks |
| `accink` | `#1b1405` | text on gold |
| `well` | `#202b39` | sunken card or tile inside a panel |
| `line` | `#35455a` | empty part of a bar or slider |
| `good` / `bad` | `#7fcf8a` / `#f08a7c` | gains and losses (always with a sign or word, not colour alone) |

## 3. Shape: heavy slab, glossy enamel

- **Floating boxes** (panel, nation chip, side buttons, Menu, speed bar, notice): radius 16, 1px border `#05080d`,
  vertical gradient `#48597a` 0%, `#27354e` 40%, `#141d2c` 44%, `#202c41` 100%, 1px inner highlight white 28%,
  solid underside 6px `#070b11`, soft shadow offset 0 12, blur 16, black 65%.
- **Gold button**: gradient `#fff0c0` 0%, `#f0bf58` 46%, `#d99c2c` 50%, `#f4c768` 100%, text `#1b1405`, 1px inner
  highlight, underside 5px `#6b4a10`.
- **Navy button**: gradient `#7890b8` 0%, `#425678` 46%, `#2a3a56` 50%, `#3d5173` 100%, underside 5px `#080c12`.
- **Pressed**: the button moves down by the underside depth (5), the underside goes, inset shadow 0 4 7 black 65%.
- **Cards and tiles** inside a panel are sunken wells: `well`, radius 10, inset shadow, faint light bottom line.

## 4. Layout

| Thing | x, y, w, h | Notes |
|---|---|---|
| Nation chip | 8, 8, ~384, 48 | flag, date, money, monthly change, people, army, rank. Tap the flag to centre the capital |
| Side buttons | 8, 64 + 68 per item, ~64x64 | Nation, Economy, Army, World, Reform. A little wider than 60 so "Economy" fits |
| Speed bar | 590, 8, 261, 48 | pause, 1x, 2x, 3x |
| Menu | top right, 48x48 | one button: settings, saves, news with unread count, find |
| Notice | 80, 356, 300, 48 | one at a time, only when something needs the player; a tap goes there |
| Side panel | 567, 8, 340, 396 | narrow, on the right; covers Menu while open |
| "Time paused" | 400, 8 | replaces the speed bar while a panel is open |
| Decision card | 128, 22, 660, 368 | picture left (232), choices stacked on the right, map dimmed |

There are no zoom, capital or layer buttons and no End month button. Pinch and double-tap zoom. The map view follows the
open page. The panel is never wider than 408, so at least 55% of the screen stays map.

**Time.** Months pass by themselves at the chosen speed. Time stops while any panel is open and resumes on close. It
also pauses for decisions, war declared, attacks, revolts and running out of money. A daily clock stays post-1.0.

**Touch.** One tap on a province opens its panel. Long press starts building. Crowded armies merge until zoomed in.

## 5. Shared parts

Built once under `godot/ui/kit/`; every look value lives in `kit/tokens.gd`.

| Part | Behaviour |
|---|---|
| `button` | gold (main) or navy (other); pressed as in §3; disabled says why on tap |
| `tabs` | at most four; the chosen one is a raised gold key in a dark sunken tray ([picture](ui_design/tabs.jpg)) |
| `card`, `stat_tile` | tile = label, big figure, one short note and a trend line ([picture](ui_design/tiles.jpg)) |
| `bar` | 8 high, filled share, optional value text |
| `slider` | round handle with 48 minus and plus keys; effect and money line above ([picture](ui_design/sliders.jpg)) |
| `panel_header` | icon or flag, title, one line under it, 48 close button |
| `side_panel` | slides in quickly (about 0.2 s); finger scroll; Android Back and close do the same |
| `decision_card` | every choice visible without scrolling where it fits, effect chips under each |
| `map_marker` | army figure with strength plate, capital star, build price tag |

A tile with no history shows no trend line. The simulation keeps yearly history only, for people, national income, rank
and factories, for the player and 12 leading nations.

## 6. Map

**Living terrain** ([picture](ui_design/map.jpg)). Sample recipe (mock-up, not game code):

- Land is 62% nation colour and 38% relief colour, shaded with hill shadows. Nation colours are vivid (not darkened).
  Each nation has a soft inner glow of its own colour along its border.
- Sea runs from deep `#0c2742` to shallow `#2f7a93` near land, with a pale coast glow `#7fc4cc` and a soft coast shadow.
  This is the deep ocean blue the owner picked, now with depth.
- National borders dark `#14100c`, province lines faint, the player's inner edge gold `#ffd766`.
- Coasts and borders are true to life. Names are spaced Cinzel capitals with the nation's flag above
  ([picture](ui_design/names.jpg); the number pills in that picture are old, figures replaced them).
- Always shown: armies and capital stars. Buildings and railways only with the Economy page open.
- Armies are painted line-infantry miniatures with a small strength plate ([picture](ui_design/figures.jpg)).
  Versions for other nations are not made yet.
- Relief source: Natural Earth rasters `NE1_50M_SR_W` and `SR_50M` (public domain).
- **To check before building:** static map memory must stay within 80.25 MiB (4096) and 20.25 MiB (2048), and the
  phone frame rate must hold.

## 7. War on the map, motion and sound

When war is declared ([picture](ui_design/war.jpg)), time stops and:

1. The camera flies to the frontier in about two seconds.
2. The frontier glows red and pulses.
3. Enemy columns march toward it with dust and strength plates; your armies stand in their path.
4. Guns flash and smoke drifts.
5. A low bar shows the war's name, one line of the numbers, **Offer terms** and **Send armies**.

Sound: war drums, cannon and distant explosions. Armies march on the map only for war and urgent warnings. Pages slide
in quickly. Settings can switch off sound and the marching. Recordings and pictures: [list](ui_design/PROMPTS.md).

## 8. Screens

| Screen | What it holds | Picture |
|---|---|---|
| Title | painted soldiers on parade at the right; name and four buttons at the left | [title](ui_design/title.jpg) |
| Choose a nation | wall of flags with All, Easy, Medium, Hard; nation panel and Play at the right | [pick](ui_design/nation-choice.jpg) |
| First minutes | three guided steps, skippable | [guide](ui_design/guide.jpg) |
| Later tips | a small bubble pointing at the thing, once | [tip](ui_design/tip.jpg) |
| Province | tiles, output bar, Build here, All buildings, Raise troops | [province](ui_design/province.jpg) |
| Nation | up to three things to do, each with a button, above small tiles; tabs Summary, Taxes, Spending, Aims | [nation](ui_design/nation.jpg) |
| Economy | tabs Build, Markets, Trade; many-place building uses price tags on the map (chosen = gold) | [build](ui_design/build.jpg) |
| Army | a card for each front; the open card holds its orders | [army](ui_design/army.jpg) |
| News | monthly newspaper (This month), with Letters and Your story tabs | [news](ui_design/news.jpg) |
| World | tabs Standing, Treaties, War | [standing](ui_design/another-nation.jpg), [treaties](ui_design/treaties.jpg), [war](ui_design/war-reasons.jpg) |
| Peace | war score, terms to tick, whether they accept | [peace](ui_design/peace.jpg) |
| Reform | tabs Laws, Research, Government | [laws](ui_design/reform.jpg), [research](ui_design/research.jpg), [government](ui_design/government.jpg) |
| Decision | large centred card | [decision](ui_design/decision.jpg) |

## 8a. The other pages

Same panel and parts. A page that does not fit scrolls, and the last card fades to show there is more.

| Page | Opens from | What it holds | Picture |
|---|---|---|---|
| Economy, Build | Economy | works under way (this replaces the old Works page), Build in many places | [works](ui_design/works.jpg) |
| All buildings | Province | filter chips, one card per building with its price | [buildings](ui_design/buildings.jpg) |
| Markets | Economy | each good, its price against 1836, Build where it is short | [markets](ui_design/markets.jpg) |
| Trade | Economy | imports, exports, balance, what is bought and sold, tariff | [trade](ui_design/trade.jpg) |
| Taxes | Nation | sliders for poor, middle, rich and tariff (Spending uses the same slider) | [taxes](ui_design/taxes.jpg) |
| Aims | Nation | one card per aim with progress | [aims](ui_design/aims.jpg) |
| Navy | Army | a card for each sea; the open card holds its mission | [navy](ui_design/navy.jpg) |
| Recruit | Army | minus and plus per arm, total, Raise | [recruit](ui_design/recruit.jpg) |
| Letters | News | what waits for an answer, then what was answered | [letters](ui_design/letters.jpg) |
| Your story (chronicle) | News | the reign, newest first, with filters | [story](ui_design/story.jpg) |
| Ledger | tap Rank in the nation chip | pick a measure; nations ranked, yours outlined in gold | [ledger](ui_design/ledger.jpg) |
| Menu | Menu button | News, Find, Save and load, Guide, Settings, title | [menu](ui_design/menu.jpg) |
| Save and load | Menu | automatic save and three slots | [saves](ui_design/saves.jpg) |
| Settings | Menu | sound, marching armies, text size, colours, crash reports, credits | [settings](ui_design/settings.jpg) |
| Find | Menu | type a place, Go moves the map there | [find](ui_design/find.jpg) |
| Guide | Menu | one short topic per page, with a button that opens it | [guide page](ui_design/guide-page.jpg) |
| Revolt or attack | by itself; time stops | camera to the place, red glow, one low bar (as for war) | [revolt](ui_design/revolt.jpg) |

There is no separate month summary: News holds it. The test-build money cheat stays in Settings, test builds only.
The pictures show what each page should hold, with sample data. Before building a page, check which figures the game
publishes. Aims, for one, are not published yet. Leave out what the game cannot do; do not invent it.

## 9. Build order

1. Shared parts and theme.
2. Map screen: terrain map, chip, side buttons, speed bar, Menu, notice.
3. Province panel and building.
4. Nation and Economy.
5. Army, News and the war scene.
6. World and Reform.
7. Title, nation choice, guide, tips, decision card, Settings.

Each step is checked on the owner's phone before it counts as done.
