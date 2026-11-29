# History lead plan (B45c, #159)

Status: **Draft**, not approved. Completed with sourced regional timelines (1836–1936), ~12 ranked region-triggered events for each of the five hero nations (60 total), and the full audit of all 104 events and 79 dispatches (`HI7`) for owner review.

Goal: historical events and dispatches for the whole world written from reference & primary sources (`DeepSeek` drafts remain retired per ledger B8, `#56`).

## 1. Core design rules (`FX5`, `MASTER_PLAN` rule 1)

1. **Triggers use region tables (`REGION`, `REG_OF` in `src/defs.js`) and world state, never nation tags.** Any nation controlling the target region (`brit`, `ngem`, `nita`, `anat`, `punj`, `nind`, `usea`, `miss`, etc.) and meeting the socioeconomic/diplomatic predicate can trigger the event (`FX5 #101`).
2. **Deterministic simulation:** random rolls come strictly from seeded `rng()`; same seed = same history.
3. **Citations live in data (`source`), not UI prose:** each event carries its treaty/statute/monograph note in metadata, and the player sees a one-sentence historical note (`history`) plus what history chose.
4. **Hard history rule (`WOW_PLAN` §6):** famine, slavery, conquest, and colonial massacres are presented plainly and seriously — never gamified as jokes or trivial bonuses.
5. **AI game theory:** every multi-option event defines a `payoff` score heuristic evaluated against rival power, treasury, and alliances (never a fixed AI percentage weight).

### Canonical region-trigger shape (matches `src/events.js` + `src/defs.js`)
```js
{
  id: "rail_guarantees_south_asia",
  y: 1853,
  until: 1865,
  cond: () => regionHolders("nind").some(c => c.tech[1] >= 1 && c.cap && !REGION.nind.p.includes(c.cap)),
  ch: [
    { label: "Guarantee 5% railway bonds", hist: true, payoff: c => c.tr > 400 ? 3 : 1 },
    { label: "Build under state treasury", hist: false, payoff: c => c.debt < 200 ? 2 : 0 }
  ],
  source: "Dalhousie Railway Minute (1853); Kerr, Engines of Change"
}
```
*(No nation tag string appears anywhere in `cond` or `ch`.)*

---

## 2. Timelines per region (1836–1936) with sources

### A. Europe
- **1836–1847 (Reform & Zollverein):** Belgian neutrality Guarantee (Treaty of London 1839); Chartism (`1838–48`); Repeal of the Corn Laws (`1846`); Irish Potato Famine (`1845–52`); Swiss Sonderbund War (`1847`).
- **1848–1870 (Revolutions & Unification):** 1848 Revolutions across Paris, Berlin, Vienna, Milan, Budapest; Crimean War (`1853–56`, Treaty of Paris); Second Italian War (`1859`) & Kingdom of Italy (`1861`); Russian Serf Emancipation (`1861`); German Wars (`1864`, `1866`, `1870–71`); Austro-Hungarian *Ausgleich* (`1867`).
- **1871–1913 (Industrial Rivalries & Alliances):** Long Depression (`1873`); Congress of Berlin (`1878`); Bismarckian Social Insurance (`1883–89`); Dreyfus Affair (`1894–1906`); Hague Peace Conferences (`1899`, `1907`); Russian 1905 Revolution & Duma; Norwegian Independence (`1905`); Balkan Wars (`1912–13`).
- **1914–1936 (Great War & Interwar Crisis):** July Crisis (`1914`); Russian Revolutions (`1917`); Suffrage expansion (`1918`); Versailles & League (`1919–20`); Ruhr Crisis & Hyperinflation (`1923`); Locarno (`1925`); 1929 Crash & Sterling off Gold (`1931`); Rise of Fascism (`1922–36`).
- *Sources:* Eric Hobsbawm (*Age of Revolution*, *Age of Capital*, *Age of Empire*, *Age of Extremes*); Christopher Clark (*Iron Kingdom*, *The Sleepwalkers*); A.J.P. Taylor (*The Struggle for Mastery in Europe 1848–1918*); Treaty of London (1839) & Treaty of Versailles (1919).

### B. Ottoman Lands and Middle East
- **1836–1847 (Tanzimat Beginnings):** Anglo-Ottoman Commercial Treaty of Balta Liman (`1838`); Edict of Gülhane (`1839`); Egyptian-Ottoman Crisis & Convention of London (`1840–41`).
- **1848–1870 (Crimea, Debt & Suez):** Crimean War alliance (`1853–56`); *Islahat Fermânı* Imperial Reform Edict (`1856`); Suez Canal construction & opening (`1859–69`); Qajar telegraph concessions (`1863–65`).
- **1871–1913 (Constitutionalism & Debt Control):** Ottoman sovereign default (`1875`); First Ottoman Constitution & Parliament (`1876`, suspended `1878`); Public Debt Administration (`1881`); British occupation of Egypt (`1882`); Berlin–Baghdad Railway (`1903`); Persian Constitutional Revolution (`1905–11`); Young Turk Revolution (`1908`); Italo-Turkish War (`1911–12`).
- **1914–1936 (Partition & Republics):** Ottoman entry into WWI (`1914`); Arab Revolt & Sykes-Picot (`1916`); Armistice of Mudros (`1918`); Turkish War of Independence & Treaty of Lausanne (`1923`); Abolition of Caliphate & Republican reforms (`1924–28`); Anglo-Iraqi Treaty (`1930`) & Iranian oil renegotiation (`1932–33`).
- *Sources:* Erik J. Zürcher (*Turkey: A Modern History*); Şükrü Hanioğlu (*A Brief History of the Late Ottoman Empire*); Donald Quataert (*The Ottoman Empire, 1700–1922*); Gülhane Hatt-ı Şerif (1839) & Treaty of Lausanne (1923).

### C. South Asia
- **1836–1847 (Company Ascendancy & Sikh Zenith):** Sikh conquest/administration of Kashmir, Peshawar & Hazara (`1834–39`); First Anglo-Afghan War (`1839–42`); Annexation of Sindh (`1843`); First Anglo-Sikh War & Treaty of Lahore (`1845–46`).
- **1848–1870 (Annexation, 1857 & Crown Rule):** Second Anglo-Sikh War & annexation of Punjab (`1848–49`); Bombay–Thane Railway & Calcutta telegraph (`1853`); Doctrine of Lapse (`1848–56`); Indian Rebellion of 1857; Government of India Act (`1858`); Canal colonies & Suez trade shift (`1869`).
- **1871–1913 (Famine Policy, Congress & Swadeshi):** Great Famine of `1876–78` & Famine Codes (`1880`); Founding of Indian National Congress (`1885`); Partition of Bengal & Swadeshi movement (`1905–11`); Indian Councils Act (`1909`).
- **1914–1936 (Mass Nationalism):** Ghadar & Home Rule (`1914–18`); Jallianwala Bagh & Rowlatt crisis (`1919`); Non-Cooperation (`1920–22`); Salt March (`1930`); Gandhi–Irwin Pact (`1931`); Government of India Act (`1935`).
- *Sources:* C.A. Bayly (*Indian Society and the Making of the British Empire*); J.S. Grewal (*The Sikhs of the Punjab*, New Cambridge History of India); Sumit Sarkar (*Modern India 1885–1947*); Ian Kerr (*Engines of Change*).

### D. East Asia
- **1836–1847 (Crisis of the Tribute System):** Lin Zexu & Canton Opium Crisis (`1839`); First Opium War (`1839–42`) & Treaty of Nanjing (`1842`); Tokugawa Tenpō Reforms (`1841–43`).
- **1848–1870 (Taiping, Perry & Meiji):** Taiping Heavenly Kingdom (`1850–64`); Perry Expedition (`1853–54`); Second Opium War (`1856–60`); Qing Self-Strengthening (`1861–95`); Bowring Treaty in Siam (`1855`); Meiji Restoration (`1868`).
- **1871–1913 (Industrial Japan & Qing Collapse):** Iwakura Mission (`1871–73`); Kanghwa Treaty (`1876`); Sino-French War (`1884–85`); First Sino-Japanese War & Treaty of Shimonoseki (`1894–95`); Hundred Days Reform (`1898`); Boxer Uprising (`1900`); Russo-Japanese War (`1904–05`); Xinhai Revolution (`1911–12`).
- **1914–1936 (Twenty-One Demands to Manchuria):** Twenty-One Demands (`1915`); May Fourth & March First Movements (`1919`); Washington Naval Conference (`1921–22`); Northern Expedition (`1926–28`); Mukden Incident (`1931`); Long March (`1934–35`).
- *Sources:* Jonathan Spence (*The Search for Modern China*); Marius Jansen (*The Making of Modern Japan*); Jürgen Osterhammel (*The Transformation of the World*); Treaties of Nanjing (1842) & Shimonoseki (1895).

