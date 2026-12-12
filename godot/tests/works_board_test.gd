extends SceneTree

const BOARD = preload("res://ui/works_board.gd")
var _commands: Array[Dictionary] = []
var _failures := 0


func _initialize() -> void:
	call_deferred("_run")


func _run() -> void:
	for target in [Vector2i(915, 412), Vector2i(640, 360)]:
		for font_size in [16, 20]:
			await _check(target, font_size)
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
	viewport.queue_free()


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
