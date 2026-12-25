extends Control
## An 8 high filled share. Set share (0 to 1); redraws itself.

const T = preload("res://ui/kit/tokens.gd")
const THEME = preload("res://ui/kit/theme.gd")

var color := T.ACC
var share := 0.0:
	set(value):
		share = clampf(value, 0.0, 1.0)
		queue_redraw()


func _init() -> void:
	custom_minimum_size = Vector2(40, T.BAR_H)
	size_flags_horizontal = Control.SIZE_EXPAND_FILL
	mouse_filter = Control.MOUSE_FILTER_IGNORE


func _draw() -> void:
	draw_style_box(THEME.box(T.LINE, int(T.BAR_H / 2)), Rect2(0, 0, size.x, T.BAR_H))
	if share > 0.0:
		draw_style_box(THEME.box(color, int(T.BAR_H / 2)), Rect2(0, 0, maxf(T.BAR_H, size.x * share), T.BAR_H))
