extends SceneTree

## Guide text readability: the first-steps shade stops at an open Guide sheet, and a real touch on
## "Skip the guide" lifts the shade for good. Sends InputEventScreenTouch like a finger would.

const SHELL = preload("res://ui/shell.tscn")
const ENGLISH = preload("res://ui/strings.en.translation")
const PREFERENCES := "user://guide.cfg"
var _failures: Array[String] = []
var _shell: Control


func _initialize() -> void:
	create_timer(120.0).timeout.connect(func():
		printerr("guide_shade_test: timed out")
		quit(1))
	call_deferred("_run")


func _run() -> void:
	TranslationServer.add_translation(ENGLISH)
	DirAccess.remove_absolute(PREFERENCES)
	var host: Node = root.get_node("CampaignHost")
	host.call("StartNewGame", 7, "OTT")
	root.size = Vector2i(915, 412)
	root.content_scale_size = Vector2i(915, 412)
	_shell = SHELL.instantiate()
	root.add_child(_shell)
	current_scene = _shell
	_shell.call("set_campaign_view", host.call("GetCampaignView"))
	await _frames(30)
	var guide: Control = _shell.get("_guide")
	var bubble: Control = guide.get("bubble")
	_expect(guide.get("step") == 0 and bubble.visible, "no first step on a new game")
	_shell.call("open_campaign_page", "guide")
	await _frames(30)
	var sheet: Control = _shell.get_node("Sheet")
	_expect(sheet.visible, "the Guide sheet did not open")
	var left := sheet.get_global_rect().position.x
	var reach: float = guide.call("shade_width")
	_expect(reach <= left + 0.5, "the shade reaches %.1f, past the sheet edge %.1f" % [reach, left])
	_expect(reach > 0.0, "the shade vanished while a step shows")
	await _tap_node(bubble.find_child("BubbleButton", true, false))
	_expect(guide.get("step") == -1, "a real touch on Skip the guide did not end the guide")
	await _frames(3)
	_expect(not bubble.visible, "the step bubble still shows after the guide ended")
	DirAccess.remove_absolute(PREFERENCES)
	for failure in _failures:
		printerr("FAIL: " + failure)
	print("guide_shade_test: %d failure(s)" % _failures.size())
	quit(0 if _failures.is_empty() else 1)


func _tap_node(control: Control) -> void:
	_expect(control != null and control.is_visible_in_tree(), "nothing to tap")
	if control != null:
		var at := control.get_global_rect().get_center()
		for pressed: bool in [true, false]:
			var touch := InputEventScreenTouch.new()
			touch.index = 0
			touch.position = at
			touch.pressed = pressed
			Input.parse_input_event(touch)
			await _frames(2)


func _frames(count: int) -> void:
	for i in count:
		await process_frame


func _expect(ok: bool, message: String) -> void:
	if not ok:
		_failures.append(message)
