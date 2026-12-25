#!/usr/bin/env python3
"""Check the hand-edited game data in data/game: it must load and must not contradict itself.

Usage: python3 tools/check_game_data.py [--dir DIR]
Reads only; prints one line per problem and exits 1 if there is any.
Loading rules match sim/LongCentury.Sim/Data.cs: tables in index.json order, then constants.json.
"""
from __future__ import annotations

import argparse
import json
import sys
from pathlib import Path

ROOT = Path(__file__).resolve().parent.parent
NUMS = {"Infinity", "-Infinity", "NaN"}


def _no_duplicates(pairs):
    out = {}
    for key, value in pairs:
        if key in out:
            raise ValueError(f"the key {key!r} appears twice in one object")
        out[key] = value
    return out


def _no_constant(name):
    raise ValueError(f'{name} is not JSON; write {{"$num": "{name}"}}')


def read(path: Path):
    with path.open(encoding="utf-8-sig") as handle:
        return json.load(handle, object_pairs_hook=_no_duplicates, parse_constant=_no_constant)


def decode(value, path, made, errors):
    """Rebuild one value as the game does: a $ref becomes the very object already made at that path."""
    if isinstance(value, list):
        out = made[path] = []
        out.extend(decode(v, f"{path}/{i}", made, errors) for i, v in enumerate(value))
        return out
    if not isinstance(value, dict):
        return value
    for marker, kind in (("$ref", str), ("$fn", str), ("$set", list), ("$map", list), ("$num", str)):
        if marker in value and not isinstance(value[marker], kind):
            errors.append(f"{path}: {marker} must hold a {'list' if kind is list else 'string'}")
            return None
    if "$ref" in value:
        if value["$ref"] not in made:
            errors.append(f"{path}: $ref {value['$ref']} points to nothing loaded before it")
            return None
        return made[value["$ref"]]
    if "$num" in value:
        if value["$num"] not in NUMS:
            errors.append(f"{path}: $num must be one of {sorted(NUMS)}")
        return float(value["$num"]) if value["$num"] in NUMS else None
    if "$fn" in value or "$undef" in value:
        return None
    if "$set" in value:
        out = made[path] = []
        out.extend(decode(v, f"{path}/$set/{i}", made, errors) for i, v in enumerate(value["$set"]))
        return out
    if "$map" in value:
        out = made[path] = {}
        for i, pair in enumerate(value["$map"]):
            if not isinstance(pair, list) or len(pair) != 2:
                errors.append(f"{path}/$map/{i}: each entry must be [key, value]")
                continue
            out[pair[0]] = decode(pair[1], f"{path}/$map/{i}", made, errors)
        return out
    out = made[path] = {}
    for key, v in value.items():
        out[key] = decode(v, f"{path}/{key}", made, errors)
    return out


def kind_of(value):
    if isinstance(value, list):
        return "array"
    if not isinstance(value, dict):
        return "constant"
    return "set" if "$set" in value else "map" if "$map" in value else "object"


def load(directory: Path, errors):
    """Return {table name: value}, reporting anything that stops the game from loading it."""
    parsed = {}
    for path in sorted(directory.glob("*.json")):
        try:
            parsed[path.name] = read(path)
        except (ValueError, OSError) as exc:
            errors.append(f"{path.name}: {exc}")
    if errors:
        return {}
    for name in ("index.json", "constants.json"):
        if name not in parsed:
            errors.append(f"{name}: missing")
    if errors:
        return {}
    made, values, listed, constants = {}, {}, {"index.json", "constants.json"}, []
    for table in parsed["index.json"]["tables"]:
        name, kind = table["name"], table["kind"]
        if name in values or name in constants:
            errors.append(f"index.json: {name} is listed twice")
        if kind == "constant":
            constants.append(name)
            continue
        file = table.get("out")
        listed.add(file)
        if file not in parsed:
            errors.append(f"index.json: {name} needs {file}, which is missing")
            continue
        root = parsed[file]
        if not (isinstance(root, dict) and "$ref" in root) and kind_of(root) != kind:
            errors.append(f"{file}: index.json says {kind}, the file holds {kind_of(root)}")
        values[name] = decode(root, name, made, errors)
    for file in sorted(set(parsed) - listed):
        errors.append(f"{file}: not listed in index.json, so the game never reads it")
    for name in sorted(set(constants) ^ set(parsed["constants.json"])):
        errors.append(f"constants.json and index.json disagree about the constant {name}")
    for name, value in parsed["constants.json"].items():
        values[name] = decode(value, name, made, errors)
    return values


