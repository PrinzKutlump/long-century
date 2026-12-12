extends VBoxContainer

signal page_requested(page: String)

const TOPICS := ["over", "eco", "war", "navy", "dip", "pol", "tech", "news"]
const TARGETS := {"war": "mil", "navy": "mil"}
const COACH_TOPICS := ["over", "news", "nat", "eco", "mil", "dip"]
const PREFERENCES := "user://guide.cfg"

var _preferences := ConfigFile.new()
var _coach: VBoxContainer


func _ready() -> void:
	_preferences.load(PREFERENCES)
	_add_text(self, tr("GN_GUIDE"))
	_coach = VBoxContainer.new()
	add_child(_coach)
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
