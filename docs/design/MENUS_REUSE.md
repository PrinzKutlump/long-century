# Military, Diplomacy, Trade: what the new design can reuse (paused 23 Dec 2026)

Branch `t/menus-mil-dip-trade` (ticket #2134, ledger B606). Not merged. The layout copies the old JS game; the owner
asked for one new design instead, so treat the drawing code as disposable and the orders and data as reusable.

## Game data each screen needs (read only, `view["menus"]`, built in `sim/LongCentury.Sim/CampaignViewMenus.cs`
## and `CampaignViewForces.cs`)
- Military: muster rows (unit, site, cost, can it be ordered, why not), queue, mobilisation preview, theatres
  (brigades by type, morale, trench, stance, objective choices, intensity, priority, hub, facing), join destinations,
  seas (our ships, enemy ships, mission, target choices). Generals come from `view.units` and `nation.leaders`.
- Diplomacy: names, per nation (government, people, provinces, rank, prestige, army, navy, industry, and what they
  would answer to improve, alliance, guarantee, influence), top ten powers, causes for war with win chance and
  infamy, our wars with score and goal. Relations and ties come from `view.diplomacy.facts`.
- Trade: world market (price, 1836 price, import share, shortage), sphere leader and follower count. Flows are
  `nation._tIm` and `nation._tEx`; totals are `nation.stat.imp` and `exp`.

## Working controls (player orders)
- Already in the game, now reachable by touch: recruit, mobilise, demobilise, theatre orders, declare war, peace
  (enforce, white, concede), improve, alliance, break alliance, guarantee, influence, subject terms.
- New on this branch: `rdest` (where new brigades join), `thmove` (move brigades), `navmission`, `navmove`
  (`CommandsForces.cs`), and diplomacy `unguar`.

## Still missing against the old game
Peace deal screen (choose terms), fabricate a claim from the map, theatre enemy estimates, supply, minister advice
and general picker, tip cards, sea blockade advice. Screen text is not yet in the string table.

## Evidence
`godot/tests/menus_old_look_test.gd` drives these with real touch events at 915x412 and 640x360.
