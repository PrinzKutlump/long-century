# Owner card decisions, 20 Dec 2026

Recorded from the owner's answers on decision cards in the project chat (20 Dec 2026, 20:44-20:45 UTC). Each decision names the tickets it releases.

## 1. Faiths: about 10 groups (N2)

Religion in 1.0 uses ten faith groups: the major branches plus the biggest regional faiths. Tickets DEM3a-DEM3d (#1466-#1469) and DEM4a-DEM4b (#1470-#1471) size to this list.

| # | Group | Note |
|---|---|---|
| 1 | Catholic | major branch |
| 2 | Protestant | major branch |
| 3 | Orthodox | major branch |
| 4 | Sunni | major branch |
| 5 | Shia | major branch |
| 6 | Jewish | major branch |
| 7 | Hindu | major branch, South Asia |
| 8 | Buddhist | major branch, East and South Asia |
| 9 | Sikh | regional, Punjab; small share, check against the source before setting numbers |
| 10 | Confucian, Shinto and folk | mixed bucket for East Asian and other folk faiths; the split can be made later |

Flags for the owner: group 9 and group 10 are the least certain. Shares per province are not set here. Each number must be sourced before it goes into data. Animist and other faiths fall into group 10 until a separate group is approved.

## 2. Bills: six big laws (N3)

**Replaced on 25 Dec 2026:** the owner chose "All laws vote, taxes stay sliders" (specs/LAWS_DESIGN.md, section 15).

Six big laws pass by bill and vote. All other laws change directly. The build plan named no list, so these six are proposed and need the owner's yes:

1. Franchise (wider suffrage)
2. Working hours limit
3. Child labour ban
4. Poor relief
5. Public schooling
6. Tariff level

Tickets POL3d1 and POL3d2 (#1475, #1476) add these rows, in data file `data/game/LAWS_BIG.json`. The tolerance law (DEM4a, #1470) is not one of the six; it changes directly.

## 3. Design notes: approved

The owner approved the three design notes. The notes are written by the worker and merged, and the owner's approval covers their content:

- Rewarded video ads only, outside the map, never during a month (ADS1a, #1505). Feeds ADS1b-ADS1e (#1506-#1509).
- Tutorial design note (UI4a, #1494). Feeds UI4b-UI4e (#1495-#1498).
- Build menu redesign design note (BUILD2a, #1510). Feeds BUILD2b-BUILD2d (#1511-#1513).

## 4. Still held (not released)

- Play account (Q13): owner said "Decide later". #1520, #1521, #1522 stay held.
- Map shapes: owner chose "Review first". #1440-#1443 and #1491-#1493 stay held until the pictures are reviewed.

## 5. Q1-Q11 mapped to tickets (B309, #1525, issue #1417)

All eleven answers are 1.0 scope, after the port completes and the hardening freeze allows new development
(issue #1417). The DD references named in #1417 are kept; where #1417 did not name a DD, the build-plan tickets
are the mapping.

| Q | Owner answer | Design ticket(s) and build-plan tickets |
|---|---|---|
| Q1 | Building and budget decisions use the game-theory evaluator first (#1341) | DD5; B273 #1341, AI1 #1447, AI2a #1444, AI2b #1445, AI2c #1446 |
| Q2 | 415 provinces before 1.0, after shapes are approved | GIS2d #862; MAP2a-d #1440-#1443, MAP3a-c #1491-#1493, MAP4a-d #1543-#1546 (B422-B426) |
| Q3 | Religion in 1.0, after the province split | DD13; DEM1a-b #1464-#1465, DEM3a-d #1466-#1469, DEM4a-b #1470-#1471 |
| Q4 | Laws pass through bills and votes | DD11; POL3a-f #1472-#1478 (B361-B367) |
| Q5 | Bonds and creditor control | DD10; FIN2a-e #1479-#1483, FIN3a-b #1484-#1485 (B368-B374) |
| Q6 | Technology prerequisites | DD12; RES2a-d #1448-#1454 (B348-B357) |
| Q7 | Months auto-advance and pause on events | CLK2a-d #1455-#1458, CLK3a-b #1459-#1460 |
| Q8 | An event card stops the game until the player chooses | CLK3a-b #1459-#1460 |
| Q9 | Ads outside the map only, never during a month, EU/UK consent, offline | ADS1a-e #1505-#1509; V24a-b #1461-#1462 |
| Q10 | Hard difficulty gives the AI a longer horizon; no resource cheats | AI3a #1486, AI3b #1487 |
| Q11 | Only the 1836 start in 1.0; later bookmarks post-1.0 | No build-plan ticket; DESIGN.md section 13 later bookmarks are post-1.0 |

Issue #1417 is closed with a comment pointing to ticket #1525 and ledger row B309. No code is changed by this
mapping; `tools/coord.py audit` is the check.
