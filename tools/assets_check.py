#!/usr/bin/env python3
"""Check assets/ against docs/assets.json (see docs/ASSETS.md). Exit 1 on any problem."""
import glob, hashlib, json, os, re, struct, subprocess, sys
# Naming rule for pictures made by the Blender and Figma pipeline (docs/ASSETS.md, BLN6 #660):
# public/assets/<folder>/<type>_<name>[_<era>].<webp|png|svg>; ships, units and buildings need an era.
SPRITE_DIRS = {"ships": "ship", "units": "unit", "buildings": "bld", "flags": "flag", "icons": "icon", "terrain": "terrain"}
ERAS = ("1836", "1870", "1914")
NAMING_EXEMPT = {"public/assets/units/blender-sample.webp"}  # BLN1 sample (#584), rename or remove later


def naming_problem(p):
    parts = p.split("/")
    if len(parts) != 4 or parts[:2] != ["public", "assets"] or parts[2] not in SPRITE_DIRS or p in NAMING_EXEMPT:
        return None
    stem, _, ext = parts[3].rpartition(".")
    want, bits = SPRITE_DIRS[parts[2]], stem.split("_")
    if ext not in ("webp", "png", "svg"):
        return f"{p}: use .webp, .png or .svg"
    if bits[0] != want or len(bits) < 2 or not all(re.fullmatch(r"[a-z0-9]+", b) for b in bits):
        return f"{p}: name must be {want}_<name>[_<era>], lowercase letters and digits only"
    if want in ("ship", "unit", "bld") and (len(bits) < 3 or bits[-1] not in ERAS):
        return f"{p}: {want} files end with an era (_1836, _1870 or _1914)"
    return None


def webp_info(data):
    """Read dimensions and lossless mode from the actual WebP container."""
    if len(data) < 12 or data[:4] != b"RIFF" or data[8:12] != b"WEBP":
        raise ValueError("not a WebP RIFF file")
    if struct.unpack_from("<I", data, 4)[0] + 8 != len(data):
        raise ValueError("WebP RIFF size does not match file size")
    width = height = lossless = None
    pos = 12
    while pos + 8 <= len(data):
        kind = data[pos:pos + 4]
        size = struct.unpack_from("<I", data, pos + 4)[0]
        start, end = pos + 8, pos + 8 + size
        if end > len(data):
            raise ValueError("truncated WebP chunk")
        chunk = data[start:end]
        if kind == b"VP8X" and size >= 10:
            width = int.from_bytes(chunk[4:7], "little") + 1
            height = int.from_bytes(chunk[7:10], "little") + 1
        elif kind == b"VP8 " and size >= 10 and chunk[3:6] == b"\x9d\x01\x2a":
            width = int.from_bytes(chunk[6:8], "little") & 0x3fff
            height = int.from_bytes(chunk[8:10], "little") & 0x3fff
            lossless = False
        elif kind == b"VP8L" and size >= 5 and chunk[0] == 0x2f:
            bits = int.from_bytes(chunk[1:5], "little")
            width = (bits & 0x3fff) + 1
            height = ((bits >> 14) & 0x3fff) + 1
            lossless = True
        pos = end + (size & 1)
    if width is None or height is None or lossless is None:
        raise ValueError("WebP has no VP8/VP8L image chunk")
    return width, height, lossless


def audio_info(path):
    """Read actual Ogg stream fields; the encoder's original q value is not recoverable."""
    try:
        proc = subprocess.run(
            ["ffprobe", "-v", "error", "-show_streams", "-show_format", "-of", "json", path],
            check=True, capture_output=True, text=True,
        )
    except FileNotFoundError as exc:
        raise ValueError("ffprobe is required for Ogg audio checks") from exc
    except subprocess.CalledProcessError as exc:
        detail = exc.stderr.strip() if exc.stderr else str(exc)
        raise ValueError(f"ffprobe failed: {detail}") from exc
    probe = json.loads(proc.stdout)
    streams = [s for s in probe.get("streams", []) if s.get("codec_type") == "audio"]
    if len(streams) != 1:
        raise ValueError("expected one audio stream")
    stream = streams[0]
    duration = float(stream.get("duration") or probe.get("format", {}).get("duration") or 0)
    bitrate = int(os.path.getsize(path) * 8 / duration if duration else 0)
    tags = {k.upper(): v for k, v in (stream.get("tags") or {}).items()}
    tags.update({k.upper(): v for k, v in (probe.get("format", {}).get("tags") or {}).items()})
    return {"codec": stream.get("codec_name"),
            "channels": int(stream.get("channels", 0)),
            "rate": int(stream.get("sample_rate", 0)), "duration": duration,
            "bitrate": bitrate, "tags": tags,
            "container": probe.get("format", {}).get("format_name", "")}

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
man = json.load(open(os.path.join(ROOT, "docs", "assets.json"), encoding="utf-8"))
bad, total = [], 0
files = set()
for adir in (os.path.join(ROOT, "assets"), os.path.join(ROOT, "public", "assets")):
    for base, _, names in os.walk(adir):
        for n in names:
            if n not in (".gitkeep", "README.md"):
                files.add(os.path.relpath(os.path.join(base, n), ROOT).replace(os.sep, "/"))
