## The parchment behind the frame. While the map shows it covers most of the screen, so the paper is
## drawn only around it: pixels under the map would be painted every frame and never seen.
extends Control

const UI := preload("res://ui/parchment.gd")

var cover: Control


func _init(map_holder: Control) -> void:
	cover = map_holder
	mouse_filter = Control.MOUSE_FILTER_IGNORE
	texture_repeat = CanvasItem.TEXTURE_REPEAT_ENABLED
	set_anchors_preset(Control.PRESET_FULL_RECT)
	resized.connect(queue_redraw)
	cover.item_rect_changed.connect(queue_redraw)
	cover.visibility_changed.connect(queue_redraw)


## The parts of the screen the map leaves showing, as non-overlapping rectangles.
func showing() -> Array[Rect2]:
	var whole := Rect2(Vector2.ZERO, size)
	var hole := Rect2(cover.position, cover.size).intersection(whole) if cover.visible else Rect2()
	if not hole.has_area():
		return [whole]
	var parts: Array[Rect2] = [
		Rect2(0, 0, size.x, hole.position.y),
		Rect2(0, hole.end.y, size.x, size.y - hole.end.y),
		Rect2(0, hole.position.y, hole.position.x, hole.size.y),
		Rect2(hole.end.x, hole.position.y, size.x - hole.end.x, hole.size.y),
	]
	return parts.filter(func(part: Rect2) -> bool: return part.has_area())


func _draw() -> void:
	for part: Rect2 in showing():
		draw_rect(part, UI.BG)
		# Source equals target, so the tile pattern lines up across the pieces.
		draw_texture_rect_region(UI.PAPER, part, part)
