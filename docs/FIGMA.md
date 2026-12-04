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
