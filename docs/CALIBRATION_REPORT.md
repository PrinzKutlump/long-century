# Calibration report: game vs Correlates of War, 1836–1936

Generated with `python3 tools/calibrate_cow.py` using AI-only worlds and seeds 7, 3, 11.

## Provenance
- Game build `long-century.html`, Node `v24.22.3`. The JavaScript read by the harness has SHA-256 `1a38e0cf2835f22885ea1327e9d6fdd89d0e67ac3c43a3498569ffdec004af9b`.
- COW summary schema 1, `cow_summary.json`, SHA-256 `e6c6a7a1d81b79c7b13af2cc9a469c46b8ef0f9cb4e6db454a69fb3d86dcea0d`.
- Latest engine or build-input commit in the checkout at report generation `d7093dd4e9ada05619bc48cb148385b444d7d3f2`.
- Build command `python3 build.py`. Set `LC_BUILD=dist/long-century.html` when running the report.

## Method and caveats
- The harness replays 1,200 months from January 1836 up to January 1936 with no player. The COW war counts include starts in 1936. The 1930s row therefore covers 1930–35 in the game and 1930–36 in COW.
- Game wars are formal declarations of any size. COW series use their published definitions, including a 1,000 battle-death threshold. The historical aggregate dates each war by its first start year.
- Great-power involvement uses the country set in [WAR_CALIBRATION.md](WAR_CALIBRATION.md). A game war also qualifies if any participant was in `G.gp` at declaration.
- COW state entries and exits use first and last years of NMC v7 coverage as a proxy. Game formations count newly alive tags and the Germany and Italy name changes.
- COW military personnel and population are reported in thousands. COW iron and steel is reported in thousand tons and includes pig iron. Game measures are land units, population in the engine's units, and annual steel factory output.
- Shares use the eight countries with the highest COW CINC in each snapshot year. The same pool is used on the game side. Ratios use `(game share + 0.005) / (COW share + 0.005)`.

Sources: Sarkees and Wayman (2010), Resort to War: 1816–2007 (inter-state and extra-state v4.0, intra-state v4.1), https://correlatesofwar.org/data-sets/cow-war/; Correlates of War Project, National Material Capabilities v7.0, https://correlatesofwar.org/data-sets/national-material-capabilities/

## (a) Wars and states per decade

Game = mean of 3 seed(s). Both war columns in this table count inter-state wars.

| Decade | COW wars | Game wars | COW GP wars | Game GP wars | COW states ended (NMC) | Game destroyed | COW states joined (NMC) | Game formed |
|---|---|---|---|---|---|---|---|---|
| 1836-39 | 0 | 3.3 | 0 | 1.3 | 0 | 1.7 | 3 | 0.0 |
| 1840s | 4 | 6.3 | 4 | 6.3 | 0 | 2.3 | 7 | 0.0 |
| 1850s | 5 | 7.0 | 3 | 6.0 | 0 | 1.0 | 5 | 0.0 |
| 1860s | 8 | 6.7 | 5 | 6.0 | 10 | 6.0 | 3 | 2.7 |
| 1870s | 4 | 7.0 | 2 | 5.7 | 3 | 3.0 | 3 | 0.3 |
| 1880s | 3 | 7.3 | 2 | 5.3 | 0 | 1.0 | 3 | 0.0 |
| 1890s | 3 | 5.7 | 3 | 5.3 | 0 | 0.3 | 3 | 0.0 |
| 1900s | 6 | 4.3 | 3 | 4.3 | 1 | 1.0 | 5 | 1.0 |
| 1910s | 10 | 4.7 | 9 | 4.7 | 1 | 0.3 | 10 | 0.0 |
| 1920s | 2 | 3.0 | 1 | 3.0 | 0 | 0.0 | 12 | 0.0 |
| 1930s | 4 | 0.7 | 2 | 0.7 | 0 | 0.0 | 1 | 0.0 |
| Total | 49 | 56.0 | 34 | 48.7 | 15 | 16.7 | 55 | 4.0 |

