#!/usr/bin/env python3
"""Compare the game with Correlates of War data, 1836-1936, and write docs/CALIBRATION_REPORT.md.

Calibration only: reads the built game (dist/lc-app-bundle.js, run `npm run build` first) through
tools/cal_harness.js and never changes engine code. A legacy build also works with
`LC_BUILD=dist/long-century.html` after `python3 build.py`.

  python3 tools/calibrate_cow.py                  # runs seeds 7 3 11 (about 90 s each, 2 at a time)
  python3 tools/calibrate_cow.py --reuse          # reuse /tmp/cal_seed_<n>.json when present
  python3 tools/calibrate_cow.py --seeds 7 --out /tmp/r.md

Reads only the public aggregate produced by tools/derive_cow.py in the private archive.
"""
import argparse, json, math, os, subprocess, sys
from collections import defaultdict
from hashlib import sha256
from pathlib import Path

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
COW = Path(ROOT) / "data" / "derived" / "cow_summary.json"
STATE_LOSS_CAUSES = ("conquest", "annexation", "plebiscite", "unification", "rebellion", "unattributed")
WAR_KINDS = ("inter-state", "extra-state", "intra-state")
REGIONS = ("Europe", "Middle East", "South Asia", "East Asia", "Americas", "Africa", "Other", "Unmapped")
DECADES = ["1836-39"] + [f"{y}s" for y in range(1840, 1940, 10)]
SNAP_YEARS = (1850, 1880, 1914)
GP_TAGS = {"GBR", "FRA", "RUS", "AUS", "USA", "PRU", "GER", "OTT", "SAR", "ITA", "CHI", "JAP"}
# game tag -> COW ccode (only states that can rank in the top 8 of a metric)
CC = {"GBR": 200, "FRA": 220, "RUS": 365, "AUS": 300, "USA": 2, "PRU": 255, "GER": 255, "OTT": 640,
      "NED": 210, "SAR": 325, "ITA": 325, "CHI": 710, "JAP": 740, "SPA": 230, "BEL": 211, "SWE": 380,
      "DEN": 390, "SWI": 225, "POR": 235, "BRA": 140, "MEX": 70, "ARG": 160, "PER": 630, "GRE": 350,
      "BAV": 245, "SAX": 269, "WUR": 271, "HAN": 240, "TUS": 337, "SIC": 329, "CHL": 155, "SER": 345,
      "RMN": 360, "NOR": 385, "PEU": 135, "COL": 100, "CLM": 100}


