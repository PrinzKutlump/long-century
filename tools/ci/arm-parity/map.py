"""Measure frame intervals while panning the rendered Atlas with days running."""
import json
from pathlib import Path
from statistics import median, quantiles
from playwright.sync_api import sync_playwright

with sync_playwright() as p:
    browser = p.chromium.launch()
    page = browser.new_page(viewport={"width": 915, "height": 412})
    page.goto("http://localhost:8080")
    page.locator('#start [data-a=pick][data-t=SWI]').click()
    page.locator('.bnav [data-t=map]').click()
    page.wait_for_function("UI.tab === 'map' && document.querySelector('#map').clientWidth > 0")
    page.evaluate("setPlay(1)")
    intervals = page.evaluate("""() => new Promise(resolve => {
      const durations = [];
      let last;
      function step(now) {
        if (last !== undefined) durations.push(now-last);
        last = now;
        UI.view.x += durations.length % 60 < 30 ? 1 : -1;
        applyView();
        if (durations.length === 180) resolve(durations);
        else requestAnimationFrame(step);
      }
      requestAnimationFrame(step);
    })""")
    browser.close()
metrics = dict(samples=len(intervals), frameMedianMs=median(intervals), frameP95Ms=quantiles(intervals, n=20)[-1])
Path("map.json").write_text(json.dumps(metrics))
print(metrics)