### E. The Americas
- **1836–1847 (Panic & Continental Expansion):** Panic of 1837; Texas Annexation (`1845`); Oregon Treaty (`1846`); Mexican-American War (`1846–48`, Guadalupe Hidalgo).
- **1848–1870 (Gold, Civil War & Confederation):** California Gold Rush (`1848–49`); Kansas–Nebraska Act (`1854`); US Civil War (`1861–65`); Emancipation Proclamation (`1863`); French Intervention in Mexico (`1861–67`); Canadian Confederation (`1867`); Transcontinental Railroad (`1869`).
- **1871–1913 (Industrial Trusts, Pacific & Revolutions):** Panic of 1873 & Reconstruction end (`1877`); War of the Pacific (`1879–84`); Abolition of Slavery in Brazil (`1888`) & Republic (`1889`); Panic of 1893; Spanish-American War (`1898`); Panama Canal (`1903–14`); Mexican Revolution (`1910–20`).
- **1914–1936 (Great Power & Depression):** US entry into WWI (`1917`); Roaring Twenties & Immigration Acts (`1924`); Wall Street Crash (`1929`); Smoot-Hawley Tariff (`1930`); Brazilian 1930 Revolution; New Deal & Good Neighbor Policy (`1933–36`).
- *Sources:* Eric Foner (*Reconstruction*, *Give Me Liberty!*); Daniel Walker Howe (*What Hath God Wrought*); Leslie Bethell (*The Cambridge History of Latin America*); Treaty of Guadalupe Hidalgo (1848).

### F. Africa
- **1836–1847 (Pre-Scramble Polities):** Great Trek & Boer Republics (`1835–40s`); Muhammad Ali's Egypt industrial peak (`1830s–41`); French conquest of Algeria (`1830–47`); Sokoto & Omani Zanzibar commercial growth (`1830s–50s`).
- **1848–1870 (Diamonds, Liberia & Suez):** Liberian independence (`1847`); Kimberley diamond rush (`1867–71`); Tewodros II & Magdala (`1868`); Suez Canal opening (`1869`).
- **1871–1913 (The Scramble & Resistance):** Egyptian Bankruptcy & Dual Control (`1876–82`); Berlin West Africa Conference (`1884–85`); Treaty of Wichalē (`1889`) & Battle of Adwa (`1896`); Mahdist Sudan (`1881–98`, Omdurman); Fashoda (`1898`); South African War (`1899–1902`); Union of South Africa (`1910`); Congo Reform (`1908`).
- **1914–1936 (Colonial Extraction & Resistance):** African campaigns of WWI (`1914–18`); Milner Report & formal Egyptian independence (`1922`); Rif War (`1921–26`); Great Depression collapse of cash-crop prices (`1929–35`); Italian invasion of Ethiopia (`1935–36`).
- *Sources:* Richard Reid (*A History of Modern Africa: 1800 to the Present*); Thomas Pakenham (*The Scramble for Africa*); General Act of Berlin (1885); Bahru Zewde (*A History of Modern Ethiopia*).

---

## 3. Sixty ranked events for the five hero nations (`12 × 5`, region-table triggers only)

Every event below uses `REGION` / `REG_OF` + world-state predicates (**never nation tags**), offers **2–3 meaningful strategic choices**, records what history chose (`[Hist]`), states the consequence cleanly next to effects, and specifies AI payoff heuristics. *(Pictures map directly onto the 40 event plates in `docs/ART_STYLE_GUIDE.md` plus shared/secondary plates.)*

### A. Britain (`brit` holder, overseas trade & industrial pioneer — 12 events)
| # | Years | Title (Stream) | Region-table trigger (no tag) | Choices (`[Hist]` marked) & Consequence | Source |
|---|---|---|---|---|---|
| 1 | 1845–50 | **Blight in the Atlantic Islands** (Society) | Holds `IRE` (`REGION.brit`); staple surplus negative | `[Hist]` Minimal relief (treasury safe, `+4` militancy, emigration surge) / State grain purchases (`-treasury`, spares pop) | Woodham-Smith, *The Great Hunger* |
| 2 | 1846–52 | **Repeal of the Corn Laws** (Economy) | Capital in `brit`; `factories >= 3`; `tariffs` high | `[Hist]` Repeal grain duties (`+industry`, `+shopkeeper`, `-landowner` loyalty) / Protect landed rents (`+aristocrat`, higher food cost) | Blake, *Disraeli* |
| 3 | 1838–44 | **The People's Charter** (Politics) | Capital in `brit`; urban literacy `>= 45%`; high artisan mil | Petition rejected (`+2` militancy, keeps oligarchy) / `[Hist]` Partial franchise concession / Grant Universal Suffrage (early reform cost) | Thompson, *English Working Class* |
| 4 | 1857–60 | **Mutiny on the Ganges** (Empire) | Non-Indian-culture owner holds `>= 3` provs in `nind`/`punj` | `[Hist]` Suppress & abolish Company rule (`-tr`, Crown direct tax) / Grant princely autonomy (lower unrest, `-tax`) | Bayly, *Indian Society* |
| 5 | 1875–82 | **Shares in the Canal** (Diplomacy) | Capital in `brit`/`fran`; holds sea access; canal owner in debt (`REGION.nile`) | `[Hist]` Buy canal shares (`-1200 tr`, `+influence` in `nile`) / Let consortium buy (`+0 tr`, rival takes sphere) | Landes, *Bankers and Pashas* |
| 6 | 1839–42 | **Guarantee of the Scheldt Ports** (Diplomacy) | `gp` in `brit`; independent owner in `lowc` threatened by `fran`/`rhin` | `[Hist]` Guarantee `lowc` neutrality (`+prestige`, defensive pact) / Remain aloof (`-prestige`) | Treaty of London (1839) |
| 7 | 1853–58 | **The Bombay Line** (Economy) | Non-local power holds `BOM` & `DEL` (`nind`/`sind` regions) | `[Hist]` Guarantee 5% railway bonds (`+rail` growth, steady interest) / Local line only | Kerr, *Engines of Change* |
| 8 | 1884–95 | **Imperial Federation Debate** (Empire) | Power holds `>= 6` overseas colony provs across `>= 2` continents | Imperial Zollverein tariff bloc (`-relations` Europe, `+colonial tax`) / `[Hist]` Free-trade Dominions (`+trade`, `-maintenance`) | Hyam, *Britain's Imperial Century* |
| 9 | 1909–12 | **The People's Budget & Lords** (Politics) | Capital in `brit`; naval race spending high; `wealth` tax debate | `[Hist]` Curb upper house veto (`+welfare`, `+liberal`, `-aristocrat`) / Shelve land taxes (`-naval cap`) | Jenkins, *Asquith* |
| 10 | 1918–24 | **Representation of the People** (Politics) | Capital in `brit`; survived major war (`warExhaust > 20` or `y >= 1918`) | `[Hist]` Expand franchise & women's vote (`+legitimacy`, `+reform`) / Hold narrow rolls (`+3` militancy) | Act of 1918 |
| 11 | 1926 | **Nine Days: General Strike** (Society) | Capital in `brit`; coal price slump & wage cuts | `[Hist]` Emergency transport volunteers & Trade Disputes Act (`+owner`, `+coal mil`) / Negotiate mine subsidy (`-tr`) | Laybourn, *General Strike 1926* |
| 12 | 1931–34 | **Abandoning Gold** (Economy) | Capital in `brit`; world depression (`crash1929` active); reserve outflow | `[Hist]` Float currency off gold (`+exports`, `-creditor prestige`) / Deflate budgets to hold parity (`+unrest`, `-ind`) | Eichengreen, *Golden Fetters* |

