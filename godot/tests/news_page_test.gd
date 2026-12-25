extends SceneTree

## NEWS2 (#2015): the News page on a live Ottoman campaign, worked by real finger events at
## 915x412 and 640x360: Menu, News, the three tabs, a swipe, "Read and answer" and close.

const SHELL = preload("res://ui/shell.tscn")
var _failures: Array[String] = []
var _shell: Control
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
		for text_scale: float in [1.0, 1.25]:
			await _check(size, text_scale)
	for failure in _failures:
		push_error(failure)
	print("news_page_test: %d failure(s)" % _failures.size())
	quit(0 if _failures.is_empty() else 1)


func _check(size: Vector2i, text_scale: float) -> void:
	_context = "%s @ %d%% text: " % [size, roundi(text_scale * 100.0)]
	root.size = size
	root.content_scale_mode = Window.CONTENT_SCALE_MODE_DISABLED
	_host.call("StartNewGame", 7, "OTT")
	_shell = SHELL.instantiate()
	_shell.map_scene = null
	_shell.theme = _shell.theme.duplicate()
	_shell.theme.default_font_size = roundi(_shell.theme.default_font_size * text_scale)
	root.add_child(_shell)
	_shell.set_process(false)
	await _frames(6)
	# Play on until a month has something to print (nearly half of them are quiet).
	for month in 40:
		_host.call("ClockResume")
		_shell.call("clock_step_now", 100.0)
		if month >= 11 and not (_host.call("GetCampaignView")["paper"]["stories"] as Array).is_empty():
			break
	_host.call("ClockPause")
	var view: Dictionary = _host.call("GetCampaignView")
	view["decision"] = null
	_shell.set_campaign_view(view)
	await _frames(6)
	var sheet := _shell.get_node("Sheet") as Control

	await _tap(_shell.get_node("TopRight/Menu"))
	await _tap(_entry(sheet, "News"))
	var page: Control = _shell.get("_campaign_page")
	_expect(page != null and page.name == "NewsPage", "the Menu opens the News page")
	_expect(Rect2(Vector2.ZERO, Vector2(size)).encloses(sheet.get_global_rect()), "panel is on screen")
	var masthead := sheet.find_child("Masthead", true, false) as Label
	var paper: Dictionary = view["paper"]
	_expect(masthead != null and masthead.text == "The %s Gazette" % paper["masthead"], "the paper has its masthead")
	_expect(not (paper["stories"] as Array).is_empty(), "play gives the paper a story")
	_expect(sheet.find_child("Markets", true, false) != null, "the paper has its markets column")
	_check_width(sheet)
	_check_inside(sheet, size)
	_check_labels(sheet)

	var quiet := view.duplicate(true)
	quiet["paper"]["stories"] = []
	_shell.set_campaign_view(quiet)
	await _frames(4)
	_expect((sheet.find_child("Headline", true, false) as Label).text == "A QUIET MONTH", "a quiet month says so")
	_expect(sheet.find_child("LastHeard", true, false) != null, "a quiet month shows what was last heard")

	# A card waits: the Letters tab counts it, and its button opens the decision card.
	var waiting := view.duplicate(true)
	waiting["decision"] = {"title": "A test letter", "month": 11, "txt": "Please answer.",
		"history": "", "opts": [{"k": "yes", "label": "Yes", "txt": ""}]}
	_shell.set("_decision_set_aside", true)
	_shell.set_campaign_view(waiting)
	await _frames(4)
	var letters := sheet.find_child("TabLetters", true, false) as Button
	_expect(letters.text == "Letters (1)", "Letters counts the waiting card, got " + letters.text)
	await _tap(letters)
	_expect(sheet.find_child("Letter", true, false) != null, "the waiting letter is shown")
	_check_labels(sheet)
	var answer := sheet.find_child("Answer", true, false) as Button
	_expect(answer != null and answer.size.y >= 44, "the answer button is at least 44 tall")
	(sheet.get_node("Body/Scroll") as ScrollContainer).ensure_control_visible(answer)
	await _frames(3)
	await _tap(answer, Vector2(4, 3))
	var card: Control = _shell.get("_event_card")
	_expect(card != null and card.visible, "Read and answer opens the decision card")
	if card != null:
		card.hide()
		_shell.call("_on_decision_set_aside")
	_shell.set_campaign_view(view)
	await _frames(4)
	_expect((sheet.find_child("TabLetters", true, false) as Button).text == "Letters", "the count goes away")

	# Your story: seeded lines so there is enough to swipe.
	var long := view.duplicate(true)
	for month in 14:
		(long["story"] as Array).append({"month": month, "title": "Line %d" % month, "choice": "", "category": "war"})
	_shell.set_campaign_view(long)
	await _frames(4)
	await _tap(sheet.find_child("TabStory", true, false))
	var scroll := sheet.get_node("Body/Scroll") as ScrollContainer
	var middle := scroll.get_global_rect().get_center()
	await _drag(middle + Vector2(0, 80), middle - Vector2(0, 80))
	_expect(scroll.scroll_vertical > 0, "a swipe scrolls your story")
	_check_width(sheet)
	_check_labels(sheet)
	await _filter_checks(sheet, view, size)
	await _tap(sheet.find_child("TabPaper", true, false))
	_expect(scroll.scroll_vertical == 0 and sheet.find_child("Paper", true, false) != null, "back to the paper")
	await _tap(sheet.get_node("Body/Header/Close"))
	_expect(not sheet.visible, "the close button shuts the page")
	await _tap(_shell.get_node("TopRight/Menu"))
	await _tap(_entry(sheet, "News"))
	sheet = _shell.get_node("Sheet") as Control
	await _tap(sheet.find_child("TabStory", true, false))
	_expect(_filter_button(sheet, "all").theme_type_variation == "Primary",
		"a newly opened News page did not start at All")
	_check_inside(sheet, size)
	_check_labels(sheet)
	_shell.free()


