"""Open every registered page on both engines and retain individual outcomes."""
from functools import partial
from http.server import SimpleHTTPRequestHandler, ThreadingHTTPServer
import json
from pathlib import Path
from threading import Thread
from playwright.sync_api import sync_playwright

server = ThreadingHTTPServer(("127.0.0.1", 0), partial(SimpleHTTPRequestHandler, directory="dist"))
Thread(target=server.serve_forever, daemon=True).start()
results = {}
with sync_playwright() as p:
    for engine in ("webkit", "firefox"):
        report = results[engine] = {"pages": {}, "errors": []}
        try:
            browser = getattr(p, engine).launch()
            page = browser.new_page(viewport={"width": 915, "height": 412})
            page.on("pageerror", lambda error: report["errors"].append(str(error)))
            page.goto(f"http://127.0.0.1:{server.server_port}")
            page.locator('#start [data-a=pick][data-t=SWI]').click()
            keys = page.evaluate("Array.from(new Set(['map', ...Object.keys(PAGES)]))")
            assert len(keys)>1, "Empty page registry"
            for key in keys:
                try:
                    page.evaluate("t => ACT.tab({t})", key)
                    page.wait_for_function("t => UI.tab === t", arg=key)
                    area = page.locator("#map" if key=="map" else "#page")
                    area.wait_for(state="visible", timeout=5000)
                    if key=="map":
                        assert area.locator("svg,canvas").count(), "Atlas failed to render"
                    else:
                        assert area.inner_text().strip(), "Blank page"
                    report["pages"][key] = "pass"
                except Exception as error:
                    report["pages"][key] = str(error)
            browser.close()
        except Exception as error:
            report["errors"].append(str(error))
Path("smoke.json").write_text(json.dumps(results, indent=2))
server.shutdown()
if any(rec["errors"] or "pass" not in rec["pages"].values() or set(rec["pages"].values())!={"pass"} for rec in results.values()):
    raise SystemExit("See smoke.json for failed pages")
