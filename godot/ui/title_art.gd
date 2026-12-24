extends Control
## The title page's picture (round 9, choice B): a lit navy backdrop with painted soldiers on parade
## at the right. Sizes are the chosen picture's, at 915x412.

const BACK := Color("0c131f")
const GLOW := Color("3a4d6e")
const DESIGN := Vector2(915, 412)
const TEXT_EDGE := 420.0  # the figures shrink rather than reach left of this on the design
const FIGURES := [  # [texture, left, top, height] back to front
	[preload("res://art/title/parade_horse.webp"), 560.0, 40.0, 350.0],
	[preload("res://art/title/parade_line.webp"), 430.0, 130.0, 260.0],
	[preload("res://art/title/parade_bearer.webp"), 724.0, 100.0, 300.0],
]

var _glow: GradientTexture2D


func _ready() -> void:
	mouse_filter = Control.MOUSE_FILTER_IGNORE
	set_anchors_and_offsets_preset(Control.PRESET_FULL_RECT)
	var gradient := Gradient.new()
	gradient.colors = PackedColorArray([GLOW, BACK])
	gradient.offsets = PackedFloat32Array([0.0, 1.0])
	_glow = GradientTexture2D.new()
	_glow.gradient = gradient
	_glow.fill = GradientTexture2D.FILL_RADIAL
	_glow.fill_from = Vector2(0.68, 0.45)
	_glow.fill_to = Vector2(1.3, 0.45)
	_glow.width = 256
	_glow.height = 256
	resized.connect(queue_redraw)


## Where each figure stands for this screen, anchored to the bottom right.
func figure_rects() -> Array[Rect2]:
	var share := minf(size.y / DESIGN.y, maxf(0.1, size.x - 340.0) / (DESIGN.x - TEXT_EDGE))
	var out: Array[Rect2] = []
	for figure: Array in FIGURES:
		var picture: Texture2D = figure[0]
		var height: float = figure[3] * share
		var corner := size - (DESIGN - Vector2(figure[1], figure[2])) * share
		out.append(Rect2(corner, Vector2(height * picture.get_width() / picture.get_height(), height)))
	return out


func _draw() -> void:
	draw_texture_rect(_glow, Rect2(Vector2.ZERO, size), false)
	var rects := figure_rects()
	for index in rects.size():
		var picture: Texture2D = FIGURES[index][0]
		draw_texture_rect(picture, Rect2(rects[index].position + Vector2(8, 8), rects[index].size), false, Color(0, 0, 0, 0.45))
		draw_texture_rect(picture, rects[index], false)
