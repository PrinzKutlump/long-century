extends SceneTree

## CLK2c (#1457): shell speed buttons mirror and change the CampaignHost clock state.

const SHELL = preload("res://ui/shell.tscn")
var _failures: Array[String] = []


func _initialize() -> void:
	call_deferred("_run")


func _run() -> void:
	var host := root.get_node_or_null("CampaignHost")
	if host == null:
		_fail("campaign host was not started")
		_finish()
		return
	for target: Vector2i in [Vector2i(915, 412), Vector2i(640, 360)]:
		for text_scale: float in [1.0, 1.25]:
			host.call("ClockPause")
			host.call("ClockSetSpeed", 1)
			await _check_shell(host, target, text_scale)
	_finish()


func _check_shell(host: Node, target: Vector2i, text_scale: float) -> void:
	var context := "%s at %d%% text" % [target, roundi(text_scale * 100.0)]
	var viewport := SubViewport.new()
	viewport.size = target
	root.add_child(viewport)
	var shell := SHELL.instantiate()
	shell.map_scene = null
	shell.theme = shell.theme.duplicate()
	shell.theme.default_font_size = roundi(shell.theme.default_font_size * text_scale)
	viewport.add_child(shell)
	await process_frame
	var bar := shell.get_node_or_null("SpeedBar") as Control
	var pause := shell.get_node_or_null("SpeedBar/Pause") as Button
	var speeds := {
		1: shell.get_node_or_null("SpeedBar/Speed1") as Button,
		2: shell.get_node_or_null("SpeedBar/Speed2") as Button,
		3: shell.get_node_or_null("SpeedBar/Speed3") as Button,
	}
	if bar == null or pause == null or speeds.values().has(null):
		_fail(context + ": speed buttons missing")
		viewport.free()
		return
	_check_buttons(host, pause, speeds, context + ": initial")
	var map_rect := (shell.get_node("Map") as Control).get_global_rect()
	var bounds := Rect2(Vector2.ZERO, Vector2(target))
	_expect(bounds.encloses(bar.get_global_rect()), context + ": speed bar overflows")
	_expect(map_rect.encloses(bar.get_global_rect()), context + ": speed bar leaves the map")
	for other: String in ["TopStrip", "TopRight"]:
		_expect(not bar.get_global_rect().intersects((shell.get_node(other) as Control).get_global_rect()),
			context + ": speed bar covers " + other)
	for button: Button in [pause, speeds[1], speeds[2], speeds[3]]:
		_expect(button.size.x >= 48 and button.size.y >= 48, context + ": undersized speed button")

	(speeds[2] as Button).pressed.emit()
	await process_frame
	_expect(int(host.call("ClockState").get("speed", 0)) == 2, context + ": speed 2 press ignored")
	_expect(not bool(host.call("ClockState").get("paused", true)), context + ": a speed tap did not start time")
	_check_buttons(host, pause, speeds, context + ": speed 2")
	pause.pressed.emit()
	await process_frame
	_expect(bool(host.call("ClockState").get("paused", false)), context + ": pause press did not pause")

	pause.pressed.emit()
	await process_frame
	_expect(not bool(host.call("ClockState").get("paused", true)), context + ": pause press did not resume")
	_check_buttons(host, pause, speeds, context + ": resumed")
	pause.pressed.emit()
	await process_frame
	_expect(bool(host.call("ClockState").get("paused", false)), context + ": pause press did not pause")
	_check_buttons(host, pause, speeds, context + ": paused")

	(speeds[3] as Button).pressed.emit()
	await process_frame
	_expect(int(host.call("ClockState").get("speed", 0)) == 3, context + ": speed 3 press ignored")
	_check_buttons(host, pause, speeds, context + ": speed 3")

	host.call("ClockSetSpeed", 1)
	await process_frame
	_expect((speeds[1] as Button).button_pressed, context + ": external speed 1 not mirrored")
	_expect(not (speeds[2] as Button).button_pressed, context + ": external speed 2 not mirrored")
	_expect(not (speeds[3] as Button).button_pressed, context + ": external speed 3 not mirrored")
	host.call("ClockPause")
	var menu := shell.get_node("TopRight/Menu") as Button
	menu.pressed.emit()
	await create_timer(0.3).timeout
	var sheet := shell.get_node("Sheet") as Control
	var tag := shell.get_node("TimePaused") as Control
	_expect(sheet.visible and not bar.visible and tag.visible, context + ": no Time paused tag with a panel open")
	_expect(bounds.encloses(tag.get_global_rect()) and not tag.get_global_rect().intersects(sheet.get_global_rect()),
		context + ": the Time paused tag is covered or off screen")
	_expect(not tag.get_global_rect().intersects((shell.get_node("TopStrip") as Control).get_global_rect()),
		context + ": the Time paused tag covers the top box")
	_expect(sheet.size.x <= 340.5, context + ": panel wider than 340")
	shell.set_sheet_open(false)
	await process_frame
	_expect(bar.visible and not tag.visible, context + ": speed bar did not come back")
	_expect(bool(host.call("ClockState").get("paused", false)), context + ": a stopped clock started on close")
	host.call("ClockResume")
	shell.set_sheet_open(true)
	await process_frame
	_expect(bool(host.call("ClockState").get("paused", false)), context + ": time ran with a panel open")
	host.call("ClockResume")  # an answered card resumes the clock behind the panel
	await process_frame
	await process_frame
	_expect(bool(host.call("ClockState").get("paused", false)), context + ": a resume behind the panel stuck")
	shell.set_sheet_open(false)
	_expect(not bool(host.call("ClockState").get("paused", true)), context + ": time did not resume on close")
	host.call("ClockPause")
	viewport.free()


func _check_buttons(host: Node, pause: Button, speeds: Dictionary, context: String) -> void:
	var state: Dictionary = host.call("ClockState")
	var speed := int(state.get("speed", 0))
	var paused := bool(state.get("paused", false))
	_expect(pause.button_pressed == paused, context + ": pause button does not match paused")
	for value: int in speeds:
		var button: Button = speeds[value]
		_expect(button.button_pressed == (value == speed), context + ": speed button %d does not match" % value)


func _expect(condition: bool, message: String) -> void:
	if not condition:
		_failures.append(message)


func _fail(reason: String) -> void:
	_failures.append(reason)


func _finish() -> void:
	for failure in _failures:
		push_error(failure)
	print("shell_test: %d failure(s)" % _failures.size())
	quit(0 if _failures.is_empty() else 1)
