extends SceneTree

const MAP = preload("res://map/map.tscn")
const ANSWER_KEY := "res://tests/fixtures/campaign_view_seed7.json"
const VECTOR := "res://map/generated/vector.json"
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
	var empty_rings := _empty_rings()
	var map := MAP.instantiate()
	map.set_campaign_view(view)
	root.add_child(map)
	if not _verify_pieces(map, view.units, int(view.get("month", 0)), empty_rings):
		quit(1)
		return
	if not _check_added_fleets(map, view, empty_rings):
		quit(1)
		return
	if args.size() > 0:
		await _benchmark(map)
	if not _follows_next_month(map, view):
		quit(1)
		return
	map.set_campaign_view({})
	if not map.units._pieces.is_empty():
		push_error("Unit pieces remained after clearing the view")
		quit(1)
		return
	quit()


# Every army and fleet in the view has a piece, and it sits on the right land or sea tile.
func _verify_pieces(map: Node2D, units: Array, month: int, empty_rings: Array[PackedVector2Array]) -> bool:
	var pieces: Array[Dictionary] = map.units._pieces
	if pieces.size() != units.size():
		push_error("Expected %d pieces, found %d" % [units.size(), pieces.size()])
		return false
	var fleets := 0
	for index in pieces.size():
		var piece: Dictionary = pieces[index]
		var unit: Dictionary = units[index]
		var province: int = map.picker.province_at(piece.anchor)
		if piece.id != unit.id or piece.naval != unit.naval:
			push_error("Wrong map piece for " + unit.id)
			return false
		if unit.naval:
			fleets += 1
			if not Rect2i(Vector2i.ZERO, map.picker.size).has_point(piece.anchor) or province != 0:
				push_error("Fleet %s is outside the sea" % unit.id)
				return false
			if not _outside_empty(piece.anchor, empty_rings):
				push_error("Fleet %s anchored inside empty land at %s" % [unit.id, piece.anchor])
				return false
		elif province == 0 or map.province_index[province - 1].sim != unit.loc:
			push_error("Army %s is outside its province" % unit.id)
			return false
	print("Verified %d army and %d fleet pieces at month %d." % [pieces.size() - fleets, fleets, month])
	return true


func _empty_rings() -> Array[PackedVector2Array]:
	var vector = JSON.parse_string(FileAccess.get_file_as_string(VECTOR))
	var rings: Array[PackedVector2Array] = []
	if not vector is Dictionary:
		return rings
	for flat: Array in vector.get("empty", []):
		var ring := PackedVector2Array()
		for index in range(0, flat.size(), 2):
			ring.append(Vector2(float(flat[index]), float(flat[index + 1])))
		rings.append(ring)
	return rings


func _outside_empty(anchor: Vector2i, empty_rings: Array[PackedVector2Array]) -> bool:
	for ring in empty_rings:
		if Geometry2D.is_point_in_polygon(Vector2(anchor), ring):
			return false
	return true


# Added fleets whose port centres fall in empty land must find open water, not sit on the desert.
func _check_added_fleets(map: Node2D, view: Dictionary, empty_rings: Array[PackedVector2Array]) -> bool:
	var extra: Dictionary = view.duplicate(true)
	var template: Dictionary = {}
	for unit: Dictionary in extra.get("units", []):
		if unit.get("naval", false):
			template = unit
			break
	if template.is_empty():
		push_error("Fixture has no fleet to copy for added fleet checks")
		return false
	for entry in [["test-MOR", "MOR"], ["test-ASW", "ASW"]]:
		var fleet: Dictionary = template.duplicate(true)
		fleet["id"] = entry[0]
		fleet["loc"] = entry[1]
		fleet["naval"] = true
		fleet["count"] = 1
		(extra["units"] as Array).append(fleet)
	map.set_campaign_view(extra)
	if not _verify_pieces(map, extra.units, int(extra.get("month", 0)), empty_rings):
		return false
	map.set_campaign_view(view)
	print("Added fleets at MOR and ASW stayed outside empty land.")
	return true


# A live month may add, move and remove units. Units that kept their post keep their exact anchor,
# so the map does not shuffle every piece when the campaign advances by one month.
func _follows_next_month(map: Node2D, view: Dictionary) -> bool:
	var stable_index := -1
	for index in view.units.size():
		var unit: Dictionary = view.units[index]
		var piece: Dictionary = map.units._pieces[index]
		if not unit.naval and piece.anchor == map.units._centres.get(unit.loc, Vector2i(-1, -1)):
			stable_index = index
			break
	if stable_index < 0:
		push_error("No army sits on its province centre to test a stable anchor")
		return false
	var stable: Dictionary = map.units._pieces[stable_index]
	var next: Dictionary = view.duplicate(true)
	var new_unit: Dictionary = next.units[stable_index].duplicate(true)
	new_unit.id = "live-%s" % stable.id
	next.units.insert(stable_index, new_unit)
	var fleet_id := ""
	for index in next.units.size():
		if next.units[index].naval:
			fleet_id = next.units[index].id
			next.units.remove_at(index)
			break
	if fleet_id == "":
		push_error("Fixture has no fleet to remove for the live month")
		return false
	var moved: Dictionary = {}
	for unit: Dictionary in next.units:
		if not unit.naval and unit.id != stable.id and unit.id != new_unit.id:
			moved = unit
			break
	if moved.is_empty():
		push_error("Fixture has no second army to move for the live month")
		return false
	var target := ""
	for province: Dictionary in map.province_index:
		if province.sim != moved.loc:
			target = province.sim
			break
	moved.loc = target
	next.month = int(next.get("month", 0)) + 1
	map.set_campaign_view(next)

	var pieces: Array[Dictionary] = map.units._pieces
	if pieces.size() != next.units.size():
		push_error("Live month expected %d pieces, found %d" % [next.units.size(), pieces.size()])
		return false
	var by_id := {}
	for piece: Dictionary in pieces:
		by_id[piece.id] = piece
	if not by_id.has(stable.id):
		push_error("Stable army %s lost its piece" % stable.id)
		return false
	if by_id[stable.id].anchor != stable.anchor:
		push_error("Stable army %s moved from %s to %s between months" % [stable.id, stable.anchor, by_id[stable.id].anchor])
		return false
	if not by_id.has(new_unit.id):
		push_error("New army %s has no piece" % new_unit.id)
		return false
	var new_province: int = map.picker.province_at(by_id[new_unit.id].anchor)
	if new_province == 0 or map.province_index[new_province - 1].sim != new_unit.loc:
		push_error("New army %s is outside its province" % new_unit.id)
		return false
	var moved_province: int = map.picker.province_at(by_id[moved.id].anchor)
	if moved_province == 0 or map.province_index[moved_province - 1].sim != moved.loc:
		push_error("Moved army %s is outside its new province" % moved.id)
		return false
	if by_id.has(fleet_id):
		push_error("Removed fleet %s still has a piece" % fleet_id)
		return false
	print("Live month %d followed: %d pieces, %s held its anchor." % [next.month, pieces.size(), stable.id])
	return true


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
	print("%s: %.2f ms/frame at 915A-412 while zooming with all pieces (%d frames)." %
		[DisplayServer.get_name(), (Time.get_ticks_usec() - start) / (1000.0 * FRAME_COUNT), FRAME_COUNT])
