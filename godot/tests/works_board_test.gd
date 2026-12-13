extends SceneTree

const BOARD = preload("res://ui/works_board.gd")
const CAMPAIGN_FIXTURE := "res://tests/fixtures/campaign_view_seed7.json"
var _commands: Array[Dictionary] = []
var _failures := 0
var _province_requested := ""


func _initialize() -> void:
	call_deferred("_run")


func _run() -> void:
	for target in [Vector2i(915, 412), Vector2i(640, 360)]:
		for font_size in [16, 20]:
			await _check(target, font_size)
	_check_construction_view()
	_check_campaign_bridge()
	print("Works board: %d failures" % _failures)
	quit(0 if _failures == 0 else 1)


func _check(target: Vector2i, font_size: int) -> void:
	_commands.clear()
	var viewport := SubViewport.new()
	viewport.size = target
	root.add_child(viewport)
	var board = BOARD.new()
	board.set_anchors_and_offsets_preset(Control.PRESET_FULL_RECT)
	board.theme = preload("res://ui/theme.tres").duplicate()
	board.theme.default_font_size = font_size
	viewport.add_child(board)
	board.configure(_preview, _issue)
	var candidates: Array[Dictionary] = []
	for i in range(6):
		candidates.append(_candidate("school", "School", str(i), i < 5, i % 3))
	candidates.append(_candidate("rail", "Railway", "0", true, 0))
	board.set_candidates(candidates, 200)
	board.choose_building("school")
	board.select_eligible(2)
	_expect(board._basket.size() == 4, "Raise selects eligible provinces below the target")
	board.select_eligible()
	board.select_eligible()
	_expect(board._basket.size() == 5, "Select all adds every eligible school without duplicates")
	board.choose_building("rail")
	board.toggle_order(candidates.back())
	_expect(board._basket.size() == 6, "Switching projects preserves the mixed basket")
	board.review_orders()
	_expect(_commands.is_empty(), "Selecting and reviewing never issues orders")
	var labels := PackedStringArray()
	for row in board._rows.get_children():
		if row is Label:
			labels.append(row.text)
	_expect(labels.has("School") and labels.has("Railway"), "Review groups rows by construction kind")
	_expect(labels.has("timber: 12"), "Review sums materials across groups")
	_expect(labels.has("Estimated total at today's prices: £60.00"), "Review totals estimates")
	_expect(labels.has("This batch exceeds 25% of the treasury."), "Warning covers the whole batch")
	await process_frame
	_expect(board.size == Vector2(target), "Board fits its landscape viewport")
	for row in board._rows.get_children():
		if row is Button:
			_expect(row.size.y >= 44 and row.get_global_rect().end.x <= target.x, "Buttons fit horizontally and meet touch size")
	board.confirm_orders()
	board.confirm_orders()
	_expect(_commands.size() == 6, "One confirmation sends six reviewed commands once")
	_expect(board._status == "Started 5, queued 1, skipped 0", "Confirmation reports actual results")
	_expect(board._basket.is_empty(), "Confirmation clears the basket")
	_check_map_scenario(board)
	viewport.queue_free()


func _check_map_scenario(board: Control) -> void:
	_province_requested = ""
	board.province_requested.connect(func(province: String): _province_requested = province)
	board.set_campaign_view(_queue_view())
	board.show_orders(true)
	var province_button := _find_button(board, "School in Zurich")
	_expect(province_button != null, "Orders view lists the queued province for the map")
	if province_button != null:
		province_button.pressed.emit()
	var expected := str(_queue_view()["provinces"][0]["id"])
	_expect(_province_requested == expected, "Province button sends the map request at this size")


func _check_construction_view() -> void:
	var view: Variant = JSON.parse_string(FileAccess.get_file_as_string(CAMPAIGN_FIXTURE))
	if not view is Dictionary or not view.get("construction") is Dictionary:
		_expect(false, "Campaign fixture includes construction")
		return
	var board = BOARD.new()
	root.add_child(board)
	board.configure(_preview, _issue)
	board.set_campaign_view(view)
	board.show_orders(true)
	_expect(_has_caption(board, "Nothing is being built."), "Player has no active projects in the fixture")
	_expect(_has_caption(board, "Nothing is waiting."), "Player queue is empty in the fixture")
	_expect(_has_caption(board, "Nothing finished in the last 12 months."), "Historical projects stay out of recent orders")

	# Use the fixture’s Paris project to exercise active orders independently of the empty player queue.
	for province: Dictionary in view["provinces"]:
		if province["id"] == "PAR":
			view["country"] = province["owner"]
			break
	board.set_campaign_view(view)
	var project := _find_button(board, "Power in Île-de-France & Picardy")
	_expect(project != null, "The Paris project comes from the frozen construction view")
	_expect(_has_caption(board, "Building · £2658.08 paid · 58%"), "Active project reports fixture paid amount and progress")
	board.province_requested.connect(func(province: String): _province_requested = province)
	if project != null:
		project.pressed.emit()
	_expect(_province_requested == "PAR", "Province button sends the map selection request")

	# Month 1200 has no queued or recent works; exercise those controls with deterministic additions.
	view["construction"]["queue"] = [{"id": 41, "b": "school", "p": "PAR"}, {"id": 42, "b": "hosp", "p": "PAR"}]
	view["nation"]["completedWorks"] = [{"t": 1199, "kind": "school", "province": "PAR", "paid": 80}]
	board.set_campaign_view(view)
	_expect(_has_caption(board, "Waiting, place 2 of 2 · £0.00 paid"), "Queued row shows its current place")
	_expect(_has_caption(board, "Finished · £80.00 paid"), "Recent completed project shows paid amount")
	_commands.clear()
	var move := _find_button(board, "Move up")
	var remove := _find_button(board, "Remove queued order")
	_expect(move != null and remove != null, "A modifiable queue offers reorder and remove controls")
	if move != null:
		move.pressed.emit()
	if remove != null:
		remove.pressed.emit()
	_expect(_commands == [
		{"kind": "queueMove", "id": 42, "direction": -1},
		{"kind": "queueRemove", "id": 41},
	], "Queue actions route through the command issuer")
	board.queue_free()


