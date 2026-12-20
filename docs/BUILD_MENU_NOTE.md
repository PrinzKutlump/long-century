# Build menu redesign design note (BUILD2a)

Status: the owner approved the build menu redesign note on the 20 Dec 2026 card. This note feeds BUILD2b, BUILD2c and BUILD2d (#1511 to #1513).
It builds on the earlier research and tap targets in [BUILD2_DESIGN.md](BUILD2_DESIGN.md); this is the short delivery note for the three Godot screen tickets.
It changes no game rules or save format by itself.

## 1. Problem and target

The old build flow had three places (Works page, Build mode on the map, Works board), and the queue and the treasury were on different screens. The redesign has one build flow in `godot/ui/build_mode.gd` (three screens, delivered by BUILD2b, BUILD2c and BUILD2d):

| Target | Check |
|---|---|
| One building in one province | 3 taps or fewer |
| One building in many provinces | 5 taps or fewer |
| Money always visible while building | treasury, queued cost and monthly spend on the queue strip |
| Never a surprise | every refused order says why in plain English; Undo; confirm only for costly or irreversible orders |
| Phone landscape | 640x360 and 915x412, 44 px targets, map at least 55% of the width, no overflow at 125% text |

## 2. Screen 1 (BUILD2b): Build lens and "Build best"

- Add a **Build lens**: provinces coloured green by the best payback of anything buildable there (dark under 3 years, light 3 to 8, pale over 8, grey none), with a row of building chips to filter. Colours come from the existing `bldPay` numbers, worked out once a month, never every frame.
- Every lens has a list twin sorted by payback for players who prefer reading.
- Tapping a province opens its province card with one big **Build best** button: building, cost and payback in years. One tap queues it.
- **More** opens the top three buildings for that province and the full list grouped Economy, Military, Society, disabled entries greyed with their plain-English reason ("highest level", "no farm", "no free slot until May").
- The AI already uses `bldBest` and its budget; the player's lens uses the same numbers, so no nation gets a special path.

## 3. Screen 2 (BUILD2c): Rule sheet, queue strip and money bar

- A **Rule** sheet helps with many provinces at once: building, target (all eligible, this region, farm provinces, or provinces painted on the map),
  best payback first, monthly budget, reserve, and once or keep going. It previews the total: "17 orders, about 43k, 6 start now, 11 wait",
  and has quick batches of 5, 10 or as many as affordable.
- Standing rules run each month while money and slots allow, stop at the target level, stop when the next build pays back in over 10 years, and can be paused or deleted. Every order is logged in the dispatches.
- One **queue strip** at the bottom of the map and the Works page: treasury, queued cost, monthly spend, slots used/total. It turns red when the queue cannot be paid within 6 months within the existing warning style.
- The strip opens the queue: drag to reorder, swipe to cancel, standing rules on top with Pause, and Undo for the last order of the day. Orders waiting for money or a slot are shown faintly on the map and start by themselves.
- At most three **suggestions** at the top of the queue from real shortages and existing minister advice; one tap queues one.

## 4. Screen 3 (BUILD2d): One flow and cleanup

- Merge the old Build mode and Works board into this one build flow and one queue; remove the Grid and By-province tabs from the Works page. The Works page keeps the queue, rules, suggestions and a "By building" table for experts.
- Keep every disabled button labelled with its reason, and confirm only when an order costs more than about 10% of the treasury.
- Deliver one screen acceptance test for `godot/ui/build_mode.gd` at 915x412 and 640x360 with the tap counts in section 1; remove the old build-mode and works-board test expectations that this flow replaces.

## 5. Save, speed and hash

- Standing rules are stored in the player's nation as a short saved list; old saves load with no rules. The save schema version changes only if a save-format ticket says so.
- Build lens colours and suggestions are worked out monthly from cached `bldPay` values, not per frame.
- Seed-7 state hash is unchanged by the design; AI building is untouched and the stress run uses no player rules. If a later PR changes the hash, it must name the reason and update the pin.

## 6. Same rules for every nation

The build flow reads only `bldPay`, `bldCan`, budget and queue state; no nation-tag check or special case is allowed. Every nation, player or AI, uses the same buildings, costs, payback and slot rules.
