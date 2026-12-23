extends Node2D

const SPACING := 30
const LAND = preload("res://map/land.gd")
const BADGE_FONT := preload("res://art/fonts/libre-caslon-text-700.woff2")
const BADGE_SIZE := Vector2(24, 18)  # screen pixels
const BADGE_TEXT := 12
const CREAM := Color("#f6e9b8")
const SEA_CLEARANCE := Vector2i(13, 10)
const ANCHOR_STEP := 15
const OUTLINE := Color("#231d17")
const REBEL_COLOUR := Color("#965744")
const NEUTRAL_COLOUR := Color("#b5a780")

var _picker: RefCounted
var _provinces: Array
var _centres := {}
var _colours := {}
var _pieces: Array[Dictionary] = []
# Owner (23 Dec 2026): one numbered badge per army, a steady size on screen, as in the old game.
const LABEL_CLEARANCE := 14.0  # screen pixels below the province name
# Where a badge may move to, in screen pixels, when a nation name or another badge is in the way.
const NUDGES: Array[Vector2] = [Vector2.ZERO, Vector2(0, 14), Vector2(-28, 0), Vector2(28, 0), Vector2(0, -32)]
var _zoom := 1.0
var _player := ""
var _names: Array = []  # nation name labels from the baked map: {t, x, y}


func setup(picker: RefCounted, provinces: Array, palette: Array) -> void:
	_picker = picker
	_provinces = provinces
	for province: Dictionary in provinces:
		var location: String = province.sim
		if not _centres.has(location) or province.tag == location:
			_centres[location] = Vector2i(int(province.centre[0]), int(province.centre[1]))
		if province.owner_tag != "":
			_colours[province.owner_tag] = Color.html(palette[int(province.owner)])


func set_names(labels: Array) -> void:
	_names = labels.filter(func(label): return int(label.k) == 1)


# Screen rectangles of the nation names, matching where land.gd draws them.
func _name_boxes() -> Array[Rect2]:
	var font := FontVariation.new()
	font.base_font = LAND.NATION_FONT
	font.spacing_glyph = LAND.NATION_SPACING
	var boxes: Array[Rect2] = []
	for label in _names:
		var size := roundi(LAND.NATION_PX)
		var width := font.get_string_size(str(label.t).to_upper(), HORIZONTAL_ALIGNMENT_LEFT, -1, size).x
		var at := Vector2(float(label.x), float(label.y)) * _zoom - Vector2(0, LAND.NATION_LIFT)
		boxes.append(Rect2(at.x - width * 0.5, at.y - size * 0.6, width, size))
	return boxes


func set_zoom(zoom: float) -> void:
	if is_equal_approx(zoom, _zoom):
		return
	_zoom = maxf(zoom, 0.0001)
	queue_redraw()


func set_campaign_view(view: Dictionary) -> void:
	# Keep the anchor of a unit that held its post, so a monthly update moves only the changed units.
	var previous := {}
	for piece: Dictionary in _pieces:
		previous[piece.id] = piece
	var units: Array = view.get("units", [])
	_player = str(view.get("country", ""))
	var kept := {}
	for unit: Dictionary in units:
		var old: Dictionary = previous.get(unit.id, {})
		if not old.is_empty() and old.loc == unit.loc and old.naval == unit.naval:
			kept[unit.id] = old.anchor
	var occupied: Array[Vector2i] = []
	for anchor: Vector2i in kept.values():
		occupied.append(anchor)
	_pieces.clear()
	for unit: Dictionary in units:
		if not _centres.has(unit.loc):
			push_error("Map has no province for unit %s at %s" % [unit.id, unit.loc])
			continue
		var anchor: Vector2i = kept.get(unit.id, Vector2i(-1, -1))
		if anchor.x < 0:
			anchor = _anchor_for(_centres[unit.loc], unit, occupied)
		if anchor.x < 0:
			push_error("Map has no ocean for fleet %s" % unit.id)
			continue
		if not kept.has(unit.id):
			occupied.append(anchor)
		var colour: Color = REBEL_COLOUR if unit.rebel else _colours.get(unit.owner, NEUTRAL_COLOUR)
		_pieces.append({"id": unit.id, "loc": unit.loc, "anchor": anchor, "naval": unit.naval, "colour": colour,
			"owner": "rebel" if unit.rebel else str(unit.owner), "count": int(unit.get("count", 1))})
	queue_redraw()


