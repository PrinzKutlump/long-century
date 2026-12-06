extends SceneTree


func _initialize() -> void:
	call_deferred("_run")


func _run() -> void:
	root.size = Vector2i(915, 412)
	var map = load("res://map/map.tscn").instantiate()
	root.add_child(map)
	if map.province_index.is_empty():
		quit(1)
		return
	for index in map.province_index.size():
		var centre: Array = map.province_index[index].centre
		var point := Vector2(centre[0] + 0.5, centre[1] + 0.5)
		var screen: Vector2 = map.map_rect.position + point * map.zoom
		if map.province_at_screen(screen) != index + 1:
			push_error("Missed province " + map.province_index[index].tag)
			quit(1)
			return
	if map.static_map_bytes > 80.25 * 1024 * 1024:
		push_error("Map exceeds the static memory budget")
		quit(1)
		return
	print("Selected %d province centres at 915×412, %d bytes estimated static map memory" %
		[map.province_index.size(), map.static_map_bytes])
	quit()
