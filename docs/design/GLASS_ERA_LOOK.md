# Glass panels and era map look (tickets #2034 GLS1, #2035 ERA1)

Status: owner chose on cards, 22 Dec 2026. Panels: **A, liquid glass**. Map: **ground stays, pieces change**. Both ship in 1.0.
Ledger: B130 (panels), B129 (map eras). Screens and pictures: `/mnt/project-files/design/glass-era-2026-12-22/`.

## 1. Panels (GLS)

Plain words: menus and panels look like pale parchment seen through glass. A thin gold edge and a soft light line on the top edge make them stand out from the map.

### Values (one shared Theme, `godot/ui/theme.tres`)
| Role | Fill | Border | Notes |
|---|---|---|---|
| Top bar and left rail | `#f4ecd8` at 84% | 1 px `#9b7820` at 55% | inner top light `#ffffff` at 70% |
| Panel (sheets, title, settings, ledger) | `#f4ecd8` at 86% | 1 px `#9b7820` at 70%, corner radius 6 | inner top light `#ffffff` at 75%, outer halo `#f4ecd8` at 25%, 3 px |
| Button | gradient `#f9f3e3` to `#e9dcb9` | 1 px `#9b7820` | text `#2c221e` |
| Primary button | `#d4af37` | 1 px `#9b7820`, radius 4 | text `#2c221e` |
| Row divider | none | 1 px `#9b7820` at 30% | |

Body text is `#2c221e` on `#f4ecd8`: about 13:1, above the 4.5:1 rule. The glass test checks it.

### Cost on phones (the reason it is not real blur)
- No live blur. The panels sit over a pre-blurred copy of the map strip, made once when the map opens and refreshed only when the zoom settles.
- Low Detail (`ART_STYLE_GUIDE.md` section 2, under 6 GB RAM) uses solid `#f4ecd8` with no transparency and no pre-blur.
- Targets: the map keeps 60 fps on the A56 with the glass panels open (the existing frame test covers it).

### Screens, in order
1. Shell: top bar, left rail, side panel (GLS3).
2. Title and settings (GLS4).
3. Ledger page and the economy sheet (GLS4).
Other sheets follow in later tickets, using the same theme; no screen sets its own panel colour.

### Art
No image files. Edges, gradients and the light line are Theme style boxes drawn by Godot. Record in `docs/ASSETS.md` as kind `original` (see that file's register).

## 2. Map look (ERA)

Plain words: the province colours and borders stay the same in every era, so each nation is easy to find. Only the army and fleet pieces, and the map frame, change style with the era.

### Eras (boundaries from `ART_STYLE_GUIDE.md`; owner to confirm, see open questions)
| Era | Years | Army piece | Fleet piece |
|---|---|---|---|
| 1 | 1836 to 1847 | engraved block with fine hatching, ivory with sepia outline | hull with ink outline |
| 2 | 1848 to 1870 | lithograph block with a dark base and white stripe | hull with a mast |
| 3 | 1871 to 1913 | chromolithograph block, brass edge, black base | dark hull with gilt trim |
| 4 | 1914 to 1936 | flat square in the nation's colour, white outline and bar | flat chevron |

### Fixed across eras
- Ground colour per nation (from the 1871 colours), sea colour, province borders.
- Owner colour is the same in every era, so reading owners never changes.
- No texture on the map ground itself.
- The look changes only the picture. Province ids and the simulation are untouched.

### Switch
The era changes on 1 January of the boundary year, using the campaign's current month. The change is instant; no animation.

Open for the owner: how the map frame looks in each era. Its drawing is not specified yet.

## 3. Tickets

| Ticket | Summary |
|---|---|
| #2034 GLS1 | umbrella for panels |
| GLS2 | Theme style boxes and the glass test |
| GLS3 | shell top bar, rail and side panel |
| GLS4 | title, settings, ledger, economy sheet |
| #2035 ERA1 | umbrella for the map look |
| ERA2 | era function and style table |
| ERA3 | piece drawing per era |
| ERA4 | wire the era into the map |

## 4. Tests
Each ticket names its own test. Run only that test file: `godot --headless --path godot --script res://tests/<name>.gd`. The full run belongs to CI.

## 5. Open questions for the owner
1. Confirm the era boundaries (1847/1848, 1870/1871, 1913/1914).
2. The colour-blind palettes and the A56 phone check come after the tickets are built, not before.
