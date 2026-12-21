extends SceneTree

## UI4b (#1495): tutorial step 1 completes on the agreed action and persists in guide.cfg.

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
	reloaded.show_tutorial(0)
	_expect(reloaded.find_child("TutorialCard", true, false).get_child_count() == 0, "finished step should not show again")
	reloaded.queue_free()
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
