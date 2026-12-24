extends SceneTree

## Round 10: a war declared on us stops time and plays on the map, with real numbers, and every button on
## the low bar works by finger. Run: godot --headless --path godot --script res://tests/war_scene_test.gd

const SHELL := preload("res://ui/shell.tscn")
const ENGLISH := preload("res://ui/strings.en.translation")
const JITTER := Vector2(2, 4)

var failures: Array[String] = []
var _wars := 0


func _initialize() -> void:
	create_timer(240.0).timeout.connect(func(): quit(1))  # never hang CI on a script error
	call_deferred("_run")


func _run() -> void:
	Input.set_emulate_touch_from_mouse(true)
	TranslationServer.add_translation(ENGLISH)
	var host := root.get_node_or_null("CampaignHost")
	_expect(host != null, "campaign host was not started")
	if host != null:
		for target: Vector2i in [Vector2i(915, 412), Vector2i(640, 360)]:
			await _on_shell(host, target)
	for failure in failures:
		push_error(failure)
	print("war_scene_test: %d failure(s)" % failures.size())
	quit(0 if failures.is_empty() else 1)


func _on_shell(host: Node, target: Vector2i) -> void:
	var context := str(target)
	root.size = target
	root.content_scale_size = target
	host.call("StartNewGame", 7, "OTT")
	var shell := SHELL.instantiate()
	root.add_child(shell)
	current_scene = shell
	await _frames(3)
	var skip := shell.find_child("BubbleButton", true, false) as Button
	if skip != null and skip.is_visible_in_tree():
		skip.pressed.emit()
	await _frames(1)
	var war: Control = shell._war
	var rail := shell.get_node("Rail") as Control
	_expect(not war.active(), context + ": a war scene with no war")

	# Declared: stopped, camera moving, numbers from the view, bar on screen.
	host.call("ClockResume")
	var before: float = shell._map.zoom
	var view := _declare(host, shell, "EGY")
	await _frames(3)
	_expect(war.active(), context + ": no war scene")
	_expect(_paused(host), context + ": war did not stop the clock")
	_expect(not rail.visible and not shell.get_node("SpeedBar").visible, context + ": the HUD stayed over the scene")
	_expect(not shell._map.units.visible, context + ": the army counters are drawn twice")
	var brigades := 0
	for unit: Dictionary in view["units"]:
		if unit["owner"] == "EGY" and not unit["naval"]:
			brigades += int(unit["count"])
	_expect(war.facts.enemy_total == brigades and brigades > 0, context + ": enemy brigades %d, view %d"
		% [war.facts.enemy_total, brigades])
	_expect(war.facts.land_border and not war.facts.columns.is_empty(), context + ": no columns on a land front")
	var facts_script = load("res://ui/war/war_facts.gd")
	var owner_of := {}
	for province: Dictionary in view["provinces"]:
		owner_of[str(province["id"])] = str(province["owner"])
	for column: Dictionary in war.facts.columns:  # no column wades: the whole march is on its own land
		var reach: float = column.halt
		while reach <= column.from:
			_expect(facts_script.stands_on(shell._map, owner_of, ["EGY"],
				column.at + column.toward * reach / war.facts.zoom, war.facts.zoom), context + ": a column marches off its land")
			reach += 12.0
	_skip_ahead(war, 3.0)
	await _frames(3)
	_expect(shell._map.zoom > before, context + ": the camera did not fly in")
	var bar := war.find_child("Bar", true, false) as Control
	_expect(Rect2(Vector2.ZERO, Vector2(target)).encloses(bar.get_global_rect()),
		context + ": bar off screen %s" % bar.get_global_rect())
	_expect(bar.get_global_rect().size.y < target.y * 0.4, context + ": bar too tall %s" % bar.get_global_rect())
	_expect((war.find_child("Numbers", true, false) as Label).text.begins_with("Egypt has %d" % brigades),
		context + ": wrong words")

	# Offer terms, back again, then put it off.
	await _tap(war, "OfferTerms")
	_expect(war.find_child("Offer", true, false) != null, context + ": no offer to send")
	await _tap(war, "Back")
	await _tap(war, "Later")
	_expect(not war.active() and rail.visible and shell._map.units.visible, context + ": Later left the scene up")
	_expect(_paused(host), context + ": Later restarted time")
	_expect((shell.get_node("SpeedBar") as Control).visible, context + ": no speed bar afterwards")

	# The same war does not come back.
	shell.set_campaign_view(view)
	await _frames(3)
	_expect(not war.active(), context + ": the same war played again")

	# Send armies opens the Army page.
	_declare(host, shell, "RUS")
	await _frames(3)
	_skip_ahead(war, 3.0)
	await _frames(3)
	await _tap(war, "SendArmies")
	_expect(not war.active() and shell.get_node("Sheet").visible, context + ": Send armies did not open a page")

	# A war that arrives behind a panel waits for it to close. Offering peace gets the sim's answer.
	_declare(host, shell, "GBR")
	await _frames(3)
	_expect(not war.active(), context + ": war scene behind a panel")
	shell.set_sheet_open(false)
	await _frames(3)
	_expect(war.active() and not war.facts.land_border, context + ": no scene after the panel, or a false border")
	_skip_ahead(war, 3.0)
	await _frames(3)
	await _tap(war, "OfferTerms")
	await _tap(war, "Offer")
	_expect((war.find_child("Numbers", true, false) as Label).text.length() > 0, context + ": no answer to the offer")
	await _tap(war, "Done")
	_expect(not war.active(), context + ": Done left the scene up")

	# A finger on the map takes the camera over.
	_declare(host, shell, "EGY")
	await _frames(3)
	_skip_ahead(war, 0.8)
	var at := root.get_final_transform() * (Vector2(target) * Vector2(0.5, 0.3))
	await _touch(at, true)
	_skip_ahead(war, 0.1)
	await _touch(at, false)
	var held: float = shell._map.zoom
	_skip_ahead(war, 1.0)
	_expect(is_equal_approx(shell._map.zoom, held), context + ": the camera fought the finger")
	war.finish()
	shell.free()
	await _frames(2)


## The real view with a new war declared on us by `enemy`.
func _declare(host: Node, shell: Control, enemy: String) -> Dictionary:
	_wars += 1
	var view: Dictionary = host.call("GetCampaignView")
	view["world"]["wars"].append({"id": "test%d" % _wars, "att": [enemy], "def": ["OTT"], "ws": 0})
	view["nation"]["war"].append("test%d" % _wars)
	shell.set_campaign_view(view)
	return view


func _skip_ahead(war: Control, seconds: float) -> void:
	for step in int(seconds * 10.0):
		war._process(0.1)


func _paused(host: Node) -> bool:
	return bool(host.call("ClockState")["paused"])


## A finger on the screen: down, a small wobble, up. Frames keep running between them.
func _tap(war: Control, node_name: String) -> void:
	var button := war.find_child(node_name, true, false) as Button
	_expect(button != null and button.is_visible_in_tree(), "no %s to tap" % node_name)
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
	for index in count:
		await process_frame


func _expect(condition: bool, message: String) -> void:
	if not condition:
		failures.append(message)
