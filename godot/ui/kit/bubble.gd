extends PanelContainer
## The parchment help bubble (round 9, options A): a title, a short text, one quiet button at the foot and
## an arrow to what it explains. It is placed beside its target and never over it.

signal pressed

const T = preload("res://ui/kit/tokens.gd")
const PARTS = preload("res://ui/kit/parts.gd")
const WIDTH := 300.0
const ARROW := 12.0

var title: Label
var body: Label
var button: Button
var count: Label
var target := Rect2()


func _init() -> void:
	name = "HelpBubble"
	mouse_filter = Control.MOUSE_FILTER_STOP
	var style := StyleBoxFlat.new()
	style.bg_color = T.BUBBLE
	style.border_color = T.ACC
	style.set_border_width_all(2)
	style.set_corner_radius_all(T.RADIUS_PANEL)
	style.set_content_margin_all(T.PAD + 2)
	style.content_margin_bottom = 0
	style.shadow_color = T.SHADOW
	style.shadow_size = T.SHADOW_SIZE
	style.shadow_offset = T.SHADOW_OFFSET
	add_theme_stylebox_override("panel", style)
	var box := PARTS.column(2)
	add_child(box)
	title = _label(box, "Title", T.BOLD_FONT, T.SIZE_BODY + 1)
	body = _label(box, "Body", T.BODY_FONT, T.SIZE_BODY - 1)
	var foot := PARTS.row(T.GAP)
	box.add_child(foot)
	button = Button.new()
	button.name = "BubbleButton"
	button.flat = true
	button.custom_minimum_size = Vector2(T.TOUCH, T.TOUCH)
	button.alignment = HORIZONTAL_ALIGNMENT_LEFT
	button.add_theme_font_override("font", load(T.BOLD_FONT))
	button.add_theme_font_size_override("font_size", T.SIZE_BODY - 1)
	for state: String in ["font_color", "font_hover_color", "font_pressed_color", "font_focus_color",
			"font_hover_pressed_color"]:
		button.add_theme_color_override(state, T.ACC_INK)
	for state: String in ["normal", "hover", "pressed", "focus", "hover_pressed"]:
		button.add_theme_stylebox_override(state, StyleBoxEmpty.new())
	button.pressed.connect(func(): pressed.emit())
	foot.add_child(button)
	var gap := Control.new()
	gap.size_flags_horizontal = Control.SIZE_EXPAND_FILL
	gap.mouse_filter = Control.MOUSE_FILTER_IGNORE
	foot.add_child(gap)
	count = PARTS.label("", "", "Count")
	count.add_theme_font_override("font", load(T.BOLD_FONT))
	count.add_theme_font_size_override("font_size", T.SIZE_BODY - 1)
	count.add_theme_color_override("font_color", T.ACC_INK)
	count.vertical_alignment = VERTICAL_ALIGNMENT_CENTER
	foot.add_child(count)


func _label(box: Control, node_name: String, font: String, size_px: int) -> Label:
	var out := PARTS.label("", "", node_name, true)
	out.add_theme_font_override("font", load(font))
	out.add_theme_font_size_override("font_size", size_px)
	out.add_theme_color_override("font_color", T.ACC_INK)
	out.custom_minimum_size.x = WIDTH - 2.0 * (T.PAD + 2)
	box.add_child(out)
	return out


func say(heading: String, text: String, action: String, progress: String = "") -> void:
	title.text = heading
	body.text = text
	button.text = action
	count.text = progress


## Puts the bubble right of, left of, under or over the target: the first side with room on screen
## that also leaves the boxes in `clear_of` alone, if any side can.
func point_at(at: Rect2, screen: Vector2, clear_of: Array = []) -> void:
	target = at
	size = get_combined_minimum_size()
	var reach := ARROW + 6.0
	var across := Vector2(
		clampf(at.get_center().x - size.x * 0.5, T.EDGE, maxf(T.EDGE, screen.x - size.x - T.EDGE)),
		clampf(at.get_center().y - size.y * 0.5, T.EDGE, maxf(T.EDGE, screen.y - size.y - T.EDGE)))
	var spots := [
		Vector2(at.end.x + reach, across.y), Vector2(at.position.x - reach - size.x, across.y),
		Vector2(across.x, at.end.y + reach), Vector2(across.x, at.position.y - reach - size.y),
		Vector2(at.end.x - size.x, at.end.y + reach),  # under it, reaching left: clear of the panel
	]
	var room := Rect2(Vector2.ZERO, screen).grow(-T.EDGE + 0.5)
	for keep: Array in [clear_of, []]:
		for spot: Vector2 in spots:
			var box := Rect2(spot, size)
			if room.encloses(box) and not keep.any(func(other: Rect2): return other.intersects(box)):
				position = spot.floor()
				queue_redraw()
				return
	# No side is wide enough (a very small screen): the far half of the screen from the target.
	position = Vector2(across.x, T.EDGE if at.get_center().y > screen.y * 0.5 else screen.y - size.y - T.EDGE)
	queue_redraw()


func _draw() -> void:
	if not target.has_area():
		return
	var box := Rect2(position, size)
	var aim := target.get_center()
	var points := PackedVector2Array()
	if box.position.x >= target.end.x:
		var y := clampf(aim.y - position.y, 24.0, size.y - 24.0)
		points = [Vector2(1, y - ARROW), Vector2(-ARROW, y), Vector2(1, y + ARROW)]
	elif box.end.x <= target.position.x:
		var y := clampf(aim.y - position.y, 24.0, size.y - 24.0)
		points = [Vector2(size.x - 1, y - ARROW), Vector2(size.x + ARROW, y), Vector2(size.x - 1, y + ARROW)]
	else:
		var x := clampf(aim.x - position.x, 24.0, size.x - 24.0)
		if box.position.y >= target.end.y:
			points = [Vector2(x - ARROW, 1), Vector2(x, -ARROW), Vector2(x + ARROW, 1)]
		else:
			points = [Vector2(x - ARROW, size.y - 1), Vector2(x, size.y + ARROW), Vector2(x + ARROW, size.y - 1)]
	draw_colored_polygon(points, T.ACC)
