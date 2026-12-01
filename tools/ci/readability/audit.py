"""Audit contrast and usable touch controls at both requested text scales."""
from functools import partial
from http.server import SimpleHTTPRequestHandler, ThreadingHTTPServer
import json
import os
from pathlib import Path
from threading import Thread
from playwright.sync_api import sync_playwright

axe = Path(os.environ["RUNNER_TEMP"]) / "a11y/node_modules/axe-core/axe.min.js"
server = ThreadingHTTPServer(("127.0.0.1", 0), partial(SimpleHTTPRequestHandler, directory="dist"))
Thread(target=server.serve_forever, daemon=True).start()
controls = """() => {
  const failures=[];
  for (const el of document.querySelectorAll('button,a[href],select,input,[role=button]')) {
    const rect=el.getBoundingClientRect();
    if (!el.checkVisibility() || !rect.width || !rect.height || el.disabled) continue;
    const label=el.getAttribute('aria-label')||el.innerText||el.name||el.tagName;
    const style=getComputedStyle(el);
    const clipped=(el.scrollWidth>el.clientWidth+1 && ['clip','hidden'].includes(style.overflowX)) ||
      (el.scrollHeight>el.clientHeight+1 && ['clip','hidden'].includes(style.overflowY));
    if(rect.width<44 || rect.height<44 || clipped) failures.push({
      label,selector:el.id?'#'+el.id:el.outerHTML.split('>')[0].slice(0,180),
      width:rect.width,height:rect.height,clipped});
  }
  return failures;
}"""
reports = []
with sync_playwright() as p:
    browser = p.chromium.launch(executable_path="/usr/bin/google-chrome")
    for width, height in ((915,412), (640,360)):
        for scale in (1.25, 1.5):
            page = browser.new_page(viewport={"width":width, "height":height})
            page.goto(f"http://127.0.0.1:{server.server_port}")
            page.evaluate("s=>localStorage.setItem('vic.tz',s)", str(scale))
            page.reload()
            page.locator('#start [data-a=pick][data-t=SWI]').click()
            page.add_script_tag(path=str(axe))
            actual = page.evaluate("parseFloat(getComputedStyle(document.documentElement).fontSize)")
            keys = page.evaluate("Array.from(new Set(['map', ...Object.keys(PAGES)]))")
            for key in keys:
                page.evaluate("t=>ACT.tab({t})", key)
                contrast = page.evaluate("""async () => (await axe.run(document, {
                  runOnly:{type:'rule',values:['color-contrast']}
                })).violations.flatMap(rule => rule.nodes.map(n=>({target:n.target,why:n.failureSummary})))""")
                reports.append(dict(page=key, width=width, scale=scale, actual=actual,
                                    wrongScale=abs(actual-16*scale)>.1, contrast=contrast, controls=page.evaluate(controls)))
                Path("readability.json").write_text(json.dumps(reports, indent=2))
            page.close()
    browser.close()
server.shutdown()
if any(row["wrongScale"] or row["contrast"] or row["controls"] for row in reports):
    raise SystemExit("Readability failures recorded in readability.json")
