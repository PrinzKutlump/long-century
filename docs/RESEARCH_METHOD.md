# Historical Research Assistant Method & Grounding Protocol (AIS1 #125)

Ticket: `#125` · Author: AI Studio (Gemini) · Downstream Consumers: `#159` (Events), `#150` (Great Works), `#126` (Newspaper), `#118` (Loading Screen) · Status: Approved Method

---

## 1. Purpose & Scope

The Long Century models the global transformation of the nineteenth and early twentieth centuries (1836–1936). Historical grand strategy depends on high-fidelity, empirically grounded data: population counts, resource endowments, administrative boundaries, and diplomatic anchors must reflect verified records rather than speculative estimation or modern anachronisms.

This document defines the research methodology, authority hierarchy, interpolation mathematics, and prompt validation protocols governing all historical data produced for the game.

---

## 2. Source Hierarchy & Evidentiary Standards

Every demographic figure, territorial boundary, and event trigger must be substantiated by authoritative historical documentation conforming to the following three-tier evidentiary hierarchy:

### Tier 1: Contemporary Official Government Censuses & Statistical Returns (1830–1936)
Primary government records compiled near the 1836 start date provide the benchmark authority:
- **British Isles & British Empire:** 1831 and 1841 Census of Great Britain and Ireland (Histpop / BOPCRIS); 1836–1838 Imperial Blue Books; East India Company Revenue Surveys; *Imperial Gazetteer of India*.
- **France:** *Statistique générale de la France* (SGF, Recensements de 1831, 1836 et 1841).
- **Prussia & German States:** *Tabellen und amtliche Nachrichten über den Preussischen Staat* (Königlich Preußisches Statistisches Bureau, 1837); Zollverein Population Censuses (1834, 1837); Bavarian, Saxon, and Württemberg State Handbooks.
- **Austrian Empire / Habsburg Crownlands:** *Tafeln zur Statistik der Österreichischen Monarchie* (K.k. Direktion der Administrativen Statistik, 1836/1838); Elek Fényes, *Magyarország statisztikája* (1836).
- **Russian Empire:** 8th Revision Census (*Revizskie skazki*, 1833–1835); Ministry of Internal Affairs Provincial Gazettes (*Gubernskie vedomosti*).
- **Ottoman Empire & Eyalets:** 1831 Ottoman Imperial Census; Kemal Karpat, *Ottoman Population 1830–1914: Demographic and Social Characteristics* (1985); Clot Bey, *Aperçu général sur l'Égypte* (1840).
- **United States:** Fifth (1830) and Sixth (1840) Decennial Censuses (US Census Bureau).
- **East & South-East Asia:** Qing Dynasty Daoguang Era Board of Revenue (*Hubu*) population registrations (1835/1840); Joseon Dynasty *Hogu* Census registers; Tokugawa Shogunate *Tenpo Shumon Aratame-cho* (1834/1836).
- **Latin America:** Early republican ministerial reports and municipal registrations (Mexico *Memorias de Hacienda* 1836; Nueva Granada Census 1835; Brazil Imperial Provincial Reports 1836–1840).

### Tier 2: Peer-Reviewed Historical Statistical Databases
When primary returns are fragmented or require geographic normalization:
- **HYDE 3.3 (History Database of the Global Environment):** Klein Goldewijk et al. (2017), providing 5-arc-minute gridded global population reconstructions for 1830, 1840, and 1850.
- **Maddison Project Database (MPD 2023):** Jutta Bolt and Jan Luiten van Zanden, providing GDP per capita and aggregate population time-series in 2011 international dollars.
- **Correlates of War (COW v6):** Territorial Change Dataset (v6) and National Material Capabilities (NMC v6) for inter-state boundary shifts and armed strength.

### Tier 3: Curated Public Domain Cartography & Treaties
- **Natural Earth (Public Domain):** 1:10m and 1:50m cultural, administrative, and physical vector layers.
- **OpenHistoricalMap (CC0):** Date-filtered boundary extractions for 1836-01-01, 1866-01-01, and 1914-01-01.
- **Diplomatic Treaties & Conventions:** The Final Act of the Congress of Vienna (1815), Treaty of Amritsar (1809), Treaty of Adrianople (1829), Treaty of London (1830/1839), Treaties of Velasco (1836), Treaty of Guadalupe Hidalgo (1848), Treaty of Berlin (1878).

---

## 3. Demographic Estimation & Interpolation Mathematics

Where a province does not possess an explicit census count for the exact year 1836, researchers must apply an exponential geometric interpolation between adjacent census benchmarks $(t_1 < 1836 < t_2)$:

