extends SceneTree

const BUILD_MODE = preload("res://ui/build_mode.gd")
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
	for child in mode.get_children():
		if child is Button and child.visible:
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



func _exec_command(order: Dictionary) -> Dictionary:
	commands.append(order)
	return {"ok": true, "queue_id": 41}


func _expect(condition: bool, message: String) -> void:
	if not condition:
		push_error(message)
		failures += 1
