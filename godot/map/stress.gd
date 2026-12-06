extends SceneTree
# Throwaway: memory, load time and screenshots for the stress test.
func _initialize(): call_deferred("_run")
func _run():
	root.size = Vector2i(915, 412)
	var t := Time.get_ticks_msec()
	var map = load("res://map/map.tscn").instantiate()
	root.add_child(map)
	await process_frame
	print("Load %d ms, provinces %d, static RAM %.1f MB, video RAM %.1f MB" % [Time.get_ticks_msec() - t, map.province_index.size(), OS.get_static_memory_usage() / 1e6, Performance.get_monitor(Performance.RENDER_VIDEO_MEM_USED) / 1e6])
	var out := OS.get_environment("SHOTS")
	var views := [[Vector2(2048, 1058), 1.0, "world"], [Vector2(2150, 560), 4.0, "europe"], [Vector2(2300, 650), 12.0, "aegean"]]
	for v in views:
		map._fit()
		map._zoom_at(Vector2(457, 206), v[1])
		map.map_rect.position = Vector2(457, 206) - v[0] * map.zoom
		for i in 4: await process_frame
		root.get_texture().get_image().save_png(out + "/" + v[2] + ".png")
	quit()
