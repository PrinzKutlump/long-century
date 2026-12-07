# Figma file: tokens and landscape frames (FIG1, #558, B94)

File: https://www.figma.com/design/tLo35jE5dCcfGmdLxDPT5A (page "Design System").

- **Colour:** collections "Color Day" and "Color Night" with the same 10 names (paper, glass, ink, gold, brass-deep, crimson, sea, good, muted, on-gold), from `docs/ART_STYLE_GUIDE.md`. The free Figma plan allows one mode per collection, so Day and Night are two collections.
- **Layout:** collection "Layout": spacing 4/8/12/16, radius 4/8, rail width 56, strip height 36, tap minimum 44.
- **Components:** Button (Primary, Secondary, Danger), RailTab (Default, Active), StatChip, Panel. Fills and radii are bound to the variables.
- **Frames:** 915x412 and 640x360 with rail, top strip, map area and side panel.
- **Fonts:** EB Garamond for text, Inter for numbers. IM Fell English SC is not in Figma, so headings use EB Garamond Bold for now.

Measured against the rules:

| Frame | Map share with panel open (rule: 55% or more) | Rail plus strip (rule: 15% or less) |
|---|---|---|
| 915x412 | 60% | 14.3% |
| 640x360 | 57% | 17.9% |

At 640x360 the chrome share is over 15%. Fixing it needs a rail under 48 px or a strip under 32 px, which breaks the 44 px tap rule; **owner decided 4 Dec 2026: 18% is allowed at 640x360** (the 15% rule stays for 915x412).

## Icon set FE3 (#598, B99)

Frame "Icon set FE3" on page "Design System", node id `43:10` (https://www.figma.com/design/tLo35jE5dCcfGmdLxDPT5A?node-id=43-10). 40 original line icons, each a 24x24 component named `Icon/<name>`: 1.8 px round stroke, single colour ink `#2c221e` (bound to the Color Day "ink" variable), small solid accents only. Tint on walnut with `#f0dc8c` by overriding the stroke; the frame has a 20 px walnut preview band. Drawn by hand as SVG, no third-party set. Owner approval pending in Figma.

- Rail (6): map-globe, nation-crown, trade-scales, army-sabres, envoys-letter, study-book
- Goods (12): grain, cotton, cloth, coal, iron, steel, timber, wine, tea, machinery, arms, luxury
- Units (6): infantry, cavalry, artillery, ironclad, sailship, transport
- Buildings (8): factory, mine, farm, port, fort, railway-station, university, barracks
- Alerts and states (8): war, unrest, famine, debt, trend-up, trend-down, warning, locked

Weakest at 20 px: army-sabres, cavalry, railway-station.
