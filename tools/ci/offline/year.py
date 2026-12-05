"""Cold-open the installed PWA with the origin stopped, then save and reopen."""
from functools import partial
from http.server import SimpleHTTPRequestHandler, ThreadingHTTPServer
import json
from pathlib import Path
from threading import Thread
from playwright.sync_api import sync_playwright

server = ThreadingHTTPServer(("127.0.0.1", 0), partial(SimpleHTTPRequestHandler, directory="dist"))
Thread(target=server.serve_forever, daemon=True).start()
url = f"http://127.0.0.1:{server.server_port}/"
report = {"dates": [], "failedRequests": [], "errors": []}
try:
    with sync_playwright() as p:
        browser = p.chromium.launch(executable_path="/usr/bin/google-chrome")
        context = browser.new_context(viewport={"width": 915, "height": 412})
        context.on("requestfailed", lambda req: report["failedRequests"].append(req.url))
        first = context.new_page()
        first.goto(url)
        first.wait_for_function("navigator.serviceWorker.controller !== null", timeout=60000)
        first.close()
        server.shutdown()
        server.server_close()
        context.set_offline(True)
        page = context.new_page()
        page.on("pageerror", lambda error: report["errors"].append(str(error)))
        page.goto(url)
        assert page.evaluate("navigator.onLine === false")
        page.locator('#start [data-a=pick][data-t=SWI]').click()
        for month in range(12):
            day = page.evaluate("""() => {
              if (G.card) cardDefault();
              endMonth(G.t);
              return G.t;
            }""")
            report["dates"].append(day)
            assert day == month+1, report
        page.evaluate("slotSave(1)")
        page.wait_for_function("!!SAVES.get('vic.s1')")
        page.reload()
        page.locator("#start [data-a=pick]").first.wait_for()
        page.evaluate("slotLoad(1)")
        assert page.evaluate("G.t===12 && G.player==='SWI'")
        page.evaluate("if(G.card) cardDefault(); endMonth(G.t)")
        assert page.evaluate("G.t===13")
        assert not report["errors"], report
        browser.close()
finally:
    Path("offline.json").write_text(json.dumps(report, indent=2))
