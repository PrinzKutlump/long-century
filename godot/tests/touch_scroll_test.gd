extends SceneTree

## Touch navigation (#2118): finger drags scroll every list, and a tap selects a row.
## Uses real InputEventScreenTouch / InputEventScreenDrag events, not direct signals.

const SCROLL_SLIDER = preload("res://ui/scroll_slider.gd")
const WORKS = preload("res://ui/works_board.gd")
const TITLE = preload("res://ui/title.tscn")

var failures: Array[String] = []

func _initialize() -> void:
	call_deferred("_run")

func _run() -> void:
	# The base DisplayServer reports a touchscreen when touch is emulated, which turns on ScrollContainer finger drag.
	Input.set_emulate_touch_from_mouse(true)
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
	title.queue_free()
	await process_frame

func _expect(condition: bool, message: String) -> void:
	if not condition:
		failures.append(message)