### B. Ottoman Empire (`anat` & `leva` holder, multi-ethnic empire — 12 events)
| # | Years | Title (Stream) | Region-table trigger (no tag) | Choices (`[Hist]` marked) & Consequence | Source |
|---|---|---|---|---|---|
| 1 | 1839–44 | **Imperial Rescript of the Rose Chamber** (Politics) | Holds `IST` (`anat`) + `leva`/`balk`; `reform < 2` | `[Hist]` Guarantee equal tax & property law (`+bureaucracy`, `+GP trust`, `-conservative mil`) / Keep tax-farming (`+short tr`, stagnation) | Gülhane Hatt-ı Şerif (1839) |
| 2 | 1838–42 | **Concessions of Balta Liman** (Economy) | Holds `IST` (`anat`); European GP offers commercial treaty | `[Hist]` Open ports at 5% tariff (`+GP alliance`, hurts guild artisans) / Protect domestic guilds (`+artisan`, `-diplomatic guard`) | Issawi, *Economic History of Turkey* |
| 3 | 1853–56 | **The Danube & Straits Crisis** (Diplomacy) | Holder of `IST` (`anat`) vs strongest `musc` GP pressing `balk`/`leva` | `[Hist]` Defend Straits with western allies (`war`, `+GP guarantee`) / Cede Orthodox protectorate (`-prestige`, avoids war) | Treaty of Paris (1856) |
| 4 | 1856–62 | **The Reform Edict (*Islahat*)** (Politics) | Holds `anat` + `>= 2` `balk` provs; post-war GP pressure | `[Hist]` Civic equality & mixed courts (`+tech speed`, `+reformer`, conservative backlash) / Delay implementation (`-GP relations`) | Zürcher, *Turkey: A Modern History* |
| 5 | 1875–81 | **Sovereign Default & Public Debt** (Economy) | Holds `IST` (`anat`); debt service > 45% revenue | `[Hist]` Accept European Debt Administration (`restores credit`, `-tax sovereignty`) / Forced domestic Haircut (`-diplomacy`, `+unrest`) | Pamuk, *Ottoman Economy* |
| 6 | 1876–78 | **The First Constitution (*Kanun-ı Esasi*)** (Politics) | Holds `IST`; fiscal crisis active & reformist cabinet | `[Hist]` Promulgate parliament then prorogue in war (`modest reform`, intact crown) / Full parliamentary monarchy (`-autocracy`, `+stability`) | Devereux, *First Ottoman Const.* |
| 7 | 1889–1904 | **Railways Across Anatolia** (Economy) | Holds `ANK` & `BAG` (`anat`/`leva`); rail < 2 | `[Hist]` Foreign-syndicate Baghdad concession (`+rail` fast, `-GP dependency`) / Slow state-funded trunk (`-tr`, sovereign control) | McMeekin, *Berlin-Baghdad Express* |
| 8 | 1908–10 | **Hurriyet in Salonika** (Politics) | Holds `SAL` (`balk`) & `IST`; army corps militancy `>= 4` | `[Hist]` Restore 1876 Constitution (`+plurality`, `+officer`, `+nationalism risk`) / Suppress Salonica garrison (civil conflict) | Hanioğlu, *Young Turks* |
| 9 | 1911–12 | **Ultimatum over Tripolitania** (Diplomacy) | Holds `TRP` (`magh`) & `IST`; `nita`/`sita` GP claims `TRP` | `[Hist]` Resistance by irregulars & naval stalemate (`-prestige`, pins rival) / Cede coastal province immediately (`saves troops`, `+officer anger`) | Herrmann, *Italo-Turkish War* |
| 10 | 1912–13 | **The Balkan League Storm** (Diplomacy) | Holds `>= 3` `balk` provs + `IST`; neighbours allied | Mobilise eastern & western corps equally / `[Hist]` Short war then London/Bucharest line (`loss of outer Balkans`, consolidates Thrace) | Hall, *Balkan Wars* |
| 11 | 1919–23 | **National Pact & Ankara Assembly** (Politics) | Holds interior `ANK` after lost war / treaty loss | Accept partition treaty (`puppet status`) / `[Hist]` Rally Ankara defence & revise borders (`Lausanne sovereignty`, `war exhaust`) | Shaw, *From Empire to Republic* |
| 12 | 1924–29 | **Script, Law & Secular Courts** (Society) | Holds `anat` post-1922; `reform >= 3` | `[Hist]` Adopt civil code & phonetic script (`+literacy rate`, conservative friction) / Traditional courts (`slower literacy`) | Lewis, *Emergence of Modern Turkey* |

### C. Sikh Empire / Punjab (`punj` holder, autonomous Indian state — 12 events)
| # | Years | Title (Stream) | Region-table trigger (no tag) | Choices (`[Hist]` marked) & Consequence | Source |
|---|---|---|---|---|---|
| 1 | 1836–40 | **Fauj-i-Khas Parade at Lahore** (Politics) | Holds `LAH` & `PES` (`punj`); independent; army `>= 8` | `[Hist]` Retain European drillmasters & silver pay (`+org`, `-tr`) / Return solely to irregular cavalry (`cheaper`, `-discipline`) | Lafont, *Fauj-i-Khas* |
| 2 | 1838–42 | **Tripartite Pact at the Khyber** (Diplomacy) | Holds `PES` (`punj`); neighbour holds `nind` & eyes `KAB` (`tura`) | `[Hist]` Permit transit & keep Peshawar (`+border tension`, intact territory) / Refuse passage cleanly (`-northern GP rel`, `+prestige`) | Grewal, *Sikhs of the Punjab* |
| 3 | 1839–45 | **Succession at the Lahore Durbar** (Politics) | Holds `LAH` (`punj`); `ruling stability < 6` after 1839 | Court factionalism & army panchayats (`-tax`, `+soldier mil`) / `[Hist]` Conciliate army pay & regency (`avoids coup`, `-tr`) | Cunningham, *History of the Sikhs* |
| 4 | 1845–47 | **The Sutlej Crossing & Lahore Treaty** (Diplomacy) | Holder of `LAH` fights adjacent `nind` power over Sutlej frontier | Fight to last regimental reserve (`war exhaust`, chance of victory) / `[Hist]` Cede Jullundur Doab & war indemnity (`survives as reduced state`) | Treaty of Lahore (1846) |
| 5 | 1848–52 | **Revolt of the Diwan & Autonomy** (Politics) | Holder of `LAH`/`MUL` (`punj`) under foreign indemnity/resident | Submit to full annexation (`ends sovereign rule` if AI weak) / `[Hist]` Rally Multan & Chillianwala defence (`war` for survival) | Grewal, *Sikhs of the Punjab* |
| 6 | 1851–62 | **The Bari Doab Canal Works** (Economy) | Holds `>= 2` provs in `punj`; peacetime & `rail/agri >= 1` | `[Hist]` Excavate perennial canal network (`+agri yield`, `+rural pop growth`, `-tr`) / Rely on monsoon wells (`no cost`, slower pop growth) | Ali, *Punjab Under Imperialism* |
| 7 | 1857–60 | **Crossroads of the 1857 Storm** (Empire) | Holds `punj` (`LAH`); rebellion fires in adjacent `nind` (`DEL`) | Side with northern uprising (`war` vs `nind` master) / `[Hist]` Enforce armed neutrality / frontier levy (`+cash`, `+loyalty`) | Wagner, *Skull of Alum Bheg* |
| 8 | 1865–78 | **Amritsar Silk & Broadcloth Guilds** (Economy) | Holds `LAH`/`MUL` in `punj`; `factories >= 1` | `[Hist]` Modernise handloom-to-steam textile workshops (`+goods`, `+capitalists`) / Export raw cotton only (`short cash`) | Talbot, *Punjab and the Raj* |
| 9 | 1873–85 | **Print Revival & Vernacular Schools** (Society) | Holds `>= 2` provs in `punj`; `school >= 1` | `[Hist]` Charter vernacular colleges & presses (`+literacy speed`, `+reform appetite`) / Restrict state education (`+0 tr`) | Oberoi, *Construction of Religious Boundaries* |
| 10 | 1888–1900 | **Canal Colonies & Railway Grain** (Economy) | Holds `LAH` & `MUL` & coastal port `SND`; `rail >= 1` | `[Hist]` Connect canal grain belts to Karachi port (`+exports`, `+tax base`) / Hold grain for local prices (`low export revenue`) | Ali, *Punjab Under Imperialism* |
| 11 | 1907–14 | **Agrarian Unrest on the Chenab** (Politics) | Holds `punj` with high land tax & canal colony laws | Enforce colony fines (`+3` farmer mil) / `[Hist]` Veto Water-Rate & Colonisation Bill (`calms peasantry`, `-tax`) | Barrier, *Punjab Disturbances 1907* |
| 12 | 1919–25 | **Civil Liberties & Municipal Reform** (Politics) | Holds `punj` post-1918; high urban literacy | `[Hist]` Expand elected municipal & shrine boards (`+legitimacy`, `-militancy`) / Emergency rule (`+high unrest`) | Grewal, *Sikhs of the Punjab* |

