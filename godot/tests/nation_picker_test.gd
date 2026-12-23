extends SceneTree

## PLAY1b (#2073), old look (B602): the title page with the nation cards under it, driven by real
## InputEventScreenTouch / InputEventScreenDrag events.

const TITLE = preload("res://ui/title.tscn")
const ENGLISH = preload("res://ui/strings.en.translation")
var failures: Array[String] = []


func _initialize() -> void:
	call_deferred("_run")


func _run() -> void:
	TranslationServer.add_translation(ENGLISH)
	Input.set_emulate_touch_from_mouse(true)
	var host := root.get_node_or_null("CampaignHost")
	if host == null:
		failures.append("campaign host was not started")
	else:
		for target: Vector2i in [Vector2i(915, 412), Vector2i(640, 360)]:
			await _check(host, target)
		await _check_start(host)
	for failure in failures:
		push_error(failure)
	print("nation_picker_test: %d failure(s)" % failures.size())
	quit(0 if failures.is_empty() else 1)


func _open(target: Vector2i) -> Control:
	root.size = target
	root.content_scale_size = target
	change_scene_to_packed(TITLE)
	await scene_changed
	await _frames(3)
	return current_scene as Control


func _check(host: Node, target: Vector2i) -> void:
	host.call("StartNewGame", 7)
	var hash_before := str(host.call("GetCoreHash"))
	var nations: Array = host.call("ListNations")
	var title := await _open(target)
	var context := str(target)
	for node_name: String in ["Skyline", "Heading", "Intro", "Settings", "Filter_hard", "Section_great", "Row_OTT"]:
		_expect(title.find_child(node_name, true, false) != null, "%s: %s missing" % [context, node_name])
	var cards := title.find_children("Card_*", "PanelContainer", true, false)
	_expect(cards.size() == nations.size(), "%s: %d cards for %d nations" % [context, cards.size(), nations.size()])
	for card: Control in cards:
		var rect := card.get_global_rect()
		_expect(rect.position.x >= -0.5 and rect.end.x <= target.x + 0.5 and rect.size.y >= 48.0,
			"%s: %s out of bounds %s" % [context, card.name, rect])
	var scroll := title.find_child("Scroll", true, false) as ScrollContainer
	# A finger on the skyline scrolls the page down to the cards.
	await _swipe(Vector2(target.x * 0.5, target.y - 40), Vector2(0, -(target.y - 80)))
	_expect(scroll.scroll_vertical > 100, "%s: swipe did not scroll the title (%d)" % [context, scroll.scroll_vertical])
	# Difficulty pill by finger.
	var hard := title.find_child("Filter_hard", true, false) as Button
	scroll.ensure_control_visible(hard)
	await _frames(3)
	await _tap(hard)
	cards = title.find_children("Card_*", "PanelContainer", true, false)
	_expect(cards.size() > 0 and cards.size() < nations.size(), "%s: Hard shows %d" % [context, cards.size()])
	for card: Control in cards:
		var word := card.find_child("Difficulty", true, false) as RichTextLabel
		_expect(word != null and str(word.get_meta("plain")) == "Hard", "%s: %s is not Hard" % [context, card.name])
	# A swipe that starts on a card must scroll and must not start a game.
	var row := title.find_child("Row_OTT", true, false) as Button
	scroll.ensure_control_visible(row)
	await _frames(3)
	var before := scroll.scroll_vertical
	await _swipe(row.get_global_rect().get_center(), Vector2(0, -120))
	_expect(scroll.scroll_vertical > before + 20, "%s: swipe over a card did not scroll" % context)
	_expect(current_scene == title and str(host.call("GetCoreHash")) == hash_before, "%s: swipe started a game" % context)


func _check_start(host: Node) -> void:
	var title := await _open(Vector2i(915, 412))
	var row := title.find_child("Row_OTT", true, false) as Button
	(title.find_child("Scroll", true, false) as ScrollContainer).ensure_control_visible(row)
	await _frames(3)
	await _tap(row)
	await _frames(5)
	var view: Dictionary = host.call("GetCampaignView")
	_expect(str(view.get("country", "")) == "OTT", "tap on the Ottoman card did not start OTT")
	_expect(current_scene != null and current_scene.scene_file_path == "res://ui/shell.tscn", "tap did not open the shell")


func _frames(count: int) -> void:
	for i in count:
		await process_frame


func _touch(at: Vector2, pressed: bool) -> void:
	var event := InputEventScreenTouch.new()
	event.position = at
	event.pressed = pressed
	Input.parse_input_event(event)
	await _frames(2)


func _tap(control: Control) -> void:
	var at := control.get_global_rect().get_center()
	await _touch(at, true)
	await _touch(at, false)
	await _frames(2)


func _swipe(from: Vector2, by: Vector2) -> void:
	await _touch(from, true)
	var last := from
	for step in range(1, 13):
		var drag := InputEventScreenDrag.new()
		drag.position = from + by * (step / 12.0)
		drag.relative = drag.position - last
		last = drag.position
		Input.parse_input_event(drag)
		await process_frame
	await _touch(from + by, false)
	await _frames(20)


func _expect(condition: bool, message: String) -> void:
	if not condition:
		failures.append(message)
