extends SceneTree

## N21: a refused peace offer is large and clear on the war scene, not repeated over the map.
## Run: godot --headless --path godot --script res://tests/war_answer_test.gd

const SHELL := preload("res://ui/shell.tscn")
const ENGLISH := preload("res://ui/strings.en.translation")
const TOKENS := preload("res://ui/kit/tokens.gd")
const JITTER := Vector2(2, 4)

var failures: Array[String] = []
var _wars := 0


func _initialize() -> void:
	create_timer(240.0).timeout.connect(func(): quit(1))
	call_deferred("_run")


func _run() -> void:
	Input.set_emulate_touch_from_mouse(true)
	TranslationServer.add_translation(ENGLISH)
	var host := root.get_node_or_null("CampaignHost")
	_expect(host != null, "campaign host was not started")
	if host != null:
		for target: Vector2i in [Vector2i(915, 412), Vector2i(640, 360)]:
			for text_scale: float in [1.0, 1.25]:
				await _check_answer(host, target, text_scale)
	for failure in failures:
		push_error(failure)
	print("war_answer_test: %d failure(s)" % failures.size())
	quit(0 if failures.is_empty() else 1)


func _check_answer(host: Node, target: Vector2i, text_scale: float) -> void:
	var context := "%s at %d%% text" % [target, roundi(text_scale * 100.0)]
	root.size = target
	root.content_scale_size = target
	host.call("ClockPause")
	host.call("StartNewGame", 7, "OTT")
	var shell := SHELL.instantiate()
	shell.theme = shell.theme.duplicate()
	shell.theme.default_font_size = roundi(shell.theme.default_font_size * text_scale)
	root.add_child(shell)
	current_scene = shell
	await _frames(3)
	var skip := shell.find_child("BubbleButton", true, false) as Button
	if skip != null and skip.is_visible_in_tree():
		skip.pressed.emit()
	await _frames(1)
	var war: Control = shell._war
	_expect(not war.active(), context + ": war scene with no war")
	_declare(host, shell, "EGY")
	await _frames(3)
	_expect(war.active(), context + ": no war scene")
	_skip_ahead(war, 3.0)
	await _frames(3)

	await _tap(war, "OfferTerms")
	await _tap(war, "Offer")
	var title := war.find_child("WarName", true, false) as Label
	var answer := war.find_child("Numbers", true, false) as Label
	var notice_node := shell.find_child("OrderNotice", true, false)
	var notice := (notice_node.find_child("Words", true, false) if notice_node != null and notice_node.find_child("Words", true, false) != null else notice_node) as Label
	_expect(title != null and title.text == tr("WAR_REFUSED"), context + ": title is not WAR_REFUSED")
	_expect(answer != null and answer.text != "", context + ": no answer text")
	_expect(notice != null and answer != null and notice.text == answer.text,
		context + ": answer is not the host's own text")
	if answer != null:
		_expect(answer.get_theme_font_size("font_size") >= 16, context + ": answer below 16 px")
		_expect(answer.get_theme_color("font_color") == TOKENS.BAD, context + ": refusal is not T.BAD")
		_expect(answer.get_visible_line_count() >= answer.get_line_count(), context + ": answer cut off")
		_expect(Rect2(Vector2.ZERO, Vector2(target)).grow(1.0).encloses(answer.get_global_rect()),
			context + ": answer off screen %s" % answer.get_global_rect())
	_expect(notice == null or not notice.is_visible_in_tree(), context + ": OrderNotice is still visible")

	var bounds := Rect2(Vector2.ZERO, Vector2(target)).grow(1.0)
	var bar := war.find_child("Bar", true, false) as Control
	_expect(bar != null and bounds.encloses(bar.get_global_rect()), context + ": bar off screen")
	if bar != null and answer != null:
		_expect(bar.get_global_rect().grow(1.0).encloses(answer.get_global_rect()),
			context + ": answer outside the bar")
	for control: Control in [title, answer]:
		if control != null:
			_expect(bounds.encloses(control.get_global_rect()), context + ": text off screen")
	for button: Button in war.find_children("*", "Button", true, false):
		if button.is_visible_in_tree():
			_expect(bounds.encloses(button.get_global_rect()), context + ": button off screen")
			_expect(button.size.x >= 48.0 and button.size.y >= 48.0, context + ": undersized button")

	await _tap(war, "Done")
	_expect(not war.active(), context + ": Done left the scene up")
	shell.free()
	await _frames(2)


func _declare(host: Node, shell: Control, enemy: String) -> void:
	_wars += 1
	var view: Dictionary = host.call("GetCampaignView")
	view["world"]["wars"].append({"id": "answer%d" % _wars, "att": [enemy], "def": ["OTT"], "ws": 0})
	view["nation"]["war"].append("answer%d" % _wars)
	shell.set_campaign_view(view)


func _skip_ahead(war: Control, seconds: float) -> void:
	for step in int(seconds * 10.0):
		war._process(0.1)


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