func _check_width(sheet: Control) -> void:
	var bounds := sheet.get_global_rect()
	for control: Control in sheet.find_children("*", "Control", true, false):
		if control.is_visible_in_tree() and control.get_global_rect().end.x > bounds.end.x + 1.0:
			_expect(false, "%s overruns the panel" % control.name)


func _check_inside(sheet: Control, size: Vector2i) -> void:
	for control: Control in sheet.find_children("*", "Control", true, false):
		if not control.is_visible_in_tree():
			continue
		var rect := control.get_global_rect()
		_expect(rect.position.x >= -1.0 and rect.end.x <= size.x + 1.0,
			"%s overruns the screen sideways: %s" % [control.name, rect])
		if not _in_scroll(control):
			_expect(rect.position.y >= -1.0 and rect.end.y <= size.y + 1.0,
				"%s overruns the screen vertically: %s" % [control.name, rect])


func _in_scroll(control: Control) -> bool:
	var node := control.get_parent()
	while node != null and node != _shell:
		if node is ScrollContainer:
			return true
		node = node.get_parent()
	return false


func _check_labels(page: Control) -> void:
	for label: Label in page.find_children("*", "Label", true, false):
		if label.is_visible_in_tree():
			var font_size := label.get_theme_font_size("font_size")
			_expect(font_size >= 12, "label %s has font size %d" % [label.name, font_size])


func _filter_button(sheet: Control, id: String) -> Button:
	return sheet.find_child("Filter_" + id, true, false) as Button


func _story_titles(sheet: Control) -> Array:
	var titles: Array = []
	for label: Label in sheet.find_children("EntryTitle", "Label", true, false):
		if label.is_visible_in_tree():
			titles.append(label.text)
	return titles


