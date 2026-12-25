extends RefCounted

# Where the map names go, by the old game's rule (owner, 23 Dec 2026): nation names from afar, province
# names close up, never both; bigger places first; a name that would touch another moves up or down
# or is left out. Rectangles are in screen pixels from the map origin (map position * zoom).

const NATION_FONT := preload("res://art/fonts/cinzel-700.woff2")
const PROVINCE_FONT := preload("res://art/fonts/libre-caslon-text-400.woff2")
const FLAGS = preload("res://ui/nation_flag.gd")
const LOOK = preload("res://map/look.gd")
const NATION_SPACING := 2
const PROVINCE_PX := 12
const PAD := 4.0
const PROVINCE_PAD := 10.0  # province names need more air, or a crowded region turns into a wall of text
const NATION_MIN := 44.0  # screen px across; smaller nations are named once the player zooms in
const REPEAT_GAP := 140.0  # screen px between two copies of one nation name
const WORLD_WIDTH := 1400.0  # screen px of map; while it is narrower than this each nation is named once
const LINE_HEIGHT := 1.2
# Where a name may move from its point, in name heights. The player's own name gets more places to try.
const SHIFTS: Array[Vector2] = [Vector2.ZERO, Vector2(0, -0.9), Vector2(0, 0.9), Vector2(0, -1.8), Vector2(0, 1.8),
	Vector2(-2.5, 0), Vector2(2.5, 0)]
const PLAYER_SHIFTS: Array[Vector2] = [Vector2(-2, -1), Vector2(2, -1), Vector2(-2, 1), Vector2(2, 1),
	Vector2(0, -2.6), Vector2(0, 2.6)]

static var _nation_font: FontVariation
static var _widths := {}  # measuring text is slow and the same names come back at every zoom


static func nation_font() -> Font:
	if _nation_font == null:
		_nation_font = FontVariation.new()
		_nation_font.base_font = NATION_FONT
		_nation_font.spacing_glyph = NATION_SPACING
	return _nation_font


static func _width(font: Font, text: String, size: int) -> float:
	var key := "%d %d %s" % [font.get_instance_id(), size, text]
	if not _widths.has(key):
		_widths[key] = font.get_string_size(text, HORIZONTAL_ALIGNMENT_LEFT, -1, size).x
	return _widths[key]


static func _touches(taken: Array[Rect2], area: Rect2) -> bool:
	for other in taken:
		if other.intersects(area):
			return true
	return false


# One line, or two split at the space that leaves the halves most even.
static func _layouts(font: Font, text: String, size: int) -> Array:
	var layouts := [PackedStringArray([text])]
	var best := INF
	var split := PackedStringArray()
	for at in range(1, text.length() - 1):
		if text[at] != " ":
			continue
		var first := text.substr(0, at)
		var second := text.substr(at + 1)
		var widest := maxf(_width(font, first, size), _width(font, second, size))
		if widest < best:
			best = widest
			split = PackedStringArray([first, second])
	if not split.is_empty():
		layouts.append(split)
	return layouts


# Returns [{lines, rect, size, nation, flag}] for the labels of one kind (1 nations, 0 provinces).
static func place(labels: Array, kind: int, zoom: float, on_land := Callable(), avoid: Array[Rect2] = [],
		first := "") -> Array:
	var nation := kind == 1
	var font: Font = nation_font() if nation else PROVINCE_FONT
	var wanted := labels.filter(func(label): return int(label.k) == kind)
	# The player's own name goes first, then the biggest places.
	wanted.sort_custom(func(a, b):
		if first != "" and (str(a.get("g", "")) == first) != (str(b.get("g", "")) == first):
			return str(a.get("g", "")) == first
		return float(a.get("a", 0.0)) > float(b.get("a", 0.0)))
	var taken: Array[Rect2] = avoid.duplicate()
	var result := []
	for label: Dictionary in wanted:
		var text := str(label.t).to_upper() if nation else str(label.t)
		var across := sqrt(float(label.get("a", 0.0))) * zoom
		var size := roundi(clampf(across / 9.0, 12.0, 18.0)) if nation else PROVINCE_PX
		var tag := str(label.get("g", ""))
		if nation and across < NATION_MIN and tag != first:
			continue
		# A province too small for its own name stays unnamed until the player zooms further.
		if not nation and across < _width(font, text, size) * 0.6:
			continue
		var here := Vector2(float(label.x), float(label.y)) * zoom
		var gap := INF if zoom * 4096.0 < WORLD_WIDTH else REPEAT_GAP
		if nation and result.any(func(other): return other.tag == tag and other.rect.get_center().distance_to(here) < gap):
			continue
		var art: Texture2D = FLAGS.texture_for(tag) if nation else null
		var flag_size := LOOK.NAME_FLAG * clampf(size / 16.0, 0.75, 1.0)
		var cap := maxf(48.0, across * 1.4)
		var layouts := _layouts(font, text, size)
		var found := false
		# A crowded name is kept without its flag rather than left out.
		for flag: Texture2D in ([art, null] if art != null else [null]):
			var above := 0.0 if flag == null else flag_size.y + LOOK.NAME_FLAG_GAP
			for number in layouts.size():
				var lines: PackedStringArray = layouts[number]
				var width := 0.0
				for line in lines:
					width = maxf(width, _width(font, line, size))
				if width > cap and number < layouts.size() - 1:
					continue
				if flag != null:
					width = maxf(width, flag_size.x)
				var height := lines.size() * size * LINE_HEIGHT + above
				for shift: Vector2 in (SHIFTS + PLAYER_SHIFTS if tag == first and nation else SHIFTS):
					var centre := Vector2(float(label.x), float(label.y)) * zoom + shift * height
					# A nation name may only sit on its own land.
					if nation and on_land.is_valid() and not (on_land.call(label, centre / zoom)
							and on_land.call(label, (centre + Vector2(0, above * 0.5)) / zoom)):
						continue
					# Moved off its point, the player's name must still lie across its land, not just touch an island.
					if tag == first and nation and on_land.is_valid() and shift != Vector2.ZERO \
							and not [-0.3, 0.3].all(func(side: float) -> bool:
								return on_land.call(label, (centre + Vector2(width * side, above * 0.5)) / zoom)):
						continue
					var rect := Rect2(centre - Vector2(width, height) * 0.5, Vector2(width, height))
					# The flag is much narrower than the name, so the two are kept clear separately.
					var parts: Array[Rect2] = [Rect2(rect.position + Vector2(0, above), Vector2(width, height - above))]
					if flag != null:
						parts.append(Rect2(Vector2(centre.x - flag_size.x * 0.5, rect.position.y), flag_size))
					var pad := PAD if nation else PROVINCE_PAD
					if parts.any(func(part: Rect2) -> bool: return _touches(taken, part.grow(pad))):
						continue
					taken.append_array(parts)
					result.append({"lines": lines, "rect": rect, "size": size, "nation": nation,
						"tag": tag, "flag": flag, "flag_size": flag_size})
					found = true
					break
				if found:
					break
			if found:
				break
	return result