func _check_campaign_bridge() -> void:
	var view: Variant = JSON.parse_string(FileAccess.get_file_as_string(CAMPAIGN_FIXTURE))
	if not (view is Dictionary):
		_expect(false, "Campaign fixture could not be read")
		return
	var bridge := Bridge.new(view)
	var board = BOARD.new()
	root.add_child(board)
	board.configure_bridge(bridge)
	board.set_campaign_view(view)
	var candidates: Array[Dictionary] = [_candidate("school", "School", "ZUR", true, 0)]
	board.set_candidates(candidates, 100)
	board.choose_building("school")
	board.toggle_order(candidates[0])
	board.review_orders()
	board.confirm_orders()
	_expect(bridge.commands == [{"kind": "building", "province": "ZUR", "building": "school"}],
		"Confirmation sends the order through the campaign bridge")
	_expect(board._construction["queue"].size() == 1, "Confirmation applies the view returned by the bridge")
	_expect(board._status == "Started 1, queued 0, skipped 0", "Bridge result is reported")
	board.show_orders(true)
	_expect(_find_button(board, "Move down") == null, "A single queued order cannot move down")
	var remove := _find_button(board, "Remove queued order")
	_expect(remove != null, "Queue controls come from the bridge view")
	if remove != null:
		remove.pressed.emit()
	_expect(bridge.commands.back() == {"kind": "queueRemove", "id": 1},
		"Queue remove runs through the campaign bridge")
	_expect(board._construction["queue"].is_empty(), "Queue remove applies the returned view")
	board.queue_free()


func _queue_view() -> Dictionary:
	return {
		"country": "SWI", "month": 1200, "treasury": 100.0,
		"construction": {"queue": [{"id": 1, "b": "school", "p": "ZUR"}], "buildings": {}, "ledger": {}},
		"nation": {"completedWorks": []},
		"provinces": [{"id": "ZUR", "name": "Zurich", "owner": "SWI"}],
	}


class Bridge:
	var view: Dictionary
	var commands: Array[Dictionary] = []

	func _init(initial: Dictionary) -> void:
		view = initial.duplicate(true)

	func preview(basket: Array[Dictionary]) -> Array:
		var rows := []
		for order in basket:
			rows.append({
				"name": "School", "province_name": order["province"], "status": "Starts now",
				"command": {"kind": "building", "province": order["province"], "building": order["building"]},
				"materials": {"timber": 2}, "estimate": 10,
			})
		return rows

	func apply(command: Dictionary) -> Dictionary:
		commands.append(command)
		if command["kind"] == "queueRemove":
			view["construction"]["queue"] = []
		else:
			view["construction"]["queue"] = [{"id": 1, "b": "school", "p": "ZUR"}]
		return {"ok": true, "view": view}


func _find_button(board: Control, caption: String) -> Button:
	for row in board._rows.get_children():
		if row is Button and row.text == caption:
			return row
	return null


func _has_caption(board: Control, caption: String) -> bool:
	for row in board._rows.get_children():
		if row is Label and row.text == caption:
			return true
	return false


func _candidate(kind: String, title: String, province: String, eligible: bool, level: int) -> Dictionary:
	return {"building": kind, "name": title, "province": province, "province_name": "Province " + province,
		"eligible": eligible, "level": level}


func _preview(basket: Array[Dictionary]) -> Array:
	var result := []
	for order in basket:
		var railway: bool = order["building"] == "rail"
		var kind := "rail" if railway else "building"
		if not railway and order["province"] == "4":
			kind = "queue"
		result.append({
			"name": "Railway" if railway else "School",
			"province_name": "Province " + order["province"],
			"status": "Joins queue" if kind == "queue" else "Starts now",
			"command": {"kind": kind, "province": order["province"], "building": order["building"]},
			"materials": {"timber": 2},
			"estimate": 10,
		})
	return result


func _issue(command: Dictionary) -> Dictionary:
	_commands.append(command)
	return {"ok": true}


func _expect(condition: bool, description: String) -> void:
	if not condition:
		push_error(description)
		_failures += 1
