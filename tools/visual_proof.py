"""Visual proof for player-visible screens (owner request, 23 Dec 2026, after the first phone build failed).
A PR that changes godot/ui, godot/map or godot/app must carry:
  1. a `## Screenshots` section with at least two phone-size images, one of them beside the design picture from
     docs/UI_DESIGN.md (the word design);
  2. a godot/tests file that adds a real touch test (InputEventScreenTouch or InputEventScreenDrag, not direct signals);
  3. a `Not checked:` line saying what was not run or seen (a placeholder does not count).
PRs that touch no such folder (docs, ledger, sim, tools) pass unchanged.
Run: python3 tools/visual_proof.py --selftest"""
import re

VISUAL_DIRS = ("godot/ui/", "godot/map/", "godot/app/")
TOUCH_RE = re.compile(r"InputEventScreen(?:Touch|Drag)")
IMAGE_RE = re.compile(r"!\[[^\]]*\]\([^)]+\)|<img\b", re.I)
SCREENSHOTS_RE = re.compile(r"^#{1,6}\s*Screenshots\b.*$", re.I | re.M)
ANY_HEADING_RE = re.compile(r"^#{1,6}\s", re.M)
NOT_CHECKED_RE = re.compile(r"^\s*(?:[-*]\s+)?\**Not checked\**\s*:[ \t]*(.*)$", re.I | re.M)


def is_visual(paths):
    return any(p.startswith(VISUAL_DIRS) for p in paths)


def screenshot_section(body):
    m = SCREENSHOTS_RE.search(body or "")
    if not m:
        return None
    rest = body[m.end():]
    nxt = ANY_HEADING_RE.search(rest)
    return rest[: nxt.start()] if nxt else rest


def has_touch_test(files):
    for f in files:
        if not f["filename"].startswith("godot/tests/"):
            continue
        for line in (f.get("patch") or "").splitlines():
            if line.startswith("+") and TOUCH_RE.search(line):
                return True
    return False


def problems(body, files):
    """Problems for a PR whose files are dicts with `filename` and `patch` (GitHub pulls/files shape)."""
    if not is_visual([f["filename"] for f in files]):
        return []
    out = []
    section = screenshot_section(body)
    if section is None:
        out.append("changes godot/ui, godot/map or godot/app but the body has no `## Screenshots` section")
    else:
        images = len(IMAGE_RE.findall(section))
        if images < 2 or not re.search(r"\bdesign\b", section, re.I):
            out.append("the Screenshots section needs at least two phone-size images, one beside the design picture "
                       f"(found {images} image(s))")
    if not has_touch_test(files):
        out.append("changes godot/ui, godot/map or godot/app but no godot/tests file adds a real touch test "
                   "(InputEventScreenTouch or InputEventScreenDrag)")
    m = NOT_CHECKED_RE.search(body or "")
    if not m or not m.group(1).strip() or m.group(1).strip().startswith("<"):
        out.append("changes godot/ui, godot/map or godot/app but the body has no filled `Not checked:` line")
    return out


def selftest():
    shot = "## Screenshots\n![new phone](a.png) ![design picture](b.png)\n\n"
    test = [{"filename": "godot/tests/x_test.gd", "patch": "+\tvar e := InputEventScreenDrag.new()"}]
    ui = [{"filename": "godot/ui/menu.gd", "patch": ""}]
    good = shot + "Not checked: full-size tablet layout\n"
    assert problems("docs only", [{"filename": "docs/a.md", "patch": ""}]) == []
    assert problems("", [{"filename": "sim/X.cs", "patch": ""}]) == []
    assert problems(good, ui + test) == [], problems(good, ui + test)
    assert len(problems(good, ui)) == 1  # no touch test
    assert len(problems(good, ui + [{"filename": "godot/tests/x_test.gd", "patch": "-InputEventScreenTouch"}])) == 1
    assert problems("## Screenshots\n![a](a.png)\n" + "Not checked: x\n", ui + test)[0].startswith("the Screenshots")
    assert problems("## Screenshots\n![a](a.png) ![b](b.png)\nNot checked: x\n", ui + test)[0].startswith("the Screenshots")
    assert len(problems("Not checked: x\n", ui + test)) == 1  # no screenshots section
    assert len(problems(shot + "Not checked: <what was not run>\n", ui + test)) == 1  # placeholder
    assert len(problems(shot, ui + test)) == 1  # no Not checked line
    assert problems(shot + "- Not checked: map at 640x360\n", ui + test) == []
    print("selftest visual_proof ok")
    return 0
