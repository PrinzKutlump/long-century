extends SceneTree

## UI4b-UI4e (#1495-#1498): tutorial steps 1-4 complete on the agreed action and persist in guide.cfg.

const GUIDE = preload("res://ui/guide.gd")
const PREF_PATH := "user://guide.cfg"
var failures: Array[String] = []


func _initialize() -> void:
	call_deferred("_run")


func _run() -> void:
	_remove_prefs()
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


func _expect(condition: bool, message: String) -> void:
	if not condition:
		failures.append(message)
