extends Node2D

const SPACING := 30
const SEA_CLEARANCE := Vector2i(13, 10)
const ANCHOR_STEP := 15
const OUTLINE := Color("#231d17")
const REBEL_COLOUR := Color("#965744")
const NEUTRAL_COLOUR := Color("#b5a780")

var _hull := PackedVector2Array([Vector2(-12, 0), Vector2(12, 0), Vector2(8, 6), Vector2(-8, 6)])
var _sail := PackedVector2Array([Vector2(0, -9), Vector2(8, -2), Vector2(0, -2)])
var _picker: RefCounted
var _provinces: Array
var _centres := {}
var _colours := {}
var _pieces: Array[Dictionary] = []
# Owner (23 Dec 2026): pieces keep a steady on-screen size. TARGET_PX is the width of a
# piece on screen; the map-space scale is that target divided by the zoom, capped to
# [MIN_SCALE, MAX_SCALE] so a far-zoomed-in map never shows giant pieces.
const TARGET_PX := 18.0
const BASE_WIDTH := 20.0
const MIN_SCALE := 0.05
const MAX_SCALE := 2.0
var _zoom := 1.0


func setup(picker: RefCounted, provinces: Array, palette: Array) -> void:
	_picker = picker
	_provinces = provinces
	for province: Dictionary in provinces:
		var location: String = province.sim
		if not _centres.has(location) or province.tag == location:
			_centres[location] = Vector2i(int(province.centre[0]), int(province.centre[1]))
		if province.owner_tag != "":
			_colours[province.owner_tag] = Color.html(palette[int(province.owner)])


func set_zoom(zoom: float) -> void:
	if is_equal_approx(zoom, _zoom):
		return
	_zoom = maxf(zoom, 0.0001)
	queue_redraw()


func piece_scale() -> float:
	return clampf(TARGET_PX / (BASE_WIDTH * _zoom), MIN_SCALE, MAX_SCALE)


func set_campaign_view(view: Dictionary) -> void:
	# Keep the anchor of a unit that held its post, so a monthly update moves only the changed units.
	var previous := {}
	for piece: Dictionary in _pieces:
		previous[piece.id] = piece
	var units: Array = view.get("units", [])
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
		_pieces.append({"id": unit.id, "loc": unit.loc, "anchor": anchor, "naval": unit.naval, "colour": colour})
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


func _draw() -> void:
	for piece in _pieces:
		draw_set_transform(Vector2(piece.anchor), 0.0, Vector2.ONE * piece_scale())
		var paint: Color = piece.colour
		if piece.naval:
			draw_colored_polygon(_hull, OUTLINE)
			draw_line(Vector2(-8, 2), Vector2(8, 2), paint.lightened(0.32), 3.0)
			draw_line(Vector2(0, 0), Vector2(0, -8), OUTLINE, 2.0)
			draw_colored_polygon(_sail, paint.lightened(0.5))
		else:
			draw_rect(Rect2(-10, 3, 20, 6), OUTLINE)
			draw_rect(Rect2(-7, -5, 14, 10), paint.darkened(0.16))
			draw_rect(Rect2(-7, -6, 14, 3), paint.lightened(0.32))
			draw_circle(Vector2(0, -7), 4, paint.lightened(0.38))
