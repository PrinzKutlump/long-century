extends PanelContainer
## A rate with − and +: label, value, effect and money line above; 48 high controls below.
## Sends changed once, on release or on a button press. It is updated in place, never rebuilt, so a
## month passing cannot take the slider from under a finger.

signal changed(value: int)

const T = preload("res://ui/kit/tokens.gd")
const PARTS = preload("res://ui/kit/parts.gd")
const DRAG = preload("res://ui/kit/drag_slider.gd")

var slider: HSlider
var holding := false
var _title: Label
var _value: Label
var _effect: Label
var _money: Label
var _minus: Button
var _plus: Button
var _shown := 0


## Node names: <id> (the row text), <id>Minus, <id>Slider, <id>Plus.
func _init(id: String = "Rate", maximum: int = 100) -> void:
	name = id + "Controls"
	theme_type_variation = "Card"
	var box := PARTS.column(2)
	add_child(box)
	var head := PARTS.row(6)
	box.add_child(head)
	_title = PARTS.label("", "Small", "Title")
	head.add_child(_title)
	_value = PARTS.label("", "Small", id)
	_value.add_theme_color_override("font_color", T.ACC)
	head.add_child(_value)
	_effect = PARTS.label("", "Muted", "Effect")
	_effect.size_flags_horizontal = Control.SIZE_EXPAND_FILL
	_effect.horizontal_alignment = HORIZONTAL_ALIGNMENT_RIGHT
	_effect.clip_text = true
	head.add_child(_effect)
	_money = PARTS.label("", "Small", "Money")
	head.add_child(_money)
	var line := PARTS.row()
	box.add_child(line)
	_minus = PARTS.button("−", "Flat", id + "Minus")
	_plus = PARTS.button("+", "Flat", id + "Plus")
	slider = DRAG.new()
	slider.name = id + "Slider"
	slider.max_value = maximum
	slider.step = 1
	slider.custom_minimum_size = Vector2(120, T.TOUCH)
	slider.size_flags_horizontal = Control.SIZE_EXPAND_FILL
	line.add_child(_minus)
	line.add_child(slider)
	line.add_child(_plus)
	_minus.pressed.connect(func(): changed.emit(_shown - 1))
	_plus.pressed.connect(func(): changed.emit(_shown + 1))
	slider.drag_started.connect(func(): holding = true)
	slider.value_changed.connect(_on_moved)
	slider.drag_ended.connect(_on_released)


func set_data(title: String, percent: int, effect: String = "", money: String = "", enabled: bool = true) -> void:
	_title.text = title
	_effect.text = effect
	_money.text = money
	_money.visible = not money.is_empty()
	slider.editable = enabled
	if holding:
		return
	_shown = percent
	slider.set_value_no_signal(percent)
	_value.text = "%d%%" % percent
	_minus.disabled = not enabled or percent <= slider.min_value
	_plus.disabled = not enabled or percent >= slider.max_value


func _on_moved(value: float) -> void:
	if holding:
		_value.text = "%d%%" % roundi(value)


func _on_released(value_changed: bool) -> void:
	holding = false
	var picked := roundi(slider.value)
	# Put the old value back first: the new one shows only when the order is accepted.
	slider.set_value_no_signal(_shown)
	_value.text = "%d%%" % _shown
	if value_changed and picked != _shown:
		slider.set_value_no_signal(picked)
		_value.text = "%d%%" % picked
		changed.emit(picked)
