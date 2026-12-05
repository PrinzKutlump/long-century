#!/usr/bin/env python3
"""Regenerate the WORLD engine modules from data/world/world.json."""

import json
import re
from pathlib import Path


def js(value):
    return json.dumps(value, ensure_ascii=True, separators=(", ", ": "))


def render(value, indent="", prefix="", suffix=""):
    candidate = indent + prefix + js(value) + suffix
    if len(candidate) <= 280:
        return [candidate]
    if isinstance(value, str):
        # SVG paths can exceed the source line budget even when fields wrap.
        lines = []
        chunk = ""
        for char in value:
            if len(js(chunk + char)) > 180:
                lines.append(chunk)
                chunk = ""
            chunk += char
        lines.append(chunk)
        if len(lines) == 1:
            return [candidate]
        body = [indent + prefix + js(lines[0]) + " +"]
        for index, part in enumerate(lines[1:], start=1):
            ending = suffix if index == len(lines) - 1 else " +"
            body.append(indent + "  " + js(part) + ending)
        return body
    if isinstance(value, dict):
        opener, closer = "{", "}"
        items = [(js(k) + ": ", v) for k, v in value.items()]
    elif isinstance(value, list):
        opener, closer = "[", "]"
        items = [("", v) for v in value]
    else:
        return [candidate]
    lines = [indent + prefix + opener]
    for index, (key, item) in enumerate(items):
        comma = "," if index + 1 < len(items) else ""
        lines.extend(render(item, indent + " ", key, comma))
    return lines + [indent + closer + suffix]


def write_module(path, lines):
    if len(lines) > 600 or any(len(line) > 300 for line in lines):
        raise ValueError(f"{path.name} exceeds the engine source limits")
    path.write_text("\n".join(lines) + "\n", encoding="utf-8")


def main():
    root = Path(__file__).resolve().parents[1]
    world = json.loads((root / "data/world/world.json").read_text(encoding="utf-8"))
    manifest = root / "engine-files.json"
    engine_files = json.loads(manifest.read_text(encoding="utf-8"))
    generated = [name for name in engine_files if re.fullmatch(r"world-provinces-[1-9][0-9]*\.js", name)]
    engine_files = [name for name in engine_files if name not in generated]
    files, batch = [], []
    for province in world["provs"]:
        record = render(province, " ", suffix=",")
        if len(batch) + len(record) > 598:
            files.append(batch)
            batch = []
        batch.extend(record)
    if batch:
        files.append(batch)
    names = []
    for index, lines in enumerate(files, start=1):
        name = f"world-provinces-{index}.js"
        names.append(name)
        write_module(root / "src" / name, [f"const WORLD_PROVINCES_{index} = [", *lines, "];"])
    lines = ["const WORLD = {"]
    for key, value in world.items():
        if key == "provs":
            lines.append(' "provs": [')
            lines.extend(f"  ...WORLD_PROVINCES_{index}," for index in range(1, len(files) + 1))
            lines.append(" ],")
        else:
            lines.extend(render(value, " ", js(key) + ": ", ","))
    write_module(root / "src/world.js", [*lines, "};"])
    for obsolete in set(generated) - set(names):
        (root / "src" / obsolete).unlink(missing_ok=True)
    offset = engine_files.index("world.js")
    engine_files[offset:offset] = names
    manifest.write_text(json.dumps(engine_files, indent=2) + "\n", encoding="utf-8")


if __name__ == "__main__":
    main()
