extends Control
## A tile's trend line. Hidden until there are two figures to join.

const T = preload("res://ui/kit/tokens.gd")

var values: Array = []:
	set(value):
		values = value
		visible = values.size() >= 2
		queue_redraw()


func _init() -> void:
	name = "Trend"
	custom_minimum_size = Vector2(40, T.TREND_H)
	mouse_filter = Control.MOUSE_FILTER_IGNORE
	visible = false


func _draw() -> void:
	if values.size() < 2:
		return
	var low: float = values.min()
	var span: float = maxf(values.max() - low, 0.000001)
	var points := PackedVector2Array()
	for index in values.size():
		# A figure that never moved draws flat through the middle.
		var share: float = 0.5 if values.max() == low else (values[index] - low) / span
		points.append(Vector2(size.x * index / (values.size() - 1), 2.0 + (size.y - 4.0) * (1.0 - share)))
	draw_polyline(points, T.ACC, 2.0, true)
