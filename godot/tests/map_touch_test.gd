extends SceneTree

## Real touch events on the map (#2127): a drag pans without selecting, and a tap on filled
## land (ground the 415 shapes miss) selects the province that owns it.

const MAP = preload("res://map/map.tscn")

var _failures: Array[String] = []
var _picked: Array[int] = []


func _initialize() -> void:
	call_deferred("_run")


func _touch(position: Vector2, pressed: bool) -> void:
	var event := InputEventScreenTouch.new()
	event.index = 0
	event.position = position
	event.pressed = pressed
	Input.parse_input_event(event)


func _run() -> void:
	root.size = Vector2i(915, 412)
	var map = MAP.instantiate()
	root.add_child(map)
	map.province_selected.connect(func(id: int) -> void: _picked.append(id))
	await process_frame
	var vector: Dictionary = JSON.parse_string(FileAccess.get_file_as_string("res://map/generated/vector.json"))
	var shape := 0
	var point := Vector2.ZERO
	for gap: Dictionary in vector.gaps:
		if map.sim_province_at(int(gap.i)) != "TRP":
			continue
		var ring := PackedVector2Array()
		for index in range(0, gap.r.size(), 2):
			ring.append(Vector2(gap.r[index], gap.r[index + 1]))
		var corners: PackedVector2Array = map.land.triangles_for(ring)
		for index in range(0, corners.size(), 3):
			var middle := (corners[index] + corners[index + 1] + corners[index + 2]) / 3.0
			if map.picker.province_at(Vector2i(middle)) == int(gap.i):
				shape = int(gap.i)
				point = middle
				break
		if shape != 0:
			break
	_expect(shape != 0, "no filled Libyan ground found")
	map._zoom_at(Vector2(457, 206), map.fit_scale * 5.0 / map.zoom)
	map.map_rect.position = Vector2(457, 206) - point * map.zoom
	await process_frame

	var before: Vector2 = map.map_rect.position
	_touch(Vector2(457, 206), true)
	var drag := InputEventScreenDrag.new()
	drag.index = 0
	drag.position = Vector2(517, 206)
	drag.relative = Vector2(60, 0)
	Input.parse_input_event(drag)
	_touch(Vector2(517, 206), false)
	await process_frame
	await process_frame
	_expect(map.map_rect.position.x > before.x + 30.0, "a drag did not pan the map")
	_expect(_picked.is_empty(), "a drag selected a province")

	map.map_rect.position = Vector2(457, 206) - point * map.zoom
	_touch(Vector2(457, 206), true)
	_touch(Vector2(457, 206), false)
	await process_frame
	await process_frame
	_expect(_picked == [shape], "a tap on filled ground picked %s, not %d" % [_picked, shape])

	# A second tap right after zooms in on the spot and does not select again.
	var zoom: float = map.zoom
	_touch(Vector2(459, 208), true)
	_touch(Vector2(459, 208), false)
	await process_frame
	await process_frame
	_expect(is_equal_approx(map.zoom, zoom * 2.0), "a double tap did not zoom in")
	_expect(_picked == [shape], "a double tap selected twice: %s" % [_picked])

	# A finger held still reports the province once, and lifting it is not also a tap.
	var held: Array = []
	map.province_held.connect(func(id: int) -> void: held.append(id))
	map.focus(point, map.zoom)
	await create_timer(0.4).timeout
	var picked := _picked.size()
	_touch(Vector2(457, 206), true)
	await create_timer(0.7).timeout
	_touch(Vector2(457, 206), false)
	await process_frame
	await process_frame
	_expect(held == [shape], "a long press reported %s, not %d" % [held, shape])
	_expect(_picked.size() == picked, "lifting after a long press also selected")

	map.set_campaign_view({"country": "OTT"})
	map.focus(Vector2(100, 100))
	map.focus_capital()
	var index: Dictionary = JSON.parse_string(FileAccess.get_file_as_string("res://map/generated/province_index.json"))
	var capital: Array = index.capitals.OTT
	var shown: Vector2 = map.map_rect.position + Vector2(capital[0], capital[1]) * map.zoom
	_expect(shown.distance_to(Vector2(457.5, 206)) < 1.0, "the capital was not centred: %s" % shown)
	print("map_touch_test: %d failure(s)" % _failures.size())
	quit(mini(_failures.size(), 1))


func _expect(ok: bool, message: String) -> void:
	if not ok:
		_failures.append(message)
		push_error(message)
