extends RefCounted
## The Godot counterpart of flagOf (src/flags.js:30): a nation that has formed another
## shows the formed nation's flag. The 78 SVGs in art/flags are the port of flagSVG.

const FOLDER := "res://art/flags/"
static var _cache: Dictionary = {}


## The flag for tag, or the formed tag when the country has one. Missing art returns null
## so callers leave the slot blank instead of crashing.
static func texture_for(tag: String, formed := "") -> Texture2D:
	var pick := (formed if not formed.is_empty() else tag).strip_edges().to_upper()
	if pick.length() != 3:
		return null
	if not _cache.has(pick):
		var path := FOLDER + pick + ".svg"
		if ResourceLoader.exists(path):
			_cache[pick] = load(path) as Texture2D
		else:
			_cache[pick] = null
	return _cache[pick]
