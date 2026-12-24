extends SceneTree

## A real two-finger pinch must stay cheap: names are not placed again while the fingers move,
## and they come back, with the houses, once the zoom settles (B601).

const MAP = preload("res://map/map.tscn")

var _failures := 0


func _initialize() -> void:
	# A script error stops _run before it can quit; without this the run never ends (it stalled CI).
	create_timer(60.0).timeout.connect(func() -> void:
		push_error("timed out")
		quit(1))
	call_deferred("_run")


func _touch(index: int, position: Vector2, pressed: bool) -> void:
	var event := InputEventScreenTouch.new()
	event.index = index
	event.position = position
	event.pressed = pressed
	Input.parse_input_event(event)


func _drag(index: int, position: Vector2) -> void:
	var event := InputEventScreenDrag.new()
	event.index = index
	event.position = position
	Input.parse_input_event(event)


func _run() -> void:
	root.size = Vector2i(915, 412)
	var map = MAP.instantiate()
	map.set_campaign_view({"provinces": [{"id": "PAR", "factories": 2}]})
	root.add_child(map)
	map.set_buildings_shown(true)
	map._zoom_at(Vector2(457, 206), map.fit_scale * 8.0 / map.zoom)
	await create_timer(0.3).timeout
	var key: String = map.land._names_key
	var start: float = map.zoom
	_touch(0, Vector2(400, 206), true)
	_touch(1, Vector2(510, 206), true)
	var worst := 0.0
	for step in 30:
		var clock := Time.get_ticks_usec()
		_drag(0, Vector2(400 - step * 4, 206))
		_drag(1, Vector2(510 + step * 4, 206))
		Input.flush_buffered_events()
		worst = maxf(worst, (Time.get_ticks_usec() - clock) / 1000.0)
		await process_frame
	_expect(map.zoom > start * 1.5, "the pinch did not zoom in")
	_expect(map.land._names_key == key, "names were placed again during the pinch")
	_expect(not map.land.labels_on, "names should be hidden during the pinch")
	_touch(0, Vector2(280, 206), false)
	_touch(1, Vector2(630, 206), false)
	await create_timer(0.3).timeout
	_expect(map.land.labels_on and map.land._names_key != key, "names did not come back after the pinch")
	_expect(is_equal_approx(map.buildings._built_zoom, map.zoom), "houses were not tidied after the pinch")
	print("map_zoom_smooth_test: worst pinch step %.2f ms, %d failure(s)" % [worst, _failures])
	quit(mini(_failures, 1))


func _expect(ok: bool, message: String) -> void:
	if not ok:
		_failures += 1
		push_error(message)
