extends SceneTree

## B620: the Army page (round 8 option A) in the real campaign, worked by real finger events at 915x412
## and 640x360: rail, front cards, every order key, a swipe over the keys, Navy, Recruit and mobilisation.

const SHELL = preload("res://ui/shell.tscn")
const SHEET = preload("res://ui/military_sheet.gd")
var _failures: Array[String] = []
var _shell: Control
var _sheet: Control
var _host: Node
var _context := ""


func _initialize() -> void:
	call_deferred("_run")


func _run() -> void:
	create_timer(150.0).timeout.connect(func(): quit(1))
	_host = root.get_node_or_null("CampaignHost")
	if _host == null:
		push_error("campaign host was not started")
		quit(1)
		return
	Input.set_emulate_touch_from_mouse(true)
	for size: Vector2i in [Vector2i(915, 412), Vector2i(640, 360)]:
		await _check(size)
	await _check_war()
	for failure in _failures:
		push_error(failure)
	print("military_sheet_test: %d failure(s)" % _failures.size())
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
	_sheet = _shell.get_node("Sheet") as Control
	await _tap(_shell.get_node("Rail/Army"))
	_expect(_sheet.visible, "Army opens the panel")
	_expect(_find("Tab_fronts") != null and _find("Tab_navy") != null and _find("Tab_recruit") != null,
		"Fronts, Navy and Recruit are tabs")

	var fronts := _fronts()
	_expect(fronts.size() >= 2, "there is a card for each front")
	var first: String = fronts[0]["id"]
	for stance: String in SHEET.STANCES:
		var key := _find("%s_stance_%s" % [first, stance]) as Button
		_expect(key != null, "the open card has the %s key" % stance)
		if key == null:
			continue
		await _show(key)
		_expect(key.size.x >= 48 and key.size.y >= 48, "%s is at least 48, got %s" % [stance, key.size])
		_expect(_sheet.get_global_rect().encloses(key.get_global_rect()), "%s is inside the panel" % stance)
		await _tap(key)
		_expect(_front(first)["stance"] == stance, "tapping %s gives the order, got %s" % [stance, _front(first)["stance"]])
		_expect((_find("%s_stance_%s" % [first, stance]) as Button).theme_type_variation == "Primary",
			stance + " turns gold")
	_expect(_find(first + "_it_1") == null, "caution and supply stay behind More")
	await _tap(_find(first + "_more") as Control)
	for pick: Array in [["it", 2, "intensity"], ["it", 0, "intensity"], ["pr", 2, "priority"], ["pr", 0, "priority"]]:
		await _tap(_find("%s_%s_%d" % [first, pick[0], pick[1]]) as Control)
		_expect(int(_front(first)[pick[2]]) == pick[1], "%s %d is sent" % [pick[2], pick[1]])

	var second: String = fronts[1]["id"]
	_expect(_find(second + "_stance_hold") == null, "another front's card stays short")
	await _tap(_find(second + "_open") as Control)
	_expect(_find(second + "_stance_hold") != null and _find(first + "_stance_hold") == null,
		"tapping a short card opens it and shuts the other")
	if _find(first + "_key") != null:
		await _tap(_find(first + "_key") as Control)
		_expect(_find(first + "_stance_hold") != null, "a short card's order key opens its card")

	var scroll := _sheet.get_node("Body/Scroll") as ScrollContainer
	scroll.scroll_vertical = 0
	await _frames(3)
	var held: String = _front(first)["stance"]
	var on := (_find(first + "_stance_probe") as Control).get_global_rect().get_center()
	await _drag(on, on + Vector2(2, -90))
	_expect(scroll.scroll_vertical > 0, "a swipe on the keys scrolls the panel")
	_expect(_front(first)["stance"] == held, "a swipe gives no order")

	await _tap(_find("Tab_navy") as Control)
	_expect(_find("Fleet") != null and _find("Recruit_frig") != null, "Navy shows the fleet and ship orders")
	# The Navy tab was opened by a real InputEventScreenTouch (_tap).
	_expect(_sheet.find_children("*", "Label", true, false).any(func(label: Label) -> bool:
		return label.text == "Fleets sail by themselves. You cannot choose their sea missions."), "the fleet note is shown")
	await _tap(_find("Tab_recruit") as Control)
	var recruit := _find("Recruit_inf") as Button
	_expect(recruit != null and not recruit.disabled, "infantry can be raised")
	await _tap(recruit)
	_expect(_queue() == 1, "the recruit order joins the queue, got %d" % _queue())
	await _tap(_find("Mobilise") as Control)
	_expect(_mobilisation() == 0 and _find("MobiliseQuestion") != null, "Mobilise asks first")
	await _tap(_find("MobiliseNo") as Control)
	_expect(_mobilisation() == 0 and _find("Mobilise") != null, "Not yet leaves the army at home")
	await _tap(_find("Mobilise") as Control)
	await _tap(_find("MobiliseYes") as Control)
	_expect(_mobilisation() == 1, "Yes mobilises")
	await _tap(_find("SendHome") as Control)
	_expect(_find("SendHome") == null, "Send home is given once")
	await _tap(_sheet.get_node("Body/Header/Close") as Control)
	_expect(not _sheet.visible, "the close button shuts the panel")
	_shell.free()


