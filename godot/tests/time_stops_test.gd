extends SceneTree

## Round 5d: war, attack, revolt and empty treasury stop the clock once, say why, and start again with
## one finger tap. Run: godot --headless --path godot --script res://tests/time_stops_test.gd

const SHELL := preload("res://ui/shell.tscn")
const STOPS := preload("res://ui/time_stops.gd")
const ENGLISH := preload("res://ui/strings.en.translation")
const JITTER := Vector2(2, 4)

var failures: Array[String] = []


func _initialize() -> void:
	create_timer(120.0).timeout.connect(func(): quit(1))  # never hang CI on a script error
	call_deferred("_run")


func _run() -> void:
	Input.set_emulate_touch_from_mouse(true)
	TranslationServer.add_translation(ENGLISH)
	_rules()
	var host := root.get_node_or_null("CampaignHost")
	_expect(host != null, "campaign host was not started")
	if host != null:
		for target: Vector2i in [Vector2i(915, 412), Vector2i(640, 360)]:
			await _notice_on_shell(host, target)
		await _card_does_not_restart(host)
	for failure in failures:
		push_error(failure)
	print("time_stops_test: %d failure(s)" % failures.size())
	quit(0 if failures.is_empty() else 1)


func _rules() -> void:
	var stops: RefCounted = STOPS.new()
	_expect(stops.check(_view(0), self).is_empty(), "the first view stopped time")
	_expect(stops.check(_view(1, ["war"]), self).size() == 1, "a declared war did not stop time")
	_expect(stops.check(_view(2, ["war"]), self).is_empty(), "the same war stopped time again")
	_expect(stops.check(_view(3, ["war", "army"]), self).size() == 1, "an attack did not stop time")
	_expect(stops.check(_view(4, ["war", "army"]), self).is_empty(), "the same attack stopped time again")
	_expect(stops.check(_view(5, ["war", "rebels"]), self).size() == 1, "a revolt did not stop time")
	_expect(stops.check(_view(9, ["war", "rebels"]), self).is_empty(), "the same revolt stopped time again")
	_expect(stops.check(_view(15, ["war"]), self).is_empty(), "peace and quiet stopped time")
	_expect(stops.check(_view(16, ["war", "rebels"]), self).is_empty(), "a revolt back within a year stopped time")
	for month in range(17, 40):
		stops.check(_view(month, ["war"]), self)
	_expect(stops.check(_view(40, ["war", "rebels"]), self).size() == 1, "a revolt long after did not stop time")
	_expect(stops.check(_view(41, ["war", "poor"]), self).size() == 1, "an emptying treasury did not stop time")
	for month in range(42, 70):  # hovering around the limit is one trouble
		var found: Array = stops.check(_view(month, ["war", "poor" if month % 2 else "tight"]), self)
		_expect(found.is_empty(), "money stopped time again in month %d" % month)
	var ours: RefCounted = STOPS.new()
	ours.check(_view(0), self)
	_expect(ours.check(_view(1, ["our_war"]), self).is_empty(), "our own declaration of war stopped time")


## A tiny CampaignView for nation AAA with the named troubles.
func _view(month: int, troubles: Array = []) -> Dictionary:
	var wars: Array = []
	if "war" in troubles:
		wars = [{"id": "w1", "att": ["BBB"], "def": ["AAA"], "ws": 0}]
	if "our_war" in troubles:
		wars = [{"id": "w2", "att": ["AAA"], "def": ["BBB"], "ws": 0}]
	var units: Array = []
	if "army" in troubles:
		units.append({"owner": "BBB", "loc": "p1", "naval": false, "rebel": false})
	if "rebels" in troubles:
		units.append({"owner": "REB", "loc": "p1", "naval": false, "rebel": true})
	var treasury := 1000.0
	var net := 10.0
	if "poor" in troubles:
		treasury = 20.0
		net = -10.0
	if "tight" in troubles:
		treasury = 60.0
		net = -10.0
	return {"country": "AAA", "month": month, "treasury": treasury, "units": units,
		"nation": {"war": wars.map(func(w: Dictionary): return w["id"]), "stat": {"net": net}},
		"world": {"wars": wars}, "nationNames": {"BBB": "Bavaria"},
		"provinces": [{"id": "p1", "name": "Home", "owner": "AAA", "controller": "AAA"}]}


func _shell(host: Node, target: Vector2i) -> Control:
	root.size = target
	root.content_scale_size = target
	host.call("StartNewGame", 7, "OTT")
	var shell := SHELL.instantiate()
	shell.map_scene = null
	root.add_child(shell)
	current_scene = shell
	await _frames(3)
	var skip := shell.find_child("BubbleButton", true, false) as Button
	if skip != null and skip.is_visible_in_tree():
		skip.pressed.emit()  # the first-game guide holds time; a player who knows the game skips it
		await _frames(1)
	return shell


