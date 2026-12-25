extends SceneTree

const WARMUP = 60
const FRAMES = 240


func _initialize() -> void:
	call_deferred("_run")


func _touch(map: Node2D, id: int, point: Vector2, pressed: bool) -> void:
	var event := InputEventScreenTouch.new()
	event.index = id
	event.position = point
	event.pressed = pressed
	map._unhandled_input(event)


func _drag(map: Node2D, id: int, point: Vector2) -> void:
	var event := InputEventScreenDrag.new()
	event.index = id
	event.position = point
	map._unhandled_input(event)


func _run() -> void:
	root.size = Vector2i(915, 412)
	DisplayServer.window_set_vsync_mode(DisplayServer.VSYNC_DISABLED)
	var map = load("res://map/map.tscn").instantiate()
	var args := OS.get_cmdline_user_args()
	var view: Variant = {}
	if not args.is_empty():
		view = JSON.parse_string(FileAccess.get_file_as_string(args[0]))
		if not view is Dictionary:
			push_error("Could not read the building benchmark campaign view")
			quit(1)
			return
		# Isolate the building layer from the separate unit benchmark.
		view.erase("units")
		map.set_campaign_view(view)
	root.add_child(map)
	if map.province_index.is_empty():
		quit(1)
		return
	map.set_buildings_shown(true)  # the busiest case: the Economy page is open

	if not args.is_empty():
		var expected := 0
		for province: Dictionary in view.provinces:
			for kind: String in ["factories", "rail", "fort", "port"]:
				expected += int(province.get(kind, 0))
		var construction: Dictionary = view.construction
		for projects: Array in construction.buildings.values():
			expected += projects.size()
		for levels: Dictionary in construction.completedBuildings.values():
			for level: float in levels.values():
				expected += int(level)
		expected += construction.greatWorks.size()
		if expected != map.buildings.markers.size():
			push_error("Expected %d building markers but placed %d" % [expected, map.buildings.markers.size()])
			quit(1)
			return
		print("Placed all %d building markers" % expected)
	map._zoom_at(Vector2(457, 206), 2.0)
	_touch(map, 0, Vector2(350, 206), true)
	_touch(map, 1, Vector2(565, 206), true)
	var frames: Array[float] = []
	var previous := Time.get_ticks_usec()
	for index in WARMUP + FRAMES:
		var pan := sin(float(index) / 32.0) * 90.0
		var pinch := cos(float(index) / 23.0) * 65.0
		_drag(map, 0, Vector2(350 + pan - pinch, 206))
		_drag(map, 1, Vector2(565 + pan + pinch, 206))
		await process_frame
		var now := Time.get_ticks_usec()
		if index >= WARMUP:
			frames.append((now - previous) / 1000.0)
		previous = now
	_touch(map, 0, Vector2.ZERO, false)
	_touch(map, 1, Vector2.ZERO, false)
	var milliseconds: float = frames.reduce(func(sum, value): return sum + value, 0.0) / FRAMES
	frames.sort()
	# The 60 fps gate is for a phone GPU. CI runs Mesa's software renderer (llvmpipe), which is far
	# slower, so there the gate is 30 fps (owner decision, 7 Dec 2026). The A56 test keeps 60 fps.
	var adapter := RenderingServer.get_video_adapter_name()
	var software := adapter.to_lower().contains("llvmpipe") or adapter.to_lower().contains("software")
	var limit_ms := 1000.0 / (30.0 if software else 60.0)
	print("Pan and pinch at 915×412: %.2f FPS, %.2f ms mean, %.2f ms p95, %.2f ms worst (%d frames), adapter %s, limit %.1f ms" %
		[1000.0 / milliseconds, milliseconds, frames[227], frames[FRAMES - 1], FRAMES, adapter, limit_ms])
	quit(int(milliseconds > limit_ms))
