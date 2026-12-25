extends SceneTree

## C4: time stops for good in January 1936 and when the player's nation is gone; a month that fails with an
## error is never played on or saved over a good save; time stays stopped after a phone call. Real touches.

const SHELL = preload("res://ui/shell.tscn")
const ENGLISH = preload("res://ui/strings.en.translation")

var _failures := 0
var _host: Node
var _shell: Control


func _initialize() -> void:
	create_timer(150.0).timeout.connect(func() -> void:
		push_error("timed out")
		quit(1))
	call_deferred("_run")


func _run() -> void:
	TranslationServer.add_translation(ENGLISH)
	_host = root.get_node("CampaignHost")
	for size: Vector2i in [Vector2i(915, 412), Vector2i(640, 360)]:
		root.size = size
		await _phone_call()
		await _year_1936()
		await _fall()
		await _broken_month()
	print("ending_test: %d failure(s)" % _failures)
	quit(mini(_failures, 1))


func _new_game() -> void:
	if is_instance_valid(_shell):
		_shell.queue_free()
		await process_frame
	_host.call("StartNewGame", 7, "SWI")
	_shell = SHELL.instantiate()
	root.add_child(_shell)
	_shell.set_campaign_view(_host.call("GetCampaignView"))
	await _frames(3)
	var skip := _shell.find_child("Skip", true, false) as Button
	if skip != null and skip.is_visible_in_tree():
		await _tap(skip)


func _phone_call() -> void:
	await _new_game()
	await _tap(_shell.find_child("Speed1", true, false))
	_expect(not _paused(), "speed key should start time")
	_shell._menu._lifecycle.notification(NOTIFICATION_APPLICATION_PAUSED)
	_shell._menu._lifecycle.notification(NOTIFICATION_APPLICATION_RESUMED)
	await _frames(3)
	_expect(_paused(), "time ran on after a phone call")
	# With a panel open, closing it afterwards must not start time either.
	await _tap(_shell.find_child("Speed1", true, false))
	_shell.open_campaign_page("nat")
	await _frames(3)
	_shell._menu._lifecycle.notification(NOTIFICATION_APPLICATION_PAUSED)
	_shell._menu._lifecycle.notification(NOTIFICATION_APPLICATION_RESUMED)
	_shell.set_sheet_open(false)
	await _frames(3)
	_expect(_paused(), "closing a panel after a phone call started time")


func _year_1936() -> void:
	await _new_game()
	_host.call("DebugEnding", "last_month")
	_shell.set_campaign_view(_host.call("GetCampaignView"))
	_expect(not _page().is_open(), "ending shown in December 1935")
	_host.call("ClockResume")
	_shell.clock_step_now(4.0)
	await _frames(3)
	_expect(_page().is_open() and _page().kind == "end", "no ending in January 1936")
	_expect(_text("Title") == "The year 1936", "wrong title: " + _text("Title"))
	_check_stopped()
	await _tap(_page().find_child("Map", true, false))
	_expect(not _page().is_open(), "Look at the map did not put the page away")
	var see := _page().find_child("SeeEnding", true, false) as Button
	_expect(see.is_visible_in_tree() and see.size.y >= 48.0, "no way back to the ending")
	await _tap(see)
	_expect(_page().is_open(), "the ending did not come back")
	# A save made now opens on the ending again.
	_expect(_host.call("SaveGame", "slot_3", "End").ok, "could not save a finished game")
	_host.call("StartNewGame", 7)
	_expect(_host.call("LoadGame", "slot_3").view.ending == "end", "a loaded finished game lost its ending")
	_host.call("DeleteSave", "slot_3")


func _fall() -> void:
	await _new_game()
	_host.call("ClockResume")
	_host.call("DebugEnding", "fall")
	_shell.set_campaign_view(_host.call("GetCampaignView"))
	await _frames(3)
	_expect(_page().is_open() and _page().kind == "fall", "no page when the nation is gone")
	_expect(_text("Title").begins_with("The fall of "), "wrong title: " + _text("Title"))
	_check_stopped()


func _broken_month() -> void:
	await _new_game()
	_expect(_host.call("SaveGame", "slot_3", "Good").ok, "could not save before the error")
	var good := FileAccess.get_md5("user://saves/slot_3.lcsave")
	_host.call("DebugEnding", "break")
	_host.call("ClockResume")
	_shell.clock_step_now(4.0)
	await _frames(3)
	_expect(_page().is_open() and _page().kind == "failed", "no message after a failed month")
	_check_stopped()
	_expect(not _host.call("SaveGame", "slot_3", "Bad").ok, "a damaged game was saved")
	_expect(FileAccess.get_md5("user://saves/slot_3.lcsave") == good, "the good save changed")
	_shell._menu.on_back_requested()
	_expect(_page().is_open(), "Back put the error away")
	var load_button := _page().find_child("Load", true, false) as Button
	_expect(load_button != null and not load_button.disabled, "no save offered")
	_expect(_host.call("LoadGame", "slot_3").ok, "the good save did not load")
	_expect(not bool(_host.call("ClockState").failed), "loading did not clear the error")
	_host.call("DeleteSave", "slot_3")


func _check_stopped() -> void:
	_expect(_paused(), "the clock still runs")
	_host.call("ClockResume")
	_expect(_paused(), "time could be started again")
	_expect(not _host.call("ClockStep", 9.0).advanced, "a month passed after the stop")
	_expect(not _host.call("ApplyOrder", {"kind": "tax"}).ok, "an order was accepted")
	_expect(not (_shell.find_child("Speed1", true, false) as Button).visible, "speed keys still shown")
	var panel := _page().find_child("Panel", true, false) as Control
	_expect(Rect2(Vector2.ZERO, _shell.size).encloses(panel.get_global_rect()),
		"page does not fit at %s: %s" % [root.size, panel.get_global_rect()])


func _page() -> Control:
	return _shell.find_child("EndingPage", true, false)


func _text(node_name: String) -> String:
	return (_page().find_child(node_name, true, false) as Label).text


func _paused() -> bool:
	return bool(_host.call("ClockState").paused)


func _tap(control: Control) -> void:
	var at := control.get_global_transform_with_canvas() * (control.size / 2.0)
	for down: bool in [true, false]:
		var touch := InputEventScreenTouch.new()
		touch.pressed = down
		touch.position = root.get_final_transform() * at
		Input.parse_input_event(touch)
		await process_frame
	await _frames(2)


func _frames(count: int) -> void:
	for i in count:
		await process_frame


func _expect(ok: bool, message: String) -> void:
	if not ok:
		_failures += 1
		push_error(message)
