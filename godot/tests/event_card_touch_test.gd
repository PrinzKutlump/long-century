extends SceneTree

## B601: a decision card on the running shell answers real finger taps. A real finger moves a
## few pixels while it taps, and the shell keeps processing frames while the card is open.
## Run: godot --headless --path godot --script res://tests/event_card_touch_test.gd

const SHELL := preload("res://ui/shell.tscn")
const ENGLISH := preload("res://ui/strings.en.translation")
const JITTER := Vector2(2, 4)

var failures: Array[String] = []


func _initialize() -> void:
	call_deferred("_run")


func _run() -> void:
	Input.set_emulate_touch_from_mouse(true)
	root.size = Vector2i(915, 412)
	TranslationServer.add_translation(ENGLISH)
	var host := root.get_node_or_null("CampaignHost")
	_expect(host != null, "campaign host was not started")
	if host != null:
		await _play_to_card(host)
	for failure in failures:
		push_error(failure)
	print("event_card_touch_test: %d failure(s)" % failures.size())
	quit(0 if failures.is_empty() else 1)


func _play_to_card(host: Node) -> void:
	host.call("StartNewGame", 7, "OTT")
	var shell := SHELL.instantiate()
	shell.map_scene = null
	root.add_child(shell)
	current_scene = shell
	shell.set_process(false)
	await _frames(3)
	host.call("ClockResume")
	host.call("ClockSetSpeed", 3)
	var seconds := 0.0
	var decision: Dictionary = {}
	for step in 3000:
		seconds += 5.0
		host.call("ClockResume")  # war or a revolt on the way stops the clock
		var result: Dictionary = shell.clock_step_now(seconds)
		if bool(result.get("card", false)):
			decision = result["view"]["decision"]
			break
	_expect(not decision.is_empty(), "no card appeared")
	if decision.is_empty():
		return
	shell.set_process(true)
	await _frames(10)
	var card := shell.get("_event_card") as Control
	var option := _buttons(card).filter(func(b: Button): return b.toggle_mode)[0] as Button
	await _tap(option)
	_expect(is_instance_valid(option) and option.button_pressed, "a tap did not select the choice")
	if not is_instance_valid(option):
		return
	await _frames(10)
	_expect(is_instance_valid(option) and option.button_pressed, "the selection was lost on a later frame")
	var seal := _buttons(card).filter(func(b: Button): return b.text == tr("EVENT_SEAL_DECREE"))
	_expect(seal.size() == 1, "the seal button did not appear")
	if seal.size() != 1:
		return
	var list := card.find_children("*", "ScrollContainer", true, false)[0] as Control
	_expect(list.get_global_rect().grow(1.0).encloses(seal[0].get_global_rect()), "the seal button is out of view")
	await _tap(seal[0])
	var view: Dictionary = host.call("GetCampaignView")
	var open: Variant = view.get("decision")
	_expect(not (open is Dictionary) or open.get("title") != decision["title"], "a tap did not seal the choice")
	_expect(not card.visible, "the card stayed open after sealing")


func _buttons(card: Control) -> Array:
	return card.find_children("*", "Button", true, false)


func _tap(control: Control) -> void:
	var at := control.get_global_rect().get_center()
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
		failures.append(message)
