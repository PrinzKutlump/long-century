"""Capture identical landscapes on both revisions and compare the visible Atlas."""
from functools import partial
from html import escape
from http.server import SimpleHTTPRequestHandler, ThreadingHTTPServer
from pathlib import Path
from threading import Thread
from PIL import Image, ImageChops
from playwright.sync_api import sync_playwright

OUT = Path("gallery")
OUT.mkdir(exist_ok=True)
failures = []
screens = set()

# Measure the exposed span on a line that intersects the settled side sheet.
SPAN = """() => {
  const map = document.querySelector('#map'), r = map.getBoundingClientRect();
  const sheet = document.querySelector('#sheet.open').getBoundingClientRect();
  const top = Math.max(r.top, sheet.top), bottom = Math.min(r.bottom, sheet.bottom);
  if (bottom - top < 1 || Math.min(r.right, sheet.right) - Math.max(r.left, sheet.left) < 1) {
    throw new Error('The open panel does not intersect the map');
  }
  const y = Math.floor((top + bottom) / 2);
  let longest=0, current=0;
  for(let x=0;x<innerWidth;x++) {
    current=map.contains(document.elementFromPoint(x,y)) ? current+1 : 0;
    longest=Math.max(longest,current);
  }
  return longest/innerWidth;
}"""


def capture(browser, revision, width, height):
    serve = partial(SimpleHTTPRequestHandler, directory=f"{revision}/dist")
    server = ThreadingHTTPServer(("127.0.0.1", 0), serve)
    Thread(target=server.serve_forever, daemon=True).start()
    page = browser.new_page(viewport={"width": width, "height": height}, has_touch=True)
    try:
        page.goto(f"http://127.0.0.1:{server.server_port}")
        page.locator('#start [data-a=pick][data-t=SWI]').click()
        page.evaluate("""() => {
            if (typeof OP !== 'undefined' && OP.step) ACT.opskip();
            newGame('SWI', 7); setPlay(0); buildMap(); render();
        }""")
        pages = page.evaluate("Array.from(new Set(['map', ...Object.keys(PAGES)]))")
        for key in [*pages, 'province-panel']:
            name = f"{width}x{height}-{key}"
            screens.add(name)
            page.evaluate("k => ACT.tab({t:k})", "map" if key == "province-panel" else key)
            if key == "province-panel":
                page.evaluate("pickProv(me().cap); shSet('half', 1)")
                page.locator('#sheet.open[data-k=half]').wait_for(state="visible")
                page.wait_for_function("""() => {
                    const sheet = document.querySelector('#sheet.open');
                    const style = getComputedStyle(sheet);
                    return style.transform === 'none' && sheet.getAnimations().every(a => a.playState !== 'running');
                }""")
                share = page.evaluate(SPAN)
                print(f"{revision} {name}: visible map {share:.1%}")
                if revision == "after" and share < .55:
                    failures.append(f"{name}: map occupies {share:.1%}")
            page.screenshot(path=OUT / f"{name}-{revision}.png", animations="disabled")
    finally:
        page.close()
        server.shutdown()


with sync_playwright() as p:
    browser = p.chromium.launch(executable_path="/usr/bin/google-chrome")
    for rev in ("before", "after"):
        for w, h in ((915,412), (640,360)):
            try:
                capture(browser, rev, w, h)
            except Exception as error:
                failures.append(f"{rev} {w}x{h}: {error}")
    browser.close()
rows = []
for name in sorted(screens):
    files = [OUT / f"{name}-{side}.png" for side in ("before", "after", "difference")]
    if all(f.exists() for f in files[:2]):
        with Image.open(files[0]) as a, Image.open(files[1]) as b:
            ImageChops.difference(a.convert("RGB"), b.convert("RGB")).save(files[2])
    cells = [f'<td><img width="400" src="{escape(f.name)}"></td>' if f.exists() else '<td>Absent</td>' for f in files]
    rows.append(f'<tr><th>{escape(name)}</th>'+''.join(cells)+'</tr>')
(OUT / "index.html").write_text('<title>Landscape comparison</title><table><tr><th>Page</th><th>Base</th><th>PR</th><th>Difference</th></tr>'+''.join(rows)+'</table>')
if failures:
    raise SystemExit("\n".join(failures))
