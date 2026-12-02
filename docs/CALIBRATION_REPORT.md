# Calibration report: game vs Correlates of War, 1836-1936

Made by `python3 tools/calibrate_cow.py` (seeds 7, 3, 11, AI-only worlds, `tools/cal_harness.js`). Engine untouched.

## Method and caveats
- Game runs replay `century.js`'s loop with no player (`newGame(null, seed)`, `monthTick`). `century.js --quiet` records (`/tmp/lc_last_run.txt`) hold only cumulative `wars` and `destroyed` every 10 years, so the harness hooks `declareWar` and nation death itself. Game wars are the wars the engine opens (any size, including colonial conquest); COW inter-state wars need 1,000 battle deaths. Expect the game to be higher.
- COW wars: Inter-State War Data v4.0 by first start year. Great-power involvement uses the set in docs/WAR_CALIBRATION.md (US, UK, France, Germany/Prussia, Austria-Hungary, Italy, Russia, Ottoman Empire, China, Japan). Game: any participant that is in that set or in `G.gp` at the declaration.
- Destroyed/formed: COW has no membership file here, so NMC v7 presence is the proxy (a state's first/last NMC year). NMC lists many micro-states, so COW counts are approximate. Game formed = newly alive tags plus Germany and Italy name changes of existing tags.
- Units. COW milper and tpop are thousands, irst is thousand tons (iron and steel combined). Game army = land units (`MEN` = 3 per unit in the engine, scale unproven), steel = annual output of steel factories (units/yr), population = `popOf` (people). No unit conversion is assumed: each series is turned into a share of the pool of the 8 largest COW powers by CINC in that year (inter-year and inter-unit safe), and ranks are compared. Ratio = game share / COW share (+0.005 smoothing).
- Game steel is steel only; COW irst also counts pig iron. Game iron ore is mined, not smelted, so it is not comparable.

Sources: Sarkees and Wayman (2010), Resort to War: 1816–2007 (inter-state and extra-state v4.0, intra-state v4.1), https://correlatesofwar.org/data-sets/cow-war/; Correlates of War Project, National Material Capabilities v7.0, https://correlatesofwar.org/data-sets/national-material-capabilities/

## (a) Wars and states per decade

Game = mean of 3 seed(s); COW inter-state counts are exact.

| Decade | COW wars | Game wars | COW GP wars | Game GP wars | COW states ended (NMC) | Game destroyed | COW states joined (NMC) | Game formed |
|---|---|---|---|---|---|---|---|---|
| 1836-39 | 0 | 2.3 | 0 | 1.3 | 0 | 1.7 | 3 | 0.0 |
| 1840s | 4 | 6.3 | 4 | 6.3 | 0 | 2.3 | 7 | 0.0 |
| 1850s | 5 | 7.0 | 3 | 6.0 | 0 | 1.0 | 5 | 0.0 |
| 1860s | 8 | 7.7 | 5 | 7.0 | 10 | 6.0 | 3 | 2.7 |
| 1870s | 4 | 7.0 | 2 | 5.7 | 3 | 3.0 | 3 | 0.3 |
| 1880s | 3 | 7.3 | 2 | 5.3 | 0 | 1.0 | 3 | 0.0 |
| 1890s | 3 | 5.7 | 3 | 5.3 | 0 | 0.3 | 3 | 0.0 |
| 1900s | 6 | 4.3 | 3 | 4.3 | 1 | 1.0 | 5 | 1.0 |
| 1910s | 10 | 4.7 | 9 | 4.7 | 1 | 0.3 | 10 | 0.0 |
| 1920s | 2 | 3.0 | 1 | 3.0 | 0 | 0.0 | 12 | 0.0 |
| 1930s | 4 | 0.7 | 2 | 0.7 | 0 | 0.0 | 1 | 0.0 |
| Total | 49 | 56.0 | 34 | 49.7 | 15 | 16.7 | 55 | 4.0 |

Per seed totals (wars / GP wars / destroyed / formed):

- seed 3: 69 / 63 / 15 / 4
- seed 7: 50 / 41 / 17 / 4
- seed 11: 49 / 45 / 18 / 4

## (b) Power rankings at 1850, 1880, 1914

### 1850: army

| Power | COW share | Game value (mean) | Game share | Ratio |
|---|---|---|---|---|
| GBR | 9% | 126 | 29% | 3.22 |
| RUS | 37% | 80 | 18% | 0.50 |
| FRA | 19% | 57 | 13% | 0.70 |
| AUS | 18% | 52 | 12% | 0.65 |
| USA | 1% | 27 | 6% | 4.76 |
| PRU | 6% | 18 | 4% | 0.74 |
| OTT | 6% | 49 | 11% | 1.76 |
| SPA | 5% | 32 | 7% | 1.42 |

Spearman rank correlation inside the pool: 0.79. Top 8 by this metric, COW: RUS, FRA, AUS, GBR, OTT, PRU, SPA, BAV. Game: GBR, CHI, RUS, FRA, AUS, OTT, SPA, USA.

### 1850: steel/iron

| Power | COW share | Game value (mean) | Game share | Ratio |
|---|---|---|---|---|
| GBR | 58% | 5,496 | 35% | 0.61 |
| RUS | 6% | 1,054 | 7% | 1.13 |
| FRA | 11% | 2,746 | 18% | 1.64 |
| AUS | 4% | 2,690 | 17% | 3.93 |
| USA | 15% | 2,146 | 14% | 0.93 |
| PRU | 5% | 864 | 6% | 1.01 |
| OTT | 0% | 0 | 0% | 1.00 |
| SPA | 1% | 615 | 4% | 2.99 |

Spearman rank correlation inside the pool: 0.81. Top 8 by this metric, COW: GBR, USA, FRA, RUS, PRU, AUS, BEL, SWE. Game: GBR, FRA, AUS, USA, RUS, SWE, PRU, SPA.

### 1850: population

| Power | COW share | Game value (mean) | Game share | Ratio |
|---|---|---|---|---|
| GBR | 11% | 194,764 | 47% | 4.28 |
| RUS | 26% | 64,836 | 16% | 0.60 |
| FRA | 14% | 36,631 | 9% | 0.66 |
| AUS | 14% | 34,278 | 8% | 0.60 |
| USA | 9% | 27,176 | 7% | 0.75 |
| PRU | 6% | 15,994 | 4% | 0.63 |
| OTT | 14% | 20,546 | 5% | 0.38 |
| SPA | 6% | 19,077 | 5% | 0.85 |

Spearman rank correlation inside the pool: 0.60. Top 8 by this metric, COW: RUS, AUS, OTT, FRA, GBR, USA, PRU, SPA. Game: CHI, GBR, RUS, FRA, AUS, JAP, USA, OTT.

### 1880: army

| Power | COW share | Game value (mean) | Game share | Ratio |
|---|---|---|---|---|
| GBR | 7% | 124 | 25% | 3.50 |
| CHI | 28% | 119 | 24% | 0.88 |
| USA | 1% | 44 | 9% | 6.13 |
| FRA | 15% | 38 | 8% | 0.53 |
| PRU | 12% | 41 | 8% | 0.71 |
| RUS | 25% | 64 | 13% | 0.53 |
| AUS | 8% | 31 | 6% | 0.84 |
| SAR | 5% | 30 | 6% | 1.28 |

Spearman rank correlation inside the pool: 0.31. Top 8 by this metric, COW: CHI, RUS, FRA, PRU, AUS, GBR, SAR, SPA. Game: GBR, CHI, RUS, USA, OTT, PRU, FRA, NED.

### 1880: steel/iron

| Power | COW share | Game value (mean) | Game share | Ratio |
|---|---|---|---|---|
| GBR | 47% | 14,732 | 22% | 0.48 |
| CHI | 0% | 0 | 0% | 0.81 |
| USA | 23% | 12,039 | 18% | 0.78 |
| FRA | 10% | 12,006 | 18% | 1.72 |
| PRU | 15% | 14,577 | 22% | 1.47 |
| RUS | 3% | 4,164 | 6% | 2.13 |
| AUS | 3% | 5,524 | 8% | 2.70 |
| SAR | 0% | 3,966 | 6% | 10.69 |

Spearman rank correlation inside the pool: 0.95. Top 8 by this metric, COW: GBR, USA, PRU, FRA, BEL, AUS, RUS, SWE. Game: GBR, PRU, USA, FRA, AUS, RUS, SAR, OTT.

### 1880: population

| Power | COW share | Game value (mean) | Game share | Ratio |
|---|---|---|---|---|
| GBR | 5% | 246,905 | 27% | 5.11 |
| CHI | 52% | 385,209 | 43% | 0.82 |
| USA | 7% | 48,593 | 5% | 0.77 |
| FRA | 5% | 40,367 | 4% | 0.85 |
| PRU | 6% | 40,414 | 4% | 0.72 |
| RUS | 14% | 82,841 | 9% | 0.67 |
| AUS | 6% | 31,833 | 4% | 0.66 |
| SAR | 4% | 26,280 | 3% | 0.75 |

Spearman rank correlation inside the pool: 0.62. Top 8 by this metric, COW: CHI, RUS, USA, PRU, AUS, FRA, JAP, GBR. Game: CHI, GBR, RUS, USA, PRU, FRA, JAP, AUS.

### 1914: army

| Power | COW share | Game value (mean) | Game share | Ratio |
|---|---|---|---|---|
| USA | 3% | 102 | 12% | 3.53 |
| PRU | 16% | 54 | 7% | 0.42 |
| GBR | 10% | 177 | 21% | 2.08 |
| RUS | 25% | 184 | 22% | 0.90 |
| CHI | 9% | 189 | 23% | 2.54 |
| FRA | 15% | 49 | 6% | 0.42 |
| AUS | 16% | 32 | 4% | 0.26 |
| JAP | 6% | 36 | 4% | 0.79 |

Spearman rank correlation inside the pool: 0.00. Top 8 by this metric, COW: RUS, PRU, AUS, FRA, GBR, CHI, SAR, JAP. Game: CHI, RUS, GBR, USA, OTT, SAR, PRU, FRA.

### 1914: steel/iron

| Power | COW share | Game value (mean) | Game share | Ratio |
|---|---|---|---|---|
| USA | 43% | 23,619 | 23% | 0.53 |
| PRU | 25% | 22,453 | 21% | 0.86 |
| GBR | 14% | 21,833 | 21% | 1.43 |
| RUS | 8% | 6,291 | 6% | 0.76 |
| CHI | 0% | 845 | 1% | 2.17 |
| FRA | 5% | 21,333 | 20% | 3.76 |
| AUS | 4% | 5,230 | 5% | 1.25 |
| JAP | 1% | 3,145 | 3% | 3.47 |

Spearman rank correlation inside the pool: 0.98. Top 8 by this metric, COW: USA, PRU, GBR, RUS, FRA, AUS, BEL, SAR. Game: USA, PRU, GBR, FRA, RUS, SAR, AUS, OTT.

### 1914: population

| Power | COW share | Game value (mean) | Game share | Ratio |
|---|---|---|---|---|
| USA | 10% | 127,128 | 10% | 1.00 |
| PRU | 7% | 60,847 | 5% | 0.72 |
| GBR | 5% | 347,338 | 28% | 5.40 |
| RUS | 18% | 120,520 | 10% | 0.55 |
| CHI | 46% | 471,218 | 37% | 0.81 |
| FRA | 3% | 53,490 | 4% | 1.22 |
| AUS | 5% | 36,168 | 3% | 0.57 |
| JAP | 5% | 44,700 | 4% | 0.70 |

Spearman rank correlation inside the pool: 0.48. Top 8 by this metric, COW: CHI, RUS, USA, PRU, AUS, JAP, GBR, SAR. Game: CHI, GBR, USA, RUS, PRU, FRA, JAP, AUS.

## Largest mismatches (one per family, ranked by |ln ratio|)

- steel/iron, 1880, SAR: COW 0.00 vs game 0.06 (|ln ratio| 2.37)
- army, 1880, USA: COW 0.01 vs game 0.09 (|ln ratio| 1.81)
- population, 1914, GBR: COW 0.05 vs game 0.28 (|ln ratio| 1.69)
- states destroyed, 1840s, all: COW 0.00 vs game 2.33 (|ln ratio| 1.20)
- wars started, 1930s, all: COW 4.00 vs game 0.67 (|ln ratio| 1.10)

## Earlier calibration findings and suggested engine parameters

The figures below come from the earlier calibration baseline. See the tables above for the regenerated results.

1. **Population of Britain, 4-5x COW (1850: 4.3x, 1880: 5.2x, 1914: 5.3x).** The game's GBR includes India (DEL/BOM etc.; `governedIndia`), COW's UKG does not. Not an engine fault: compare GBR without Indian provinces, or add an `exclude` list to this tool. If the game should show a UK-core ranking, the knob is the start population of the Indian provinces in `src/world.js` (do not edit by hand, one 83k-char line).
2. **Army size ranks (1914 rank correlation -0.02; 1880 0.45).** Continental conscript powers are at 0.35-0.4 of their COW share in 1914 (Germany, France, Austria) and Russia at 0.5-0.75, while GBR 2.7x, USA 3.7x, China 2.2x. Suggested: in `src/society.js` `soldiersWanted(c,p)` (the `solT` target), raise the target for conscription/mass-army reforms and cap it for volunteer-army governments; check `MEN` (3, `src/mil.js`) and the war-time `U.sup` upkeep in mil.js, which is what limits recruiting.
3. **War frequency after 1900 (game 8 wars in 1900-36 vs COW 22; 1910s: 3.0 vs 10, with great powers 2.7 vs 9).** The game is at or above COW in 1840-1899 (about 1.3x) then collapses. Suggested in `src/diplo.js` `aiWarMonth`: the monthly roll `rng()>.035` could rise toward .05 after 1900, the great-power edge gate `e.r<(isGP(cb.t)?1.8:1.2)` could fall toward 1.5, and `CONG_P=.3` (crisis instead of war) could fall; the war-weariness gate `c.we>10` and `COAL_AT` infamy limit also bite. Note COW counts WWI as one war, so the 1910s COW total is mostly small Balkan, Turkish, Baltic and Polish wars.

Also noted: steel output of minor and mid powers is 2-10x COW share (Austria 3.7x in 1850, Italy 10x in 1880, France 2.8x in 1914, Britain 0.5x in 1850), so steel factory output (`f._out` in `src/econ.js`, `GOODS.steel` in `src/defs.js`) is too evenly spread; China and Japan show 0 steel in 1850-80 (COW also near 0). States formed: game forms about 4 per run (Germany, Italy, Confederacy, Norway); NMC lists 55 new states in the period, mostly 1900-30 successor states, which the game does not generate.

