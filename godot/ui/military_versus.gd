extends Control
## Our share of a front in gold against the enemy's in red, on one bar.

const T = preload("res://ui/kit/tokens.gd")
const THEME = preload("res://ui/kit/theme.gd")

var ours := 0.0
var theirs := 0.0


func _init() -> void:
	custom_minimum_size = Vector2(40, T.BAR_H)
	size_flags_horizontal = Control.SIZE_EXPAND_FILL
	size_flags_vertical = Control.SIZE_SHRINK_CENTER
	mouse_filter = Control.MOUSE_FILTER_IGNORE


func _draw() -> void:
	var radius := int(T.BAR_H / 2)
	draw_style_box(THEME.box(T.BAD, radius), Rect2(0, 0, size.x, T.BAR_H))
	if ours <= 0.0:
		return
	var share := ours / (ours + theirs)
	draw_style_box(THEME.box(T.ACC, radius), Rect2(0, 0, maxf(T.BAR_H, size.x * share), T.BAR_H))