## A war is drawn from the live view with an enemy added: bars, numbers and the objective list.
func _check_war() -> void:
	_context = "war: "
	root.size = Vector2i(915, 412)
	_host.call("StartNewGame", 7, "OTT")
	_shell = SHELL.instantiate()
	root.add_child(_shell)
	_shell.set_process(false)
	await _frames(6)
	var view: Dictionary = _host.call("GetCampaignView")
	var front: Dictionary = view["army"]["fronts"][0]
	front.merge({"enemy": 9.0, "facing": ["Russia"], "stance": "attack",
		"attack": [{"id": "cauc", "name": "Caucasus"}]}, true)
	view["world"]["wars"] = [{"att": ["RUS"], "def": ["OTT"], "ws": 8.0}]
	_shell.set_campaign_view(view)
	await _frames(6)
	_sheet = _shell.get_node("Sheet") as Control
	await _tap(_shell.get_node("Rail/Army"))
	_expect(_find("Versus") != null, "a front at war shows the two sides on a bar")
	_expect((_find("Theirs") as Label).text == "9", "the enemy's number is shown")
	_expect((_find("WarScore") as Label).text == "score −8", "the war score is shown")
	await _tap(_find(front["id"] + "_objective") as Control)
	var choice := _find(front["id"] + "_ob_cauc") as Button
	_expect(choice != null and _find(front["id"] + "_ob_") != null, "the objective list offers the choices")
	if choice != null:
		await _tap(choice)
		var sent: Dictionary = _host.call("GetCampaignView")
		for card: Dictionary in sent["army"]["fronts"]:
			if card["id"] == front["id"]:
				_expect(card["objective"] == "cauc", "picking an objective sends it")
	_shell.free()


func _fronts() -> Array:
	var view: Dictionary = _host.call("GetCampaignView")
	return view["army"]["fronts"]


func _front(id: String) -> Dictionary:
	for front: Dictionary in _fronts():
		if front["id"] == id:
			return front
	return {}


func _queue() -> int:
	var view: Dictionary = _host.call("GetCampaignView")
	return (view["military"]["recq"] as Array).size()


func _mobilisation() -> int:
	var view: Dictionary = _host.call("GetCampaignView")
	var mob: Variant = view["military"]["mobilization"]
	return int(mob["st"]) if mob is Dictionary else 0


func _find(node_name: String) -> Node:
	return _sheet.find_child(node_name, true, false)


func _expect(condition: bool, detail: String) -> void:
	if not condition:
		_failures.append(_context + detail)


func _frames(count: int) -> void:
	for _index in count:
		await process_frame


func _show(control: Control) -> void:
	var scroll := _sheet.get_node("Body/Scroll") as ScrollContainer
	if scroll.is_ancestor_of(control):
		scroll.ensure_control_visible(control)
		await _frames(3)


func _touch(at: Vector2, pressed: bool) -> void:
	var event := InputEventScreenTouch.new()
	event.position = at
	event.pressed = pressed
	Input.parse_input_event(event)


func _drag(from: Vector2, to: Vector2) -> void:
	_touch(from, true)
	await _frames(2)
	for step in range(1, 7):
		var event := InputEventScreenDrag.new()
		event.position = from.lerp(to, step / 6.0)
		event.relative = (to - from) / 6.0
		Input.parse_input_event(event)
	await _frames(2)
	_touch(to, false)
	await create_timer(0.3).timeout
	await _frames(3)


func _tap(control: Control) -> void:
	_expect(control != null, "control to tap exists")
	if control == null:
		return
	await _show(control)
	var at := control.get_global_rect().get_center()
	_touch(at, true)
	await _frames(2)
	_touch(at, false)
	await create_timer(0.3).timeout
	await _frames(3)
