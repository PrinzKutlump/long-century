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

Six big laws pass by bill and vote. All other laws change directly. The build plan named no list, so these six are proposed and need the owner's yes:

1. Franchise (wider suffrage)
2. Working hours limit
3. Child labour ban
4. Poor relief
5. Public schooling
6. Tariff level

Tickets POL3d1 and POL3d2 (#1475, #1476) add these rows, in data file `data/export/LAWS_BIG.json`. The tolerance law (DEM4a, #1470) is not one of the six; it changes directly.

## 3. Design notes: approved

The owner approved the three design notes. The notes are written by the worker and merged, and the owner's approval covers their content:

- Rewarded video ads only, outside the map, never during a month (ADS1a, #1505). Feeds ADS1b-ADS1e (#1506-#1509).
- Tutorial design note (UI4a, #1494). Feeds UI4b-UI4e (#1495-#1498).
- Build menu redesign design note (BUILD2a, #1510). Feeds BUILD2b-BUILD2d (#1511-#1513).

## 4. Still held (not released)

- Play account (Q13): owner said "Decide later". #1520, #1521, #1522 stay held.
- Map shapes: owner chose "Review first". #1440-#1443 and #1491-#1493 stay held until the pictures are reviewed.
