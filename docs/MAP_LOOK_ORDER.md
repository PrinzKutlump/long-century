# Map and look: order of work and who takes it

Owner decisions, 4 Dec 2026 (#643, ledger B104–B107):

- Claude owns every map and look ticket; each ticket holds a full brief so the owner can start a Claude Sonnet or Haiku agent on it.
- The Figma map frame is redesigned as a real atlas first.
- Armies are tabletop pieces (#642).
- Map option B (#647, B108): flat atlas zoomed out, gentle tilt up close, switch in Options, auto-off below 30 fps.
- Until Friday 11 Dec 2026 at least 7 of every 10 merged changes must be visible on the phone.

Labels: `model:sonnet`, `model:haiku`, `model:opus` (Claude lead: Figma design and reviews). `ready` means its needs are met.

> **Godot (owner, 5 Dec 2026, ledger B122 and B123, #730; reworked by GD31 #733).** The map is now built in Godot. The owner decisions above all stand (atlas look, tabletop pieces, option B tilt with a switch and auto-off below 30 fps). Design work in Figma and Blender (FIG, BLN, FE3 icons) is engine-free and continues. The order below is the Godot one; the JS wave table further down is kept as a **JS reference** record and its map tickets are paused (successors in [GODOT_TICKET_MAP.md](GODOT_TICKET_MAP.md)).

## Order in Godot

| Step | Ticket | What you will see | Needs |
|---|---|---|---|
| 1 | GD1 #734 | A Godot app installs on the A56 (empty screen, our icon) | – |
| 1 | GD2 #735 | Nothing new: proof that the C# simulation runs on the phone | GD1 |
| 1 | FIG2 #559, FE3 #598, BLN tickets | Atlas frame, icons and 3D pieces for your approval (engine-free) | – |
| 2 | GD3 #736 | The province map in Godot: real shapes, owner colours, pan, pinch zoom, every tap hits (carries MAPID1, MAP1, MAP6, A11, TAPBUG1) | GD1, GIS1 data |
| 3 | GD4 #737 | Drawn borders, curved names without overlaps, relief up close, antique-atlas symbols far out, gentle tilt with the Options switch (carries FE12, FE13a, FE13b, FE14, MAPLOOK1, MAPTILT1) | GD3, atlas frame |
| 4 | GD5 #738 | You test the map on the A56: at least 30 fps panning, first taps hit, start under 5 s (Gate 1; carries PHONE2, MAPPERF2, FE28) | GD3, GD4 |
| later (G4) | GD28 #761 | Armies as tabletop pieces, fleets at sea, railways, cities and buildings as built (carries UNIT1, MAP2–MAP4, NAVBUG1) | ported war and buildings |
| later (G4) | GD18–GD24 | New screen frame, icons, UI kit and every sheet (carries FE1–FE24) | GD18 theme |


## How to start an agent (owner)

Open a new Claude Code session on this repository, pick the model the ticket's label names, and paste:

> Work on issue #NNN in PrinzKutlump/long-century. Follow its brief exactly, including "How to work". Open a pull request when the acceptance checks pass, or stop and comment on the issue if you get stuck.

Run at most 3 Sonnet and 2 Haiku agents at the same time, and at most 2 open pull requests per agent. The Claude lead (Opus) reviews every pull request against its ticket before you merge.

## Order (JS reference, 4 Dec 2026)

> **JS reference note.** Waves for the JavaScript map (PixiJS); paused on 5 Dec 2026. The Godot order is above.

| Wave | Ticket | What you will see | Model | Needs |
|---|---|---|---|---|
| 1 now | FIG2 #559 | Atlas map frame in Figma (relief, coasts, rivers, cities, army pieces) for your approval | Opus | – |
| 1 now | FE3 #598 | 40 original icons in Figma for your approval | Opus | – |
| 1 now | MAPDATA1 #144 | Nothing yet (clean map shape file) | Sonnet | – |
| 1 now | MAPFEEL1 #373 | Map drags and zooms smoothly with inertia and pinch | Sonnet | – |
| 1 now | GIS1 #631 | Real coastlines and province borders instead of straight cells | Sonnet | – |
| 1 now | FE1 #596 | One colour set from Figma across the game | Haiku | – |
| 1 now | FE2 #597 | Victorian fonts, offline | Haiku | – |
| 2 | MAP1 #114 | Map layers that fade in by zoom | Sonnet | #144 |
| 2 | MAPID1 #630 | Faster map, map modes switch instantly, every tap hits | Sonnet | #144 |
| 2 | FE4 #599 | Icons in the game | Haiku | #598 |
| 2 | FE5 #600 | Brass buttons, parchment sheets, gauges (UI kit) | Sonnet | #596, #597 |
| 3 | FE12 #607 | Drawn country and province borders | Sonnet | #630, #114 |
| 3 | FE14 #609 | Curved nation names, no overlapping labels | Sonnet | #114, #597 |
| 3 | UNIT1 #566 | Armies as tabletop pieces, fleets as hull seals | Sonnet | #114 |
| 3 | FE6 #601 | Component gallery for review | Haiku | #600 |
| 3 | FE7 #602 | New screen frame: rail, top bar, sheets over the map | Sonnet | #600, approved V3-1 |
| 3 | FE9 #604 | Tap any number to see its causes | Sonnet | #600 |
| 3 | UIB1 #632 | (Groundwork for translation) | Haiku | #600 |
| 3 | MAPPERF2 #350 | (Sharpness and speed settings measured) | Haiku | #114 |
| 3 | MAP6 #503 | (Memory guard for cheaper phones) | Haiku | #630 |
| 4 | FE13a #608 | Antique-atlas symbols when zoomed out | Sonnet | #114, atlas frame |
| 4 | MAP2 #115 | Armies march and fleets sail day by day | Sonnet | #566 |
| 4 | MAP3 #116 | Railways, cities and buildings (small 3D-looking models) appear as built | Sonnet | #114, #599; art BLN5 #565 |
| 4 | MAPTILT1 #648 | Map leans back up to 30° when zoomed in (option B), pieces upright | Sonnet | #373, #630, #114 |
| 4 | FE8 #603 | Rail buttons switch map mode with their sheet | Sonnet | #602, #630 |
| 4 | FE10 #605 | One alert line, most serious first | Sonnet | #602 |
| 5 | FE13b #644 | Painted relief up close | Sonnet | #608, BLN2 #562 |
| 5 | FE17–FE24 #612–#619 | New sheets, each after you approve its Figma frame | Sonnet / Haiku | #602, #604 |
| 5 | FE28 #623 | Performance pass on the A56 | Sonnet | map waves |
| Gate P | – | You play 30 minutes on the A56 and say yes | You | waves 1–5 |
| After | FE25–FE27, FE29 #620–#622, #624 | Colour-blind modes, text size, motion, old pages removed | Sonnet / Haiku | Gate P |

Merged into others (closed): FE11 → MAPID1, FE15 → UNIT1, FE16 → MAPFEEL1. MAPLOOK1 #374 is an umbrella for FE12, FE13a, FE13b.

## Visible-work rule (until Friday 11 Dec 2026, B106)

Of every 10 pull requests merged, at least 7 must change something the owner can see on the phone. In Godot (5 Dec 2026) the rule applies to G1 map work from GD3 on; GD1, GD2 and the plan tickets GD0 and GD31 are the plumbing it allows, because the old app is frozen. Plumbing (CI, docs, ledger, tooling) waits unless it fixes a broken build. The Claude lead counts this in the progress board each review.
