extends Node2D

const FINISHED := Color("#e0c692")
const IN_PROGRESS := Color("#98c3c5")
const EDGE := Color("#221a13")
const COMPLETED_BUILDINGS := ["factories", "rail", "fort", "port"]

var _centres: Dictionary = {}
var markers: Array[Dictionary] = []


func setup(provinces: Array) -> void:
	_centres.clear()
	for province: Dictionary in provinces:
		var id: String = province.sim
		if not _centres.has(id) or province.tag == id:
			_centres[id] = Vector2(province.centre[0], province.centre[1])


func set_campaign_view(view: Dictionary) -> void:
	markers.clear()
	var projects: Dictionary = view.get("construction", {}).get("buildings", {})
	for province: Dictionary in view.get("provinces", []):
		var id: String = province.id
		if not _centres.has(id):
			continue
		var slot := 0
		for kind: String in COMPLETED_BUILDINGS:
			for level in int(province.get(kind, 0)):
				_add_marker(id, kind, slot, false)
				slot += 1
		for project: Dictionary in projects.get(id, []):
			_add_marker(id, str(project.get("b", project.get("k", ""))), slot, true)
			slot += 1
	queue_redraw()


func _add_marker(id: String, kind: String, slot: int, in_progress: bool) -> void:
	var centre: Vector2 = _centres[id]
	var offset := Vector2((slot % 5 - 2) * 7, 13 + floori(slot / 5.0) * 7)
	markers.append({"province": id, "kind": kind, "position": centre + offset, "in_progress": in_progress})


func _draw() -> void:
	for marker: Dictionary in markers:
		var position_on_map: Vector2 = marker.position
		var colour := IN_PROGRESS if marker.in_progress else FINISHED
		draw_rect(Rect2(position_on_map - Vector2(3, 3), Vector2(6, 6)), EDGE)
		draw_rect(Rect2(position_on_map - Vector2(2, 2), Vector2(4, 4)), colour)