def check_world(values, errors):
    """Provinces, nations and goods must agree with each other."""
    world = values.get("WORLD")
    if world is None:
        errors.append("WORLD: table missing")
        return
    provs, nats = world.get("provs", []), world.get("nats", [])
    goods = values.get("GOODS", {})
    by_id, tags = {}, set()
    for p in provs:
        if p["id"] in by_id:
            errors.append(f"province {p['id']}: id used twice")
        by_id[p["id"]] = p
    for n in nats:
        if n["tag"] in tags:
            errors.append(f"nation {n['tag']}: tag used twice")
        tags.add(n["tag"])
    for pid, p in by_id.items():
        if p.get("o") is not None and p["o"] not in tags:
            errors.append(f"province {pid}: owner {p['o']} is not a nation")
        pop = p.get("pop")
        if isinstance(pop, bool) or not isinstance(pop, (int, float)) or not pop >= 0:
            errors.append(f"province {pid}: population must be a number, zero or more")
        for field in ("farm", "mine"):
            if p.get(field) and p[field] not in goods:
                errors.append(f"province {pid}: {field} {p[field]} is not in GOODS")
        for other in p.get("adj", []):
            if other not in by_id:
                errors.append(f"province {pid}: neighbour {other} does not exist")
            elif pid not in by_id[other].get("adj", []):
                errors.append(f"province {pid}: {other} does not list it back as a neighbour")
    listed = {p["id"] for p in provs}
    for part in (name for name in values if name.startswith("WORLD_PROVINCES_")):
        for p in values[part]:
            if p["id"] not in listed:
                errors.append(f"province {p['id']}: in {part} but not in WORLD.provs")
    for n in nats:
        capital = by_id.get(n.get("cap"))
        if capital is None:
            errors.append(f"nation {n['tag']}: capital {n.get('cap')} is not a province")
        elif capital.get("o") != n["tag"]:
            errors.append(f"nation {n['tag']}: capital {n['cap']} belongs to {capital.get('o')}")


def check_map(values, map_file: Path, errors):
    """The phone map is drawn from data/world/world.json, so what both hold must match."""
    world, drawn = values.get("WORLD"), read(map_file)
    if world is None:
        return
    for key, ident, fields in (("provs", "id", ("o",)), ("nats", "tag", ("n", "col", "cap"))):
        mine = {row[ident]: row for row in world.get(key, [])}
        theirs = {row[ident]: row for row in drawn[key]}
        for name in sorted(set(mine) ^ set(theirs)):
            errors.append(f"{name}: in only one of data/game and {map_file.name}")
        for name in sorted(set(mine) & set(theirs)):
            for field in fields:
                if mine[name].get(field) != theirs[name].get(field):
                    errors.append(f"{name}: {field} differs between data/game and {map_file.name}")


def check_dir(directory: Path, map_file: Path = ROOT / "data" / "world" / "world.json"):
    errors = []
    try:
        values = load(directory, errors)
        if not errors:
            check_world(values, errors)
            check_map(values, map_file, errors)
    except (OSError, ValueError, KeyError, TypeError, AttributeError) as exc:
        errors.append(f"{directory}: a table has the wrong shape ({type(exc).__name__}: {exc})")
    return errors


def main(argv: list[str] | None = None) -> int:
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--dir", default=ROOT / "data" / "game", type=Path, help="default: data/game")
    args = parser.parse_args(argv)
    if not args.dir.is_dir():
        print(f"{args.dir}: not a directory", file=sys.stderr)
        return 1
    errors = check_dir(args.dir)
    for line in errors:
        print(line, file=sys.stderr)
    if not errors:
        print(f"game data ok: {len(list(args.dir.glob('*.json')))} files")
    return 1 if errors else 0


if __name__ == "__main__":
    sys.exit(main())
