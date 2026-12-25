extends SceneTree

## N16: a refused order shows a readable notice that lasts its full four seconds,
## stays clear of the next page and lets taps through to the buttons under it.

const SHELL = preload("res://ui/shell.tscn")
const REFUSED := {"kind": "government", "party": "XXX"}
const JITTER := Vector2(2, 4)

var _failures: Array[String] = []
var _host: Node
var _shell: Control
var _notice: Control
var _words: Label


func _initialize() -> void:
	create_timer(120.0).timeout.connect(func():
		push_error("Order notice test timed out")
		quit(1))
	call_deferred("_run")


func _run() -> void:
	_host = root.get_node_or_null("CampaignHost")
	if _host == null:
		push_error("campaign host was not started")
		quit(1)
		return
	Input.set_emulate_touch_from_mouse(true)
	_host.call("StartNewGame", 7, "OTT")
	root.size = Vector2i(915, 412)
	root.content_scale_mode = Window.CONTENT_SCALE_MODE_DISABLED
	_shell = SHELL.instantiate()
	_shell.map_scene = null
	root.add_child(_shell)
	_shell.set_process(false)
	await _frames(4)
	_shell.set_campaign_view(_host.call("GetCampaignView"))
	await _frames(2)
	await _check_refusal()
	await _check_touch_under_notice()
	await _check_open_page_by_touch()
	await _check_layout()
	_shell.free()
	for failure in _failures:
		push_error(failure)
	print("order_notice_test: %d failure(s)" % _failures.size())
	quit(0 if _failures.is_empty() else 1)


func _refuse() -> Dictionary:
	return _shell.get("_pages").call("_issue_order", REFUSED)


func _check_refusal() -> void:
	var result: Dictionary = _refuse()
	_expect(not bool(result.get("ok", true)), "the host refused the order")
	var reason := str(result.get("txt", result.get("why", "")))
	_expect(not reason.is_empty(), "the host gave a reason")
	_notice = _shell.find_child("OrderNotice", true, false) as Control
	_expect(_notice != null, "OrderNotice exists")
	_expect(_notice is PanelContainer, "OrderNotice is a panel")
	if _notice == null:
		return
	_words = _notice.find_child("Words", true, false) as Label
	if _words == null:
		_notice = _shell.get("_order_notice") as Label
		_words = _notice
	_expect(_words != null, "the notice has its Words label")
	if _words == null:
		return
	_expect(_words.text == reason, "the notice shows the host reason")
	_expect(_notice.z_index == 5, "the notice floats above the panel")
	_expect(_notice.mouse_filter == Control.MOUSE_FILTER_IGNORE and _words.mouse_filter == Control.MOUSE_FILTER_IGNORE,
		"the notice ignores mouse hits")
	_expect(_notice.get_node_or_null("Timer") is Timer, "the notice owns its timer")
	var bounds := Rect2(Vector2.ZERO, Vector2(915, 412))
	_expect(bounds.encloses(_notice.get_global_rect()), "the notice fits on screen")
	_expect(bounds.encloses(_words.get_global_rect()), "the notice words fit on screen")
	_expect(_notice.get_global_rect().size.x <= 420.5, "the notice is at most 420 wide")
	_expect(absf(_notice.get_global_rect().get_center().x - 915.0 / 2.0) <= 1.0, "the notice is centred")
	_expect(absf(_notice.get_global_rect().end.y - (412.0 - 8.0)) <= 1.0, "the notice sits 8 px above the bottom")

	await create_timer(3.0).timeout
	var second: Dictionary = _refuse()
	var second_reason := str(second.get("txt", second.get("why", "")))
	_expect(_notice.visible, "the second refusal shows the notice")
	_expect(_words.text == second_reason, "the second refusal shows its own reason")
	await create_timer(2.0).timeout
	_expect(_notice.visible, "the second notice is still visible 2 s after it was shown")
	await create_timer(5.0).timeout
	_expect(not _notice.visible, "the second notice is gone 5 s after it was shown")