func _filter_checks(sheet: Control, view: Dictionary, size: Vector2i) -> void:
	var story: Array = []
	var index := 0
	for pair: Array in [["war", "War"], ["diplomacy", "Diplomacy"], ["politics", "Politics"],
			["economy", "Economy"], ["science", "Science"], ["choice", "Choice"]]:
		for n in 2:
			story.append({"month": 20 - index, "title": "%s %d" % [pair[1], n + 1],
				"choice": "x" if pair[0] == "choice" else "", "category": pair[0]})
			index += 1
	var view_a := view.duplicate(true)
	view_a["decision"] = null
	view_a["story"] = story
	_shell.set_campaign_view(view_a)
	await _frames(2)
	(sheet.get_node("Body/Scroll") as ScrollContainer).scroll_vertical = 0
	await _frames(2)
	var all_titles := _story_titles(sheet)
	_expect(all_titles.size() == 12, "All shows %d story rows, wanted 12" % all_titles.size())
	_expect(_filter_button(sheet, "all").theme_type_variation == "Primary", "All is not chosen first")
	var widths: Array[float] = []
	for id: String in ["all", "war", "world", "works"]:
		var button := _filter_button(sheet, id)
		_expect(button != null and button.is_visible_in_tree(), "Filter_%s is missing" % id)
		widths.append(button.size.x)
		_expect(button.size.y >= 48.0, "Filter_%s is %s high" % [id, button.size.y])
	_expect(widths.max() - widths.min() <= 2.0, "filter buttons are not equal width: %s" % [widths])
	_check_inside(sheet, size)
	var expected := {
		"war": ["War 1", "War 2"],
		"world": ["Diplomacy 1", "Diplomacy 2", "Politics 1", "Politics 2"],
		"works": ["Economy 1", "Economy 2", "Science 1", "Science 2"],
	}
	for id: String in ["war", "world", "works"]:
		await _tap(_filter_button(sheet, id))
		var shown := _story_titles(sheet)
		var want: Array = expected[id]
		_expect(shown.size() == want.size() and shown.all(func(t: String): return t in want)
			and want.all(func(t: String): return t in shown),
			"%s filter shows %s, wanted %s" % [id, shown, want])
		_expect(_filter_button(sheet, id).theme_type_variation == "Primary", "%s is not chosen" % id)
		_check_inside(sheet, size)
		var refreshed: Dictionary = view_a.duplicate(true)
		refreshed["month"] = int(refreshed.get("month", 0)) + 1
		_shell.set_campaign_view(refreshed)
		await _frames(4)
		_expect(_story_titles(sheet) == shown, "%s filter did not survive a new view" % id)
		_expect(_filter_button(sheet, id).theme_type_variation == "Primary",
			"%s lost its chosen look after refresh" % id)
	await _tap(_filter_button(sheet, "all"))
	var back := _story_titles(sheet)
	_expect(back.size() == 12 and back.all(func(t: String): return t in all_titles),
		"All did not bring back every row: %s" % [back])
	# 70 newer economy rows cannot push the one old war row out of the War filter.
	var newer: Array = []
	for i in 70:
		newer.append({"month": 80 - i, "title": "Works %d" % i, "choice": "", "category": "economy"})
	newer.append({"month": 5, "title": "The one war", "choice": "", "category": "war"})
	var big: Dictionary = view_a.duplicate(true)
	big["story"] = newer
	_shell.set_campaign_view(big)
	await _frames(4)
	await _tap(_filter_button(sheet, "war"))
	_expect(_story_titles(sheet) == ["The one war"],
		"War filter after 70 newer economy rows shows %s" % [_story_titles(sheet)])
	await _tap(_filter_button(sheet, "world"))
	var no_match := sheet.find_child("NoMatch", true, false) as Label
	_expect(no_match != null and no_match.text == tr("NEWS_NO_MATCH"),
		"an empty filter does not say NEWS_NO_MATCH")
	_check_inside(sheet, size)
	_check_labels(sheet)


func _entry(sheet: Control, part: String) -> Button:
	for button: Button in sheet.get_node("Body/Scroll/SheetHost").find_children("*", "Button", true, false):
		if button.text.begins_with(part):
			return button
	return null


func _frames(count: int) -> void:
	for _index in count:
		await process_frame


func _touch(at: Vector2, pressed: bool) -> void:
	var event: InputEventScreenTouch = InputEventScreenTouch.new()
	event.position = at
	event.pressed = pressed
	Input.parse_input_event(event)


func _move(from: Vector2, to: Vector2) -> void:
	for step in range(1, 7):
		var event := InputEventScreenDrag.new()
		event.position = from.lerp(to, step / 6.0)
		event.relative = (to - from) / 6.0
		Input.parse_input_event(event)


func _drag(from: Vector2, to: Vector2) -> void:
	_touch(from, true)
	await _frames(2)
	_move(from, to)
	await _frames(2)
	_touch(to, false)
	await _settle()


func _settle() -> void:
	await create_timer(0.3).timeout
	await _frames(3)


func _tap(control: Control, wobble := Vector2.ZERO) -> void:
	_expect(control != null and control.is_visible_in_tree(), "control to tap is on screen")
	if control == null:
		return
	var at := control.get_global_rect().get_center()
	_touch(at, true)
	await _frames(2)
	if wobble != Vector2.ZERO:
		_move(at, at + wobble)
		await _frames(1)
	_touch(at + wobble, false)
	await _settle()


func _expect(condition: bool, message: String) -> void:
	if not condition:
		_failures.append(_context + message)
