extends SceneTree

const BUILD_MODE = preload("res://ui/build_mode.gd")
const CAMPAIGN_FIXTURE := "res://tests/fixtures/campaign_view_seed7.json"
var commands: Array[Dictionary] = []
var failures := 0
var month := 0
var treasury := 400.0


func _initialize() -> void:
	call_deferred("_run")


func _run() -> void:
	for target in [Vector2i(915, 412), Vector2i(640, 360)]:
		for text_scale in [1.0, 1.25]:
			await _check_build_mode(target, text_scale)
	# Touch is sent to the root window, which headless keeps at 915x412; 640x360 has the fit check only.
	for text_scale in [1.0, 1.25]:
		await _check_review_touch(Vector2i(915, 412), text_scale)
	_check_fixture_materials()
	_check_live_view()
	print("Build mode: %d failures" % failures)
	quit(0 if failures == 0 else 1)


func _check_build_mode(target: Vector2i, text_scale: float) -> void:
	commands.clear()
	treasury = 400.0
	var viewport := SubViewport.new()
	viewport.size = target
	root.add_child(viewport)
	var mode = BUILD_MODE.new()
	mode.theme = preload("res://ui/theme.tres").duplicate()
	mode.theme.default_font_size = roundi(16 * text_scale)
	mode.set_anchors_and_offsets_preset(Control.PRESET_FULL_RECT)
	viewport.add_child(mode)
	mode.configure(_preview, _exec_command)
	mode.choose_project("school", "School")
	mode.toggle_province("foreign", "The province must be controlled.")
	_expect(mode._detail.text.contains("controlled"), "Refusal states the reason")
	for province in ["a", "b", "c", "d", "e"]:
		mode.toggle_province(province)
	mode.toggle_province("e")
	mode.toggle_province("e")
	mode.review_selection()
	_expect(mode._detail.text.begins_with("Estimated total at today's prices: £100.00"),
		"The total is an estimate at current prices")
	_expect(mode._detail.text.contains("timber: 10"), "Material quantities sum across five schools")
	_expect(not mode._detail.text.contains("exceeds 25%"), "Exactly one quarter does not warn")
	treasury = 399.0
	mode.review_selection()
	_expect(mode._detail.text.contains("exceeds 25%"), "The warning uses the whole batch")
	_expect(mode._detail.text.contains("final bill follows the market"), "The estimate explains price changes")
	_expect(commands.is_empty(), "Selection and review are read-only")
	await process_frame
	for child in _visible_buttons(mode):
		_expect(child.size.y >= 44, "Button touch target meets the minimum")
		_expect(Rect2(Vector2.ZERO, Vector2(target)).encloses(child.get_rect()), "Button %s at %s @ %s fits the viewport: %s" % [child.text, target, text_scale, child.get_rect()])
	month += 1
	mode.confirm_review()
	_expect(commands.is_empty(), "A stale review requires confirmation again")
	mode.confirm_review()
	mode.confirm_review()
	_expect(commands.size() == 5, "One confirmation sends five reviewed school orders")
	_expect(mode._detail.text == "Started 4, queued 1, skipped 0", "Result reports started and queued orders")
	mode.undo_queued()
	_expect(commands.size() == 6 and commands.back() == {"kind": "queueRemove", "id": 41},
		"Undo removes queued orders through ExecCommand")
	mode.undo_queued()
	_expect(commands.size() == 6, "Undo does not repeat removals")
	viewport.queue_free()


func _check_fixture_materials() -> void:
	var view: Variant = JSON.parse_string(FileAccess.get_file_as_string(CAMPAIGN_FIXTURE))
	if not view is Dictionary or not view.get("construction") is Dictionary:
		_expect(false, "Campaign fixture contains construction data")
		return
	var construction: Dictionary = view["construction"]
	_expect(construction["queue"].is_empty(), "Month 1200 fixture has no queued orders to undo")
	var mode = BUILD_MODE.new()
	root.add_child(mode)
	mode.configure(func(_project, provinces):
		var orders: Array[Dictionary] = []
		for province: String in provinces:
			# The project costs are the original quantities, while left is the undelivered balance.
			var project: Dictionary = construction["buildings"][province][0]
			var cost: Dictionary = project["cost"]
			var estimate := 0.0
			for good: String in cost:
				estimate += float(cost[good]) * float(view["world"]["price"][good])
			orders.append({"materials": cost, "estimate": estimate})
		return {"treasury": view["treasury"], "month": view["month"], "orders": orders}
	, Callable())
	mode.choose_project("fixture", "Construction")
	mode.toggle_province("PAR")
	mode.toggle_province("BUC")
	mode.review_selection()
	var review: String = mode._detail.text
	_expect(review.begins_with("Estimated total at today's prices: £6345.97"), "Fixture estimate uses current prices")
	for line in ["cement: 450.0", "furniture: 150.0", "machinery: 120.0", "paper: 150.0", "steel: 200.0"]:
		_expect(review.split("\n").has(line), "Fixture project materials include " + line)
	_expect(not mode._confirm_button.visible, "A fixture-only preview cannot dispatch commands")
	_expect(not mode._undo_button.visible, "An empty fixture queue has no undo action")
	mode.queue_free()


