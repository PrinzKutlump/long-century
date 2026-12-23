extends Node2D

const LOOK = preload("res://map/look.gd")
const COMPLETED_BUILDINGS := ["factories", "rail", "fort", "port"]

var _centres: Dictionary = {}
var _slots: Dictionary = {}
var markers: Array[Dictionary] = []
var _mesh: ArrayMesh
# Owner (23 Dec 2026): one small house per built-up province, as in the old game, at a steady
# size on screen and below the army badge. HOUSE_HALF and DROP are in screen pixels.
const HOUSE_HALF := LOOK.HOUSE_HALF
const DROP := 22.0
const SHOW_FROM := LOOK.HOUSES_FROM  # zoom relative to fit: the wider views stay clean
var picker: RefCounted  # keeps every house on its own province's land
var _provinces: Array = []
var _zoom := 1.0
var _built_zoom := 0.0
var _moving_limit := 1.3  # how far the houses may stretch during a pinch before a quick rebuild
var land: Node2D  # asked where the map names are, so no house covers one


func setup(provinces: Array) -> void:
	_provinces = provinces
	_centres.clear()
	for province: Dictionary in provinces:
		var id: String = province.sim
		if not _centres.has(id) or province.tag == id:
			_centres[id] = Vector2(province.centre[0], province.centre[1])


func set_zoom(zoom: float, fit: float = 1.0) -> void:
	visible = zoom >= fit * SHOW_FROM
	if is_equal_approx(zoom, _zoom):
		return
	_zoom = maxf(zoom, 0.0001)
	# While the fingers move, stretch the houses already built; settle() tidies them afterwards.
	if _mesh != null and absf(log(_zoom / _built_zoom)) < log(_moving_limit):
		return
	_rebuild_mesh()
	queue_redraw()


func settle() -> void:
	if visible and not markers.is_empty():
		_rebuild_mesh()
		queue_redraw()


func set_campaign_view(view: Dictionary) -> void:
	markers.clear()
	_slots.clear()
	var construction: Dictionary = view.get("construction", {})
	var projects: Dictionary = construction.get("buildings", {})
	var completed: Dictionary = construction.get("completedBuildings", {})
	for province: Dictionary in view.get("provinces", []):
		var id: String = province.id
		if not _centres.has(id):
			continue
		for kind: String in COMPLETED_BUILDINGS:
			for level in int(province.get(kind, 0)):
				_add_marker(id, kind, false)
		var levels: Dictionary = completed.get(id, {})
		for kind: String in levels:
			for level in int(levels[kind]):
				_add_marker(id, kind, false)
		for project: Dictionary in projects.get(id, []):
			_add_marker(id, str(project.get("b", project.get("k", ""))), true)
	for work: Dictionary in construction.get("greatWorks", []):
		var id := str(work.get("province", ""))
		if _centres.has(id):
			_add_marker(id, str(work.id), work.inProgress, true)
	_rebuild_mesh()
	queue_redraw()


func _add_marker(id: String, kind: String, in_progress: bool, great_work := false) -> void:
	var slot: int = _slots.get(id, 0)
	_slots[id] = slot + 1
	var centre: Vector2 = _centres[id]
	var offset := Vector2((slot % 5 - 2) * 7, 13 + floori(slot / 5.0) * 7)
	markers.append({"province": id, "kind": kind, "position": centre + offset,
		"in_progress": in_progress, "great_work": great_work})


func _rebuild_mesh() -> void:
	_mesh = null
	_built_zoom = _zoom
	if markers.is_empty():
		return

	var vertices := PackedVector2Array()
	var colours := PackedColorArray()
	var houses := {}  # province -> true when something there is finished
	for marker: Dictionary in markers:
		houses[marker.province] = houses.get(marker.province, false) or not marker.in_progress
	var half := HOUSE_HALF / _zoom
	var shape := [Vector2(-1, 1), Vector2(-1, -0.2), Vector2(0, -1.2), Vector2(1, -0.2), Vector2(1, 1)]
	for id: String in houses:
		var centre := _on_land(id, minf(DROP / _zoom, 18.0))
		if not centre.is_finite():
			continue
		var colour: Color = LOOK.HOUSE if houses[id] else LOOK.HOUSE_PLANNED
		var spot := Rect2(centre * _zoom - Vector2.ONE * HOUSE_HALF, Vector2.ONE * HOUSE_HALF * 2.0)
		if land != null and land.labels_on and land.placed_names().any(func(name: Dictionary) -> bool: return name.rect.intersects(spot)):
			continue
		for index in [0, 1, 2, 0, 2, 3, 0, 3, 4]:
			vertices.append(centre + shape[index] * half)
			colours.append(colour)

	if vertices.is_empty():
		_mesh = null
		return
	var arrays := []
	arrays.resize(Mesh.ARRAY_MAX)
	arrays[Mesh.ARRAY_VERTEX] = vertices
	arrays[Mesh.ARRAY_COLOR] = colours
	_mesh = ArrayMesh.new()
	_mesh.add_surface_from_arrays(Mesh.PRIMITIVE_TRIANGLES, arrays, [], {}, Mesh.ARRAY_FLAG_USE_2D_VERTICES)


# Below the army counter if that is still this province, else above, else the centre; never in the sea.
func _on_land(id: String, drop: float) -> Vector2:
	var centre: Vector2 = _centres[id]
	if picker == null:
		return centre + Vector2(0, drop)
	var half := HOUSE_HALF / _zoom
	for spot: Vector2 in [centre + Vector2(0, drop), centre - Vector2(0, drop), centre]:
		var dry := true
		for corner: Vector2 in [Vector2(-half, -half), Vector2(half, -half), Vector2(-half, half), Vector2(half, half)]:
			var found: int = picker.province_at(Vector2i(spot + corner))
			dry = dry and found > 0 and _provinces[found - 1].sim == id
		if dry:
			return spot
	return Vector2(INF, INF)


func _draw() -> void:
	if _mesh:
		draw_mesh(_mesh, null)
