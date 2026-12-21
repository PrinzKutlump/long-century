extends VBoxContainer

signal page_requested(page: String)

const TOPICS := ["over", "eco", "war", "navy", "dip", "pol", "tech", "news"]
const TARGETS := {"war": "mil", "navy": "mil"}
const COACH_TOPICS := ["over", "news", "nat", "eco", "mil", "dip"]
const PREFERENCES := "user://guide.cfg"
const TUTORIAL_TOTAL_STEPS := 4
const TUTORIAL_PAGES := ["nat"]
const TUTORIAL_TEXT := {
	"TUT_TITLE": "Guided tour",
	"TUT_STEP_1_TITLE": "Find your nation",
	"TUT_STEP_1_BODY": "Open your Nation sheet to see who you lead and what you own.",
	"TUT_STEP_1_ACTION": "Open Nation",
	"TUT_NEXT": "Next",
	"TUT_SKIP": "Skip tutorial",
	"TUT_DONE": "Tour complete.",
}

var _preferences := ConfigFile.new()
var _preferences_loaded := false
var _coach: VBoxContainer
var _tutorial: VBoxContainer


func _ready() -> void:
	_load_preferences()
	_install_tutorial_text()
	_add_text(self, tr("GN_GUIDE"))
	_coach = VBoxContainer.new()
	add_child(_coach)
	_tutorial = VBoxContainer.new()
	_tutorial.name = "TutorialCard"
	_tutorial.add_theme_constant_override("separation", 6)
	add_child(_tutorial)
	for topic in TOPICS:
		var key: String = "GN_GUIDE_" + topic.to_upper()
		_add_text(self, tr(key))
		_add_text(self, tr(key + "_BODY"))
		_add_button(self, tr(key + "_ACTION"), func(): page_requested.emit(TARGETS.get(topic, topic)))
	_add_text(self, tr("GN_TIPS"))
	_add_button(self, tr("GN_SHOW_TIPS"), _reset_tips)


func show_coach(topic: String, month: int) -> void:
	for child in _coach.get_children():
		_coach.remove_child(child)
		child.queue_free()
	if topic not in COACH_TOPICS or month > 36 or _preferences.get_value("tips", "all", false):
		return
	if _preferences.get_value("tips", topic, false):
		return
	var key := "GN_COACH_" + topic.to_upper()
	_add_text(_coach, tr(key))
	_add_text(_coach, tr(key + "_BODY"))
	_add_button(_coach, tr("GN_GOT_IT"), _dismiss_tip.bind(topic))
	_add_button(_coach, tr("GN_HIDE_TIPS"), _dismiss_tip.bind("all"))


func _dismiss_tip(key: String) -> void:
	_preferences.set_value("tips", key, true)
	_preferences.save(PREFERENCES)
	show_coach("", 0)


func _reset_tips() -> void:
	_preferences.clear()
	_preferences.save(PREFERENCES)
	show_coach("over", 0)


func _load_preferences() -> void:
	if _preferences_loaded:
		return
	_preferences.load(PREFERENCES)
	_preferences_loaded = true


func _install_tutorial_text() -> void:
	var translation := Translation.new()
	translation.locale = "en"
	for key in TUTORIAL_TEXT:
		translation.add_message(key, TUTORIAL_TEXT[key])
	TranslationServer.add_translation(translation)


func _tut(key: String) -> String:
	var translated := tr(key)
	return translated if translated != key else str(TUTORIAL_TEXT.get(key, key))


## Tutorial step (0-4): 0 is the first step, 4 means all steps are complete.
func tutorial_step() -> int:
	_load_preferences()
	return int(_preferences.get_value("tutorial", "step", 0))


## Shows the current tutorial step card when it is due (new campaign, month <= 36).
func show_tutorial(month: int) -> void:
	_load_preferences()
	_clear_tutorial()
	if month > 36:
		return
	if bool(_preferences.get_value("tutorial", "done", false)) or bool(_preferences.get_value("tutorial", "skipped", false)):
		return
	var step := tutorial_step()
	if step < 0 or step >= TUTORIAL_PAGES.size():
		return
	var number := step + 1
	_add_text(_tutorial, _tut("TUT_TITLE"))
	_add_text(_tutorial, _tut("TUT_STEP_%d_TITLE" % number))
	_add_text(_tutorial, _tut("TUT_STEP_%d_BODY" % number))
	var page: String = TUTORIAL_PAGES[step]
	_add_button(_tutorial, _tut("TUT_STEP_%d_ACTION" % number), func(): tutorial_action(page))
	_add_button(_tutorial, _tut("TUT_SKIP"), skip_tutorial)


## Records the agreed action for the current step, emits the page and advances one step.
func tutorial_action(page: String) -> void:
	_load_preferences()
	if bool(_preferences.get_value("tutorial", "done", false)) or bool(_preferences.get_value("tutorial", "skipped", false)):
		return
	var step := tutorial_step()
	if step < 0 or step >= TUTORIAL_PAGES.size() or page != TUTORIAL_PAGES[step]:
		return
	page_requested.emit(page)
	_preferences.set_value("tutorial", "step", step + 1)
	if step + 1 >= TUTORIAL_TOTAL_STEPS:
		_preferences.set_value("tutorial", "done", true)
	_preferences.save(PREFERENCES)
	_clear_tutorial()


func skip_tutorial() -> void:
	_load_preferences()
	_preferences.set_value("tutorial", "skipped", true)
	_preferences.save(PREFERENCES)
	_clear_tutorial()


func _clear_tutorial() -> void:
	if not is_instance_valid(_tutorial):
		return
	for child in _tutorial.get_children():
		_tutorial.remove_child(child)
		child.queue_free()


func _add_text(parent: VBoxContainer, copy: String) -> void:
	var label := Label.new()
	label.autowrap_mode = TextServer.AUTOWRAP_WORD_SMART
	label.text = copy
	parent.add_child(label)


func _add_button(parent: VBoxContainer, copy: String, action: Callable) -> void:
	var button := Button.new()
	button.custom_minimum_size = Vector2(44, 44)
	button.text_overrun_behavior = TextServer.OVERRUN_TRIM_ELLIPSIS
	button.text = copy
	button.pressed.connect(action)
	parent.add_child(button)