func _anchor_for(centre: Vector2i, unit: Dictionary, occupied: Array[Vector2i]) -> Vector2i:
	if not unit.naval and _available(centre, occupied):
		return centre
	# Look along expanding rings, keeping armies in their province and ships in water.
	# A fleet's simulation location names its port, even when that port is inland on the map.
	var limit := maxi(_picker.size.x, _picker.size.y) if unit.naval else SPACING * 4
	var fallback := Vector2i(-1, -1) if unit.naval else centre
	for radius in range(ANCHOR_STEP, limit + ANCHOR_STEP, ANCHOR_STEP):
		for offset in range(-radius, radius + 1, ANCHOR_STEP):
			var perimeter := [
				Vector2i(offset, -radius), Vector2i(offset, radius),
				Vector2i(-radius, offset), Vector2i(radius, offset)]
			for displacement: Vector2i in perimeter:
				var candidate := centre + displacement
				if not _valid_anchor(candidate, unit):
					continue
				if _available(candidate, occupied):
					return candidate
				if fallback.x < 0:
					fallback = candidate
	return fallback


func _valid_anchor(point: Vector2i, unit: Dictionary) -> bool:
	if not unit.naval:
		var index: int = _picker.province_at(point)
		return index > 0 and _provinces[index - 1].sim == unit.loc
	if not Rect2i(SEA_CLEARANCE, _picker.size - SEA_CLEARANCE * 2).has_point(point):
		return false
	if _picker.province_at(point) != 0:
		return false
	for corner in [-SEA_CLEARANCE, SEA_CLEARANCE, Vector2i(-SEA_CLEARANCE.x, SEA_CLEARANCE.y), Vector2i(SEA_CLEARANCE.x, -SEA_CLEARANCE.y)]:
		if _picker.province_at(point + corner) != 0:
			return false
	return true


func _available(point: Vector2i, occupied: Array[Vector2i]) -> bool:
	for anchor in occupied:
		if point.distance_squared_to(anchor) < SPACING * SPACING:
			return false
	return true


# One badge for each owner's army (or fleet) in a place, carrying its total size.
func badges() -> Array:
	var groups := {}
	for piece: Dictionary in _pieces:
		var key := "%s/%s/%s" % [piece.loc, piece.owner, piece.naval]
		if not groups.has(key):
			groups[key] = {"anchor": piece.anchor, "naval": piece.naval, "colour": piece.colour,
				"owner": piece.owner, "count": 0}
		groups[key].count += piece.count
	var result := groups.values()
	result.sort_custom(func(a: Dictionary, b: Dictionary) -> bool:
		if (a.owner == _player) != (b.owner == _player):
			return a.owner == _player
		return a.count > b.count)
	return result


func _draw() -> void:
	var placed: Array[Rect2] = _name_boxes()
	var box := StyleBoxFlat.new()
	box.set_corner_radius_all(4)
	box.set_border_width_all(2)
	for badge: Dictionary in badges():
		# A badge that would cover a bigger one is left out until the player zooms in.
		var below := Vector2(0.0, minf(LABEL_CLEARANCE, 8.0 * _zoom))
		var nudge := Vector2.INF
		for candidate in NUDGES:
			var spot := Rect2(Vector2(badge.anchor) * _zoom + below + candidate - BADGE_SIZE * 0.5, BADGE_SIZE)
			if not placed.any(func(other: Rect2) -> bool: return other.intersects(spot)):
				nudge = candidate
				placed.append(spot)
				break
		if nudge == Vector2.INF:
			continue
		# Draw in screen pixels: the parent's zoom is cancelled here.
		draw_set_transform(Vector2(badge.anchor) + (below + nudge) / _zoom, 0.0, Vector2.ONE / _zoom)
		var paint: Color = badge.colour
		var edge := CREAM if badge.owner == _player else OUTLINE
		var text := str(badge.count)
		var width := BADGE_FONT.get_string_size(text, HORIZONTAL_ALIGNMENT_LEFT, -1, BADGE_TEXT).x
		var baseline := Vector2(-width * 0.5, 4.0)
		if badge.naval:
			var hull := PackedVector2Array([Vector2(-14, 2), Vector2(14, 2), Vector2(9, 9), Vector2(-9, 9)])
			draw_colored_polygon(hull, paint)
			draw_polyline(hull + PackedVector2Array([hull[0]]), OUTLINE, 1.5)
			baseline.y = 0.0
			draw_string_outline(BADGE_FONT, baseline, text, HORIZONTAL_ALIGNMENT_LEFT, -1, BADGE_TEXT, 4, CREAM)
			draw_string(BADGE_FONT, baseline, text, HORIZONTAL_ALIGNMENT_LEFT, -1, BADGE_TEXT, OUTLINE)
		else:
			var width_px := maxf(BADGE_SIZE.x, width + 10.0)
			box.bg_color = paint
			box.border_color = edge
			draw_style_box(box, Rect2(-width_px * 0.5, -BADGE_SIZE.y * 0.5, width_px, BADGE_SIZE.y))
			draw_string_outline(BADGE_FONT, baseline, text, HORIZONTAL_ALIGNMENT_LEFT, -1, BADGE_TEXT, 3, OUTLINE)
			draw_string(BADGE_FONT, baseline, text, HORIZONTAL_ALIGNMENT_LEFT, -1, BADGE_TEXT, Color.WHITE)