func _check_live_view() -> void:
	var view: Variant = JSON.parse_string(FileAccess.get_file_as_string(CAMPAIGN_FIXTURE))
	if not (view is Dictionary):
		_expect(false, "Live CampaignView fixture could not be read")
		return
	commands.clear()
	var mode = BUILD_MODE.new()
	root.add_child(mode)
	mode.configure(Callable(), _exec_command)
	mode.set_campaign_view(view)
	_expect(mode.rail_max() == 1, "Civ Switzerland has railway level 1 and no rail technology")
	var price: Dictionary = view["world"]["price"]
	var school := 150.0 * float(price["timber"]) + 60.0 * float(price["cement"]) + 80.0 * float(price["paper"])
	mode.choose_project("school", "School")
	mode.toggle_province("ZUR")
	mode.review_selection()
	_expect(mode._detail.text.begins_with("Estimated total at today's prices: £%.2f" % school),
		"Live school cost uses today's prices")
	_expect(commands.is_empty(), "A live review is read-only")
	mode.confirm_review()
	_expect(commands == [{"kind": "building", "province": "ZUR", "building": "school"}],
		"A live building order goes through ExecCommand")
	mode.choose_project("rail", "Railway")
	mode.toggle_province("ZUR")
	_expect(mode._detail.text.begins_with("Our technology allows railways up to level 1."),
		"Live rail data refuses the technology cap")
	_expect(commands.size() == 1, "A refused rail order sends nothing")
	mode.choose_project("school", "School")
	mode.toggle_province("PAR")
	_expect(mode._detail.text.begins_with("Only in provinces we hold."),
		"Construction data refuses a province we do not hold")
	var rows: Array = mode.construction_rows("PAR")
	_expect(rows.size() == 1 and rows[0]["b"] == "power", "Construction rows come from the live view")
	var summary: Dictionary = mode.works_summary()
	_expect(summary["ledger"] > 0 and summary["queued"] == 0, "Works summary reads the live construction ledger")
	mode.queue_free()


func _preview(project: String, provinces: Array[String]) -> Dictionary:
	var orders: Array[Dictionary] = []
	for province in provinces:
		var kind := "queue" if province == provinces.back() else "building"
		orders.append({
			"command": {"kind": kind, "province": province, "building": project},
			"estimate": 20.0,
			"materials": {"timber": 2},
		})
	return {"month": month, "treasury": treasury, "orders": orders}



## A real touch press and release, sent to the root window the way a finger reaches the game.
func _tap(at: Vector2) -> void:
	for down: bool in [true, false]:
		var touch := InputEventScreenTouch.new()
		touch.index = 0
		touch.pressed = down
		touch.position = at
		Input.parse_input_event(touch)


## A tap on Review orders must reach the button and show the estimate. The panel sits directly under
## the root window here, because input sent to a SubViewport does not reach its buttons headless.
func _check_review_touch(target: Vector2i, text_scale: float) -> void:
	commands.clear()
	treasury = 400.0
	var saved_size := root.size
	root.size = Vector2i(915, 412)
	var mode = BUILD_MODE.new()
	mode.theme = preload("res://ui/theme.tres").duplicate()
	mode.theme.default_font_size = roundi(16 * text_scale)
	mode.set_anchors_and_offsets_preset(Control.PRESET_FULL_RECT)
	root.add_child(mode)
	mode.configure(_preview, _exec_command)
	mode.choose_project("school", "School")
	mode.toggle_province("a")
	mode.toggle_province("b")
	await process_frame
	var review_button: Button = mode._review_button
	var context := "%s @ %s" % [target, text_scale]
	_expect(review_button.visible, "Review orders shows once provinces are selected: " + context)
	mode._detail.text = ""
	_tap(review_button.get_global_rect().get_center())
	await process_frame
	_expect(mode._detail.text.begins_with("Estimated total"), "A touch on Review orders shows the estimate: " + context)
	_expect(commands.is_empty(), "A touch on Review orders sends no order: " + context)
	mode.queue_free()
	await process_frame
	root.size = saved_size


## Buttons may sit in the flow containers, so every visible button below the panel counts.
func _visible_buttons(node: Node) -> Array[Button]:
	var found: Array[Button] = []
	for child in node.get_children():
		if child is Button and child.visible:
			found.append(child)
		found.append_array(_visible_buttons(child))
	return found


func _exec_command(order: Dictionary) -> Dictionary:
	commands.append(order)
	return {"ok": true, "queue_id": 41}


func _expect(condition: bool, message: String) -> void:
	if not condition:
		push_error(message)
		failures += 1
