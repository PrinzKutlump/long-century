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
	for index in map.province_index.size():
		# Owner 0 is the ocean colour; every land province needs a nation or the unowned slot (#788).
		if map.province_index[index].owner == 0:
			push_error("Land province %s uses the ocean colour" % map.province_index[index].tag)
			quit(1)
			return
	if map.static_map_bytes > 80.25 * 1024 * 1024:
		push_error("Map exceeds the static memory budget")
		quit(1)
		return
	if not _keeps_view_on_resize(map):
		quit(1)
		return
	print("Selected %d province centres at 915×412, %d bytes estimated static map memory" %
		[map.province_index.size(), map.static_map_bytes])
	quit()


# GD3a: a window size change (Android system bars) must not reset the player's zoom.
func _keeps_view_on_resize(map) -> bool:
	map._zoom_at(Vector2(457, 206), 4.0)
	var zoom_before: float = map.zoom
	var centre_before: Vector2 = (map.get_viewport_rect().size * 0.5 - map.map_rect.position) / map.zoom
	root.size = Vector2i(915, 380)
	map._on_resize()
	var centre_after: Vector2 = (map.get_viewport_rect().size * 0.5 - map.map_rect.position) / map.zoom
	root.size = Vector2i(915, 412)
	map._on_resize()
	if absf(map.zoom - zoom_before) > 0.0001 or centre_after.distance_to(centre_before) > 1.0:
		push_error("Resize reset the view: zoom %.3f to %.3f" % [zoom_before, map.zoom])
		return false
	return true
