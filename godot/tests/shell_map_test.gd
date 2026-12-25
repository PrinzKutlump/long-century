extends SceneTree

## PLAY5c (#2085): tapping the live map opens the province sheet, sea closes it, Build here opens the build page.

const SHELL = preload("res://ui/shell.tscn")
const MAP = preload("res://map/map.tscn")
const ENGLISH = preload("res://ui/strings.en.translation")

var _failures: Array[String] = []

func _initialize() -> void:
	call_deferred("_run")

func _run() -> void:
	TranslationServer.add_translation(ENGLISH)
	var host := root.get_node_or_null("CampaignHost")
	if host == null:
		_fail("campaign host was not started")
		_finish()
		return
	host.call("StartNewGame", 7)
	var viewport := SubViewport.new()
	viewport.size = Vector2i(915, 412)
	root.add_child(viewport)
	var shell := SHELL.instantiate()
	shell.map_scene = MAP
	viewport.add_child(shell)
	shell.set_process(false)
	await process_frame
	await process_frame
	var view: Dictionary = host.call("GetCampaignView")
	shell.call("set_campaign_view", view)
	await process_frame
	var map: Node = shell.get("_map")
	if map == null:
		_fail("shell did not keep the map node")
		viewport.free()
		_finish()
		return
	_check_units(map)
	var land := _land_shape(map, view)
	if land.x == 0:
		_fail("no land shape maps to a province in the view")
	else:
		_check_tap_opens(shell, map, view, land)
		_check_sea_closes(shell, map)
		_check_build_here(shell, map, view, land)
	_check_economy_layers(shell, map)
	if land.x != 0:
		map.province_held.emit(land.x)
		_expect(shell.get_node("Sheet").visible and shell.get("_group") == "economy", "long press did not open Build")
		shell.call("set_sheet_open", false)
	viewport.free()
	_finish()

func _land_shape(map: Node, view: Dictionary) -> Vector2i:
	var known := {}
	for entry: Variant in view.get("provinces", []):
		if entry is Dictionary:
			known[str(entry.get("id", ""))] = true
	var index: Array = map.get("province_index")
	for shape in index.size():
		var sim := str(index[shape].sim)
		if sim != "" and known.has(sim):
			return Vector2i(shape + 1, 0)
	return Vector2i.ZERO

## Houses and rail lines show only while an Economy page is open (owner pick 7b).
func _check_economy_layers(shell: Node, map: Node) -> void:
	var buildings: Node = map.get("buildings")
	shell.call("open_campaign_page", "build")
	_expect(bool(buildings.get("shown")), "Economy page does not show buildings")
	shell.call("open_campaign_page", "nat")
	_expect(not bool(buildings.get("shown")), "buildings stay on another page")
	shell.call("open_campaign_page", "eco")
	shell.call("set_sheet_open", false)
	_expect(not bool(buildings.get("shown")), "buildings stay after the panel closes")

func _check_units(map: Node) -> void:
	var units: Node = map.get("units")
	var pieces: Array = units.get("_pieces")
	_expect(pieces.size() > 0, "units layer has no pieces after a live view")

func _check_tap_opens(shell: Node, map: Node, view: Dictionary, land: Vector2i) -> void:
	var sim := str(map.call("sim_province_at", land.x))
	_expect(sim != "", "land shape has no sim province")
	var name := ""
	for entry: Variant in view.get("provinces", []):
		if entry is Dictionary and str(entry.get("id", "")) == sim:
			name = str(entry.get("name", ""))
	map.province_selected.emit(land.x)
	var page: Control = shell.get("_province_page")
	_expect(page != null, "tap on land did not open the province sheet")
	if page == null:
		return
	_expect(shell.get_node("Sheet").visible, "sheet is not visible after a land tap")
	_expect((page.get_node("Name") as Label).text == name,
		"province sheet shows the wrong name: " + (page.get_node("Name") as Label).text)
	shell.call("set_campaign_view", view)
	_expect(shell.get("_province_page") != null, "province sheet closed on a month refresh")

func _check_sea_closes(shell: Node, map: Node) -> void:
	map.province_selected.emit(0)
	_expect(shell.get("_province_page") == null, "tap on sea did not close the province sheet")
	_expect(not shell.get_node("Sheet").visible, "sheet still visible after a sea tap")

func _check_build_here(shell: Node, map: Node, view: Dictionary, land: Vector2i) -> void:
	map.province_selected.emit(land.x)
	var page: Control = shell.get("_province_page")
	if page == null:
		_fail("could not reopen the province for Build here")
		return
	(page.get_node("BuildHere") as Button).pressed.emit()
	_expect(shell.get("_province_page") == null, "Build here left the province sheet open")
	_expect(shell.get("_campaign_page") != null, "Build here did not open the build page")

func _expect(condition: bool, message: String) -> void:
	if not condition:
		_fail(message)

func _fail(message: String) -> void:
	_failures.append(message)
	push_error(message)

func _finish() -> void:
	if _failures.is_empty():
		print("shell_map_test: all checks passed")
		quit(0)
	else:
		print("shell_map_test: %d failure(s)" % _failures.size())
		quit(1)
