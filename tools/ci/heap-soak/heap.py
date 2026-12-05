"""Sample post-collection heap on one browser during a one-hour campaign."""
import json
from pathlib import Path
import time
from playwright.sync_api import sync_playwright
from game_preview import chrome_path, game_url

out = Path("heap-evidence")
out.mkdir(exist_ok=True)
records = []
with sync_playwright() as p:
    browser = p.chromium.launch(executable_path=chrome_path())
    page = browser.new_page(viewport={"width": 915, "height": 412})
    errors = []
    page.on("pageerror", lambda error: errors.append(str(error)))
    page.goto(game_url())
    page.locator('#start [data-a=pick][data-t=SWI]').click()
    page.locator('.bnav [data-t=map]').click()
    cdp = page.context.new_cdp_session(page)
    cdp.send("HeapProfiler.enable")
    started = time.monotonic()
    for index in range(3):
        deadline = started + index*1800
        while time.monotonic() < deadline:
            page.evaluate("""() => {
                if(G.card) { cardDefault(); render(); }
                if(!UI.play && G.t<1190) setPlay(1);
                if(UI.play && G.t>=1190) setPlay(0);
                UI.view.x += 12; applyView(); UI.view.x -= 12; applyView();
            }""")
            page.wait_for_timeout(5000)
        cdp.send("HeapProfiler.collectGarbage")
        used = cdp.send("Runtime.getHeapUsage")["usedSize"]
        elapsed = time.monotonic()-started
        with (out/f"heap-{index*30:02d}m.heapsnapshot").open("w") as snapshot:
            def write_chunk(event):
                snapshot.write(event["chunk"])
            cdp.on("HeapProfiler.addHeapSnapshotChunk", write_chunk)
            cdp.send("HeapProfiler.takeHeapSnapshot")
            cdp.remove_listener("HeapProfiler.addHeapSnapshotChunk", write_chunk)
        records.append(dict(seconds=elapsed, usedBytes=used))
        (out/"measurements.json").write_text(json.dumps(dict(samples=records, errors=errors), indent=2))
    browser.close()

baseline, final = records[0], records[-1]
growth_per_hour = (final["usedBytes"]/baseline["usedBytes"] - 1) * 3600 / (final["seconds"]-baseline["seconds"])
print(f"Retained heap growth: {growth_per_hour:+.1%} per hour")
if growth_per_hour > .20 or errors:
    raise SystemExit("Heap growth threshold exceeded or browser errors recorded")
