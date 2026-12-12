# Godot campaign view contract (GD17v, #1120, ledger B208)

The screens in the Godot port read one frozen view of the campaign. This file lists every field of that view,
its type and units, and the JS line it comes from. The answer key for the screens is
`godot/tests/fixtures/campaign_view_seed7.json`, written by `tools/export_view_fixture.mjs` from the JS engine
(seed 7, nation SWI, month 1200). Nothing in that file is typed by hand; re-run the tool to refresh it.

GD17c #998 must make the C# `CampaignView` produce exactly these fields, with the same values as the fixture.

## Fields (JS `campaignView()`, `src/turn.js` lines 60 to 68)

| Field | Type | Units / meaning | JS source |
|---|---|---|---|
| `month` | integer | Month index since the start of the game (`G.t`). The fixture is at 1200 | `src/turn.js:65` (`G.t`) |
| `country` | string | Nation tag, three letters (`country.tag`), e.g. `"SWI"` | `src/turn.js:65` (`country.tag`) |
| `name` | string | Display name of the nation (`country.n`), e.g. `"Switzerland"` | `src/turn.js:65` (`country.n`) |
| `treasury` | number (double) | Pounds sterling in the treasury (`country.tr`), not rounded | `src/turn.js:65` (`country.tr`) |
| `decision` | object or null | The pending decision card, or `null` when none is waiting | `src/turn.js:66` |
| `decision.title` | string | Title of the pending card (`card.title`) | `src/turn.js:66` (`card.title`) |
| `decision.month` | integer | Month the card was raised (`card.t`) | `src/turn.js:66` (`card.t`) |

`campaignView()` returns `null` when no player is set (`src/turn.js:61`). The fixture always has a player.

Every field is read-only in the view: JS freezes the object (`Object.freeze`, `src/turn.js:64`) and so must the C# view.

## What the fixture covers

- `month` 1200, `country` "SWI", `name` "Switzerland", `treasury` 2082304.3600675007, `decision` null.
- The decision object is `null` at month 1200. Screen tests for a live card need a second fixture or a month with
  a pending card; that is not in this ticket.

## Gap: fields the screens name but the JS view does not have yet

The screen tickets were written against "CampaignView", but the JS `campaignView()` above has only the seven
fields listed. These screens need more numbers, and nothing in this contract supplies them yet:

- Economy, trade and research sheets (#999, #1000): budget, debt, production, prices, research queue.
- Politics and diplomacy sheets (#1001): government, parties, relations.
- Military sheet and armies/fleets on the map (#1002, #1072): every army and fleet with its position.

These are not added here. Adding them means either extending the JS view (a frozen engine, so no) or
exporting them read-only from the game state `G` in the fixture tool. That choice and the field list belong to a
follow-up contract ticket, decided by the owner before the dependent screens are claimed.
