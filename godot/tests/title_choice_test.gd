extends SceneTree

## B610 round 9: the title page and the flag wall under a real finger: tap, swipe, filter, choose, play.

const TITLE = preload("res://ui/title.tscn")
const RULES = preload("res://ui/nation_rating.gd")
const ENGLISH = preload("res://ui/strings.en.translation")

var failures: Array[String] = []


func _initialize() -> void:
	create_timer(120.0).timeout.connect(func() -> void: quit(1))
	call_deferred("_run")


func _run() -> void:
	Input.set_emulate_touch_from_mouse(true)  # without it a headless run reports no touchscreen
	root.size = Vector2i(915, 412)
	TranslationServer.add_translation(ENGLISH)
	_check_rules()
	change_scene_to_packed(TITLE)
	await scene_changed
	await _frames(3)
	for node_name: String in ["NewGame", "Load", "Settings"]:
		_expect(_find(node_name) != null and Rect2(0, 0, 915, 412).encloses(_find(node_name).get_global_rect()),
			"title: %s missing or off screen" % node_name)
	await _tap("Load")
	_expect(_find("Saves") != null, "Load did not open the saves")
	await _tap("CloseSaves")
	_expect(_find("Saves") == null, "the saves did not close")
	await _tap("NewGame")
	_expect(_find("NationPicker") != null, "New game did not open the flags")
	await _tap("Back")
	_expect(_find("NationPicker") == null, "the cross did not go back to the title")
	await _tap("NewGame")
	await _check_picker()
	for failure in failures:
		push_error(failure)
	print("title_choice_test: %d failure(s)" % failures.size())
	quit(0 if failures.is_empty() else 1)


func _check_picker() -> void:
	var scroll := _find("Scroll") as ScrollContainer
	var list := _find("List")
	var first := list.get_child(0) as Control
	var from := first.get_global_rect().get_center()
	var kind := (_find("Kind") as Label).text
	var title := (_find("Name") as Label).text
	# Swipe until the last flag is on screen.
	var last := list.get_child(list.get_child_count() - 1) as Control
	for swipe in 12:
		await _drag(from + Vector2(0, 170), from + Vector2(0, -50))
		await _frames(20)
	_expect(scroll.get_global_rect().encloses(last.get_global_rect()), "swiping did not reach the last nation")
	_expect((_find("Name") as Label).text == title and (_find("Kind") as Label).text == kind, "a swipe chose a nation")
	await _tap("FilterEasy")
	_expect(scroll.scroll_vertical == 0 and list.get_child_count() > 0, "Easy did not filter from the top")
	_expect((_find("Kind") as Label).text.ends_with("Easy"), "the panel does not show an easy nation")
	var other := list.get_child(1) as Button
	await _tap(str(other.name))
	_expect((_find("Name") as Label).text == (other.find_child("NationName", true, false) as Label).text,
		"a tap on a flag did not show that nation")
	var want := str(other.name).trim_prefix("Row_")
	await _tap("Start")
	await _frames(10)
	var view: Dictionary = root.get_node("CampaignHost").call("GetCampaignView")
	_expect(current_scene.scene_file_path == "res://ui/shell.tscn" and str(view.get("country", "")) == want,
		"Play did not start the chosen nation")


func _check_rules() -> void:
	var nations: Array = root.get_node("CampaignHost").call("ListNations")
	for nation: Dictionary in nations:
		var lines: Array = RULES.traits(nation, nations)
		_expect(lines.size() >= 1 and lines.size() <= 4 and bool(lines[0][0]), "%s: no strength" % nation["tag"])
		for line: Array in lines:
			_expect(not str(line[1]).begins_with("NP_"), "%s: missing string %s" % [nation["tag"], line[1]])
	_expect(RULES.ordinal(1) == "1st" and RULES.ordinal(12) == "12th" and RULES.ordinal(23) == "23rd", "ordinals")


func _find(node_name: String) -> Node:
	return current_scene.find_child(node_name, true, false)


func _frames(count: int) -> void:
	for i in count:
		await process_frame


func _tap(node_name: String) -> void:
	var node := _find(node_name) as Control
	_expect(node != null, "missing " + node_name)
	if node == null:
		return
	var at := node.get_global_rect().get_center()
	_touch(at, true)
	await _frames(2)
	_touch(at + Vector2(3, 2), false)  # a real finger moves a little
	await _frames(4)


func _touch(at: Vector2, down: bool) -> void:
	var event := InputEventScreenTouch.new()
	event.position = at
	event.pressed = down
	Input.parse_input_event(event)


func _drag(from: Vector2, to: Vector2) -> void:
	_touch(from, true)
	await process_frame
	var last := from
	for step in 8:
		var drag := InputEventScreenDrag.new()
		drag.position = from.lerp(to, (step + 1) / 8.0)
		drag.relative = drag.position - last
		Input.parse_input_event(drag)
		last = drag.position
		await process_frame
	_touch(to, false)
	await process_frame


func _expect(condition: bool, message: String) -> void:
	if not condition:
		failures.append(message)