## The real view with a Russian war declared on us.
func _attacked(host: Node, id: String) -> Dictionary:
	var view: Dictionary = host.call("GetCampaignView")
	view["world"]["wars"].append({"id": id, "att": ["RUS"], "def": ["OTT"], "ws": 0})
	view["nation"]["war"].append(id)
	return view


func _paused(host: Node) -> bool:
	return bool(host.call("ClockState")["paused"])


func _notice_on_shell(host: Node, target: Vector2i) -> void:
	var context := str(target)
	var shell: Control = await _shell(host, target)
	var notice := shell.get_node("StopNotice") as Control
	_expect(not notice.visible, context + ": a notice with no trouble")
	host.call("ClockResume")
	shell.set_campaign_view(_attacked(host, "t1"))
	await _frames(5)
	_expect(_paused(host), context + ": war did not stop the clock")
	_expect(notice.visible, context + ": no notice")
	var rect := notice.get_global_rect()
	_expect(Rect2(Vector2.ZERO, Vector2(target)).encloses(rect), context + ": notice off screen %s" % rect)
	for other: String in ["TopStrip", "TopRight", "Rail", "SpeedBar"]:
		_expect(not rect.intersects((shell.get_node(other) as Control).get_global_rect()),
			context + ": notice covers " + other)
	# A panel hides it, and closing the panel neither restarts time nor loses it.
	shell.set_sheet_open(true)
	await _frames(3)
	_expect(not notice.visible, context + ": notice over an open panel")
	shell.set_sheet_open(false)
	await _frames(3)
	_expect(notice.visible and _paused(host), context + ": closing a panel lost the stop")
	await _tap(notice.find_child("Resume", true, false) as Button)
	_expect(not _paused(host), context + ": one tap did not start time again")
	_expect(not notice.visible, context + ": the notice stayed after Resume")
	shell.set_campaign_view(_attacked(host, "t1"))
	await _frames(3)
	_expect(not notice.visible, context + ": the same war brought the notice back")
	# A war that arrives while a panel is open: closing the panel must not run on.
	host.call("ClockResume")
	shell.set_sheet_open(true)
	shell.set_campaign_view(_attacked(host, "t2"))
	shell.set_sheet_open(false)
	await _frames(3)
	_expect(_paused(host) and notice.visible, context + ": closing the panel restarted time after a war")
	await _tap(shell.get_node("SpeedBar/Pause") as Button)
	_expect(not _paused(host) and not notice.visible, context + ": the pause key did not clear the notice")
	shell.set_campaign_view(_attacked(host, "t4"))
	await _frames(3)
	await _tap(shell.get_node("SpeedBar/Speed2") as Button)
	_expect(not _paused(host) and not notice.visible, context + ": a speed key did not clear the notice")
	host.call("ClockPause")
	shell.free()


## A card that was waiting to restart the clock must not do so once war has stopped it.
func _card_does_not_restart(host: Node) -> void:
	var shell: Control = await _shell(host, Vector2i(915, 412))
	shell.set_process(false)
	host.call("ClockResume")
	host.call("ClockSetSpeed", 3)
	var option := ""
	for step in 3000:
		host.call("ClockResume")  # a real revolt on the way also stops the clock
		var result: Dictionary = shell.clock_step_now(float(step + 1) * 5.0)
		if bool(result.get("card", false)):
			option = str(result["view"]["decision"]["opts"][0]["k"])
			break
	_expect(option != "", "no card appeared")
	if option != "":
		shell.set_campaign_view(_attacked(host, "t3"))
		host.call("ChooseCard", option)
		_expect(_paused(host), "answering a card restarted time after a war")
	host.call("ClockPause")
	shell.free()


## A finger on the screen: down, a small wobble, up. Frames keep running between them.
func _tap(button: Button) -> void:
	_expect(button != null and button.is_visible_in_tree(), "nothing to tap")
	if button == null:
		return
	var at := root.get_final_transform() * button.get_global_rect().get_center()
	await _touch(at, true)
	var drag := InputEventScreenDrag.new()
	drag.position = at + JITTER
	drag.relative = JITTER
	Input.parse_input_event(drag)
	await _frames(1)
	await _touch(at + JITTER, false)


func _touch(at: Vector2, pressed: bool) -> void:
	var event := InputEventScreenTouch.new()
	event.position = at
	event.pressed = pressed
	Input.parse_input_event(event)
	await _frames(3)


func _frames(count: int) -> void:
	for frame in count:
		await process_frame


func _expect(condition: bool, message: String) -> void:
	if not condition:
		failures.append(message)
