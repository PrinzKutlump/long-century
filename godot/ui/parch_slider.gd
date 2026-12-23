extends VBoxContainer
## The old game's slider (src/ui3.js slider, CSS .sl): small-capital name, "i", the figure,
## and a thin red track with a round thumb. Every page with a rate to set uses this one.
## The figure follows the finger; the order goes out once, on release.

signal grabbed
signal committed(value: int)
signal cancelled

const UI = preload("res://ui/parchment.gd")
const SCROLL_SLIDER = preload("res://ui/scroll_slider.gd")
const THUMB = preload("res://art/ui/thumb.svg")

var slider: HSlider
var _figure: Label
var _was: int


## info_button is the "i" made by page_kit.gd, or null.
func setup(node_name: String, title: String, value: int, maximum: int, editable: bool, info_button: Button = null) -> void:
	name = node_name
	_was = value
	add_theme_constant_override("separation", 0)
	var head := HBoxContainer.new()
	head.custom_minimum_size.y = 36
	var label := UI.smallcaps(title, 17)
	label.size_flags_vertical = Control.SIZE_SHRINK_CENTER
	head.add_child(label)
	if info_button:
		head.add_child(info_button)
	_figure = UI.label("%d%%" % value, 17, UI.INK, UI.BOLD, false)
	_figure.name = node_name + "Value"
	_figure.custom_minimum_size.x = 48
	_figure.horizontal_alignment = HORIZONTAL_ALIGNMENT_RIGHT
	_figure.vertical_alignment = VERTICAL_ALIGNMENT_CENTER
	head.add_child(_figure)
	add_child(head)
	slider = SCROLL_SLIDER.new()
	slider.name = node_name + "Slider"
	slider.max_value = maximum
	slider.step = 1
	slider.value = value
	slider.editable = editable
	slider.custom_minimum_size = Vector2(120, 44)
	_style(slider)
	slider.drag_started.connect(grabbed.emit)
	slider.value_changed.connect(_moved)
	slider.drag_ended.connect(_released)
	add_child(slider)


func _style(node: HSlider) -> void:
	var track := UI.box(Color("#EFE9DC"), Color(UI.LINE2, 0.8), 4)
	track.content_margin_top = 4
	track.content_margin_bottom = 4
	var filled := UI.box(UI.RED, Color.TRANSPARENT, 4)
	filled.content_margin_top = 4
	filled.content_margin_bottom = 4
	node.add_theme_stylebox_override("slider", track)
	node.add_theme_stylebox_override("grabber_area", filled)
	node.add_theme_stylebox_override("grabber_area_highlight", filled)
	node.add_theme_stylebox_override("focus", StyleBoxEmpty.new())
	for key in ["grabber", "grabber_highlight", "grabber_disabled"]:
		node.add_theme_icon_override(key, THUMB)


func _moved(value: float) -> void:
	var now := roundi(value)
	_figure.text = "%d%%" % now if now == _was else "was %d%%  →  %d%%" % [_was, now]


func _released(changed: bool) -> void:
	if changed and roundi(slider.value) != _was:
		committed.emit(roundi(slider.value))
	else:
		cancelled.emit()
