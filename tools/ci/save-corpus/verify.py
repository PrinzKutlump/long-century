"""Exercise the Settings file chooser with old and malformed saves."""
import json
from pathlib import Path
from playwright.sync_api import sync_playwright
from game_preview import chrome_path, game_url

reports = {}
try:
    with sync_playwright() as p:
        browser = p.chromium.launch(executable_path=chrome_path())
        page = browser.new_page(viewport={"width": 915, "height": 412})
        errors = []
        page.on("pageerror", lambda error: errors.append(str(error)))
        page.goto(game_url())
        page.locator('#start [data-a=pick][data-t=SWI]').click()
        packed = page.evaluate("pack()")
        invalid = page.evaluate("() => { const save=JSON.parse(saveJSON()); save.t=-1; return JSON.stringify(save); }")
        old = Path("testdata/prev_build_save.txt").read_text()
        for name, content, valid in (("truncated", packed[:len(packed)//2], False),
                                     ("edited", invalid, False), ("previous-version", old, True)):
            prior = page.evaluate("pack()")
            page.evaluate("openSettings()")
            with page.expect_file_chooser() as chooser:
                page.locator('#modal [data-a=importfile]').click()
            chooser.value.set_files({"name": name+".txt", "mimeType": "text/plain", "buffer": content.encode()})
            page.wait_for_function("""() => {
                const text=document.querySelector('#ticker').textContent;
                return /Imported:|could not be read/.test(text);
            }""")
            message = page.locator("#ticker").inner_text()
            accepted = "Imported:" in message
            reports[name] = dict(accepted=accepted, message=message)
            assert accepted == valid, reports[name]
            if not accepted:
                assert page.evaluate("pack()") == prior, "Refusal changed the live save"
                continue
            month = page.evaluate("G.t")
            page.evaluate("if(G.card) cardDefault(); endMonth(G.t); slotSave(1)")
            page.wait_for_function("!!SAVES.get('vic.s1')")
            page.reload()
            page.locator('#start [data-a=pick]').first.wait_for()
            page.evaluate("slotLoad(1)")
            assert page.evaluate("G.t") == month+1
        assert not errors, errors
        browser.close()
finally:
    Path("save-import.json").write_text(json.dumps(reports, indent=2))