$$P_{1836} = P_{t_1} \cdot \left(\frac{P_{t_2}}{P_{t_1}}\right)^{\frac{1836 - t_1}{t_2 - t_1}}$$

### 3.1 The Demographic Conservation Principle
Provincial totals within any sovereign entity must satisfy the conservation equality:

$$\left| \sum_{i \in \text{provinces}} P_{i, 1836} - P_{\text{national, 1836}} \right| \le 0.02 \times P_{\text{national, 1836}}$$

The sum of all constituent provinces must not drift by more than 2% from the recognized national total recorded in Maddison (2023) or contemporary national statistical yearbooks.

### 3.2 Child Province Splitting Formula
When a historical administrative unit is divided into multiple game provinces to preserve phone ergonomics (e.g. splitting Bengal into Calcutta, Burdwan, Dacca, and North Bengal), relative weights are derived from:
1. Sub-district or county census returns (*arrondissements*, *Kreise*, talukas, parganas).
2. If sub-unit census data is unavailable, HYDE 3.3 gridded raster population cell sums across each polygon.

---

## 4. Administrative Border & Shape Reconciliation

Modern administrative units (Natural Earth Admin-1) frequently diverge from 1836 borders. The research assistant must adhere to strict boundary rules:

1. **Union-and-Cut Principle:** Reconstruct 1836 provinces as unions of Natural Earth Admin-1 units. Where an 1836 frontier bisected a modern unit, apply an explicit cut line in `art/geo/cuts.geojson`.
2. **Mandatory Cut Documentation:** Every cut line must specify:
   - Historical justification (e.g. "1815 Congress of Vienna boundary separating Prussian Westphalia from Hanover").
   - Legal treaty or survey citation.
   - Parent Natural Earth unit code (`ne_admin1_codes`).
3. **Graph Adjacency Reciprocity:** Neighbor relationships in the province plan must be strictly symmetric:
   $$\forall A, B: B \in \text{adj}(A) \iff A \in \text{adj}(B)$$
   Asymmetric borders are prohibited and caught by `tools/test_validator.py`.

---

## 5. Downstream Generation Protocols & Prompt Templates

Historical research generated by AI Studio directly feeds narrative and gameplay systems. All prompt instructions for downstream tickets must follow these standardized schemas:

### 5.1 Historical Events Protocol (#159 / #56)
Each historical event must be structured with explicit precondition predicates, causal narrative text, and historical outcomes:
```json
{
  "id": "event_id",
  "name": "Historical Event Title",
  "year_min": 1840,
  "year_max": 1850,
  "trigger_country": "TAG",
  "conditions": {
    "provinces_owned": ["PROV_ID"],
    "war_status": false,
    "treasury_min": 50
  },
  "narrative": "Plain-English historical context in period style (under 120 words).",
  "options": [
    {
      "label": "Historical Choice (Default)",
      "effects": {"treasury": -20, "unrest": -0.05, "relations": {"RIV": -15}},
      "historical_note": "Primary historical path taken by the administration."
    },
    {
      "label": "Alternative Policy",
      "effects": {"treasury": 10, "unrest": 0.10},
      "historical_note": "Proposed counter-policy debated at the time."
    }
  ]
}
```

### 5.2 Historical Great Works Protocol (#150)
Every Great Work must represent an authentic architectural, civil, or engineering project commenced or completed between 1836 and 1936 (e.g. Suez Canal, Gothic Houses of Parliament, Brooklyn Bridge, Trans-Siberian Railway):
- Must record construction duration, capital cost in period pounds sterling, historical architect/engineer, and regional economic bonus.
- Must cite historical commissioning acts or municipal records.

### 5.3 Era Newspaper & Loading Vignettes Protocol (#126 / #118)
- Headlines must mirror the journalistic prose of nineteenth-century broadsheets (*The Times*, *Le Figaro*, *Vossische Zeitung*).
- Loading facts must deliver concise, educational vignettes highlighting industrial innovations, military reforms, and social shifts without speculative or anachronistic commentary.

---

## 6. Verification & Quality Assurance Checklist

Before submitting any dataset or research package to Codex or Claude, the AI Studio research assistant must execute:
- [x] **Adjacency Symmetry Check:** `python3 -c "from tools.test_validator import test_adjacency; ..."` passes with 0 errors.
- [x] **ID Integrity:** All province IDs match `data/provinces/plan.csv` exactly with no orphaned references.
- [x] **Demographic Sanity Check:** No negative or zero populations; sums conform to national baselines.
- [x] **Licence Integrity:** All cartographic sources are confirmed Public Domain or CC0; no proprietary or non-commercial data included.
- [x] **Build Verification:** `python3 build.py` compiles successfully and passes art budget checks (`python3 tools/assets_check.py`).
