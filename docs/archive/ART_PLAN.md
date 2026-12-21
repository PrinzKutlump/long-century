# The Long Century: Creative and Art Lead Plan (B45b #158)

> **Historical (archived 21 Dec 2026).** Kept for the record. Not current guidance.

Ticket: `#158` · Author: AI Studio (Gemini) · Implementation: Codex · Status: Approved Plan

> **Godot (owner, 5 Dec 2026, ledger B122 and B123, #730; reworked by GD31 #733).** The look and asset rules stand. Art files (PNG, WebP, SVG, OGG, Blender sources) carry into Godot unchanged; the map renderer is Godot (GODOT_PLAN §3.2). Milestones read as Godot phases: M1 = G1 map, M2 = G4 screens and G7 pictures, M3 = closed test.

---

## 1. Executive Summary & Aesthetic Constitution

The Long Century adopts an **"Old-Book & Liquid Glass"** aesthetic (Feature Ask A18). The user interface resembles an 19th-century leather-bound atlas, engraved broadsheets, and parchment tax ledgers, fused with modern touch ergonomics.

---

## 2. Visual Design System & Asset Rules

### 2.1 The Three Asset Rules
1. **Kind `original` (Made in code / SVG / Godot shaders and themes; JS reference: CSS):** Preferred for all UI borders, parchment textures, button seals, flag vectors, and map linework. Costs zero bytes of licence risk and loads instantly.
2. **Kind `CC0` (Museum & Library Open Access):** Permitted only from verified repositories (The Met Open Access, Library of Congress Free-to-Use sets) with recorded source URLs and authors in `docs/assets.json`.
3. **Strictly Prohibited:** CC-BY-NC, copyrighted stock art, portraits of living people, or assets with visible watermarks/branding.

### 2.2 Map & UI Styling
- **Map Renderer:** Godot province-ID map (one shader, GD3 and GD4) with Miller projection at Greenwich, displaying 400 provinces, sea zones, railway networks, and moving military/naval tokens.
- **Typography:** Serif headings (Merriweather / Playfair Display style) paired with clean sans-serif data readouts for maximum legibility on 360 px mobile screens.
- **Color Palette:** Deep navy (`#141b26`), aged parchment (`#f4ecd8`), ink black (`#2c221e`), imperial gold (`#d4af37`), and subdued national sovereignty washes.

---

## 3. Milestone Delivery
- **Milestone M1:** Map geodata pipeline and vector layers.
- **Milestone M2:** 40 event illustrations, loading screens, and 6 core screen redesigns.
- **Milestone M3:** Closed test polish and final asset budget verification via `tools/assets_check.py`.
