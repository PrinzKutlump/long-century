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
	root.add_child(map)
	if map.province_index.is_empty():
		quit(1)
		return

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