listed = set()
rules = man.get("quality_rules", {})
picture_rules = rules.get("pictures", {})
music_rules = rules.get("music", {})
for it in man["items"]:
    p = it.get("path", "")
    listed.add(p)
    if it.get("license") not in man["allowed"]:
        bad.append(f"{p}: licence {it.get('license')} not allowed")
    if it.get("license") in ("CC0", "PD") and not (it.get("source_url") and it.get("author") and it.get("retrieved")):
        bad.append(f"{p}: CC0 and PD items need source_url, author, retrieved")
    if it.get("license") == "AI" and not all(it.get(k) for k in ("tool", "prompt", "created", "reviewed_by")):
        bad.append(f"{p}: AI items need tool, prompt, created, reviewed_by (docs/ASSETS.md)")
    if it.get("license") == "OFL":
        if not p.lower().endswith((".ttf", ".otf", ".woff", ".woff2")):
            bad.append(f"{p}: OFL is allowed for font files only (ledger B63)")
        elif not glob.glob(os.path.join(ROOT, os.path.dirname(p), "OFL*.txt")):
            bad.append(f"{p}: OFL fonts need an OFL*.txt licence in the same folder")
        if not (it.get("source_url") and it.get("author") and it.get("retrieved")):
            bad.append(f"{p}: OFL items need source_url, author, retrieved")
    full = os.path.join(ROOT, p)
    if p.startswith(("assets/", "public/assets/")):
        if not os.path.exists(full):
            bad.append(f"{p}: file missing")
            continue
        data = open(full, "rb").read()
        total += len(data)
        if it.get("sha256") != hashlib.sha256(data).hexdigest():
            bad.append(f"{p}: sha256 does not match")
        approved_sample = p in {
            "assets/samples/era1_army_token.webp",
            "assets/samples/era1_event_picture.webp",
            "assets/samples/era1_map_frame.webp",
        }
        if approved_sample and not it.get("style_sample"):
            bad.append(f"{p}: approved Era 1 sample must be marked style_sample")
        if it.get("style_sample") and not approved_sample:
            bad.append(f"{p}: only the three approved Era 1 samples may be exempt")
        image_file = p.lower().endswith((".webp", ".png", ".svg", ".jpg", ".jpeg"))
        if (image_file or it.get("kind") == "picture") and not approved_sample:
            try:
                is_svg = p.lower().endswith(".svg") and it.get("asset_class") == "icon"
                if is_svg:
                    svg = data.decode("utf-8", "replace")
                    dims = re.search(r'<svg[^>]*\bwidth=["\'](\d+)["\'][^>]*\bheight=["\'](\d+)["\']', svg)
                    if not dims:
                        dims = re.search(r'<svg[^>]*\bheight=["\'](\d+)["\'][^>]*\bwidth=["\'](\d+)["\']', svg)
                        if dims:
                            height, width = map(int, dims.groups())
                        else:
                            raise ValueError("SVG icon needs numeric width and height")
                    else:
                        width, height = map(int, dims.groups())
                    lossless = None
                else:
                    width, height, lossless = webp_info(data)
                asset_class = it.get("asset_class")
                minimum = picture_rules.get("minimum_pixels", {}).get(asset_class)
                if not minimum or width < minimum[0] or height < minimum[1]:
                    bad.append(f"{p}: {width}x{height} below minimum for {asset_class}: {minimum}")
                quality = it.get("webp_quality")
                min_quality = picture_rules.get("minimum_lossy_quality")
                if not isinstance(min_quality, int):
                    raise ValueError("manifest is missing minimum_lossy_quality")
                if lossless is None:
                    pass
                elif lossless and quality != "lossless":
                    bad.append(f"{p}: lossless WebP must declare webp_quality=lossless")
                elif not lossless and (not isinstance(quality, int) or quality < min_quality):
                    bad.append(f"{p}: declared WebP quality must be at least {min_quality}")
                if it.get("layered_scene") and (
                        not isinstance(it.get("layers"), list) or len(it["layers"]) < 3
                        or not all(isinstance(layer, str) and layer.strip() for layer in it["layers"])):
                    bad.append(f"{p}: layered scene must list at least three layer paths")
            except (ValueError, TypeError) as exc:
                bad.append(f"{p}: picture check failed: {exc}")
    elif not os.path.exists(full):
        bad.append(f"{p}: original item path missing")

