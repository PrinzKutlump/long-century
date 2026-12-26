extends SceneTree

## UI4b-UI4e (#1495-#1498): tutorial steps 1-4 complete on the agreed action and persist in guide.cfg.

const GUIDE = preload("res://ui/guide.gd")
const SHELL = preload("res://ui/shell.tscn")
const SHELL_PAGES = preload("res://ui/shell_pages.gd")
const ENGLISH = preload("res://ui/strings.en.translation")
const PREF_PATH := "user://guide.cfg"
const FORBIDDEN := ["minister", "mission: ", "Methods", "odds", "Military"]
const WORDS_PAGE := {
	"Open Nation": "nat", "Open Economy": "eco", "Open Army": "mil",
	"Open the World page": "dip", "Open Reform": "pol", "Open Research": "research", "Open News": "news",
}
var failures: Array[String] = []


func _initialize() -> void:
	call_deferred("_run")


func _run() -> void:
	_remove_prefs()
	TranslationServer.add_translation(ENGLISH)
	_check_guide_copy()
	var host := root.get_node_or_null("CampaignHost")
	_expect(host != null, "campaign host was not started")
	if host != null:
		await _check_guide_actions(host)
	var guide: Node = GUIDE.new()
	root.add_child(guide)
	await process_frame
	var pages: Array = []
	guide.page_requested.connect(func(page: String) -> void: pages.append(page))
	guide.show_tutorial(0)
	var card: Node = guide.find_child("TutorialCard", true, false)
	_expect(card != null and card.get_child_count() == 5, "step 1 card should show title, body, action and skip")
	guide.tutorial_action("eco")
	_expect(pages.is_empty() and guide.tutorial_step() == 0, "wrong page must not complete step 1")
	var action := _button(card, tr("TUT_STEP_1_ACTION"))
	_expect(action != null, "step 1 action button missing")
	if action != null:
		action.pressed.emit()
	await process_frame
	_expect(pages == ["nat"], "step 1 action should request nat page")
	_expect(guide.tutorial_step() == 1, "step 1 should advance to step 2")
	guide.queue_free()
	await process_frame
	var reloaded: Node = GUIDE.new()
	root.add_child(reloaded)
	await process_frame
	_expect(reloaded.tutorial_step() == 1, "step 1 progress should persist in guide.cfg")
	reloaded.page_requested.connect(func(page: String) -> void: pages.append(page))
	reloaded.show_tutorial(0)
	var card2: Node = reloaded.find_child("TutorialCard", true, false)
	_expect(card2 != null and card2.get_child_count() == 5, "step 2 card should show after step 1")
	reloaded.tutorial_action("mil")
	_expect(pages == ["nat"] and reloaded.tutorial_step() == 1, "wrong page must not complete step 2")
	var action2 := _button(card2, tr("TUT_STEP_2_ACTION"))
	_expect(action2 != null, "step 2 action button missing")
	if action2 != null:
		action2.pressed.emit()
	await process_frame
	_expect(pages == ["nat", "eco"], "step 2 action should request eco page")
	_expect(reloaded.tutorial_step() == 2, "step 2 should advance to step 3")
	reloaded.queue_free()
	await process_frame
	var after_two: Node = GUIDE.new()
	root.add_child(after_two)
	await process_frame
	_expect(after_two.tutorial_step() == 2, "step 2 progress should persist in guide.cfg")
	after_two.page_requested.connect(func(page: String) -> void: pages.append(page))
	after_two.show_tutorial(0)
	var card3: Node = after_two.find_child("TutorialCard", true, false)
	_expect(card3 != null and card3.get_child_count() == 5, "step 3 card should show after step 2")
	after_two.tutorial_action("pol")
	_expect(pages == ["nat", "eco"] and after_two.tutorial_step() == 2, "wrong page must not complete step 3")
	var action3 := _button(card3, tr("TUT_STEP_3_ACTION"))
	_expect(action3 != null, "step 3 action button missing")
	if action3 != null:
		action3.pressed.emit()
	await process_frame
	_expect(pages == ["nat", "eco", "mil"], "step 3 action should request mil page")
	_expect(after_two.tutorial_step() == 3, "step 3 should advance to step 4")
	after_two.queue_free()
	await process_frame
	var after_three: Node = GUIDE.new()
	root.add_child(after_three)
	await process_frame
	_expect(after_three.tutorial_step() == 3, "step 3 progress should persist in guide.cfg")
	after_three.page_requested.connect(func(page: String) -> void: pages.append(page))
	after_three.show_tutorial(0)
	var card4: Node = after_three.find_child("TutorialCard", true, false)
	_expect(card4 != null and card4.get_child_count() == 5, "step 4 card should show after step 3")
	after_three.tutorial_action("mil")
	_expect(pages == ["nat", "eco", "mil"] and after_three.tutorial_step() == 3, "wrong page must not complete step 4")
	var action4 := _button(card4, tr("TUT_STEP_4_ACTION"))
	_expect(action4 != null, "step 4 action button missing")
	if action4 != null:
		action4.pressed.emit()
	await process_frame
	_expect(pages == ["nat", "eco", "mil", "pol"], "step 4 action should request pol page")
	_expect(after_three.tutorial_step() == 4, "step 4 should complete the tutorial")
	after_three.queue_free()
	await process_frame
	var after_four: Node = GUIDE.new()
	root.add_child(after_four)
	await process_frame
	_expect(after_four.tutorial_step() == 4, "step 4 progress should persist in guide.cfg")
	after_four.show_tutorial(0)
	_expect(after_four.find_child("TutorialCard", true, false).get_child_count() == 0,
		"completed step 4 should not show again")
	after_four.queue_free()
	await process_frame
	_remove_prefs()
	var skipper: Node = GUIDE.new()
	root.add_child(skipper)
	await process_frame
	skipper.show_tutorial(0)
	skipper.skip_tutorial()
	_expect(skipper.find_child("TutorialCard", true, false).get_child_count() == 0, "skip should hide card")
	skipper.queue_free()
	await process_frame
	var after_skip: Node = GUIDE.new()
	root.add_child(after_skip)
	await process_frame
	after_skip.show_tutorial(0)
	_expect(after_skip.find_child("TutorialCard", true, false).get_child_count() == 0, "skip should persist")
	after_skip.queue_free()
	await process_frame
	_remove_prefs()
	for failure in failures:
		push_error(failure)
	print("guide_test: %d failure(s)" % failures.size())
	quit(0 if failures.is_empty() else 1)