### D. Prussia / Germany (`ngem` & `rhin` holder — 12 events)
| # | Years | Title (Stream) | Region-table trigger (no tag) | Choices (`[Hist]` marked) & Consequence | Source |
|---|---|---|---|---|---|
| 1 | 1836–42 | **Extend the Customs Union (*Zollverein*)** (Economy) | Dominant power in `ngem`; `rhin` & `alps` neighbours unaligned | `[Hist]` Drop internal tolls & standardise weights (`+market`, `+sphere growth`, `-tariff cash`) / Keep royal customs (`+tax`, diplomatic isolation) | Henderson, *The Zollverein* |
| 2 | 1842–48 | **The Trunk Line from Berlin** (Economy) | Holds `BER` & `>= 3` `ngem` provs; `tech[1] >= 1` | `[Hist]` State-guaranteed military-gauge railways (`+troop speed`, `+rail`) / Leave lines purely private (`slower network`) | Nipperdey, *Germany from Napoleon to Bismarck* |
| 3 | 1848–50 | **Crown from the Gutter** (Politics) | Dominant `ngem` power during 1848 constitutional crisis | Accept liberal assembly's crown (`early union risk`, `+liberal`, `+war vs rivals`) / `[Hist]` Refuse & octroy royal constitution (`+conservatives`, `army loyal`) | Clark, *Iron Kingdom* |
| 4 | 1862–65 | **The Army Budget Conflict (*Lücke*)** (Politics) | Holds `BER`; parliament stalls military expansion bill | Yield to parliamentary budget veto (`-army size`) / `[Hist]` Govern through constitutional loophole (`+army reform`, `+liberal friction`) | Steinberg, *Bismarck* |
| 5 | 1864–66 | **The Elbe Duchies Question** (Diplomacy) | Leading `ngem` power borders non-German holder of `SLH` | `[Hist]` Demand joint administration & press claim (`war` trigger for `SLH`) / Leave duchies in personal union (`-prestige`) | Clark, *Iron Kingdom* |
| 6 | 1866–68 | **North German Confederation** (Diplomacy) | Leading `ngem` wins war over `danu` power (`VIE`) | Annex every German minor (`+huge infamy`, GP coalition) / `[Hist]` Form North Confederation & conciliatory peace (`moderate infamy`, prepares full union) | Treaty of Prague (1866) |
| 7 | 1870–75 | **Heavy Steel of the Ruhr** (Economy) | Holds `RHN` (`rhin`) + high iron/coal output; `steel` tech unlocked | `[Hist]` Tariff protection + Krupp/Bessemer expansion (`+heavy ind`, `+artillery power`) / Free trade imports (`lower steel share`) | Milward & Saul, *Dev. Continental Europe* |
| 8 | 1883–89 | **State Sickness & Pension Insurance** (Society) | Holds `>= 6` provs in `ngem`/`rhin`; high industrial workforce | Repression without welfare (`+socialist mil`) / `[Hist]` Enact workers' sickness & pension bills (`-tr`, halves craftsman militancy) | Bismarck Social Laws (1883–89) |
| 9 | 1890–1900 | **High Seas & Colonial Shift** (Diplomacy) | Unified `ngem`+`rhin`+`alps` GP holds Baltic/North Sea ports | Keep continental army priority only (`+land tech`, calms sea GP) / `[Hist]` Launch Dreadnought fleet (`+naval race`, cools island GP) | Massie, *Dreadnought* |
| 10 | 1895–1902 | **Opening the Kiel Canal** (Economy) | Holds `SLH` & `KON`/`BER`; `steel` ships unlocked | `[Hist]` Cut Baltic–North Sea ship canal (`-tr`, `+fleet mobility`) / Defer canal (`0 cost`) | Kiel Canal Act (1886/95) |
| 11 | 1919–24 | **Weimar Settlement & Reparations** (Politics) | Capital in `ngem` after lost Great War | Default on currency (`hyperinflation spike`, `+crisis`) / `[Hist]` Parliamentary republic & Rentenmark stabilisation (`slow recovery`, `+debt burden`) | Mommsen, *Rise and Fall of Weimar* |
| 12 | 1930–34 | **Emergency Decrees in Slump** (Politics) | Capital in `ngem`; `crash1929` active & high unemployment | `[Hist]` Deflationary decree budgets (`deepens unrest`, weak centre) / Broad parliamentary work stimulus (`retains coalition`) | Evans, *Coming of the Third Reich* |

### E. United States (`usea`, `miss`, `fwst` holder — 12 events)
| # | Years | Title (Stream) | Region-table trigger (no tag) | Choices (`[Hist]` marked) & Consequence | Source |
|---|---|---|---|---|---|
| 1 | 1837–41 | **Specie Circular & Panic of 1837** (Economy) | Holds `NYC` (`usea`); frontier land boom & bank failures | `[Hist]` Independent Treasury hard money (`longer slump`, `+sound credit`) / Charter central emergency bank (`faster bounce`, `-agrarian`) | Howe, *What Hath God Wrought* |
| 2 | 1845–48 | **Texas & the Rio Grande** (Diplomacy) | Holds `NOL` (`miss`); independent `TEX` borders `mexi` power | `[Hist]` Admit `TEX` & press Rio Grande (`war` risk with `mexi` holder) / Decline union (`TEX` stays independent) | Howe, *What Hath God Wrought* |
| 3 | 1846–50 | **Line of the 49th Parallel** (Diplomacy) | Holds `PLN` & `miss`; shares `ORG`/`cana` border with Atlantic GP | `[Hist]` Settle border at 49°N (`peaceful expansion`, `+tr`) / Press "54°40' or Fight" (`war` risk) | Oregon Treaty (1846) |
| 4 | 1849–53 | **Gold in the Sierra Foothills** (Economy) | Holds `SFO` (`fwst`); gold discovery window | `[Hist]` Open claims & Pacific port boom (`+tr`, `+western pop migration`) / State bullion monopoly (`-migration`) | Brands, *Age of Gold* |
| 5 | 1854–60 | **Kansas, Nebraska & Sectional Rift** (Politics) | Holds `usea`+`miss`+`fwst`; `slavery < 2` | `[Hist]` Popular sovereignty repeal (`+8` abolitionist/sectional mil) / Maintain strict statutory line (`delays clash`, `-planter`) | Foner, *Fiery Trial* |
| 6 | 1861–65 | **Emancipation & Union War Measure** (Society) | In active civil war (`G.wars` includes `civil`) holding `usea` | Confine war solely to union borders (`loses foreign sympathy`) / `[Hist]` Emancipation decree (`abolishes slavery`, `+manpower`, deters Europe) | Foner, *Fiery Trial* |
| 7 | 1865–72 | **Spanning the Continent by Rail** (Economy) | Holds `NYC` (`usea`), `STL` (`miss`), `SFO` (`fwst`); post-1865 | `[Hist]` Land-grant transcontinental trunks (`+western rail`, `+migration`, `-public land`) / Direct tax bond line (`slower rail`) | White, *Railroaded* |
| 8 | 1865–77 | **Reconstruction & Civil Rights** (Politics) | Won `civil` war in `usea`/`miss`; rebuilding `RIC`/`NOL` | `[Hist]` Enforce amendments then compromise withdrawal (`partial gains`, ends military cost) / Sustained federal enforcement (`-tr`, `+rights`) | Foner, *Reconstruction* |
| 9 | 1890–1904 | **Sherman Antitrust & Silver Debate** (Economy) | Holds `NYC`+`CIN`+`SFO`; `factories >= 12` | `[Hist]` Enforce antitrust oversight on gold parity (`+credit`, `+farmer friction`) / Free silver inflation (`+farmer`, `-bondholders`) | Brands, *American Colossus* |
| 10 | 1898–1905 | **Caribbean & Canal Crossroads** (Empire) | Strongest naval power in Americas (`usea`+`miss`); `mexi` island unrest | `[Hist]` Seize maritime coaling stations & canal zone (`-tr`, `+Pacific reach`, `+anti-imperialist critics`) / Decline overseas protectorates | McCullough, *Path Between the Seas* |
| 11 | 1917–20 | **Atlantic Convoys & Fourteen Points** (Diplomacy) | Major `usea`+`fwst` GP during European Great War | Neutral arsenal trade only (`+huge cash`, `+Europe exhaustion`) / `[Hist]` Enter war & propose League (`war`, `+global prestige`) | Kennedy, *Over Here* |
| 12 | 1933–36 | **Bank Holiday & Public Works** (Economy) | Capital in `usea`; `crash1929` active & unemployment high | `[Hist]` Deposit guarantee + hydroelectric public works (`-tr`, `+jobs`, recovery) / Strict balanced-budget austerity (`prolonged slump`) | Kennedy, *Freedom from Fear* |

---

## 4. Audit of all 104 existing `EVENTS` in `src/events.js` + `src/history.js` (`HI7`)

Audited programmatically from `src/events.js` (`EVENTS.length === 104`):
- **8 `keep`:** `7` global shocks (`panic1837`, `panic1857`, `panic1873`, `panic1893`, `panic1907`, `crash1929`, `influenza1918`) + `1` region/GP event (`berlin`).
- **96 `rewrite`:** `17` core events checking hardcoded tags or hardcoded `(x,y)` boxes (`famine`, `y1848`, `taiping`, `italy1..3`, `germany1..4`, `civilwar`, `crimea`, `mutiny`, `meiji`, `rjwar`, `balkan`, `boxers`) + `79` `HISTORY_DISPATCHES` events pushed with `() => alive(tag) && eligible(G.c[tag])`. *(Keep gameplay outcomes & dates intact during M2 migration so `seed-7` balance only shifts where intentionally reviewed.)*

