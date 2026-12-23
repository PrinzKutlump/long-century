extends SceneTree

## Cabinet, budget sliders and Settings answer real fingers: every action is an InputEventScreenTouch
## or InputEventScreenDrag sent through the input pipeline, never a direct signal.

const SHELL = preload("res://ui/shell.tscn")

var failures: Array[String] = []
var shell: Control
var host: Node


func _initialize() -> void:
	call_deferred("_run")


func _run() -> void:
	host = root.get_node_or_null("CampaignHost")
	if host == null:
		failures.append("campaign host was not started")
		_finish()
		return
	# Makes ScrollContainer treat this machine as a touchscreen, as a phone is.
	Input.emulate_touch_from_mouse = true
	for target: Vector2i in [Vector2i(915, 412), Vector2i(640, 360)]:
		await _check(target)
	_finish()


func _check(target: Vector2i) -> void:
	var at := str(target)
	host.call("StartNewGame", 7, "OTT")
	root.size = target
	root.content_scale_size = target
	shell = SHELL.instantiate()
	root.add_child(shell)
	await _frames(3)
	shell.set_campaign_view(host.call("GetCampaignView"))
	await _frames(3)
	var scroll := shell.get_node("Sheet/Body/Scroll") as ScrollContainer

	await _tap(shell.get_node("Rail/Items/Cabinet"))
	var page: Control = shell.get("_campaign_page")
	_expect(page != null and page.get_meta("page") == "over", at + ": the Cabinet icon did not open the Cabinet")
	await _swipe(Vector2(target.x * 0.6, target.y - 60), Vector2(0, -150))
	_expect(scroll.scroll_vertical > 60, at + ": a swipe did not scroll the Cabinet")
	scroll.scroll_vertical = 0
	await _frames(3)
	await _tap(page.find_child("Budget", true, false))
	page = shell.get("_campaign_page")
	_expect(page.get_meta("page") == "nat", at + ": the Budget pill did not open the budget")

	await _tap(page.find_child("JumpTaxes", true, false))
	var slider := page.find_child("TaxRate0Slider", true, false) as HSlider
	_expect(scroll.get_global_rect().encloses(slider.get_global_rect()), at + ": the Taxes pill did not show the slider")
	_expect(slider.size.y >= 44, at + ": the slider is under 44px high")
	# A swipe that starts on the slider scrolls the page and leaves the rate alone.
	var rate := slider.value
	var before := scroll.scroll_vertical
	await _swipe(slider.get_global_rect().get_center(), Vector2(0, -80))
	_expect(scroll.scroll_vertical > before + 30, at + ": a swipe up from the slider did not scroll")
	_expect(_tax(0) == int(rate), at + ": a swipe up from the slider changed the tax")
	scroll.scroll_vertical = before
	await _frames(3)
	# A sideways drag moves the figure under the finger and orders on release.
	var rect := slider.get_global_rect()
	var from := Vector2(rect.position.x + 11 + (rect.size.x - 22) * slider.value / 100.0, rect.get_center().y)
	var figure := page.find_child("TaxRate0Value", true, false) as Label
	await _finger(from, true)
	await _drag(from, Vector2(rect.size.x * 0.3, 0))
	_expect(figure.text.begins_with("was %d%%" % int(rate)), at + ": the figure does not show the change: " + figure.text)
	_expect(_tax(0) == int(rate), at + ": the tax changed before the finger lifted")
	await _finger(from + Vector2(rect.size.x * 0.3, 0), false)
	await _frames(6)
	_expect(_tax(0) > int(rate) + 20, at + ": the drag did not set the tax, it is %d" % _tax(0))
	var status := page.find_child("OrderStatus", true, false) as Label
	_expect(status != null and status.text.contains(str(_tax(0))), at + ": no line says what was set")

	await _tap(shell.get_node("TopStrip/Gauges/Settings"))
	var settings := shell.find_child("SettingsScreen", true, false) as Control
	_expect(settings != null, at + ": the gear did not open Settings")
	if settings != null:
		var sound := settings.find_child("SoundToggle", true, false) as CheckButton
		var was := sound.button_pressed
		await _tap(sound)
		_expect(sound.button_pressed != was, at + ": a tap did not flip the sound switch")
		await _tap(sound)
		await _tap(settings.find_child("TextSize2", true, false))
		var large := settings.find_child("TextSize2", true, false) as Button
		_expect(large.button_pressed, at + ": the text size did not stay chosen")
		await _tap(settings.find_child("Close", true, false))
		await _frames(3)
		_expect(shell.find_child("SettingsScreen", true, false) == null, at + ": Settings did not close")

	# While time runs the speed buttons stay on the top row, clear of the news line.
	host.call("ClockResume")
	shell.sync_clock_buttons()
	await _frames(3)
	var ticker: Control = shell.get("_chrome").ticker
	for speed in [1, 2, 3]:
		var button := shell.find_child("Speed%d" % speed, true, false) as Control
		var box := button.get_global_rect()
		_expect(not box.intersects(ticker.get_global_rect()), at + ": speed %d covers the news line" % speed)
		_expect(box.position.x >= 0 and not box.intersects((shell.get_node("TopStrip") as Control).get_global_rect()),
			at + ": speed %d overlaps the header or leaves the screen" % speed)
	await _tap(shell.find_child("Speed2", true, false))
	_expect(int(host.call("ClockState").get("speed", 0)) == 2, at + ": a tap did not set speed 2")
	host.call("ClockPause")
	shell.queue_free()
	await _frames(3)


func _tax(index: int) -> int:
	return roundi(float(host.call("GetCampaignView")["nation"]["tax"][index]) * 100.0)


func _finger(at: Vector2, down: bool) -> void:
	var event := InputEventScreenTouch.new()
	event.position = at
	event.pressed = down
	Input.parse_input_event(event)
	await _frames(2)


func _drag(from: Vector2, by: Vector2) -> void:
	for step in 10:
		var event := InputEventScreenDrag.new()
		event.position = from + by * (step + 1) / 10.0
		event.relative = by / 10.0
		Input.parse_input_event(event)
		await _frames(1)


func _swipe(from: Vector2, by: Vector2) -> void:
	await _finger(from, true)
	await _drag(from, by)
	await _finger(from + by, false)
	await _frames(20)


func _tap(control: Node) -> void:
	if control == null:
		failures.append("a control to tap is missing")
		return
	var centre := (control as Control).get_global_rect().get_center()
	await _finger(centre, true)
	await _finger(centre, false)
	await _frames(4)


func _frames(count: int) -> void:
	for index in count:
		await process_frame


func _expect(condition: bool, message: String) -> void:
	if not condition and not failures.has(message):
		failures.append(message)


func _finish() -> void:
	for message in failures:
		push_error(message)
	print("Cabinet and settings touch: %d failures" % failures.size())
	quit(0 if failures.is_empty() else 1)