for track in man.get("music_tracks", []):
    label = track.get("name", "music track")
    if track.get("license") not in man["allowed"]:
        bad.append(f"{label}: licence {track.get('license')} not allowed")
    if track.get("license") in ("CC0", "PD") and not all(
            track.get(k) for k in ("source_url", "author", "retrieved")):
        bad.append(f"{label}: CC0 and PD items need source_url, author, retrieved")
    if track.get("license") == "AI" and not all(
            track.get(k) for k in ("tool", "prompt", "created", "reviewed_by")):
        bad.append(f"{label}: AI items need tool, prompt, created, reviewed_by")
    stems = track.get("stems", [])
    if len(stems) != len(set(stems)):
        bad.append(f"{label}: stems must be distinct files")
    min_stems = music_rules.get("minimum_stems")
    if not isinstance(min_stems, int):
        bad.append(f"{label}: manifest is missing music minimum_stems")
        min_stems = 3
    if len(stems) < min_stems:
        bad.append(f"{label}: needs at least {min_stems} stems")
    loop = track.get("loop_seconds")
    low = music_rules.get("minimum_loop_seconds")
    high = music_rules.get("maximum_loop_seconds")
    if not isinstance(low, (int, float)) or not isinstance(high, (int, float)):
        bad.append(f"{label}: manifest is missing music loop bounds")
        low, high = 60, 90
    if not isinstance(loop, (int, float)) or not low <= loop <= high:
        bad.append(f"{label}: loop must be {low}-{high} seconds")
    durations = []
    for p in stems:
        full = os.path.join(ROOT, p)
        if p not in {item.get("path") for item in man["items"]}:
            bad.append(f"{p}: music stem needs a regular manifest item")
            continue
        if not os.path.isfile(full):
            continue
        try:
            info = audio_info(full)
            durations.append(info["duration"])
            if (info["codec"] not in ("vorbis", "opus")
                    or "ogg" not in info["container"].split(",")):
                bad.append(f"{p}: music must use Ogg Vorbis or Opus")
            if info["channels"] != music_rules.get("channels"):
                bad.append(f"{p}: music must be stereo")
            required_rate = music_rules.get("sample_rate_hz")
            if info["rate"] != required_rate:
                bad.append(f"{p}: music must be {required_rate} Hz")
            min_bitrate = music_rules.get("minimum_bitrate")
            if not isinstance(min_bitrate, int):
                bad.append(f"{label}: manifest is missing music minimum_bitrate")
                min_bitrate = 160000
            if info["bitrate"] < min_bitrate:
                bad.append(f"{p}: average bitrate is below {min_bitrate} bps")
            tags = info["tags"]
            if not p.lower().endswith((".ogg", ".opus")):
                bad.append(f"{p}: music stem must use .ogg or .opus")
            if not tags.get("LOOPSTART") or not tags.get("LOOPEND"):
                bad.append(f"{p}: missing LOOPSTART/LOOPEND tags")
            else:
                try:
                    loop_start, loop_end = int(tags["LOOPSTART"]), int(tags["LOOPEND"])
                    if loop_start < 0 or loop_end <= loop_start:
                        raise ValueError("invalid sample range")
                    length = (loop_end - loop_start) / info["rate"]
                    if abs(length - loop) > 1 / info["rate"]:
                        bad.append(f"{p}: loop tags do not match track loop_seconds")
                    if loop_end > info["duration"] * info["rate"]:
                        bad.append(f"{p}: loop end is beyond the encoded stem duration")
                except (ValueError, ZeroDivisionError):
                    bad.append(f"{p}: invalid LOOPSTART/LOOPEND tags")
        except (OSError, ValueError, KeyError, TypeError, json.JSONDecodeError) as exc:
            bad.append(f"{p}: music check failed: {exc}")
    if durations and max(durations) - min(durations) > 0.001:
        bad.append(f"{label}: stems must have equal duration")
for f in sorted(files):
    if naming_problem(f):
        bad.append(naming_problem(f))
for f in sorted(files - listed):
    bad.append(f"{f}: file has no row in docs/assets.json")
if total > man["budget_kb"] * 1024:
    bad.append(f"assets total {total // 1024} KB over budget {man['budget_kb']} KB")
for b in bad:
    print("FAIL", b)
print("assets ok" if not bad else f"{len(bad)} problem(s)", f"({len(man['items'])} items, {total // 1024} KB)")
sys.exit(1 if bad else 0)