| # | Event `id` | Year | Current trigger kind | Action | Migration / Audit Note |
|---:|---|---:|---|---|---|
| 1 | `famine` | 1845 | tag+prov (`GBR`, `IRE`) | rewrite | Trigger for any owner of `IRE` (`P('IRE').o`) |
| 2 | `y1848` | 1848 | bounds+gov (`eu`, `abs`) | rewrite | Use Europe `REGIONS` set instead of hardcoded `(x,y)` bounding box |
| 3 | `taiping` | 1850 | tag+prov (`CHI`, `NAN`) | rewrite | Trigger on holder of `schi` / `NAN`/`WUH` with high militancy |
| 4 | `italy1` | 1859 | tag+prov (`SAR`, `AUS`, `LOM`) | rewrite | Any primary `italian`-culture holder of `PIE` vs holder of `LOM` |
| 5 | `italy3` | 1866 | tag+prov (`SAR`, `AUS`, `LOM`) | rewrite | Renew crisis for `italian`-culture holder of `nita` vs `LOM` owner |
| 6 | `italy2` | 1860 | tag+prov (`SAR`, `LOM`) | rewrite | Primary `italian`-culture holder of `nita` region (`>=1` prov) |
| 7 | `germany1` | 1864 | tag+prov (`PRU`, `DEN`, `SLH`) | rewrite | Leading power in `ngem`/`rhin` vs foreign holder of `SLH` |
| 8 | `germany2` | 1866 | tag (`PRU`, `AUS`) | rewrite | Leading `ngem`/`rhin` power vs `danu` rival over German leadership |
| 9 | `germany4` | 1868 | tag (`PRU`, `AUS`) | rewrite | Renewed German hegemony challenge via `ngem` vs `danu` |
| 10 | `germany3` | 1870 | tag+prov (`PRU`, `FRA`, `LOR`) | rewrite | Leading `ngem` power vs `fran` power holding `LOR` |
| 11 | `civilwar` | 1861 | tag+prov+reform (`USA`, `RIC`, `NOL`) | rewrite | Major `usea`+`miss` power with `slavery < 2` and regional divide |
| 12 | `crimea` | 1853 | tag+sphere (`RUS`, `OTT`) | rewrite | Strongest `musc` GP vs holder of `anat` Straits (`IST`) |
| 13 | `mutiny` | 1857 | tag+prov (`GBR`, `DEL`, `CAL`) | rewrite | Non-South-Asian power ruling `>=3` provs in `nind`/`punj` |
| 14 | `meiji` | 1868 | tag (`JAP`) | rewrite | Uncivilised holder of `japa` region facing foreign GP pressure |
| 15 | `berlin` | 1884 | region (`freeAfrica` + GP) | **keep** | Checks open Africa provinces & GP status; zero nation tags |
| 16 | `rjwar` | 1904 | tag (`RUS`, `JAP`) | rewrite | Top industrial `japa` power vs top `sibe`/`manc` power over `SEO`/`MUK` |
| 17 | `balkan` | 1912 | tag (`AUS`, `RUS`, `OTT`) | rewrite | Holders of `balk` vs `danu`/`anat`/`musc` GPs when `OTT`/Straits holder weakens |
| 18 | `boxers` | 1900 | tag+prov (`CHI`, `PEK`) | rewrite | Holder of `nchi` (`PEK`) with foreign treaty ports / high militancy |
| 19 | `zollverein` | 1836 | tag (`PRU`) | **rewrite** | Dispatch pushed via `hd()`; convert `tag` wrapper to region/state owner predicate |
| 20 | `panic1837` | 1837 | global (no tag) | **keep** | Global macro shock; fires identically for all states |
| 21 | `panic1837Relief` | 1837 | tag (`USA`) | **rewrite** | Dispatch pushed via `hd()`; convert `tag` wrapper to region/state owner predicate |
| 22 | `chartism` | 1838 | tag (`GBR`) | **rewrite** | Dispatch pushed via `hd()`; convert `tag` wrapper to region/state owner predicate |
| 23 | `belgianNeutrality` | 1839 | tag+cond (`GBR`) | **rewrite** | Dispatch pushed via `hd()`; convert `tag` wrapper to region/state owner predicate |
| 24 | `opiumCrisis` | 1839 | tag+cond (`CHI`) | **rewrite** | Dispatch pushed via `hd()`; convert `tag` wrapper to region/state owner predicate |
| 25 | `tanzimatEdict` | 1839 | tag (`OTT`) | **rewrite** | Dispatch pushed via `hd()`; convert `tag` wrapper to region/state owner predicate |
| 26 | `texasAdmission` | 1845 | tag+cond (`USA`) | **rewrite** | Dispatch pushed via `hd()`; convert `tag` wrapper to region/state owner predicate |
| 27 | `punjabTrade` | 1846 | tag+cond (`PUN`) | **rewrite** | Dispatch pushed via `hd()`; convert `tag` wrapper to region/state owner predicate |
| 28 | `mexicanSettlement` | 1846 | tag+cond (`USA`) | **rewrite** | Dispatch pushed via `hd()`; convert `tag` wrapper to region/state owner predicate |
| 29 | `oregon` | 1846 | tag+cond (`USA`) | **rewrite** | Dispatch pushed via `hd()`; convert `tag` wrapper to region/state owner predicate |
| 30 | `cornLawsDispatch` | 1846 | tag (`GBR`) | **rewrite** | Dispatch pushed via `hd()`; convert `tag` wrapper to region/state owner predicate |
| 31 | `sonderbund` | 1847 | tag (`SWI`) | **rewrite** | Dispatch pushed via `hd()`; convert `tag` wrapper to region/state owner predicate |
| 32 | `secondRepublic` | 1848 | tag (`FRA`) | **rewrite** | Dispatch pushed via `hd()`; convert `tag` wrapper to region/state owner predicate |
| 33 | `californiaGold` | 1849 | tag (`USA`) | **rewrite** | Dispatch pushed via `hd()`; convert `tag` wrapper to region/state owner predicate |
| 34 | `punjab1849` | 1849 | tag+cond (`PUN`) | **rewrite** | Dispatch pushed via `hd()`; convert `tag` wrapper to region/state owner predicate |
| 35 | `punjab1849Independent` | 1849 | tag+cond (`PUN`) | **rewrite** | Dispatch pushed via `hd()`; convert `tag` wrapper to region/state owner predicate |
| 36 | `bombayRailway` | 1853 | tag (`GBR`) | **rewrite** | Dispatch pushed via `hd()`; convert `tag` wrapper to region/state owner predicate |
| 37 | `perry` | 1853 | tag+cond (`JAP`) | **rewrite** | Dispatch pushed via `hd()`; convert `tag` wrapper to region/state owner predicate |
| 38 | `perryReturn` | 1854 | tag+cond (`JAP`) | **rewrite** | Dispatch pushed via `hd()`; convert `tag` wrapper to region/state owner predicate |
| 39 | `kansasNebraska` | 1854 | tag (`USA`) | **rewrite** | Dispatch pushed via `hd()`; convert `tag` wrapper to region/state owner predicate |
| 40 | `bowring1855` | 1855 | tag+cond (`SIA`) | **rewrite** | Dispatch pushed via `hd()`; convert `tag` wrapper to region/state owner predicate |
| 41 | `siam1856` | 1856 | tag+cond (`SIA`) | **rewrite** | Dispatch pushed via `hd()`; convert `tag` wrapper to region/state owner predicate |
| 42 | `panic1857` | 1857 | global (no tag) | **keep** | Global macro shock; fires identically for all states |
| 43 | `panic1857Relief` | 1857 | tag (`USA`) | **rewrite** | Dispatch pushed via `hd()`; convert `tag` wrapper to region/state owner predicate |
| 44 | `india1858` | 1858 | tag+cond (`GBR`) | **rewrite** | Dispatch pushed via `hd()`; convert `tag` wrapper to region/state owner predicate |
| 45 | `india1858Rail` | 1858 | tag+cond (`GBR`) | **rewrite** | Dispatch pushed via `hd()`; convert `tag` wrapper to region/state owner predicate |
| 46 | `serfEmancipation` | 1861 | tag (`RUS`) | **rewrite** | Dispatch pushed via `hd()`; convert `tag` wrapper to region/state owner predicate |
| 47 | `selfStrengthening` | 1861 | tag (`CHI`) | **rewrite** | Dispatch pushed via `hd()`; convert `tag` wrapper to region/state owner predicate |
| 48 | `polish1863` | 1863 | tag+cond (`RUS`) | **rewrite** | Dispatch pushed via `hd()`; convert `tag` wrapper to region/state owner predicate |
| 49 | `reconstruction` | 1865 | tag+cond (`USA`) | **rewrite** | Dispatch pushed via `hd()`; convert `tag` wrapper to region/state owner predicate |
| 50 | `ausgleich` | 1867 | tag (`AUS`) | **rewrite** | Dispatch pushed via `hd()`; convert `tag` wrapper to region/state owner predicate |
| 51 | `meijiChoice` | 1868 | tag (`JAP`) | **rewrite** | Dispatch pushed via `hd()`; convert `tag` wrapper to region/state owner predicate |
| 52 | `parisCommune` | 1871 | tag (`FRA`) | **rewrite** | Dispatch pushed via `hd()`; convert `tag` wrapper to region/state owner predicate |
| 53 | `iwakura` | 1871 | tag (`JAP`) | **rewrite** | Dispatch pushed via `hd()`; convert `tag` wrapper to region/state owner predicate |
| 54 | `panic1873` | 1873 | global (no tag) | **keep** | Global macro shock; fires identically for all states |
| 55 | `panic1873Relief` | 1873 | tag (`USA`) | **rewrite** | Dispatch pushed via `hd()`; convert `tag` wrapper to region/state owner predicate |
| 56 | `ottomanDebt` | 1875 | tag (`OTT`) | **rewrite** | Dispatch pushed via `hd()`; convert `tag` wrapper to region/state owner predicate |
| 57 | `suezShares` | 1875 | tag+cond (`GBR`) | **rewrite** | Dispatch pushed via `hd()`; convert `tag` wrapper to region/state owner predicate |
| 58 | `egyptDebt` | 1876 | tag (`EGY`) | **rewrite** | Dispatch pushed via `hd()`; convert `tag` wrapper to region/state owner predicate |
| 59 | `ottomanConstitution` | 1876 | tag (`OTT`) | **rewrite** | Dispatch pushed via `hd()`; convert `tag` wrapper to region/state owner predicate |
| 60 | `pacific1879` | 1879 | tag+cond (`CHL`) | **rewrite** | Dispatch pushed via `hd()`; convert `tag` wrapper to region/state owner predicate |
| 61 | `pacific1883` | 1883 | tag+cond (`CHL`) | **rewrite** | Dispatch pushed via `hd()`; convert `tag` wrapper to region/state owner predicate |
| 62 | `pacific1883Claims` | 1883 | tag+cond (`CHL`) | **rewrite** | Dispatch pushed via `hd()`; convert `tag` wrapper to region/state owner predicate |
| 63 | `brazilAbolition` | 1888 | tag (`BRA`) | **rewrite** | Dispatch pushed via `hd()`; convert `tag` wrapper to region/state owner predicate |
| 64 | `wichale` | 1889 | tag+cond (`ETH`) | **rewrite** | Dispatch pushed via `hd()`; convert `tag` wrapper to region/state owner predicate |
| 65 | `brazilRepublic` | 1889 | tag (`BRA`) | **rewrite** | Dispatch pushed via `hd()`; convert `tag` wrapper to region/state owner predicate |
| 66 | `brazilTransition` | 1891 | tag (`BRA`) | **rewrite** | Dispatch pushed via `hd()`; convert `tag` wrapper to region/state owner predicate |
| 67 | `wichaleDenounced` | 1893 | tag+cond (`ETH`) | **rewrite** | Dispatch pushed via `hd()`; convert `tag` wrapper to region/state owner predicate |
| 68 | `wichaleUnsigned` | 1893 | tag+cond (`ETH`) | **rewrite** | Dispatch pushed via `hd()`; convert `tag` wrapper to region/state owner predicate |
| 69 | `panic1893` | 1893 | global (no tag) | **keep** | Global macro shock; fires identically for all states |
| 70 | `panic1893Relief` | 1893 | tag (`USA`) | **rewrite** | Dispatch pushed via `hd()`; convert `tag` wrapper to region/state owner predicate |
| 71 | `siam1893` | 1893 | tag+cond (`SIA`) | **rewrite** | Dispatch pushed via `hd()`; convert `tag` wrapper to region/state owner predicate |
| 72 | `korea1894` | 1894 | tag+cond (`JAP`) | **rewrite** | Dispatch pushed via `hd()`; convert `tag` wrapper to region/state owner predicate |
| 73 | `dreyfus` | 1894 | tag (`FRA`) | **rewrite** | Dispatch pushed via `hd()`; convert `tag` wrapper to region/state owner predicate |
| 74 | `siam1896` | 1896 | tag+cond (`SIA`) | **rewrite** | Dispatch pushed via `hd()`; convert `tag` wrapper to region/state owner predicate |
| 75 | `adwa` | 1896 | tag+cond (`ETH`) | **rewrite** | Dispatch pushed via `hd()`; convert `tag` wrapper to region/state owner predicate |
| 76 | `fashoda` | 1898 | tag+cond (`FRA`) | **rewrite** | Dispatch pushed via `hd()`; convert `tag` wrapper to region/state owner predicate |
| 77 | `hague1899` | 1899 | tag (`RUS`) | **rewrite** | Dispatch pushed via `hd()`; convert `tag` wrapper to region/state owner predicate |
| 78 | `norway1905` | 1905 | tag+cond (`SWE`) | **rewrite** | Dispatch pushed via `hd()`; convert `tag` wrapper to region/state owner predicate |
| 79 | `russian1905` | 1905 | tag (`RUS`) | **rewrite** | Dispatch pushed via `hd()`; convert `tag` wrapper to region/state owner predicate |
| 80 | `persianConstitution` | 1906 | tag (`PER`) | **rewrite** | Dispatch pushed via `hd()`; convert `tag` wrapper to region/state owner predicate |
| 81 | `panic1907` | 1907 | global (no tag) | **keep** | Global macro shock; fires identically for all states |
| 82 | `panic1907Relief` | 1907 | tag (`USA`) | **rewrite** | Dispatch pushed via `hd()`; convert `tag` wrapper to region/state owner predicate |
| 83 | `youngTurks` | 1908 | tag (`OTT`) | **rewrite** | Dispatch pushed via `hd()`; convert `tag` wrapper to region/state owner predicate |
| 84 | `congoReform` | 1908 | tag (`BEL`) | **rewrite** | Dispatch pushed via `hd()`; convert `tag` wrapper to region/state owner predicate |
| 85 | `mexicanRevolution` | 1910 | tag (`MEX`) | **rewrite** | Dispatch pushed via `hd()`; convert `tag` wrapper to region/state owner predicate |
| 86 | `tripoli1911` | 1911 | tag+cond (`OTT`) | **rewrite** | Dispatch pushed via `hd()`; convert `tag` wrapper to region/state owner predicate |
| 87 | `xinhai` | 1911 | tag (`CHI`) | **rewrite** | Dispatch pushed via `hd()`; convert `tag` wrapper to region/state owner predicate |
| 88 | `july1914` | 1914 | tag+cond (`AUS`) | **rewrite** | Dispatch pushed via `hd()`; convert `tag` wrapper to region/state owner predicate |
| 89 | `suffrage` | 1918 | tag (`GBR`) | **rewrite** | Dispatch pushed via `hd()`; convert `tag` wrapper to region/state owner predicate |
| 90 | `influenza1918` | 1918 | global (no tag) | **keep** | Global macro shock; fires identically for all states |
| 91 | `washingtonNaval` | 1922 | tag+cond (`JAP`) | **rewrite** | Dispatch pushed via `hd()`; convert `tag` wrapper to region/state owner predicate |
| 92 | `crash1929` | 1929 | global (no tag) | **keep** | Global macro shock; fires identically for all states |
| 93 | `crash1929Relief` | 1929 | tag (`USA`) | **rewrite** | Dispatch pushed via `hd()`; convert `tag` wrapper to region/state owner predicate |
| 94 | `gold1931` | 1931 | tag (`GBR`) | **rewrite** | Dispatch pushed via `hd()`; convert `tag` wrapper to region/state owner predicate |
| 95 | `newDeal` | 1933 | tag (`USA`) | **rewrite** | Dispatch pushed via `hd()`; convert `tag` wrapper to region/state owner predicate |
| 96 | `persianBudget` | 1907 | tag (`PER`) | **rewrite** | Dispatch pushed via `hd()`; convert `tag` wrapper to region/state owner predicate |
| 97 | `persianPetition` | 1908 | tag (`PER`) | **rewrite** | Dispatch pushed via `hd()`; convert `tag` wrapper to region/state owner predicate |
| 98 | `koreanNeutrality` | 1894 | tag+cond (`KOR`) | **rewrite** | Dispatch pushed via `hd()`; convert `tag` wrapper to region/state owner predicate |
| 99 | `koreanMovement` | 1919 | tag (`JAP`) | **rewrite** | Dispatch pushed via `hd()`; convert `tag` wrapper to region/state owner predicate |
| 100 | `ethiopianMissions` | 1896 | tag+cond (`ETH`) | **rewrite** | Dispatch pushed via `hd()`; convert `tag` wrapper to region/state owner predicate |
| 101 | `saltProtests` | 1930 | tag (`GBR`) | **rewrite** | Dispatch pushed via `hd()`; convert `tag` wrapper to region/state owner predicate |
| 102 | `indiaTalks` | 1931 | tag+cond (`GBR`) | **rewrite** | Dispatch pushed via `hd()`; convert `tag` wrapper to region/state owner predicate |
| 103 | `chileDepression` | 1930 | tag (`CHL`) | **rewrite** | Dispatch pushed via `hd()`; convert `tag` wrapper to region/state owner predicate |
| 104 | `companyLahore` | 1846 | tag+cond (`GBR`) | **rewrite** | Dispatch pushed via `hd()`; convert `tag` wrapper to region/state owner predicate |

