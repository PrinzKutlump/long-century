extends SceneTree

## UI2 (#2144): the Night atlas parts in the real campaign, worked by real finger events at 915x412
## and 640x360: rail, chip, tabs, slider drag and swipe, + button, close, scroll, a month passing
## under a held slider, taps on the panel not reaching the map, and a blocked button saying why.

const SHELL = preload("res://ui/shell.tscn")
var _failures: Array[String] = []
var _shell: Control
var _host: Node
var _context := ""


func _initialize() -> void:
	call_deferred("_run")


func _run() -> void:
	create_timer(120.0).timeout.connect(func(): quit(1))
	_host = root.get_node_or_null("CampaignHost")
	if _host == null:
		push_error("campaign host was not started")
		quit(1)
		return
	Input.set_emulate_touch_from_mouse(true)
	for size: Vector2i in [Vector2i(915, 412), Vector2i(640, 360)]:
		await _check(size)
	for failure in _failures:
		push_error(failure)
	print("ui_kit_test: %d failure(s)" % _failures.size())
	quit(0 if _failures.is_empty() else 1)


func _check(size: Vector2i) -> void:
	_context = str(size) + ": "
	root.size = size
	root.content_scale_mode = Window.CONTENT_SCALE_MODE_DISABLED
	_host.call("StartNewGame", 7, "OTT")
	_shell = SHELL.instantiate()
	root.add_child(_shell)
	_shell.set_process(false)
	await _frames(6)
	_shell.set_campaign_view(_host.call("GetCampaignView"))
	await _frames(6)
	var sheet := _shell.get_node("Sheet") as Control
	var screen := Rect2(Vector2.ZERO, Vector2(size))
	for path in ["Rail/Nation", "Rail/Economy", "Rail/Army", "Rail/World", "Rail/Reform", "TopStrip",
			"TopRight/Menu"]:
		var control := _shell.get_node(path) as Control
		_expect(screen.encloses(control.get_global_rect()), "%s is on screen %s" % [path, control.get_global_rect()])
		_expect(control.size.x >= 48 and control.size.y >= 48, path + " is at least 48")

	await _tap(_shell.get_node("TopStrip"))
	_expect(sheet.visible, "tapping the nation chip opens the panel")
	await _tap(sheet.get_node("Body/Header/Close"))
	_expect(not sheet.visible, "the close button shuts the panel")
	await _tap(_shell.get_node("Rail/Nation"))
	_expect(sheet.visible and (_shell.get_node("Rail/Nation") as Button).button_pressed, "Nation opens and is lit")
	_expect(screen.encloses(sheet.get_global_rect()), "panel is on screen %s" % sheet.get_global_rect())
	_expect(sheet.get_global_rect().position.x >= size.x * 0.55 - 1.0, "55% of the screen stays map")

	await _tap(sheet.find_child("Spending", true, false))
	var slider := sheet.find_child("Spending_eduSlider", true, false) as HSlider
	_expect(slider != null, "the Spending tab has the schools slider")
	if slider == null:
		_shell.free()
		return
	var scroll := sheet.get_node("Body/Scroll") as ScrollContainer
	var before := _education()
	var rect := slider.get_global_rect()
	var knob := Vector2(rect.position.x + rect.size.x * before / 100.0, rect.get_center().y)

	# A swipe up that starts on the slider scrolls the panel and leaves the figure alone.
	await _drag(knob, knob + Vector2(2, -90))
	_expect(scroll.scroll_vertical > 0, "a swipe on the slider scrolls the panel")
	_expect(_education() == before, "a swipe leaves the slider value alone")
	scroll.scroll_vertical = 0
	await _frames(3)

	# Holding the slider through a month: the same slider stays, and the order goes on release.
	rect = slider.get_global_rect()
	var from := Vector2(rect.position.x + rect.size.x * 0.6, rect.get_center().y)
	var to := Vector2(rect.position.x + rect.size.x * 0.25, rect.get_center().y)
	_touch(from, true)
	await _frames(2)
	_move(from, to)
	await _frames(2)
	_host.call("ClockResume")
	_shell.call("clock_step_now", 100.0)
	_host.call("ClockPause")
	await _frames(3)
	_expect(is_instance_valid(slider) and slider == sheet.find_child("Spending_eduSlider", true, false),
		"a month passing keeps the slider under the finger")
	_expect(_education() == before, "no order goes out while the slider is held")
	_touch(to, false)
	await _frames(6)
	var dragged := _education()
	_expect(dragged < 40 and dragged > 10, "dragging sets the figure, got %d" % dragged)

	await _tap(sheet.find_child("Spending_eduPlus", true, false), Vector2(5, 3))
	_expect(_education() == dragged + 1, "+ adds one, even with a small wobble of the finger")
	await _tap(sheet.find_child("Spending_eduMinus", true, false))
	_expect(_education() == dragged, "− takes one off")

	var middle := scroll.get_global_rect().get_center()
	await _drag(middle + Vector2(0, 60), middle - Vector2(0, 80))
	_expect(scroll.scroll_vertical > 0, "a swipe scrolls the panel")
	_expect((_shell.get("_province_id") as String).is_empty(), "touches on the panel do not reach the map")

	await _tap(_shell.get_node("Rail/Economy"))
	await _tap(sheet.find_child("Tab_eco", true, false))
	_expect((sheet.find_child("Tab_eco", true, false) as Button).button_pressed, "the Markets tab opens")
	await _tap(_shell.get_node("Rail/Economy"))
	_expect(not sheet.visible, "the lit rail button closes the panel")

	# A new letter counts only when it mentions our nation, on the Menu button until the News page is opened.
	_shell.get("_unread").count_in(_host.call("GetCampaignView"), true)
	var view: Dictionary = _host.call("GetCampaignView")
	var nation_name := str(view.get("name", ""))
	view["reports"] = (view.get("reports", []) as Array) + [
		{"month": 9999, "text": "A letter about %s." % nation_name},
		{"month": 9999, "text": "A letter."},
	]
	_shell.set_campaign_view(view)
	await _frames(3)
	var badge := _shell.get_node("TopRight/Menu/Unread") as Label
	_expect(badge.visible and badge.text == "1", "the Menu button counts only a new letter about us")
	await _tap(_shell.get_node("TopRight/Menu"))
	_expect(badge.visible and badge.text == "1", "opening the Menu leaves the new letter count")
	await _tap(_menu_entry(sheet, "News"))
	var page: Control = _shell.get("_campaign_page")
	_expect(page != null and page.name == "NewsPage", "the Menu opens the News page")
	_expect(not badge.visible, "opening the News page clears the count")
	await _tap(sheet.get_node("Body/Header/Close"))

	_shell.call("_open_sample")
	await _frames(6)
	var sample: Control = _shell.get("_sample")
	await _tap(sample.find_child("Blocked", true, false))
	var reason := root.get_node("TouchScroll").find_child("Reason", true, false) as Control
	_expect(reason != null and reason.visible, "a blocked button says why on tap")
	await _tap(sample.find_child("Main", true, false))
	_expect((sample.get("_said") as Label).text == "Main button pressed", "the main button answers a tap")
	await _tap(sample.find_child("SampleClose", true, false))
	_expect(not sample.visible, "the sample page closes")
	_shell.free()