func _check_touch_under_notice() -> void:
	await _tap(_shell.get_node("Rail/Army") as Control)
	await create_timer(0.6).timeout
	_refuse()
	_expect(_notice != null and _notice.visible, "the notice is visible over the army page")
	if _notice == null:
		return
	var notice_rect := _notice.get_global_rect()
	var target: Button = null
	var point := Vector2.ZERO
	for node: Node in _shell.find_children("*", "Button", true, false):
		var button := node as Button
		if not button.is_visible_in_tree() or button.disabled:
			continue
		var shared := notice_rect.intersection(button.get_global_rect())
		if shared.size.x >= 20.0 and shared.size.y >= 20.0:
			target = button
			point = shared.get_center()
			break
	_expect(target != null, "a button sits under the notice")
	if target == null:
		return
	var presses := [0]
	target.pressed.connect(func() -> void: presses[0] += 1)
	await _tap_at(point)
	_expect(presses[0] == 1, "a touch through the notice presses the button under it")


func _check_open_page_by_touch() -> void:
	_refuse()
	_expect(_notice != null and _notice.visible, "the notice is visible before opening another page")
	await _tap(_shell.get_node("Rail/World") as Control)
	_expect(_notice != null and not _notice.visible, "opening another page by touch hides the notice at once")


func _check_layout() -> void:
	for target: Vector2i in [Vector2i(915, 412), Vector2i(640, 360)]:
		for text_scale: float in [1.0, 1.25]:
			await _check_layout_one(target, text_scale)


func _check_layout_one(target: Vector2i, text_scale: float) -> void:
	var viewport := SubViewport.new()
	viewport.size = target
	root.add_child(viewport)
	var shell := SHELL.instantiate()
	shell.map_scene = null
	shell.theme = shell.theme.duplicate()
	shell.theme.default_font_size = roundi(shell.theme.default_font_size * text_scale)
	viewport.add_child(shell)
	shell.set_process(false)
	await _frames(3)
	var pages: Object = shell.get("_pages")
	pages.call("_issue_order", REFUSED)
	var context := "%s at %d%% text" % [target, roundi(text_scale * 100.0)]
	var bounds := Rect2(Vector2.ZERO, Vector2(target))
	var panel := shell.find_child("OrderNotice", true, false) as Control
	var words := shell.find_child("Words", true, false) as Label
	_expect(panel != null and words != null, context + ": the notice was not made")
	if panel != null and words != null:
		_expect(bounds.encloses(panel.get_global_rect()), context + ": the notice overflows")
		_expect(bounds.encloses(words.get_global_rect()), context + ": the notice words overflow")
		_expect(panel.get_global_rect().size.x <= 420.5, context + ": the notice is over 420 wide")
		_expect(absf(panel.get_global_rect().end.y - (target.y - 8.0)) <= 1.0, context + ": the notice is not 8 px above the bottom")
	pages.call("_show_order_notice",
		"A much longer refusal reason that has to wrap across several lines on the small screen and still stay fully inside the screen at large text.")
	await process_frame
	for node: Node in shell.find_children("*", "Control", true, false):
		var control := node as Control
		if control.is_visible_in_tree():
			_expect(bounds.encloses(control.get_global_rect()), context + ": " + str(control.get_path()) + " overflows")
	viewport.queue_free()
	await process_frame


func _tap(control: Control) -> void:
	_expect(control != null, "control to tap exists")
	if control == null:
		return
	await _tap_at(control.get_global_rect().get_center())


func _tap_at(at: Vector2) -> void:
	_touch(at, true)
	await _frames(2)
	var drag := InputEventScreenDrag.new()
	drag.index = 0
	drag.position = at + JITTER
	drag.relative = JITTER
	Input.parse_input_event(drag)
	await _frames(2)
	_touch(at + JITTER, false)
	await _frames(3)


func _touch(at: Vector2, pressed: bool) -> void:
	var event := InputEventScreenTouch.new()
	event.index = 0
	event.position = at
	event.pressed = pressed
	Input.parse_input_event(event)


func _frames(count: int) -> void:
	for index in count:
		await process_frame


func _expect(condition: bool, message: String) -> void:
	if not condition:
		_failures.append(message)