func _remove_prefs() -> void:
	if FileAccess.file_exists(PREF_PATH):
		DirAccess.remove_absolute(ProjectSettings.globalize_path(PREF_PATH))


func _button(parent: Node, caption: String) -> Button:
	for child in parent.get_children():
		if child is Button and child.text == caption:
			return child
	return null


## N20: guide copy promises nothing missing from the game.
func _check_guide_copy() -> void:
	var file := FileAccess.open("res://ui/strings.csv", FileAccess.READ)
	_expect(file != null, "strings.csv missing")
	if file == null:
		return
	var checked := 0
	while not file.eof_reached():
		var row := file.get_csv_line()
		if row.size() < 2 or not row[0].begins_with("GN_GUIDE_"):
			continue
		checked += 1
		for word: String in FORBIDDEN:
			_expect(not row[1].contains(word), "%s still says %s" % [row[0], word])
	_expect(checked >= 8, "no GN_GUIDE texts checked")


## N20: every _ACTION button on a real shell opens the page its words name.
func _check_guide_actions(host: Node) -> void:
	Input.set_emulate_touch_from_mouse(true)
	for target: Vector2i in [Vector2i(915, 412), Vector2i(640, 360)]:
		for text_scale: float in [1.0, 1.25]:
			await _check_guide_shell(host, target, text_scale)


func _check_guide_shell(host: Node, target: Vector2i, text_scale: float) -> void:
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
		await _tap(skip)
	await _frames(1)
	for index in GUIDE.TOPICS.size():
		var topic: String = GUIDE.TOPICS[index]
		var key := "GN_GUIDE_%s_ACTION" % topic.to_upper()
		shell.open_campaign_page("guide")
		await _frames(2)
		var page := shell._campaign_page as Control
		_expect(shell.get_node("Sheet").visible and page != null, context + ": guide page did not open")
		if page == null:
			continue
		var buttons: Array[Button] = []
		for child in page.get_children():
			if child is Button:
				buttons.append(child)
		_expect(buttons.size() == GUIDE.TOPICS.size() + 1, context + ": guide has %d buttons" % buttons.size())
		if index >= buttons.size():
			continue
		var button := buttons[index]
		var caption := tr(key)
		_expect(button.text == caption, context + ": topic %s says %s" % [topic, button.text])
		var named: String = WORDS_PAGE.get(caption, "")
		_expect(named != "" and GUIDE.TARGETS.get(topic, topic) == named and SHELL_PAGES.PAGES.has(named),
			context + ": %s names no existing page" % caption)
		await _scroll_to(button)
		_expect(Rect2(Vector2.ZERO, Vector2(target)).grow(1.0).encloses(button.get_global_rect()),
			context + ": %s off screen %s" % [caption, button.get_global_rect()])
		for control in page.find_children("*", "Control", true, false):
			if control.is_visible_in_tree():
				var rect: Rect2 = control.get_global_rect()
				_expect(rect.position.x >= -1.0 and rect.end.x <= target.x + 1.0,
					context + ": %s overruns the width" % control.name)
		if named == "" or not SHELL_PAGES.PAGES.has(named):
			continue
		await _tap(button)
		await _frames(2)
		var entry: Dictionary = SHELL_PAGES.PAGES[named]
		var opened := shell._campaign_page as Control
		_expect(opened != null and opened != page and opened.get_script() == entry["script"],
			context + ": %s did not open page %s" % [caption, named])
	shell.free()
	await _frames(2)


func _scroll_to(button: Button) -> void:
	var parent := button.get_parent()
	while parent != null and not parent is ScrollContainer:
		parent = parent.get_parent()
	if parent is ScrollContainer:
		(parent as ScrollContainer).ensure_control_visible(button)
	await _frames(2)


func _tap(control: Control) -> void:
	var at := root.get_final_transform() * control.get_global_rect().get_center()
	await _touch(at, true)
	await _frames(1)
	var drag := InputEventScreenDrag.new()
	drag.position = at + Vector2(2, 4)
	drag.relative = Vector2(2, 4)
	Input.parse_input_event(drag)
	await _frames(1)
	await _touch(at + Vector2(2, 4), false)
	await _frames(2)


func _touch(at: Vector2, pressed: bool) -> void:
	var event := InputEventScreenTouch.new()
	event.position = at
	event.pressed = pressed
	Input.parse_input_event(event)
	await _frames(2)


func _frames(count: int) -> void:
	for index in count:
		await process_frame


func _expect(condition: bool, message: String) -> void:
	if not condition:
		failures.append(message)
