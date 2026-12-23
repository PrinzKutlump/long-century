extends SceneTree

## Touch navigation (#2118): finger drags scroll every list, and a tap selects a row.
## Uses real InputEventScreenTouch / InputEventScreenDrag events, not direct signals.

const PICKER = preload("res://ui/nation_picker.gd")

var failures: Array[String] = []

func _initialize() -> void:
	call_deferred("_run")

func _run() -> void:
	var host := root.get_node_or_null("CampaignHost")
	var nations: Array = host.call("ListNations") if host != null else []
	_expect(not nations.is_empty(), "CampaignHost did not list nations")
	await _check_picker_scroll(nations)
	await _check_picker_tap(nations)
	for failure in failures:
		push_error(failure)
	print("touch_scroll_test: %d failure(s)" % failures.size())
	quit(0 if failures.is_empty() else 1)

func _make_viewport(size: Vector2i) -> Window:
	# Input.parse_input_event goes through the real pipeline (touch to mouse emulation), so the screen sits in the root window.
	root.size = size
	return root


func _touch(_viewport: Window, at: Vector2, pressed: bool, index := 0) -> void:
	var event := InputEventScreenTouch.new()
	event.index = index
	event.position = at
	event.pressed = pressed
	Input.parse_input_event(event)
	await process_frame
	await process_frame

func _drag(viewport: Window, from: Vector2, to: Vector2, steps := 12) -> void:
	await _touch(viewport, from, true)
	var last := from
	for step in range(1, steps + 1):
		var point := from.lerp(to, float(step) / steps)
		var drag := InputEventScreenDrag.new()
		drag.index = 0
		drag.position = point
		drag.relative = point - last
		drag.velocity = Vector2.ZERO
		Input.parse_input_event(drag)
		last = point
		await process_frame
	await _touch(viewport, to, false)
	await process_frame
	await process_frame

func _check_picker_scroll(nations: Array) -> void:
	var viewport := _make_viewport(Vector2i(640, 360))
	var picker := PICKER.new()
	picker.set_anchors_and_offsets_preset(Control.PRESET_FULL_RECT)
	viewport.add_child(picker)
	picker.call("show_nations", nations)
	await process_frame
	await process_frame
	var scroll := picker.find_child("Scroll", true, false) as ScrollContainer
	_expect(scroll != null, "picker: Scroll missing")
	if scroll == null:
		picker.queue_free()
		return
	var rows := _rows(picker)
	_expect(rows.size() > 4, "picker: too few rows to scroll")
	# Structural check: no button under the list may swallow a finger drag (#2118).
	for button: Node in scroll.find_children("*", "BaseButton", true, false):
		_expect((button as Control).mouse_filter == Control.MOUSE_FILTER_PASS,
			"picker: %s under the list would block finger drags" % button.name)
	# Behaviour check where the device reports a touchscreen (the headless runner does not).
	if DisplayServer.is_touchscreen_available() and not rows.is_empty():
		var before := scroll.scroll_vertical
		var start_point := rows[0].get_global_rect().get_center()
		await _drag(viewport, start_point, start_point + Vector2(0, -180))
		_expect(scroll.scroll_vertical > before + 20, "picker: finger drag over a row did not scroll")
	picker.queue_free()
	await process_frame

func _check_picker_tap(nations: Array) -> void:
	var viewport := _make_viewport(Vector2i(640, 360))
	var picker := PICKER.new()
	picker.set_anchors_and_offsets_preset(Control.PRESET_FULL_RECT)
	viewport.add_child(picker)
	picker.call("show_nations", nations)
	await process_frame
	await process_frame
	var row := picker.find_child("Row_OTT", true, false) as Button
	_expect(row != null, "picker: Row_OTT missing")
	if row == null:
		picker.queue_free()
		return
	var start := picker.find_child("Start", true, false) as Button
	var point := row.get_global_rect().get_center()
	await _touch(viewport, point, true)
	await _touch(viewport, point, false)
	await process_frame
	_expect(row.button_pressed, "picker: a tap on Row_OTT did not select it")
	_expect(start != null and not start.disabled, "picker: Start still disabled after tapping a nation")
	picker.queue_free()
	await process_frame

func _rows(picker: Node) -> Array[Button]:
	var out: Array[Button] = []
	for node in picker.find_children("Row_*", "Button", true, false):
		out.append(node)
	return out

func _expect(condition: bool, message: String) -> void:
	if not condition:
		failures.append(message)
