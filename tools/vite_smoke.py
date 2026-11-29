"""AND1 smoke test for the Vite (Android/PWA) build.

Serves dist/ with `npx vite preview`, opens it in headless Chrome at phone size, starts a game,
opens Settings, and fails on any page error, a missing Sound row, or a request for a missing file.
Run with the same LC_TEST_BUILD setting as `npx vite build`:  python3 tools/vite_smoke.py
"""
import os, shutil, signal, subprocess, sys, time, urllib.request
from playwright.sync_api import sync_playwright

PORT = 4173
URL = f"http://127.0.0.1:{PORT}/"


def wait_up(proc):
    for _ in range(60):
        try:
            urllib.request.urlopen(URL, timeout=1)
            return
        except Exception:
            if proc.poll() is not None:
                sys.exit("FAIL vite preview exited")
            time.sleep(0.5)
    sys.exit("FAIL vite preview did not start")


def main():
    server = subprocess.Popen(["npx", "vite", "preview", "--host", "127.0.0.1", "--port", str(PORT), "--strictPort"],
                              stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL, start_new_session=True)
    problems = []
    try:
        wait_up(server)
        with sync_playwright() as p:
            chrome = shutil.which("google-chrome") or shutil.which("chromium")
            b = p.chromium.launch(executable_path=chrome, args=["--no-sandbox"])
            page = b.new_page(viewport={"width": 390, "height": 844})
            page.on("pageerror", lambda e: problems.append("page error: " + str(e)[:200]))
            page.on("response", lambda r: r.status >= 400 and problems.append(f"HTTP {r.status} {r.url}"))
            page.goto(URL)
            page.wait_for_function("typeof newGame === 'function' && !document.getElementById('lc-boot-splash')", timeout=30000)
            # start a game the way a player does: the first nation button on the start screen
            page.wait_for_selector("#start [data-a=pick]", timeout=30000)
            page.click("#start [data-a=pick]")
            page.wait_for_timeout(500)
            try:
                page.evaluate("openSettings()")
            except Exception as e:
                problems.append("Settings did not open: " + str(e).splitlines()[0][:200])
            page.wait_for_timeout(300)
            if not page.evaluate("[...document.querySelectorAll('[data-a=sndset]')].length === 3"):
                problems.append("Settings has no Sound row (ui_audio.js missing from the bundle?)")
            expected_cheat = os.environ.get("LC_TEST_BUILD") == "1"
            cheat = page.locator('#modal [data-a="cheat"]')
            if cheat.count() != int(expected_cheat):
                problems.append(f"Expected {int(expected_cheat)} Settings cheat button(s)")
            if expected_cheat and cheat.count() == 1:
                before = page.evaluate("me().tr")
                cheat.click()
                if page.evaluate("me().tr") != before + 100_000_000:
                    problems.append("Settings cheat did not add £100 million")
            if not expected_cheat:
                if not page.evaluate("() => { const before = me().tr; ACT.cheat(); return me().tr === before; }"):
                    problems.append("Release build cheat action changed the treasury")
            b.close()
    finally:
        os.killpg(server.pid, signal.SIGTERM)  # npx starts vite as a child: stop the whole group
    for x in problems:
        print("FAIL", x)
    print("PASS vite smoke" if not problems else f"{len(problems)} problem(s)")
    return 1 if problems else 0


if __name__ == "__main__":
    sys.exit(main())