def decade(year):
    return 0 if year < 1840 else min((year - 1840) // 10 + 1, 10)


def load_cow(path):
    with path.open(encoding="utf-8") as stream:
        data = json.load(stream)
    if data["schema"] != 1 or data["decades"] != DECADES:
        raise ValueError("Unsupported COW summary schema or decade buckets")
    return data


def run_seeds(seeds, reuse):
    todo = [s for s in seeds if not (reuse and os.path.exists(f"/tmp/cal_seed_{s}.json"))]
    procs = []
    for s in todo:
        procs.append(subprocess.Popen(["node", os.path.join(ROOT, "tools", "cal_harness.js"), str(s), f"/tmp/cal_seed_{s}.json"]))
        while sum(p.poll() is None for p in procs) >= 2:  # two cores
            procs[0].wait() if procs[0].poll() is None else procs[[p.poll() is None for p in procs].index(True)].wait()
    for p in procs:
        if p.wait() != 0:
            sys.exit("harness failed")
    return {s: json.load(open(f"/tmp/cal_seed_{s}.json")) for s in seeds}


def state_formations(run):
    return run["formed"] + [e for e in run["renamed"] if e["to"] in ("Germany", "Italy")]


def is_gp_war(war):
    return bool((set(war["sideA"]) | set(war["sideD"])) & (GP_TAGS | set(war["gp"])))


def game_decades(runs):
    """Mean per decade across seeds: wars, wars with a great power, destroyed, formed."""
    out = {k: [0.0] * 11 for k in ("wars", "gpwars", "destroyed", "formed")}
    for d in runs.values():
        for w in d["wars"]:
            if w["kind"] != "inter-state":
                continue
            i = decade(1836 + w["t"] // 12)
            out["wars"][i] += 1
            if is_gp_war(w):
                out["gpwars"][i] += 1
        for e in d["destroyed"]:
            out["destroyed"][decade(1836 + (e["t"] - 1) // 12)] += 1
        for e in state_formations(d):
            out["formed"][decade(1836 + (e["t"] - 1) // 12)] += 1
    n = len(runs)
    return {k: [v / n for v in vs] for k, vs in out.items()}


def game_regions(runs):
    columns = (*WAR_KINDS, *STATE_LOSS_CAUSES, "formed")
    totals = {region: dict.fromkeys(columns, 0) for region in REGIONS}
    for run in runs.values():
        for war in run["wars"]:
            totals[war["region"]][war["kind"]] += 1
        for loss in run["destroyed"]:
            totals[loss["region"]][loss["cause"]] += 1
        for formation in state_formations(run):
            totals[formation["region"]]["formed"] += 1
    return [
        (region, *(f"{totals[region][column] / len(runs):.1f}" for column in columns))
        for region in REGIONS
        if region != "Unmapped" or any(totals[region].values())
    ]


def spearman(a, b):
    def ranks(x):
        order = sorted(range(len(x)), key=lambda i: -x[i])
        r = [0] * len(x)
        for k, i in enumerate(order):
            r[i] = k + 1
        return r
    ra, rb = ranks(a), ranks(b)
    n = len(a)
    return 1 - 6 * sum((x - y) ** 2 for x, y in zip(ra, rb)) / (n * (n * n - 1)) if n > 2 else float("nan")


def snapshot_tables(runs, nmc):
    """Compare COW top-eight shares with the same pool in each game snapshot."""
    metrics = [("army", "milper", "units"), ("steel/iron", "irst", "steel"), ("population", "tpop", "pop")]
    cells, tables = [], []
    seeds = sorted(runs)
    for y in SNAP_YEARS:
        cow = nmc[str(y)]
        pool = cow["pool"]
        pool_tag = {}
        for cc in pool:
            pool_tag[cc] = next((t for t, c in CC.items() if c == cc and any(t in runs[s]["snaps"][str(y)] for s in seeds)), None)
        for mname, cm, gm in metrics:
            metric = cow["metrics"][cm]
            cow_pool = dict(zip(pool, metric["shares"], strict=True))
            # game values: mean across seeds (state absent = 0)
            gv = {}
            for cc in pool:
                tag = pool_tag[cc]
                gv[cc] = sum(runs[s]["snaps"][str(y)].get(tag, {}).get(gm, 0) for s in seeds) / len(seeds) if tag else 0
            tot_g = sum(gv.values()) or 1
            rows = []
            for cc in pool:
                sc, sg = cow_pool[cc], gv[cc] / tot_g
                name = next((t for t, c in CC.items() if c == cc and t == pool_tag[cc]), None) or str(cc)
                ratio = (sg + 0.005) / (sc + 0.005)
                rows.append((name, cow_pool[cc], sc, gv[cc], sg, ratio))
                if max(sc, sg) >= 0.05:
                    cells.append((abs(math.log(ratio)), mname, y, name, sc, sg))
            rho = spearman([r[1] for r in rows], [r[3] for r in rows])
            # top 8 lists over all mapped states
            top_c = [next((t for t, c in CC.items() if c == cc), str(cc)) for cc in metric["top"]]
            mean_g = defaultdict(float)
            for s in seeds:
                for tag, v in runs[s]["snaps"][str(y)].items():
                    mean_g[tag] += v[gm] / len(seeds)
            top_g = [t for t, _ in sorted(mean_g.items(), key=lambda kv: -kv[1])[:8]]
            tables.append((y, mname, rows, rho, top_c, top_g))
    return tables, cells


def md_table(head, rows):
    return "\n".join(["| " + " | ".join(head) + " |", "|" + "---|" * len(head)] + ["| " + " | ".join(map(str, r)) + " |" for r in rows])


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("--seeds", type=int, nargs="+", default=[7, 3, 11])
    ap.add_argument("--reuse", action="store_true")
    ap.add_argument("--out", default=os.path.join(ROOT, "docs", "CALIBRATION_REPORT.md"))
    ap.add_argument("--cow-summary", type=Path, default=COW)
    a = ap.parse_args()
    try:
        cow = load_cow(a.cow_summary)
        inter = cow["wars"]["inter-state"]
        cw_all, cw_gp = inter["total"], inter["great_powers"]
        cf, cd = cow["states"]["formed"], cow["states"]["destroyed"]
        nmc = cow["snapshots"]
        citations = cow["citations"]
    except (OSError, TypeError, KeyError, ValueError) as exc:
        ap.error(f"COW aggregate summary unavailable or invalid ({exc}). See #13 and tools/derive_cow.py.")
    runs = run_seeds(a.seeds, a.reuse)
    if any(w.get("kind") not in WAR_KINDS for d in runs.values() for w in d["wars"]):
        ap.error("Calibration data lacks war categories. Run again without --reuse.")
    if any(e.get("cause") not in STATE_LOSS_CAUSES for d in runs.values() for e in d["destroyed"]):
        ap.error("Calibration data lacks state-loss causes. Run again without --reuse.")
    if any(any("provinces" not in d.get("britishIndia", {}).get(str(y), {}) for y in SNAP_YEARS) for d in runs.values()):
        ap.error("Calibration data lacks the British India split. Run again without --reuse.")
    if any(event.get("region") not in REGIONS for d in runs.values()
           for key in ("wars", "destroyed", "formed", "renamed") for event in d[key]):
        ap.error("Calibration data lacks regional attribution. Run again without --reuse.")
    build = next(iter(runs.values())).get("build")
    if not build or any(d.get("build") != build or d["seed"] != seed for seed, d in runs.items()):
        ap.error("Seed outputs have missing or mixed build provenance. Run again without --reuse.")
    revision = subprocess.run(
        ["git", "log", "-1", "--format=%H", "--", "src", "engine-files.json", "scripts/transpile-engine.cjs",
         "vite.config.js", "package-lock.json", "build.py", "build.mjs"],
        cwd=ROOT, capture_output=True, text=True
    ).stdout.strip()
    build_file = Path(build["file"])
    command = ["python3 tools/calibrate_cow.py"]
    if a.seeds != [7, 3, 11]:
        command.append("--seeds " + " ".join(map(str, a.seeds)))
    if a.reuse:
        command.append("--reuse")
    gd = game_decades(runs)
    n = len(runs)
    L = ["# Calibration report: game vs Correlates of War, 1836–1936",
         "", f"Generated with `{' '.join(command)}` using AI-only worlds and seeds {', '.join(map(str, a.seeds))}.",
         "", "## Provenance",
         f"- Game build `{build_file.name}`, Node `{build['node']}`. The JavaScript read by the harness has SHA-256 `{build['sha256']}`.",
         f"- COW summary schema {cow['schema']}, `{a.cow_summary.name}`, SHA-256 `{sha256(a.cow_summary.read_bytes()).hexdigest()}`.",
         *([f"- Latest engine or build-input commit in the checkout at report generation `{revision}`."] if revision and not a.reuse else []),
         *(["- Build command `python3 build.py`. Set `LC_BUILD=dist/long-century.html` when running the report."] if build_file.suffix == ".html" else []),
         "", "## Method and caveats",
         "- The harness replays 1,200 months from January 1836 up to January 1936 with no player. "
         "The COW war counts include starts in 1936. The 1930s row therefore covers 1930–35 in the game and 1930–36 in COW.",
         "- Game wars are formal declarations of any size. COW series use their published definitions, including a 1,000 battle-death threshold. "
         "The historical aggregate dates each war by its first start year.",
         "- Great-power involvement uses the country set in [WAR_CALIBRATION.md](WAR_CALIBRATION.md). "
         "A game war also qualifies if any participant was in `G.gp` at declaration.",
         "- COW state entries and exits use first and last years of NMC v7 coverage as a proxy. "
         "Game formations count newly alive tags and the Germany and Italy name changes.",
         "- COW military personnel and population are reported in thousands. COW iron and steel is reported in thousand tons and includes pig iron. "
         "Game measures are land units, population in the engine's units, and annual steel factory output.",
         "- Shares use the eight countries with the highest COW CINC in each snapshot year. "
         "The same pool is used on the game side. Ratios use `(game share + 0.005) / (COW share + 0.005)`.",
         ""]
    L += ["Sources: " + "; ".join(citations), "", "## (a) Wars and states per decade", "", f"Game = mean of {n} seed(s). Both war columns in this table count inter-state wars.", ""]
    rows = []
    for i, d in enumerate(DECADES):
        rows.append((d, cw_all[i], f"{gd['wars'][i]:.1f}", cw_gp[i], f"{gd['gpwars'][i]:.1f}", cd[i], f"{gd['destroyed'][i]:.1f}", cf[i], f"{gd['formed'][i]:.1f}"))
    rows.append(("Total", sum(cw_all), f"{sum(gd['wars']):.1f}", sum(cw_gp), f"{sum(gd['gpwars']):.1f}", sum(cd), f"{sum(gd['destroyed']):.1f}", sum(cf), f"{sum(gd['formed']):.1f}"))
    L.append(md_table(["Decade", "COW wars", "Game wars", "COW GP wars", "Game GP wars", "COW states ended (NMC)", "Game destroyed", "COW states joined (NMC)", "Game formed"], rows))
    buckets = {kind: [0] * len(DECADES) for kind in WAR_KINDS}
    for run in runs.values():
        for war in run["wars"]:
            buckets[war["kind"]][decade(1836 + war["t"] // 12)] += 1
    L += ["", "### War starts by category", "",
          "The engine civil-war marker takes precedence. Otherwise, two living, independent belligerents count as inter-state.\n"
          "A declaration involving a subject, absent belligerent, or unowned target counts as extra-state.\n"
          "Independence is a proxy for COW system membership. Counts include opening wars and exclude peaceful claims and local revolts outside a formal war.", ""]
    cat_rows = [(label, *(value for kind in WAR_KINDS
                          for value in (cow["wars"][kind]["total"][i], f"{buckets[kind][i] / n:.1f}")))
                for i, label in enumerate(DECADES)]
    cat_cols = ["Decade", *(f"{side} {kind}" for kind in WAR_KINDS for side in ("COW", "Game"))]
    cat_rows.append(("Total", *(value for kind in WAR_KINDS
                                for value in (sum(cow["wars"][kind]["total"]), f"{sum(buckets[kind]) / n:.1f}"))))
    L.append(md_table(cat_cols, cat_rows))
    loss_buckets = {kind: [0] * len(DECADES) for kind in STATE_LOSS_CAUSES}
    for run in runs.values():
        for loss in run["destroyed"]:
            loss_buckets[loss["cause"]][decade(1836 + (loss["t"] - 1) // 12)] += 1
    loss_rows = [(label, *(f"{loss_buckets[kind][i] / n:.1f}" for kind in STATE_LOSS_CAUSES))
                 for i, label in enumerate(DECADES)]
    loss_rows.append(("Total", *(f"{sum(loss_buckets[kind]) / n:.1f}" for kind in STATE_LOSS_CAUSES)))
    L += ["", "### Game state losses by cause", "",
          "Counts are means per seed. Attribution uses the engine action that removed the last province. "
          "NMC membership exits give only a total. Unattributed losses remain visible.", ""]
    L.append(md_table(["Decade", *STATE_LOSS_CAUSES], loss_rows))
    L += ["", "### Per-seed totals", ""]
    L.append(md_table(["Seed", *WAR_KINDS, "All wars", "All GP wars", "Destroyed", "Formed"], [
        (s, *(sum(w["kind"] == kind for w in d["wars"]) for kind in WAR_KINDS),
         len(d["wars"]), sum(map(is_gp_war, d["wars"])), len(d["destroyed"]), len(state_formations(d)))
        for s, d in sorted(runs.items())
    ]))
    L += ["", "## (b) Game wars and states by region", "",
          "Each event is counted once. War starts use the goal province, then the goal country's capital, then the defender's capital at declaration. "
          "A state loss uses the last province lost, or its pre-tick capital when the transfer is unobserved. "
          "Formation and unification renames use the new capital.", "",
          "East Asia includes Southeast Asia. The Middle East includes Egypt and the Caucasus. "
          "Other covers Oceania and parts of Central and North Asia. Counts are means per seed.", "",
          "Historical regional counts are unavailable in the checked-in summary.\n"
          "The COW war codebooks combine South and East Asia into an Asia category, and inter-state combat can cover multiple regions.\n"
          "A comparison on these six regional definitions needs historical theatre attribution and a compatible counting rule.\n"
          "[COW war codebooks](https://correlatesofwar.org/data-sets/cow-war/)", ""]
    L.append(md_table(["Region", *WAR_KINDS, *STATE_LOSS_CAUSES, "Formed"], game_regions(runs)))
    L += ["", "## (c) Power rankings at 1850, 1880, 1914", ""]
    L += ["### Britain and British India", "",
          "British India covers British-owned provinces on the South Asia map, including Burma when held, with Afghanistan and Ceylon excluded.\n"
          "Land units are split by station because the engine lacks a recruitment origin for every unit.\n"
          "Britain retains its other holdings. The COW snapshot pool supplies no separate historical British India population or army series.\n"
          "Steel uses the full Britain total.", ""]
    india_rows = []
    for year in SNAP_YEARS:
        key = str(year)
        values = []
        for group in ("britain", "india"):
            for metric in ("pop", "units"):
                total = sum((d["snaps"][key].get("GBR", {}) if group == "britain" else
                             d["britishIndia"][key]).get(metric, 0) for d in runs.values())
                values.append(f"{total / n:,.1f}")
        india_rows.append((year, *values))
    L.append(md_table(["Year", "Britain population", "Britain land units",
                       "British India population", "British India land units"], india_rows))
    L += [""]
    tables, cells = snapshot_tables(runs, nmc)
    for y, mname, rows, rho, top_c, top_g in tables:
        L += [f"### {y}: {mname}", "",
              md_table(["Power", "COW share", "Game value (mean)", "Game share", "Ratio"],
                       [(r[0], f"{r[2]:.0%}", f"{r[3]:,.0f}", f"{r[4]:.0%}", f"{r[5]:.2f}") for r in rows]),
              "", f"Spearman rank correlation inside the pool: {rho:.2f}. Top 8 by this metric, COW: {', '.join(top_c)}. Game: {', '.join(top_g)}.", ""]
    # Report the largest difference within each family, then rank families.
    families = {}
    for score, metric, year, name, historical, game in cells:
        if metric not in families or score > families[metric][0]:
            families[metric] = (score, metric, year, name, historical, game)
    for i, label in enumerate(DECADES[1:-1], start=1):
        for kind in WAR_KINDS:
            historical, game = cow["wars"][kind]["total"][i], buckets[kind][i] / n
            score = abs(math.log((game + 1) / (historical + 1)))
            if "wars" not in families or score > families["wars"][0]:
                families["wars"] = (score, f"{kind} war starts", label, "", historical, game)
        historical, game = cd[i], gd["destroyed"][i]
        score = abs(math.log((game + 1) / (historical + 1)))
        if "losses" not in families or score > families["losses"][0]:
            families["losses"] = (score, "state losses (NMC exits)", label, "", historical, game)
    L += ["## Three largest mismatches", "",
          "The largest cell in each family is ranked by absolute log ratio. Snapshot shares qualify when either share is at least 5%. "
          "War comparisons use the largest difference across the three categories. Event counts use +1 smoothing and full decades only.", ""]
    for score, metric, period, name, historical, game in sorted(families.values(), reverse=True)[:3]:
        label = f"{metric}, {period}" + (f", {name}" if name else "")
        fmt = ".2%" if name else ".2f"
        L.append(f"- **{label}.** COW {historical:{fmt}} and game {game:{fmt}}. Absolute log ratio {score:.2f}.")

    population_rows = {y: next(row for row in rows if row[0] == "GBR")
                       for y, metric, rows, *_ in tables if metric == "population" and any(row[0] == "GBR" for row in rows)}
    britain_ratios = ", ".join(f"{row[5]:.2f}× in {year}" for year, row in population_rows.items())
    army_ranks = ", ".join(f"{rho:.2f} in {year}" for year, metric, _, rho, *_ in tables if metric == "army" and year >= 1880)
    late = DECADES.index("1900s")
    tens = DECADES.index("1910s")
    late_wars = ", ".join(f"{kind} {sum(buckets[kind][late:]) / n:.1f} to {sum(cow['wars'][kind]['total'][late:])}"
                         for kind in WAR_KINDS)
    L += ["", "## Earlier headline findings after the split", "",
          f"1. **Britain's population.** Removing British India gives Britain-to-COW population share ratios of {britain_ratios}. "
          "These ratios retain Britain's other holdings.",
          f"2. **Army ranks.** The COW-pool rank correlations after separating units stationed in British India are {army_ranks}.",
          f"3. **War starts after 1900.** Game means compared with COW counts for 1900 onward are {late_wars}. "
          f"The 1910s inter-state count is {gd['wars'][tens]:.1f} in the game and {cw_all[tens]} in COW.", ""]
    open(a.out, "w").write("\n".join(L) + "\n")
    print("wrote", a.out)


if __name__ == "__main__":
    main()
