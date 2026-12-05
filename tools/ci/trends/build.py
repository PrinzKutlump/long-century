"""Render recent hosted benchmark artifacts as a self-contained Pages dashboard."""
from functools import lru_cache
from html import escape
import json
from pathlib import Path
import subprocess
import sys
import tempfile

# Crash and flake artifacts arrive when the upstream producers #439 and #440 land.
SOURCES = [
    ("night.yml", "measurements-bench", "bench.json", "Hosted x64 · 4× throttle",
     {"monthMs": "month", "saveBytes": "save"}),
    ("weak-machine.yml", "weak-machine-metrics", "metrics.json", "Ubuntu Slim · 4× throttle",
     {"monthMs": "month", "frameMs": "frame"}),
    ("arm-parity.yml", "arm64-map", "map.json", "Hosted arm64", {"frameMedianMs": "frame"}),
    ("crash-bisect.yml", "bisect-result", "bisect.json", "Campaign stress crashes", None),
    ("flaky-tests.yml", "flaky-retries", "retries.json", "Scheduled engine flakes", None),
]
METRICS = {"month": ("Simulation month", "ms"), "frame": ("Map frame", "ms"),
           "save": ("Packed save", "bytes"), "crash": ("Campaign crashes", "reported signatures"),
           "flaky": ("Flaky tests", "tests")}
COLORS = ["#7bdadd", "#e3ad56", "#d79bff"]


def gh(*args):
    return subprocess.run(["gh", *args], capture_output=True, text=True, timeout=25)


@lru_cache(maxsize=None)
def runs(workflow):
    result = gh("run", "list", "--workflow", workflow, "--branch", "main", "--status", "completed",
                "--limit", "21", "--json", "databaseId,createdAt,headSha,url,event")
    if result.returncode:
        print(f"::notice::No run data for {workflow}")
        return []
    seen = set()
    selected = []
    for run in json.loads(result.stdout):
        if run["event"] not in ("schedule", "workflow_run") or run["databaseId"] in seen:
            continue
        seen.add(run["databaseId"])
        selected.append(run)
    return selected


def load(workflow, artifact, file):
    with tempfile.TemporaryDirectory() as temp:
        for run in runs(workflow):
            path = Path(temp) / file
            path.unlink(missing_ok=True)
            result = gh("run", "download", str(run["databaseId"]), "-n", artifact, "-D", temp)
            if result.returncode == 0 and path.is_file():
                yield run, json.loads(path.read_text())


def rows():
    for workflow, artifact, file, runner, fields in SOURCES:
        for run, data in load(workflow, artifact, file):
            if file == "bisect.json":
                yield dict(run, runner=runner, metric="crash", value=len(data), samples=len(data))
            elif file == "retries.json":
                yield dict(run, runner=runner, metric="flaky", value=sum("pass" in a for a in data.values()), samples=len(data))
            else:
                for field, metric in fields.items():
                    if field in data:
                        samples = data.get({"frame": "frameSamples", "month": "monthSamples"}.get(metric, "samples"))
                        if samples is None:
                            samples = data.get("samples", 120 if workflow=="night.yml" else None)
                        yield dict(run, runner=runner, metric=metric, value=data[field], samples=samples)


def chart(metric, all_rows):
    title, unit = METRICS[metric]
    points = sorted((r for r in all_rows if r["metric"] == metric), key=lambda r: r["createdAt"])
    if not points:
        return f"<section><h2>{title}</h2><p>No results available.</p></section>"
    stamps = sorted({r["createdAt"] for r in points})
    scale = max(1, *(r["value"] for r in points))
    svg = ['<svg viewBox="0 0 640 150" role="img" aria-label="'+title+'">']
    data = []
    for index, runner in enumerate(sorted({r["runner"] for r in points})):
        series = [r for r in points if r["runner"] == runner]
        coordinates = [(20+600*stamps.index(r["createdAt"])/max(1,len(stamps)-1),
                        130-108*r["value"]/scale) for r in series]
        color = COLORS[index % len(COLORS)]
        coords = " ".join(f"{x:.1f},{y:.1f}" for x,y in coordinates)
        svg.append(f'<polyline points="{coords}" fill="none" stroke="{color}" stroke-width="2"/>')
        for (x,y), row in zip(coordinates, series):
            caption = escape(f'{runner} · {row["createdAt"][:10]} · {row["value"]:g} {unit}')
            svg.append(f'<circle cx="{x}" cy="{y}" r="4" fill="{color}"><title>{caption}</title></circle>')
        latest = series[-1]
        url = escape(latest["url"], quote=True)
        samples = latest.get("samples")
        count = f" · {samples} samples" if samples is not None else ""
        data.append(f'<li><a href="{url}">{escape(runner)}</a> · {latest["value"]:,.2f} {unit} · {latest["createdAt"][:10]} · {latest["headSha"][:7]}{count}</li>')
    return f"<section><h2>{title}</h2>{''.join(svg)}</svg><ul>{''.join(data)}</ul></section>"


def build(out):
    out = Path(out)
    out.mkdir(parents=True, exist_ok=True)
    data = list(rows())
    (out/"data.json").write_text(json.dumps(data))
    head = """<!doctype html><html lang="en"><meta charset="utf-8"><meta name="viewport" content="width=device-width">
    <title>The Long Century · CI trends</title>
    <style>body{background:#121820;color:#edf2f7;font:16px system-ui;margin:32px auto;padding:0 20px;max-width:970px}
    a{color:#8bdde7}main{display:grid;gap:18px;grid-template-columns:repeat(auto-fit,minmax(min(100%,380px),1fr))}
    section{border:1px solid #425166;border-radius:12px;padding:18px}svg{width:100%;background:#1a2430}li{margin:.4em 0}</style>
    <h1>The Long Century CI trends</h1>
    <p>Recent scheduled results grouped by runner. Missing samples appear as gaps. <a href="data.json">Download data</a>.</p><main>"""
    (out/"index.html").write_text(head + "".join(chart(name, data) for name in METRICS) + "</main></html>")


if __name__ == "__main__":
    build(sys.argv[1])
