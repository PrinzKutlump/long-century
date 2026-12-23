extends Node2D

const SPACING := 30
const LOOK = preload("res://map/look.gd")
const BADGE_SIZE := LOOK.COUNTER_SIZE  # screen pixels
const BADGE_TEXT := 12
const SEA_CLEARANCE := Vector2i(13, 10)
const ANCHOR_STEP := 15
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
var _fit := 1.0
var _font: FontVariation
var _player := ""


func setup(picker: RefCounted, provinces: Array, palette: Array) -> void:
	_picker = picker
	_provinces = provinces
	for province: Dictionary in provinces:
		var location: String = province.sim
		if not _centres.has(location) or province.tag == location:
			_centres[location] = Vector2i(int(province.centre[0]), int(province.centre[1]))
		if province.owner_tag != "":
			_colours[province.owner_tag] = LOOK.counter(province.owner_tag, Color.html(palette[int(province.owner)]))


func set_zoom(zoom: float, fit: float = 1.0) -> void:
	if is_equal_approx(zoom, _zoom) and is_equal_approx(fit, _fit):
		return
	_zoom = maxf(zoom, 0.0001)
	_fit = maxf(fit, 0.0001)
	queue_redraw()


func set_campaign_view(view: Dictionary) -> void:
	# Keep the anchor of a unit that held its post, so a monthly update moves only the changed units.
	var previous := {}
	for piece: Dictionary in _pieces:
		previous[piece.id] = piece
	_player = str(view.get("country", ""))
	var units: Array = view.get("units", [])
	# Like the old game, armies far from us and our friends are not on the map.
	if view.has("seen"):
		var seen: Dictionary = view.seen
		var friends: Array = view.friends
		units = units.filter(func(unit): return friends.has(unit.owner) or seen.has(unit.loc))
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


# What is shown at this zoom: from far off only the player's, and one nation's neighbouring armies as one.
func shown() -> Array:
	var detail := _zoom / _fit
	var result := []
	for badge: Dictionary in badges():
		if detail < LOOK.OWN_ONLY_BELOW and badge.owner != _player:
			continue
		var home := {}
		if detail < LOOK.MERGE_UNTIL:
			for other: Dictionary in result:
				if other.owner == badge.owner and other.naval == badge.naval \
						and Vector2(other.anchor - badge.anchor).length() * _zoom < LOOK.COUNTER_MERGE:
					home = other
					break
		if home.is_empty():
			result.append(badge.duplicate())
		else:
			home.count += badge.count
	return result


# Where each counter goes at this zoom: the player's first, then the biggest. The names keep clear.
func spots() -> Array:
	var placed: Array[Rect2] = []
	var result := []
	var below := Vector2(0.0, minf(LABEL_CLEARANCE, 8.0 * _zoom))
	for badge: Dictionary in shown():
		# A badge that would crowd a bigger one is left out until the player zooms in.
		for candidate in NUDGES:
			var rect := Rect2(Vector2(badge.anchor) * _zoom + below + candidate - BADGE_SIZE * 0.5, BADGE_SIZE)
			var roomy := rect.grow(LOOK.COUNTER_GAP * 0.5)
			if not placed.any(func(other: Rect2) -> bool: return other.intersects(roomy)):
				placed.append(rect)
				result.append({"badge": badge, "rect": rect, "offset": below + candidate})
				break
	return result


func _draw() -> void:
	if _font == null:
		_font = FontVariation.new()
		_font.base_font = ThemeDB.fallback_font
		_font.variation_embolden = 0.8
	var box := StyleBoxFlat.new()
	box.set_corner_radius_all(LOOK.COUNTER_RADIUS)
	box.set_border_width_all(1)
	box.border_color = LOOK.COUNTER_EDGE
	box.shadow_color = LOOK.SHADOW
	box.shadow_size = 3
	box.shadow_offset = Vector2(0, 2)
	for spot: Dictionary in spots():
		var badge: Dictionary = spot.badge
		# Draw in screen pixels: the parent's zoom is cancelled here.
		draw_set_transform(Vector2(badge.anchor) + Vector2(spot.offset) / _zoom, 0.0, Vector2.ONE / _zoom)
		var text := str(badge.count)
		var width := _font.get_string_size(text, HORIZONTAL_ALIGNMENT_LEFT, -1, BADGE_TEXT).x
		var across := maxf(BADGE_SIZE.x, width + 26.0)
		box.bg_color = badge.colour
		# A fleet is the same counter with a rounded hull and an anchor.
		box.corner_radius_bottom_left = 10 if badge.naval else LOOK.COUNTER_RADIUS
		box.corner_radius_bottom_right = box.corner_radius_bottom_left
		draw_style_box(box, Rect2(-across * 0.5, -BADGE_SIZE.y * 0.5, across, BADGE_SIZE.y))
		var left := -(width + 16.0) * 0.5
		var icon := Vector2(left + 6.0, 0.0)
		if badge.naval:
			draw_line(icon + Vector2(0, -5), icon + Vector2(0, 5), LOOK.COUNTER_TEXT, 1.5, true)
			draw_line(icon + Vector2(-3, -2), icon + Vector2(3, -2), LOOK.COUNTER_TEXT, 1.5, true)
			draw_arc(icon, 5.0, 0.3, PI - 0.3, 10, LOOK.COUNTER_TEXT, 1.5, true)
		else:
			draw_circle(icon + Vector2(0, -3), 2.5, LOOK.COUNTER_TEXT, true, -1.0, true)
			draw_arc(icon + Vector2(0, 5), 4.5, PI, TAU, 10, LOOK.COUNTER_TEXT, 1.8, true)
		draw_string(_font, Vector2(left + 16.0, 4.5), text, HORIZONTAL_ALIGNMENT_LEFT, -1, BADGE_TEXT, LOOK.COUNTER_TEXT)
