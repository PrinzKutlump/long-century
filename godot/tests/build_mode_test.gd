extends SceneTree

const BUILD_MODE = preload("res://ui/build_mode.gd")
var commands: Array[Dictionary] = []
var failures := 0
var month := 0


func _initialize() -> void:
	call_deferred("_run")


func _run() -> void:
	for target in [Vector2i(915, 412), Vector2i(640, 360)]:
		await _check_build_mode(target)
	print("Build mode: %d failures" % failures)
	quit(0 if failures == 0 else 1)


func _check_build_mode(target: Vector2i) -> void:
	commands.clear()
	var viewport := SubViewport.new()
	viewport.size = target
	root.add_child(viewport)
	var mode = BUILD_MODE.new()
	mode.set_anchors_and_offsets_preset(Control.PRESET_FULL_RECT)
	viewport.add_child(mode)
	mode.configure(_preview, _exec_command)
	mode.choose_project("school", "School")
	mode.toggle_province("foreign", "The province must be controlled.")
	_expect(mode._detail.text.contains("controlled"), "Refusal states the reason")
	mode.toggle_province("a")
	mode.toggle_province("b")
	mode.toggle_province("b")
	mode.toggle_province("b")
	mode.review_selection()
	_expect(commands.is_empty(), "Selection and review are read-only")
	await process_frame
	for child in mode.get_children():
		if child is Button and child.visible:
			_expect(child.size.y >= 44, "Button touch target meets the minimum")
			_expect(Rect2(Vector2.ZERO, Vector2(target)).encloses(child.get_rect()), "Button fits the viewport")
	month += 1
	mode.confirm_review()
	_expect(commands.is_empty(), "A stale review requires confirmation again")
	mode.confirm_review()
	mode.confirm_review()
	_expect(commands.size() == 2, "Confirm sends each reviewed order once")
	_expect(mode._detail.text == "Started 1, queued 1, skipped 0", "Result reports started and queued orders")
	mode.undo_queued()
	_expect(commands.size() == 3 and commands.back() == {"kind": "queueRemove", "id": 41},
		"Undo removes queued orders through ExecCommand")
	mode.undo_queued()
	_expect(commands.size() == 3, "Undo does not repeat removals")
	viewport.queue_free()


func _preview(project: String, provinces: Array[String]) -> Dictionary:
	return {
		"description": "Estimated total at today's prices",
		"month": month,
		"orders": [
			{"kind": "building", "province": provinces[0], "building": project},
			{"kind": "queue", "province": provinces[1], "building": project},
		],
	}


func _exec_command(order: Dictionary) -> Dictionary:
	commands.append(order)
	return {"ok": true, "queue_id": 41}


func _expect(condition: bool, message: String) -> void:
	if not condition:
		push_error(message)
		failures += 1
