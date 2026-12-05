"""Exercise the installed nightly APK through the WebView's touch input channel."""
import itertools
import json
import subprocess
import time
from pathlib import Path
from urllib.request import urlopen

import websocket

APP = "com.longcentury.strategy"
OUT = Path("soak-output")
IDS = itertools.count(1)


def adb(*args):
    return subprocess.check_output(["adb", *args], text=True, timeout=30).strip()


def connect(port):
    for _ in range(60):
        try:
            with urlopen(f"http://127.0.0.1:{port}/json/list", timeout=2) as response:
                for target in json.load(response):
                    if target["type"] == "page" and target["url"].startswith("https://localhost"):
                        return websocket.create_connection(target["webSocketDebuggerUrl"], timeout=10, suppress_origin=True)
        except OSError:
            pass
        time.sleep(1)
    raise RuntimeError("Game WebView did not start")


def call(ws, method, params):
    seq = next(IDS)
    ws.send(json.dumps({"id": seq, "method": method, "params": params}))
    while True:
        reply = json.loads(ws.recv())
        if reply.get("id") == seq:
            if "error" in reply:
                raise RuntimeError(reply["error"])
            return reply["result"]


def evaluate(ws, expression):
    result = call(ws, "Runtime.evaluate", {"expression": expression, "returnByValue": True})
    if "exceptionDetails" in result:
        raise RuntimeError(result["exceptionDetails"])
    return result["result"].get("value")


def tap(ws, selector):
    expression = """(() => {
        const el = document.querySelector(%s);
        if (!el) return {missing:true};
        if (el.id !== 'map') el.scrollIntoView({block:'nearest',inline:'nearest'});
        const r = el.getBoundingClientRect(), blockers = new Set();
        for (const fy of [.5,.3,.7,.15,.85]) for (const fx of [.5,.3,.7,.15,.85]) {
            const x = r.x+r.width*fx, y = r.y+r.height*fy;
            const hit = document.elementFromPoint(x,y);
            if (el.contains(hit) && (el.id !== 'map' || !hit.closest('#mapbtns'))) return {x,y};
            blockers.add(hit ? (hit.id || hit.tagName) : 'outside viewport');
        }
        return {blockers:[...blockers], width:r.width, height:r.height, tab:UI.tab};
    })()""" % json.dumps(selector)
    for _ in range(25):
        coords = evaluate(ws, expression)
        if "x" in coords:
            break
        if selector != "#eracard" and evaluate(ws, "!!document.querySelector('#eracard')"):
            tap(ws, "#eracard")
        time.sleep(.2)
    else:
        raise RuntimeError(f"Touch target missing or covered: {selector}: {coords}")
    call(ws, "Input.dispatchTouchEvent", {"type": "touchStart", "touchPoints": [coords]})
    call(ws, "Input.dispatchTouchEvent", {"type": "touchEnd", "touchPoints": []})


def exercise(ws, pid):
    start_button = '#start [data-a=pick][data-t=SWI]'
    for _ in range(60):
        if evaluate(ws, f"!!document.querySelector('{start_button}')"):
            break
        time.sleep(1)
    tap(ws, start_button)
    skip_intro = '[data-a=opskip]'
    for _ in range(40):
        if evaluate(ws, f'!!document.querySelector("{skip_intro}")'):
            tap(ws, skip_intro)
            break
        if not evaluate(ws, "typeof OP !== 'undefined' && OP.step > 0"):
            break
        time.sleep(.25)
    rail = ".bnav [data-a=tab]"
    pages = evaluate(ws, f"Array.from(document.querySelectorAll('{rail}'), el => el.dataset.t)")
    assert "map" in pages and len(pages) > 1, pages
    assert evaluate(ws, "innerWidth > innerHeight"), "Expected landscape"
    start = time.monotonic()
    previous_day = evaluate(ws, "G.t * 32 + dayOfMonth()")
    last_progress = start
    visits = dict.fromkeys(pages, 0)
    for page in itertools.cycle(pages):
        evaluate(ws, "if (G.card) { cardDefault(); render(); } if (!UI.play) setPlay(1)")
        tap(ws, f'{rail}[data-t="{page}"]')
        assert evaluate(ws, "UI.tab") == page, page
        if page == "map":
            evaluate(ws, "closeSheet(); closeChooser()")
            tap(ws, "#map")
        visits[page] += 1
        time.sleep(2)
        now = time.monotonic()
        day = evaluate(ws, "G.t * 32 + dayOfMonth()")
        if day > previous_day:
            last_progress = now
        assert day >= previous_day and now-last_progress < 30, "Day clock stopped"
        previous_day = day
        assert adb("shell", "pidof", APP) == pid, "App restarted"
        with (OUT / "visits.jsonl").open("a") as log:
            print(json.dumps(dict(elapsed=round(now-start, 2), day=day, visits=visits)), file=log)
        if now-start >= 900 and all(visits.values()):
            break


def main():
    OUT.mkdir(exist_ok=True)
    adb("install", "-t", "long-century-nightly-debug.apk")
    adb("shell", "settings", "put", "system", "accelerometer_rotation", "0")
    adb("shell", "settings", "put", "system", "user_rotation", "1")
    adb("logcat", "-b", "crash", "-c")
    with (OUT / "crashes.txt").open("w") as crash_log:
        reader = subprocess.Popen(["adb", "logcat", "-b", "crash", "-v", "threadtime"], stdout=crash_log)
        try:
            adb("shell", "am", "start", "-W", "-n", APP + "/.MainActivity")
            pid = adb("shell", "pidof", APP)
            port = adb("forward", "tcp:0", "localabstract:webview_devtools_remote_" + pid)
            ws = connect(port)
            try:
                exercise(ws, pid)
            finally:
                ws.close()
            assert reader.poll() is None, "Lost crash log stream"
        finally:
            reader.terminate()
            reader.wait(timeout=10)
            (OUT / "logcat.txt").write_text(adb("logcat", "-d", "-t", "1000"))
    assert not (OUT / "crashes.txt").read_text().strip(), "Crash recorded; see crashes.txt"


if __name__ == "__main__":
    main()