func _menu_entry(sheet: Control, part: String) -> Button:
	for button: Button in sheet.get_node("Body/Scroll/SheetHost").find_children("*", "Button", true, false):
		if button.text.contains(part):
			return button
	return null


func _education() -> int:
	var view: Dictionary = _host.call("GetCampaignView")
	return roundi(float(view["nation"]["sp"]["edu"]) * 100.0)


func _frames(count: int) -> void:
	for _index in count:
		await process_frame


func _touch(at: Vector2, pressed: bool) -> void:
	var event: InputEventScreenTouch = InputEventScreenTouch.new()
	event.position = at
	event.pressed = pressed
	Input.parse_input_event(event)


func _move(from: Vector2, to: Vector2) -> void:
	for step in range(1, 7):
		var event := InputEventScreenDrag.new()
		event.position = from.lerp(to, step / 6.0)
		event.relative = (to - from) / 6.0
		Input.parse_input_event(event)


func _drag(from: Vector2, to: Vector2) -> void:
	_touch(from, true)
	await _frames(2)
	_move(from, to)
	await _frames(2)
	_touch(to, false)
	await _settle()


## The panel slides in over 0.16 s.
func _settle() -> void:
	await create_timer(0.3).timeout
	await _frames(3)


func _tap(control: Control, wobble := Vector2.ZERO) -> void:
	_expect(control != null and control.is_visible_in_tree(), "control to tap is on screen")
	if control == null:
		return
	var at := control.get_global_rect().get_center()
	_touch(at, true)
	await _frames(2)
	if wobble != Vector2.ZERO:
		_move(at, at + wobble)
		await _frames(1)
	_touch(at + wobble, false)
	await _settle()


func _expect(condition: bool, message: String) -> void:
	if not condition:
		_failures.append(_context + message)
