"""Compare medians for two fixed workloads on Chromium at 4x CPU slowdown."""
import json
from functools import partial
from http.server import SimpleHTTPRequestHandler, ThreadingHTTPServer
from pathlib import Path
from statistics import median
from threading import Thread
from playwright.sync_api import sync_playwright

server = ThreadingHTTPServer(("127.0.0.1", 0), partial(SimpleHTTPRequestHandler, directory="dist"))
Thread(target=server.serve_forever, daemon=True).start()
with sync_playwright() as p:
    browser = p.chromium.launch()
    page = browser.new_page(viewport={"width": 915, "height": 412})
    page.goto(f"http://127.0.0.1:{server.server_port}")
    page.locator('#start [data-a=pick][data-t=SWI]').click()
    page.locator('.bnav [data-t=map]').click()
    session = page.context.new_cdp_session(page)
    session.send("Emulation.setCPUThrottlingRate", {"rate": 4})
    # The CDP command fails if throttling is unavailable. Warm both workloads.
    frames = page.evaluate("""() => new Promise(resolve => {
      const samples = [];
      let last;
      function frame(now) {
        if (last !== undefined) samples.push(now-last);
        last = now;
        UI.view.x += samples.length % 40 < 20 ? 1 : -1;
        applyView();
        if (samples.length === 140) resolve(samples.slice(20));
        else requestAnimationFrame(frame);
      }
      requestAnimationFrame(frame);
    })""")
    months = page.evaluate("""() => {
      newGame('SWI',7);
      const samples = [];
      for (let i=0; i<36; ++i) {
        const start = performance.now();
        monthTick();
        if (i>=6) samples.push(performance.now()-start);
      }
      return samples;
    }""")
    browser.close()
server.shutdown()
metrics = {"workload": 1, "frameMs": median(frames), "monthMs": median(months),
           "frameSamples": len(frames), "monthSamples": len(months)}
baseline = json.loads(Path("baseline/metrics.json").read_text())
comparable = baseline.get("workload") == metrics["workload"]
metrics["baseline"] = "compared" if comparable else "first comparable sample"
regressions = []
for key in ("frameMs", "monthMs"):
    assert metrics[key] > 0
    if comparable:
        change = metrics[key] / baseline[key] - 1
        print(f"{key}: {metrics[key]:.2f} ms, change {change:+.1%}")
        if change > 0.10:
            regressions.append(key)
print(metrics)
Path("metrics.json").write_text(json.dumps(metrics))
if regressions:
    raise SystemExit("Over 10% regression: " + ", ".join(regressions))