### War starts by category

The engine civil-war marker takes precedence. Otherwise, two living, independent belligerents count as inter-state.
A declaration involving a subject, absent belligerent, or unowned target counts as extra-state.
Independence is a proxy for COW system membership. Counts include opening wars and exclude peaceful claims and local revolts outside a formal war.

| Decade | COW inter-state | Game inter-state | COW extra-state | Game extra-state | COW intra-state | Game intra-state |
|---|---|---|---|---|---|---|
| 1836-39 | 0 | 3.3 | 4 | 0.0 | 5 | 0.0 |
| 1840s | 4 | 6.3 | 11 | 0.0 | 17 | 0.0 |
| 1850s | 5 | 7.0 | 12 | 0.0 | 8 | 0.0 |
| 1860s | 8 | 6.7 | 11 | 0.0 | 23 | 1.0 |
| 1870s | 4 | 7.0 | 14 | 0.0 | 12 | 0.0 |
| 1880s | 3 | 7.3 | 12 | 0.0 | 4 | 0.0 |
| 1890s | 3 | 5.7 | 22 | 0.0 | 16 | 0.0 |
| 1900s | 6 | 4.3 | 15 | 0.0 | 9 | 0.0 |
| 1910s | 10 | 4.7 | 8 | 0.0 | 17 | 0.0 |
| 1920s | 2 | 3.0 | 7 | 0.0 | 20 | 0.0 |
| 1930s | 4 | 0.7 | 4 | 0.0 | 8 | 0.0 |
| Total | 49 | 56.0 | 120 | 0.0 | 139 | 1.0 |

### Game state losses by cause

Counts are means per seed. Attribution uses the engine action that removed the last province. NMC membership exits give only a total. Unattributed losses remain visible.

| Decade | conquest | annexation | plebiscite | unification | rebellion | unattributed |
|---|---|---|---|---|---|---|
| 1836-39 | 1.7 | 0.0 | 0.0 | 0.0 | 0.0 | 0.0 |
| 1840s | 2.3 | 0.0 | 0.0 | 0.0 | 0.0 | 0.0 |
| 1850s | 1.0 | 0.0 | 0.0 | 0.0 | 0.0 | 0.0 |
| 1860s | 2.7 | 0.0 | 2.0 | 1.0 | 0.3 | 0.0 |
| 1870s | 1.7 | 0.0 | 0.3 | 1.0 | 0.0 | 0.0 |
| 1880s | 1.0 | 0.0 | 0.0 | 0.0 | 0.0 | 0.0 |
| 1890s | 0.3 | 0.0 | 0.0 | 0.0 | 0.0 | 0.0 |
| 1900s | 1.0 | 0.0 | 0.0 | 0.0 | 0.0 | 0.0 |
| 1910s | 0.3 | 0.0 | 0.0 | 0.0 | 0.0 | 0.0 |
| 1920s | 0.0 | 0.0 | 0.0 | 0.0 | 0.0 | 0.0 |
| 1930s | 0.0 | 0.0 | 0.0 | 0.0 | 0.0 | 0.0 |
| Total | 12.0 | 0.0 | 2.3 | 2.0 | 0.3 | 0.0 |

### Per-seed totals

| Seed | inter-state | extra-state | intra-state | All wars | All GP wars | Destroyed | Formed |
|---|---|---|---|---|---|---|---|
| 3 | 69 | 0 | 1 | 70 | 63 | 15 | 4 |
| 7 | 50 | 0 | 1 | 51 | 41 | 17 | 4 |
| 11 | 49 | 0 | 1 | 50 | 45 | 18 | 4 |

## (b) Game wars and states by region

Each event is counted once. War starts use the goal province, then the goal country's capital, then the defender's capital at declaration. A state loss uses the last province lost, or its pre-tick capital when the transfer is unobserved. Formation and unification renames use the new capital.

East Asia includes Southeast Asia. The Middle East includes Egypt and the Caucasus. Other covers Oceania and parts of Central and North Asia. Counts are means per seed.

