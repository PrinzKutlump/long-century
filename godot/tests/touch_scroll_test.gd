extends SceneTree

## Touch navigation (#2118): finger drags scroll every list, and a tap selects a row.
## Uses real InputEventScreenTouch / InputEventScreenDrag events, not direct signals.

const PICKER = preload("res://ui/nation_picker.gd")
const SCROLL_SLIDER = preload("res://ui/scroll_slider.gd")
const WORKS = preload("res://ui/works_board.gd")
const TITLE = preload("res://ui/title.tscn")

var failures: Array[String] = []

func _initialize() -> void:
	call_deferred("_run")

func _run() -> void:
	# The base DisplayServer reports a touchscreen when touch is emulated, which turns on ScrollContainer finger drag.
	Input.set_emulate_touch_from_mouse(true)
	TranslationServer.add_translation(preload("res://ui/strings.en.translation"))
	var host := root.get_node_or_null("CampaignHost")
	var nations: Array = host.call("ListNations") if host != null else []
	_expect(not nations.is_empty(), "CampaignHost did not list nations")
	await _check_picker_scroll(nations)
	await _check_picker_tap(nations)
	await _check_slider()
	await _check_disabled_reason()
	await _check_nested_list()
	await _check_back_on_title()
	for failure in failures:
		push_error(failure)
	print("touch_scroll_test: %d failure(s)" % failures.size())
	quit(0 if failures.is_empty() else 1)

# Input events arrive in window pixels, so the window keeps the project's base size (no stretch).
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
	var viewport := _make_viewport(Vector2i(915, 412))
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
	_expect(DisplayServer.is_touchscreen_available(), "test setup: no touchscreen reported")
	if not rows.is_empty():
		var before := scroll.scroll_vertical
		var start_point := rows[0].get_global_rect().get_center()
		var chosen := rows.filter(func(row: Button) -> bool: return row.button_pressed)
		await _drag(viewport, start_point, start_point + Vector2(0, -180))
		_expect(scroll.scroll_vertical > before + 20, "picker: finger drag over a row did not scroll (%d -> %d)" % [before, scroll.scroll_vertical])
		_expect(rows.filter(func(row: Button) -> bool: return row.button_pressed) == chosen, "picker: the swipe changed the selection")
	picker.queue_free()
	await process_frame

func _check_picker_tap(nations: Array) -> void:
	var viewport := _make_viewport(Vector2i(915, 412))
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

## A scroll with one screen of content holding the control under test.
func _list_with(control: Control) -> ScrollContainer:
	root.size = Vector2i(915, 412)
	var scroll := ScrollContainer.new()
	scroll.size = Vector2(400, 300)
	var column := VBoxContainer.new()
	column.size_flags_horizontal = Control.SIZE_EXPAND_FILL
	scroll.add_child(column)
	var above := Control.new()
	above.custom_minimum_size.y = 180 # room to drag up without leaving the screen
	column.add_child(above)
	column.add_child(control)
	for i in 20:
		var filler := Label.new()
		filler.text = "line %d" % i
		filler.custom_minimum_size.y = 40
		column.add_child(filler)
	root.add_child(scroll)
	await process_frame
	await process_frame
	return scroll

func _check_slider() -> void:
	var slider: HSlider = SCROLL_SLIDER.new()
	slider.max_value = 100
	slider.value = 10
	slider.custom_minimum_size = Vector2(300, 44)
	var scroll := await _list_with(slider)
	var start := slider.get_global_rect().get_center() + Vector2(0, 0)
	await _drag(root, start, start + Vector2(0, -150))
	_expect(slider.value == 10 and scroll.scroll_vertical > 20,
		"slider: an up swipe must scroll and keep the value (value %s, scroll %d)" % [slider.value, scroll.scroll_vertical])
	scroll.scroll_vertical = 0
	await process_frame
	start = slider.get_global_rect().get_center()
	await _drag(root, start, start + Vector2(100, 0))
	_expect(slider.value > 60 and scroll.scroll_vertical == 0, "slider: a sideways drag must set the value (%s)" % slider.value)
	scroll.queue_free()
	await process_frame

func _check_disabled_reason() -> void:
	var button := Button.new()
	button.text = "Order"
	button.disabled = true
	button.tooltip_text = "Not enough money."
	button.custom_minimum_size.y = 44
	var scroll := await _list_with(button)
	var point := button.get_global_rect().get_center()
	await _touch(root, point, true)
	await _touch(root, point, false)
	var shown := root.get_node("TouchScroll").find_children("*", "Label", true, false)
	_expect(not shown.is_empty() and (shown[0] as Label).text == "Not enough money.",
		"disabled button: a tap must show why it is greyed out")
	scroll.queue_free()
	await process_frame

func _check_nested_list() -> void:
	var board: ScrollContainer = WORKS.new()
	var scroll := await _list_with(board)
	_expect(board.size.y > 44, "works list: has no height inside the sheet (%d)" % board.size.y)
	scroll.queue_free()
	await process_frame

func _check_back_on_title() -> void:
	root.size = Vector2i(915, 412)
	var title: Control = TITLE.instantiate()
	root.add_child(title)
	await process_frame
	_expect(not quit_on_go_back, "title: Android back must not quit by itself")
	title.call("_open_settings")
	await process_frame
	title.notification(Node.NOTIFICATION_WM_GO_BACK_REQUEST)
	await process_frame
	_expect(title.get("_settings") == null, "title: back did not close settings")
	title.call("_start_game")
	await process_frame
	title.notification(Node.NOTIFICATION_WM_GO_BACK_REQUEST)
	await process_frame
	_expect(title.get("_picker") == null, "title: back did not close the nation picker")
	title.queue_free()
	await process_frame

func _rows(picker: Node) -> Array[Button]:
	var out: Array[Button] = []
	for node in picker.find_children("Row_*", "Button", true, false):
		out.append(node)
	return out

func _expect(condition: bool, message: String) -> void:
	if not condition:
		failures.append(message)