---

## 5. Audit of all 79 `HISTORY_DISPATCHES` in `src/history.js` (`HI7`)

Audited programmatically (`HISTORY_DISPATCHES.length === 79`). Every dispatch already stores `title`, `history`, `date`, `span`, and multi-option `options` — **only the `tag` wrapper needs rewriting to `REGION` / `REG_OF` predicates in M2** (`FX5`).

| # | Dispatch `id` | Year | Current trigger kind | Action | Migration / Audit Note |
|---:|---|---:|---|---|---|
| 1 | `zollverein` | 1836 | tag (`PRU`) + stat/reform | **rewrite** | Replace hardcoded `PRU` with dynamic region-table owner (`REG_OF` / `REGION`) |
| 2 | `panic1837Relief` | 1837 | tag (`USA`) + stat/reform | **rewrite** | Replace hardcoded `USA` with dynamic region-table owner (`REG_OF` / `REGION`) |
| 3 | `chartism` | 1838 | tag (`GBR`) + stat/reform | **rewrite** | Replace hardcoded `GBR` with dynamic region-table owner (`REG_OF` / `REGION`) |
| 4 | `belgianNeutrality` | 1839 | tag (`GBR`) + stat/reform | **rewrite** | Replace hardcoded `GBR` with dynamic region-table owner (`REG_OF` / `REGION`) |
| 5 | `opiumCrisis` | 1839 | tag (`CHI`) + stat/reform | **rewrite** | Replace hardcoded `CHI` with dynamic region-table owner (`REG_OF` / `REGION`) |
| 6 | `tanzimatEdict` | 1839 | tag (`OTT`) + stat/reform | **rewrite** | Replace hardcoded `OTT` with dynamic region-table owner (`REG_OF` / `REGION`) |
| 7 | `texasAdmission` | 1845 | tag (`USA`) + stat/reform | **rewrite** | Replace hardcoded `USA` with dynamic region-table owner (`REG_OF` / `REGION`) |
| 8 | `punjabTrade` | 1846 | tag (`PUN`) + state/prov | **rewrite** | Replace hardcoded `PUN` with dynamic region-table owner (`REG_OF` / `REGION`) |
| 9 | `mexicanSettlement` | 1846 | tag (`USA`) + state/prov | **rewrite** | Replace hardcoded `USA` with dynamic region-table owner (`REG_OF` / `REGION`) |
| 10 | `oregon` | 1846 | tag (`USA`) + stat/reform | **rewrite** | Replace hardcoded `USA` with dynamic region-table owner (`REG_OF` / `REGION`) |
| 11 | `cornLawsDispatch` | 1846 | tag (`GBR`) + stat/reform | **rewrite** | Replace hardcoded `GBR` with dynamic region-table owner (`REG_OF` / `REGION`) |
| 12 | `sonderbund` | 1847 | tag (`SWI`) + stat/reform | **rewrite** | Replace hardcoded `SWI` with dynamic region-table owner (`REG_OF` / `REGION`) |
| 13 | `secondRepublic` | 1848 | tag (`FRA`) + stat/reform | **rewrite** | Replace hardcoded `FRA` with dynamic region-table owner (`REG_OF` / `REGION`) |
| 14 | `californiaGold` | 1849 | tag (`USA`) + stat/reform | **rewrite** | Replace hardcoded `USA` with dynamic region-table owner (`REG_OF` / `REGION`) |
| 15 | `punjab1849` | 1849 | tag (`PUN`) + state/prov | **rewrite** | Replace hardcoded `PUN` with dynamic region-table owner (`REG_OF` / `REGION`) |
| 16 | `punjab1849Independent` | 1849 | tag (`PUN`) + state/prov | **rewrite** | Replace hardcoded `PUN` with dynamic region-table owner (`REG_OF` / `REGION`) |
| 17 | `bombayRailway` | 1853 | tag (`GBR`) + stat/reform | **rewrite** | Replace hardcoded `GBR` with dynamic region-table owner (`REG_OF` / `REGION`) |
| 18 | `perry` | 1853 | tag (`JAP`) + stat/reform | **rewrite** | Replace hardcoded `JAP` with dynamic region-table owner (`REG_OF` / `REGION`) |
| 19 | `perryReturn` | 1854 | tag (`JAP`) + stat/reform | **rewrite** | Replace hardcoded `JAP` with dynamic region-table owner (`REG_OF` / `REGION`) |
| 20 | `kansasNebraska` | 1854 | tag (`USA`) + stat/reform | **rewrite** | Replace hardcoded `USA` with dynamic region-table owner (`REG_OF` / `REGION`) |
| 21 | `bowring1855` | 1855 | tag (`SIA`) + state/prov | **rewrite** | Replace hardcoded `SIA` with dynamic region-table owner (`REG_OF` / `REGION`) |
| 22 | `siam1856` | 1856 | tag (`SIA`) + state/prov | **rewrite** | Replace hardcoded `SIA` with dynamic region-table owner (`REG_OF` / `REGION`) |
| 23 | `panic1857Relief` | 1857 | tag (`USA`) + stat/reform | **rewrite** | Replace hardcoded `USA` with dynamic region-table owner (`REG_OF` / `REGION`) |
| 24 | `india1858` | 1858 | tag (`GBR`) + state/prov | **rewrite** | Replace hardcoded `GBR` with dynamic region-table owner (`REG_OF` / `REGION`) |
| 25 | `india1858Rail` | 1858 | tag (`GBR`) + state/prov | **rewrite** | Replace hardcoded `GBR` with dynamic region-table owner (`REG_OF` / `REGION`) |
| 26 | `serfEmancipation` | 1861 | tag (`RUS`) + stat/reform | **rewrite** | Replace hardcoded `RUS` with dynamic region-table owner (`REG_OF` / `REGION`) |
| 27 | `selfStrengthening` | 1861 | tag (`CHI`) + stat/reform | **rewrite** | Replace hardcoded `CHI` with dynamic region-table owner (`REG_OF` / `REGION`) |
| 28 | `polish1863` | 1863 | tag (`RUS`) + state/prov | **rewrite** | Replace hardcoded `RUS` with dynamic region-table owner (`REG_OF` / `REGION`) |
| 29 | `reconstruction` | 1865 | tag (`USA`) + state/prov | **rewrite** | Replace hardcoded `USA` with dynamic region-table owner (`REG_OF` / `REGION`) |
| 30 | `ausgleich` | 1867 | tag (`AUS`) + stat/reform | **rewrite** | Replace hardcoded `AUS` with dynamic region-table owner (`REG_OF` / `REGION`) |
| 31 | `meijiChoice` | 1868 | tag (`JAP`) + stat/reform | **rewrite** | Replace hardcoded `JAP` with dynamic region-table owner (`REG_OF` / `REGION`) |
| 32 | `parisCommune` | 1871 | tag (`FRA`) + stat/reform | **rewrite** | Replace hardcoded `FRA` with dynamic region-table owner (`REG_OF` / `REGION`) |
| 33 | `iwakura` | 1871 | tag (`JAP`) + stat/reform | **rewrite** | Replace hardcoded `JAP` with dynamic region-table owner (`REG_OF` / `REGION`) |
| 34 | `panic1873Relief` | 1873 | tag (`USA`) + stat/reform | **rewrite** | Replace hardcoded `USA` with dynamic region-table owner (`REG_OF` / `REGION`) |
| 35 | `ottomanDebt` | 1875 | tag (`OTT`) + stat/reform | **rewrite** | Replace hardcoded `OTT` with dynamic region-table owner (`REG_OF` / `REGION`) |
| 36 | `suezShares` | 1875 | tag (`GBR`) + state/prov | **rewrite** | Replace hardcoded `GBR` with dynamic region-table owner (`REG_OF` / `REGION`) |
| 37 | `egyptDebt` | 1876 | tag (`EGY`) + stat/reform | **rewrite** | Replace hardcoded `EGY` with dynamic region-table owner (`REG_OF` / `REGION`) |
| 38 | `ottomanConstitution` | 1876 | tag (`OTT`) + stat/reform | **rewrite** | Replace hardcoded `OTT` with dynamic region-table owner (`REG_OF` / `REGION`) |
| 39 | `pacific1879` | 1879 | tag (`CHL`) + state/prov | **rewrite** | Replace hardcoded `CHL` with dynamic region-table owner (`REG_OF` / `REGION`) |
| 40 | `pacific1883` | 1883 | tag (`CHL`) + state/prov | **rewrite** | Replace hardcoded `CHL` with dynamic region-table owner (`REG_OF` / `REGION`) |
| 41 | `pacific1883Claims` | 1883 | tag (`CHL`) + state/prov | **rewrite** | Replace hardcoded `CHL` with dynamic region-table owner (`REG_OF` / `REGION`) |
| 42 | `brazilAbolition` | 1888 | tag (`BRA`) + stat/reform | **rewrite** | Replace hardcoded `BRA` with dynamic region-table owner (`REG_OF` / `REGION`) |
| 43 | `wichale` | 1889 | tag (`ETH`) + stat/reform | **rewrite** | Replace hardcoded `ETH` with dynamic region-table owner (`REG_OF` / `REGION`) |
| 44 | `brazilRepublic` | 1889 | tag (`BRA`) + stat/reform | **rewrite** | Replace hardcoded `BRA` with dynamic region-table owner (`REG_OF` / `REGION`) |
| 45 | `brazilTransition` | 1891 | tag (`BRA`) + stat/reform | **rewrite** | Replace hardcoded `BRA` with dynamic region-table owner (`REG_OF` / `REGION`) |
| 46 | `wichaleDenounced` | 1893 | tag (`ETH`) + state/prov | **rewrite** | Replace hardcoded `ETH` with dynamic region-table owner (`REG_OF` / `REGION`) |
| 47 | `wichaleUnsigned` | 1893 | tag (`ETH`) + state/prov | **rewrite** | Replace hardcoded `ETH` with dynamic region-table owner (`REG_OF` / `REGION`) |
| 48 | `panic1893Relief` | 1893 | tag (`USA`) + stat/reform | **rewrite** | Replace hardcoded `USA` with dynamic region-table owner (`REG_OF` / `REGION`) |
| 49 | `siam1893` | 1893 | tag (`SIA`) + state/prov | **rewrite** | Replace hardcoded `SIA` with dynamic region-table owner (`REG_OF` / `REGION`) |
| 50 | `korea1894` | 1894 | tag (`JAP`) + stat/reform | **rewrite** | Replace hardcoded `JAP` with dynamic region-table owner (`REG_OF` / `REGION`) |
| 51 | `dreyfus` | 1894 | tag (`FRA`) + stat/reform | **rewrite** | Replace hardcoded `FRA` with dynamic region-table owner (`REG_OF` / `REGION`) |
| 52 | `siam1896` | 1896 | tag (`SIA`) + state/prov | **rewrite** | Replace hardcoded `SIA` with dynamic region-table owner (`REG_OF` / `REGION`) |
| 53 | `adwa` | 1896 | tag (`ETH`) + state/prov | **rewrite** | Replace hardcoded `ETH` with dynamic region-table owner (`REG_OF` / `REGION`) |
| 54 | `fashoda` | 1898 | tag (`FRA`) + stat/reform | **rewrite** | Replace hardcoded `FRA` with dynamic region-table owner (`REG_OF` / `REGION`) |
| 55 | `hague1899` | 1899 | tag (`RUS`) + stat/reform | **rewrite** | Replace hardcoded `RUS` with dynamic region-table owner (`REG_OF` / `REGION`) |
| 56 | `norway1905` | 1905 | tag (`SWE`) + state/prov | **rewrite** | Replace hardcoded `SWE` with dynamic region-table owner (`REG_OF` / `REGION`) |
| 57 | `russian1905` | 1905 | tag (`RUS`) + stat/reform | **rewrite** | Replace hardcoded `RUS` with dynamic region-table owner (`REG_OF` / `REGION`) |
| 58 | `persianConstitution` | 1906 | tag (`PER`) + stat/reform | **rewrite** | Replace hardcoded `PER` with dynamic region-table owner (`REG_OF` / `REGION`) |
| 59 | `panic1907Relief` | 1907 | tag (`USA`) + stat/reform | **rewrite** | Replace hardcoded `USA` with dynamic region-table owner (`REG_OF` / `REGION`) |
| 60 | `youngTurks` | 1908 | tag (`OTT`) + stat/reform | **rewrite** | Replace hardcoded `OTT` with dynamic region-table owner (`REG_OF` / `REGION`) |
| 61 | `congoReform` | 1908 | tag (`BEL`) + stat/reform | **rewrite** | Replace hardcoded `BEL` with dynamic region-table owner (`REG_OF` / `REGION`) |
| 62 | `mexicanRevolution` | 1910 | tag (`MEX`) + stat/reform | **rewrite** | Replace hardcoded `MEX` with dynamic region-table owner (`REG_OF` / `REGION`) |
| 63 | `tripoli1911` | 1911 | tag (`OTT`) + state/prov | **rewrite** | Replace hardcoded `OTT` with dynamic region-table owner (`REG_OF` / `REGION`) |
| 64 | `xinhai` | 1911 | tag (`CHI`) + stat/reform | **rewrite** | Replace hardcoded `CHI` with dynamic region-table owner (`REG_OF` / `REGION`) |
| 65 | `july1914` | 1914 | tag (`AUS`) + stat/reform | **rewrite** | Replace hardcoded `AUS` with dynamic region-table owner (`REG_OF` / `REGION`) |
| 66 | `suffrage` | 1918 | tag (`GBR`) + stat/reform | **rewrite** | Replace hardcoded `GBR` with dynamic region-table owner (`REG_OF` / `REGION`) |
| 67 | `washingtonNaval` | 1922 | tag (`JAP`) + stat/reform | **rewrite** | Replace hardcoded `JAP` with dynamic region-table owner (`REG_OF` / `REGION`) |
| 68 | `crash1929Relief` | 1929 | tag (`USA`) + stat/reform | **rewrite** | Replace hardcoded `USA` with dynamic region-table owner (`REG_OF` / `REGION`) |
| 69 | `gold1931` | 1931 | tag (`GBR`) + stat/reform | **rewrite** | Replace hardcoded `GBR` with dynamic region-table owner (`REG_OF` / `REGION`) |
| 70 | `newDeal` | 1933 | tag (`USA`) + stat/reform | **rewrite** | Replace hardcoded `USA` with dynamic region-table owner (`REG_OF` / `REGION`) |
| 71 | `persianBudget` | 1907 | tag (`PER`) + stat/reform | **rewrite** | Replace hardcoded `PER` with dynamic region-table owner (`REG_OF` / `REGION`) |
| 72 | `persianPetition` | 1908 | tag (`PER`) + stat/reform | **rewrite** | Replace hardcoded `PER` with dynamic region-table owner (`REG_OF` / `REGION`) |
| 73 | `koreanNeutrality` | 1894 | tag (`KOR`) + state/prov | **rewrite** | Replace hardcoded `KOR` with dynamic region-table owner (`REG_OF` / `REGION`) |
| 74 | `koreanMovement` | 1919 | tag (`JAP`) + stat/reform | **rewrite** | Replace hardcoded `JAP` with dynamic region-table owner (`REG_OF` / `REGION`) |
| 75 | `ethiopianMissions` | 1896 | tag (`ETH`) + state/prov | **rewrite** | Replace hardcoded `ETH` with dynamic region-table owner (`REG_OF` / `REGION`) |
| 76 | `saltProtests` | 1930 | tag (`GBR`) + stat/reform | **rewrite** | Replace hardcoded `GBR` with dynamic region-table owner (`REG_OF` / `REGION`) |
| 77 | `indiaTalks` | 1931 | tag (`GBR`) + state/prov | **rewrite** | Replace hardcoded `GBR` with dynamic region-table owner (`REG_OF` / `REGION`) |
| 78 | `chileDepression` | 1930 | tag (`CHL`) + stat/reform | **rewrite** | Replace hardcoded `CHL` with dynamic region-table owner (`REG_OF` / `REGION`) |
| 79 | `companyLahore` | 1846 | tag (`GBR`) + state/prov | **rewrite** | Replace hardcoded `GBR` with dynamic region-table owner (`REG_OF` / `REGION`) |