Historical regional counts are unavailable in the checked-in summary.
The COW war codebooks combine South and East Asia into an Asia category, and inter-state combat can cover multiple regions.
A comparison on these six regional definitions needs historical theatre attribution and a compatible counting rule.
[COW war codebooks](https://correlatesofwar.org/data-sets/cow-war/)

| Region | inter-state | extra-state | intra-state | conquest | annexation | plebiscite | unification | rebellion | unattributed | Formed |
|---|---|---|---|---|---|---|---|---|---|---|
| Europe | 16.3 | 0.0 | 0.0 | 2.7 | 0.0 | 2.3 | 2.0 | 0.0 | 0.0 | 3.0 |
| Middle East | 5.0 | 0.0 | 0.0 | 0.3 | 0.0 | 0.0 | 0.0 | 0.0 | 0.0 | 0.0 |
| South Asia | 17.3 | 0.0 | 0.0 | 4.0 | 0.0 | 0.0 | 0.0 | 0.0 | 0.0 | 0.0 |
| East Asia | 5.0 | 0.0 | 0.0 | 1.0 | 0.0 | 0.0 | 0.0 | 0.0 | 0.0 | 0.0 |
| Americas | 1.7 | 0.0 | 1.0 | 1.0 | 0.0 | 0.0 | 0.0 | 0.3 | 0.0 | 1.0 |
| Africa | 8.7 | 0.0 | 0.0 | 1.7 | 0.0 | 0.0 | 0.0 | 0.0 | 0.0 | 0.0 |
| Other | 2.0 | 0.0 | 0.0 | 1.3 | 0.0 | 0.0 | 0.0 | 0.0 | 0.0 | 0.0 |

## (c) Power rankings at 1850, 1880, 1914

### Britain and British India

British India covers British-owned provinces on the South Asia map, including Burma when held, with Afghanistan and Ceylon excluded.
Land units are split by station because the engine lacks a recruitment origin for every unit.
Britain retains its other holdings. The COW snapshot pool supplies no separate historical British India population or army series.
Steel uses the full Britain total.

| Year | Britain population | Britain land units | British India population | British India land units |
|---|---|---|---|---|
| 1850 | 28,605.6 | 103.7 | 166,158.8 | 22.3 |
| 1880 | 35,345.3 | 111.0 | 211,559.9 | 13.3 |
| 1914 | 65,880.2 | 172.0 | 281,458.2 | 5.0 |

### 1850: army

| Power | COW share | Game value (mean) | Game share | Ratio |
|---|---|---|---|---|
| GBR | 9% | 104 | 25% | 2.80 |
| RUS | 37% | 80 | 19% | 0.52 |
| FRA | 19% | 57 | 14% | 0.74 |
| AUS | 18% | 52 | 12% | 0.68 |
| USA | 1% | 27 | 6% | 5.00 |
| PRU | 6% | 18 | 4% | 0.78 |
| OTT | 6% | 49 | 12% | 1.85 |
| SPA | 5% | 32 | 8% | 1.49 |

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
| GBR | 11% | 28,606 | 12% | 1.08 |
| RUS | 26% | 64,836 | 26% | 0.99 |
| FRA | 14% | 36,631 | 15% | 1.07 |
| AUS | 14% | 34,278 | 14% | 0.98 |
| USA | 9% | 27,176 | 11% | 1.21 |
| PRU | 6% | 15,994 | 6% | 1.01 |
| OTT | 14% | 20,546 | 8% | 0.61 |
| SPA | 6% | 19,077 | 8% | 1.36 |

Spearman rank correlation inside the pool: 0.79. Top 8 by this metric, COW: RUS, AUS, OTT, FRA, GBR, USA, PRU, SPA. Game: CHI, RUS, FRA, AUS, JAP, GBR, USA, OTT.

### 1880: army

| Power | COW share | Game value (mean) | Game share | Ratio |
|---|---|---|---|---|
| GBR | 7% | 111 | 23% | 3.22 |
| CHI | 28% | 119 | 25% | 0.90 |
| USA | 1% | 44 | 9% | 6.29 |
| FRA | 15% | 38 | 8% | 0.55 |
| PRU | 12% | 41 | 9% | 0.73 |
| RUS | 25% | 64 | 13% | 0.54 |
| AUS | 8% | 31 | 6% | 0.87 |
| SAR | 5% | 30 | 6% | 1.31 |

Spearman rank correlation inside the pool: 0.43. Top 8 by this metric, COW: CHI, RUS, FRA, PRU, AUS, GBR, SAR, SPA. Game: CHI, GBR, RUS, USA, OTT, PRU, FRA, NED.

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
| GBR | 5% | 35,345 | 5% | 1.03 |
| CHI | 52% | 385,209 | 56% | 1.06 |
| USA | 7% | 48,593 | 7% | 0.98 |
| FRA | 5% | 40,367 | 6% | 1.08 |
| PRU | 6% | 40,414 | 6% | 0.91 |
| RUS | 14% | 82,841 | 12% | 0.86 |
| AUS | 6% | 31,833 | 5% | 0.84 |
| SAR | 4% | 26,280 | 4% | 0.95 |

Spearman rank correlation inside the pool: 0.93. Top 8 by this metric, COW: CHI, RUS, USA, PRU, AUS, FRA, JAP, GBR. Game: CHI, RUS, USA, PRU, FRA, JAP, GBR, AUS.

### 1914: army

| Power | COW share | Game value (mean) | Game share | Ratio |
|---|---|---|---|---|
| USA | 3% | 102 | 12% | 3.55 |
| PRU | 16% | 54 | 7% | 0.42 |
| GBR | 10% | 172 | 21% | 2.03 |
| RUS | 25% | 184 | 23% | 0.90 |
| CHI | 9% | 189 | 23% | 2.56 |
| FRA | 15% | 49 | 6% | 0.42 |
| AUS | 16% | 32 | 4% | 0.27 |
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
| USA | 10% | 127,128 | 13% | 1.27 |
| PRU | 7% | 60,847 | 6% | 0.91 |
| GBR | 5% | 65,880 | 7% | 1.39 |
| RUS | 18% | 120,520 | 12% | 0.70 |
| CHI | 46% | 471,218 | 48% | 1.04 |
| FRA | 3% | 53,490 | 5% | 1.53 |
| AUS | 5% | 36,168 | 4% | 0.72 |
| JAP | 5% | 44,700 | 5% | 0.87 |

Spearman rank correlation inside the pool: 0.69. Top 8 by this metric, COW: CHI, RUS, USA, PRU, AUS, JAP, GBR, SAR. Game: CHI, USA, RUS, GBR, PRU, FRA, JAP, AUS.

## Three largest mismatches

The largest cell in each family is ranked by absolute log ratio. Snapshot shares qualify when either share is at least 5%. War comparisons use the largest difference across the three categories. Event counts use +1 smoothing and full decades only.

- **extra-state war starts, 1890s.** COW 22.00 and game 0.00. Absolute log ratio 3.14.
- **steel/iron, 1880, SAR.** COW 0.10% and game 5.92%. Absolute log ratio 2.37.
- **army, 1880, USA.** COW 1.05% and game 9.27%. Absolute log ratio 1.84.

## Earlier headline findings after the split

1. **Britain's population.** Removing British India gives Britain-to-COW population share ratios of 1.08× in 1850, 1.03× in 1880, 1.39× in 1914. These ratios retain Britain's other holdings.
2. **Army ranks.** The COW-pool rank correlations after separating units stationed in British India are 0.43 in 1880, 0.00 in 1914.
3. **War starts after 1900.** Game means compared with COW counts for 1900 onward are inter-state 12.7 to 22, extra-state 0.0 to 34, intra-state 0.0 to 54. The 1910s inter-state count is 4.7 in the game and 10 in COW.

