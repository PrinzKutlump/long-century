extends Node2D

const FINISHED := Color("#e0c692")
const IN_PROGRESS := Color("#98c3c5")
const EDGE := Color("#221a13")
const COMPLETED_BUILDINGS := ["factories", "rail", "fort", "port"]

var _centres: Dictionary = {}
var _slots: Dictionary = {}
var markers: Array[Dictionary] = []
var _mesh: ArrayMesh


func setup(provinces: Array) -> void:
	_centres.clear()
	for province: Dictionary in provinces:
		var id: String = province.sim
		if not _centres.has(id) or province.tag == id:
			_centres[id] = Vector2(province.centre[0], province.centre[1])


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
	if markers.is_empty():
		return

	var vertices := PackedVector2Array()
	var colours := PackedColorArray()
	for marker: Dictionary in markers:
		var centre: Vector2 = marker.position
		var colour := IN_PROGRESS if marker.in_progress else FINISHED
		_append_quad(vertices, colours, centre, 3.0, EDGE, marker.great_work)
		_append_quad(vertices, colours, centre, 2.0, colour, marker.great_work)

	var arrays := []
	arrays.resize(Mesh.ARRAY_MAX)
	arrays[Mesh.ARRAY_VERTEX] = vertices
	arrays[Mesh.ARRAY_COLOR] = colours
	_mesh = ArrayMesh.new()
	_mesh.add_surface_from_arrays(Mesh.PRIMITIVE_TRIANGLES, arrays, [], {}, Mesh.ARRAY_FLAG_USE_2D_VERTICES)


func _append_quad(vertices: PackedVector2Array, colours: PackedColorArray, centre: Vector2,
		radius: float, colour: Color, diamond: bool) -> void:
	var corners := [Vector2(-1, -1), Vector2(1, -1), Vector2(1, 1), Vector2(-1, 1)]
	if diamond:
		corners = [Vector2(0, -1), Vector2(1, 0), Vector2(0, 1), Vector2(-1, 0)]
	for index in [0, 1, 2, 0, 2, 3]:
		vertices.append(centre + corners[index] * radius)
		colours.append(colour)


func _draw() -> void:
	if _mesh:
		draw_mesh(_mesh, null)
