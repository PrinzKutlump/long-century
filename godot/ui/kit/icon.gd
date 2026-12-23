extends Control
## Line icons drawn in code, so they stay sharp on every screen. Colour follows the parent button.

const T = preload("res://ui/kit/tokens.gd")
# Each shape is a list of polylines on a 24x24 grid.
const SHAPES := {
	"nation": [[5, 22, 5, 3], [5, 4, 19, 4, 16, 9, 19, 14, 5, 14]],
	"economy": [[3, 21, 3, 10, 9, 14, 9, 10, 15, 14, 15, 4, 20, 4, 21, 21, 3, 21]],
	"army": [[12, 2, 20, 5, 20, 11, 17, 18, 12, 22, 7, 18, 4, 11, 4, 5, 12, 2], [8, 12, 11, 15, 16, 9]],
	"world": [[3, 12, 21, 12], [12, 3, 8, 8, 8, 16, 12, 21, 16, 16, 16, 8, 12, 3]],
	"reform": [[3, 9, 12, 3, 21, 9, 3, 9], [6, 11, 6, 18], [12, 11, 12, 18], [18, 11, 18, 18], [3, 21, 21, 21]],
	"close": [[6, 6, 18, 18], [18, 6, 6, 18]],
	"settings": [[4, 7, 20, 7], [4, 12, 20, 12], [4, 17, 20, 17]],
	"dispatches": [[3, 6, 21, 6, 21, 19, 3, 19, 3, 6], [3, 7, 12, 14, 21, 7]],
	"pause": [[8, 5, 8, 19], [16, 5, 16, 19]],
}

var shape := "":
	set(value):
		shape = value
		queue_redraw()


func _init() -> void:
	mouse_filter = Control.MOUSE_FILTER_IGNORE
	custom_minimum_size = Vector2(24, 24)


## Adds the icon to a button: centred, or above the caption when the button has one.
static func on(button: Button, shape_name: String) -> Control:
	var icon: Control = load("res://ui/kit/icon.gd").new()
	icon.name = "Icon"
	icon.shape = shape_name
	button.add_child(icon)
	var top := 0.5 if button.text.is_empty() else 0.32
	icon.anchor_left = 0.5
	icon.anchor_right = 0.5
	icon.anchor_top = top
	icon.anchor_bottom = top
	icon.offset_left = -12
	icon.offset_top = -12
	icon.offset_right = 12
	icon.offset_bottom = 12
	button.draw.connect(icon.queue_redraw)
	if not button.text.is_empty():
		for state in ["normal", "hover", "pressed", "hover_pressed", "disabled"]:
			var style := button.get_theme_stylebox(state).duplicate() as StyleBox
			style.content_margin_top = 28
			button.add_theme_stylebox_override(state, style)
	return icon


func _draw() -> void:
	var ink := T.INK
	var button := get_parent() as Button
	if button != null and button.button_pressed and button.theme_type_variation != &"":
		ink = T.ACC_INK
	for line: Array in SHAPES.get(shape, []):
		var points := PackedVector2Array()
		for index in range(0, line.size(), 2):
			points.append(Vector2(line[index], line[index + 1]))
		draw_polyline(points, ink, 2.0, true)
	if shape == "world":
		draw_arc(Vector2(12, 12), 9.0, 0.0, TAU, 40, ink, 2.0, true)
