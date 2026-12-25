extends Control
## Map markers in the kit's look: an army counter (strength) or a build price chip. Tapping is the caller's job:
## the marker is 48 high so it can be a touch target.

const T = preload("res://ui/kit/tokens.gd")
const THEME = preload("res://ui/kit/theme.gd")

var kind := "army"  # or "price"
var text := ""
var color := T.BAD


func _init(marker_kind: String = "army", caption: String = "", fill: Color = T.BAD) -> void:
	kind = marker_kind
	text = caption
	color = fill
	custom_minimum_size = Vector2(56, T.TOUCH)


func _draw() -> void:
	var font: Font = load(T.BOLD_FONT)
	var box := Rect2(0, (size.y - 28) / 2.0, size.x, 28)
	var fill := color if kind == "army" else T.PANEL
	draw_style_box(THEME.box(fill, T.RADIUS if kind == "price" else 4, 0, T.INK if kind == "army" else T.ACC), box)
	draw_string(font, Vector2(0, box.position.y + 19), text, HORIZONTAL_ALIGNMENT_CENTER, size.x, T.SIZE_LABEL + 1,
		T.INK if kind == "army" else T.ACC)
