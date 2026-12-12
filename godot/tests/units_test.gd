extends SceneTree

const MAP = preload("res://map/map.tscn")
const ANSWER_KEY := "res://tests/fixtures/campaign_view_seed7.json"
const FRAME_COUNT := 120


func _initialize() -> void:
	call_deferred("_run")


func _run() -> void:
	var args := OS.get_cmdline_user_args()
	var view = JSON.parse_string(FileAccess.get_file_as_string(ANSWER_KEY if args.is_empty() else args[0]))
	if not view is Dictionary or not view.has("units") or view.units.is_empty():
		push_error("Missing CampaignView fixture")
		quit(1)
		return

	root.size = Vector2i(915, 412)
	var map := MAP.instantiate()
	map.set_campaign_view(view)
	root.add_child(map)
	var pieces: Array[Dictionary] = map.units._pieces
	if pieces.size() != view.units.size():
		push_error("Expected %d pieces, found %d" % [view.units.size(), pieces.size()])
		quit(1)
		return
	var fleets := 0
	for index in pieces.size():
		var piece: Dictionary = pieces[index]
		var unit: Dictionary = view.units[index]
		var province: int = map.picker.province_at(piece.anchor)
		if piece.id != unit.id or piece.naval != unit.naval:
			push_error("Wrong map piece for " + unit.id)
			quit(1)
			return
		if unit.naval:
			fleets += 1
			if not Rect2i(Vector2i.ZERO, map.picker.size).has_point(piece.anchor) or province != 0:
				push_error("Fleet %s is outside the sea" % unit.id)
				quit(1)
				return
		elif province == 0 or map.province_index[province - 1].sim != unit.loc:
			push_error("Army %s is outside its province" % unit.id)
			quit(1)
			return

	print("Verified %d army and %d fleet pieces at month %d." % [pieces.size() - fleets, fleets, view.month])
	if args.size() > 0:
		await _benchmark(map)
	map.set_campaign_view({})
	if not map.units._pieces.is_empty():
		push_error("Unit pieces remained after clearing the view")
		quit(1)
		return
	quit()


func _benchmark(map: Node2D) -> void:
	Engine.max_fps = 0
	if DisplayServer.get_name() != "headless":
		DisplayServer.window_set_vsync_mode(DisplayServer.VSYNC_DISABLED)
	for index in 20:
		await process_frame
	var start := Time.get_ticks_usec()
	for index in FRAME_COUNT:
		map._zoom_at(Vector2(457, 206), 1.005 if index < FRAME_COUNT / 2.0 else 1.0 / 1.005)
		await process_frame
	print("%s: %.2f ms/frame at 915×412 while zooming with all pieces (%d frames)." %
		[DisplayServer.get_name(), (Time.get_ticks_usec() - start) / (1000.0 * FRAME_COUNT), FRAME_COUNT])
