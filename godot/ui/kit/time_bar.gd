extends HBoxContainer
## The pause and speed keys. Time stops while a panel is open (hold) and a "Time paused" tag takes their place.

const T = preload("res://ui/kit/tokens.gd")
const PARTS = preload("res://ui/kit/parts.gd")
const SPEEDS := [1, 2, 3]

var tag: PanelContainer
var _pause: Button
var _buttons: Dictionary = {}
var _held := false  # a panel is open
var _resume := false  # the clock was running when the panel stopped it


func build() -> void:
	name = "SpeedBar"
	add_theme_constant_override("separation", 4)
	_pause = _key("Pause", tr("CLK_PAUSE"))
	_pause.toggle_mode = true
	_pause.pressed.connect(_toggle)
	var group := ButtonGroup.new()
	for speed: int in SPEEDS:
		var button := _key("Speed%d" % speed, tr("CLK_SPEED_%d" % speed))
		button.toggle_mode = true
		button.button_group = group
		button.pressed.connect(_set_speed.bind(speed))
		_buttons[speed] = button
	tag = PanelContainer.new()
	tag.name = "TimePaused"
	tag.theme_type_variation = "Chip"
	tag.mouse_filter = Control.MOUSE_FILTER_IGNORE
	tag.visible = false
	var words := PARTS.label(tr("UI_TIME_PAUSED"), "Small", "Words")
	words.vertical_alignment = VERTICAL_ALIGNMENT_CENTER
	tag.add_child(words)
	sync()


func hold(open: bool) -> void:
	if open == _held:
		return
	_held = open
	visible = not open
	tag.visible = open
	var host := _host()
	if open:
		_resume = false
		sync()
	elif _resume and host != null:
		host.call("ClockResume")
		sync()


## War or danger: stop the clock, and do not let a closing panel or an answered card start it again.
func stop() -> void:
	var host := _host()
	if host == null:
		return
	_resume = false
	host.call("ClockStop")
	sync()


## Mirrors the host clock. A card that resumes the clock behind an open panel is stopped again here.
func sync() -> void:
	var host := _host()
	if host == null or _pause == null:
		return
	var state: Dictionary = host.call("ClockState")
	if _held and not bool(state.get("paused", true)):
		host.call("ClockPause")
		_resume = true
		state = host.call("ClockState")
	_pause.button_pressed = bool(state.get("paused", true))
	var speed := int(state.get("speed", 1))
	for key: int in _buttons:
		(_buttons[key] as Button).button_pressed = key == speed


func _host() -> Node:
	return get_node_or_null("/root/CampaignHost") if is_inside_tree() else null


func _key(node_name: String, caption: String) -> Button:
	var button := PARTS.button(caption, "Rail", node_name)
	button.custom_minimum_size = Vector2(T.TOUCH, T.TOUCH)
	add_child(button)
	return button


func _toggle() -> void:
	var host := _host()
	if host == null:
		return
	host.call("ClockResume" if bool(host.call("ClockState").get("paused", true)) else "ClockPause")
	sync()


func _set_speed(speed: int) -> void:
	var host := _host()
	if host == null:
		return
	host.call("ClockSetSpeed", speed)
	host.call("ClockResume")  # choosing a speed starts time
	sync()
