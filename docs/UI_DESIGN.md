# Interface design: Night atlas (owner approved, 23 Dec 2026)

Ledger B610. The owner chose style "A. Night atlas" on a decision card after seeing three styles on the same screens.
This file says how every screen and the map **look and are arranged**. It replaces the parchment copy of the old JS screens
and the earlier glass pick for anything visual. The old JS game still says what each screen must **do**. Layout budgets
in `docs/LANDSCAPE.md` and the screen proof rule in `docs/COORDINATION.md` §4 still apply.

Units below are points at 915x412 (the Godot base viewport).

## 1. Rules

1. The map stays on screen on every page except the title. There are no full-screen text pages.
2. One shell: everything that opens, opens in the same right-hand panel. Only a decision uses a centred card.
3. One set of parts (§4). A screen never draws its own button, slider, card, tab or header.
4. Show numbers as tiles and bars with one short line of meaning. Never a list of plain text lines.
5. A choice shows what it costs, what it wins and, where the game knows it, what the other side will do.
6. Every control is at least 48 high and wide. The pictures show a few at 40 to 44: build those at 48.
7. No developer text on screen. All screen text goes through the string table.

## 2. Colours and type

| Token | Value | Use |
|---|---|---|
| `panel` | `#151d27` | panel, HUD chip, rail button, round map button |
| `card` | `#1f2a37` | card, tile, tab strip inside a panel |
| `card2` | `#283546` | secondary button, close button, slider − and + |
| `line` | `#35455a` | borders, empty part of a bar or slider |
| `ink` | `#f6efdc` | main text |
| `mut` | `#aab6c4` | labels and explanations |
| `acc` | `#e8b14c` | main button, selected tab, selected rail item, slider fill |
| `accink` | `#1b1405` | text on `acc` |
| `good` / `bad` | `#7fcf8a` / `#f08a7c` | gains and losses (always with a sign or word, not colour alone) |

Titles and nation names: Cinzel 700. Everything else: Inter, with tabular figures. Sizes: title 17, body 13 to 15,
labels 12 (never smaller), big figure 18 to 22. Corner radius: 14 panel, 10 card and button, round for circular buttons.
Shadow under floating things: offset 0 6, blur 24, black 45%. Fonts and licences are in `public/fonts/`.

## 3. Layout

| Thing | x, y, w, h | Notes |
|---|---|---|
| Nation chip | 8, 8, 236, 48 | flag, date, money, monthly change, rank. Opens Nation |
| Rail | 8, 64 + 68 per item, 60x64 | Nation, Economy, Army, World, Reform. Selected item is filled `acc` |
| Top right | 48x48, 8 apart | settings and saves, dispatches (with count), run time |
| Map buttons | right edge, 48x48, 8 apart | zoom in, zoom out, capital, lens |
| End month | 757, 350, 150, 54 | only when no panel is open |
| Notice | 80, 356, 300, 48 | one at a time, only when something needs the player; a tap goes there |
| Side panel | right edge 8 from the side, y 4 to 8, w 332 to 408 | header, tabs, cards, buttons pinned at the bottom |
| Decision card | 128, 22, 660, 368 | picture left (232), text and choices right, map dimmed |

The panel is never wider than 408, so at least 55% of the screen stays map. (The budget picture is 422; build it at 408.)
The notice takes the map screen's controls from about 15% to about 18% of the screen; measure it in the build.

## 4. Shared parts

Built once under `godot/ui/kit/`, used by every screen:

| Part | Behaviour |
|---|---|
| `theme` | the tokens above as one Godot theme |
| `button` | primary (`acc`) and secondary (`card2`); pressed state follows its own shape; disabled says why on tap |
| `tabs` | at most four, one selected |
| `card`, `stat_tile` | tile = label, big figure, one short note |
| `bar` | 8 high, filled share, optional value text |
| `slider` | label, value, effect and money line above; 48 − and + at the ends; dragging never scrolls the page |
| `panel_header` | icon or flag, title, one line under it, 48 close button |
| `side_panel` | slides in from the right; contents scroll by finger; Android Back and close do the same |
| `hud`, `rail` | §3 |
| `decision_card` | every choice on screen without scrolling where it fits, effect chips under each choice |
| `map_marker` | army counter and build price chip |

## 5. Map look

Sea `#17242f` with a `#1f3140` band along coasts, coast line `#6c8798`. Nation fills are the nation colour mixed 22%
toward `#22303c`; unowned land `#46515a`. Province lines `#10181f` 0.6 wide, national borders 2.2, the player's border
gold `#ffd36b` 2. Selected province: white outline 3 and a 22% white wash. Nation names: Cinzel, cream, dark halo.

## 6. Screens

| Screen | Panel contents | Picture |
|---|---|---|
| Map | chip, rail, map buttons, notice, End month | [map](ui_design/map.jpg) |
| Title | map backdrop, name, Continue, New game, Load, Settings | [title](ui_design/title.jpg) |
| Choose a nation | tap the map or a flag chip; nation panel with strengths, weaknesses, Play | [pick](ui_design/choose-nation.jpg) |
| Province | tiles, output bar, Build here, All buildings, Raise troops | [province](ui_design/province.jpg) |
| Economy | tabs Build, Markets, Trade. Build mode: price chips on provinces | [build](ui_design/build.jpg) |
| Nation | tabs Summary, Taxes, Spending, Aims. Sliders | [budget](ui_design/budget.jpg) |
| Army | tabs Armies, Navy, Recruit. Stances, odds, move arrow | [army](ui_design/army.jpg) |
| World | the chosen nation: tabs Standing, Treaties, War | [nation](ui_design/another-nation.jpg) |
| Reform | tabs Laws, Research, Government | [reform](ui_design/reform.jpg) |
| Decision | centred card | [decision](ui_design/decision.jpg) |

Not drawn yet: Markets, Trade, Research, Government, Ledger, News, Guide, Settings, saves, month summary, peace terms.
They use the same panel and parts; draw them before building them.

The pictures are sample data. Laws, odds, support shares and some money figures in them are invented for layout: build
each screen from real game data and leave out what the game does not have.

## 7. Build order

1. Shared parts and theme, with a sample page. Owner checks it on the phone.
2. Map screen: map look, chip, rail, map buttons, notice, End month.
3. Province panel and building.
4. Nation and Economy.
5. Army and World.
6. Reform.
7. Title, nation choice, decision card, Settings.

Each step is checked on the owner's phone before the next one.