---

## 6. M2 & M3 delivery split (opened after review)

1. **`M2 — Event Schema & Dispatch Migration (FX5)` (Codex):** Add `regionHolders(regId)` / `ownerOf(provId)` helpers in `src/events.js` & `src/history.js`, migrate the 96 tag-keyed events/dispatches to region tables without breaking save compatibility.
2. **`M2 — Hero Nation Event Expansion (60 Events)` (AI Studio + Codex):** Author the 60 ranked events above in exact `src/events.js` shape with `payoff` tables and `source` citations, wired to the 40 event pictures in `docs/ART_STYLE_GUIDE.md`.
3. **`#191 WOW5` & `#195 WOW9` (M3):** Historical Ghost Map & Almanac fed from the same verified source timelines.

## 7. Still open for #159

- [x] Timeline per region (`Europe`, `Ottoman lands and Middle East`, `South Asia`, `East Asia`, `Americas`, `Africa`) with sources
- [x] About 12 ranked events per hero nation (`GBR`, `OTT`, `PUN`, `PRU`, `USA` — 60 total), triggers from region tables (`REGION` / `REG_OF`, zero nation tags)
- [x] Complete audit table of all 104 events and 79 dispatches: `id`, `year`, `trigger kind`, `keep` or `rewrite`
- [ ] Owner approval of this plan
