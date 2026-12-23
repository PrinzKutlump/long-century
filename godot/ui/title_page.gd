extends RefCounted
## B608: the drawn parts of the old title page (src/ui.css .titlepage): paper, ornate frame,
## skyline, ornament and the introduction with its decorated first letter.

const LOOK = preload("res://ui/parchment.gd")
const FRAME := preload("res://art/ui/frame.png")
const SKYLINE := preload("res://art/ui/skyline.png")
const BORDER := 16.0
const SLICE := 84.0
const INTRO_SIZE := 16
const LINE_HEIGHT := 25.0
const CAP_BOX := Vector2(36, 50)


static func background() -> Control:
	var node := Control.new()
	node.name = "Paper"
	node.mouse_filter = Control.MOUSE_FILTER_IGNORE
	node.texture_repeat = CanvasItem.TEXTURE_REPEAT_ENABLED
	node.set_anchors_and_offsets_preset(Control.PRESET_FULL_RECT)
	node.draw.connect(func():
		node.draw_rect(Rect2(Vector2.ZERO, node.size), LOOK.BG)
		node.draw_texture_rect(LOOK.PAPER, Rect2(Vector2.ZERO, node.size), true)
		node.draw_rect(Rect2(0, 0, node.size.x, 1.0), LOOK.RED))
	return node


static func frame() -> PanelContainer:
	var panel := PanelContainer.new()
	panel.texture_repeat = CanvasItem.TEXTURE_REPEAT_ENABLED
	panel.add_theme_stylebox_override("panel", LOOK.padded(StyleBoxEmpty.new(), BORDER + 8.0, BORDER + 8.0))
	panel.draw.connect(_draw_frame.bind(panel))
	return panel


static func _draw_frame(panel: Control) -> void:
	var area := Rect2(Vector2.ZERO, panel.size)
	var shadow := StyleBoxFlat.new()
	shadow.bg_color = LOOK.PANEL
	shadow.shadow_color = Color(0.12, 0.07, 0.02, 0.28)
	shadow.shadow_size = 18
	shadow.shadow_offset = Vector2(0, 12)
	panel.draw_style_box(shadow, area)
	panel.draw_texture_rect(LOOK.PAPER, area, true)
	var whole := FRAME.get_size().x
	var far := panel.size - Vector2(BORDER, BORDER)
	# Edges repeat a whole number of tiles, as CSS border-image "round" does.
	for axis in 2:
		var run: float = panel.size[axis] - BORDER * 2.0
		var count := maxi(1, roundi(run / BORDER))
		var step := run / count
		for i in count:
			var at := BORDER + step * i
			if axis == 0:
				panel.draw_texture_rect_region(FRAME, Rect2(at, 0, step, BORDER), Rect2(SLICE, 0, SLICE, SLICE))
				panel.draw_texture_rect_region(FRAME, Rect2(at, far.y, step, BORDER), Rect2(SLICE, whole - SLICE, SLICE, SLICE))
			else:
				panel.draw_texture_rect_region(FRAME, Rect2(0, at, BORDER, step), Rect2(0, SLICE, SLICE, SLICE))
				panel.draw_texture_rect_region(FRAME, Rect2(far.x, at, BORDER, step), Rect2(whole - SLICE, SLICE, SLICE, SLICE))
	for corner: Vector2 in [Vector2.ZERO, Vector2(1, 0), Vector2(0, 1), Vector2.ONE]:
		panel.draw_texture_rect_region(FRAME, Rect2(far * corner, Vector2(BORDER, BORDER)),
			Rect2(corner * (whole - SLICE), Vector2(SLICE, SLICE)))


static func skyline(width: float) -> TextureRect:
	var node := TextureRect.new()
	node.name = "Skyline"
	node.texture = SKYLINE
	node.expand_mode = TextureRect.EXPAND_IGNORE_SIZE
	node.custom_minimum_size = Vector2(width, width * SKYLINE.get_height() / SKYLINE.get_width())
	node.size_flags_horizontal = Control.SIZE_SHRINK_CENTER
	node.mouse_filter = Control.MOUSE_FILTER_IGNORE
	return node


static func ornament() -> TextureRect:
	var node := TextureRect.new()
	node.texture = LOOK.HEADORN
	node.expand_mode = TextureRect.EXPAND_IGNORE_SIZE
	node.stretch_mode = TextureRect.STRETCH_KEEP_ASPECT_CENTERED
	node.custom_minimum_size = Vector2(300, 22)
	node.mouse_filter = Control.MOUSE_FILTER_IGNORE
	return node


## Justified text whose first letter sits in a box two lines deep.
static func intro(text: String, width: float) -> Control:
	var node := Control.new()
	node.name = "Intro"
	node.mouse_filter = Control.MOUSE_FILTER_IGNORE
	node.set_meta("plain", text)
	var lines := _wrap(text.substr(1), width)
	node.custom_minimum_size = Vector2(width, maxf(CAP_BOX.y, lines.size() * LINE_HEIGHT) + 8.0)
	node.draw.connect(_draw_intro.bind(node, text.left(1), lines, width))
	return node


static func _wrap(text: String, width: float) -> Array:
	var lines: Array = [[]]
	var used := 0.0
	var space := _width(" ")
	for word in text.split(" ", false):
		var room := width - (CAP_BOX.x + 6.0 if lines.size() <= 2 else 0.0)
		var wide := _width(word)
		if not lines[-1].is_empty() and used + space + wide > room:
			lines.append([])
			used = 0.0
		used += wide + (space if not lines[-1].is_empty() else 0.0)
		lines[-1].append(word)
	return lines


static func _width(text: String) -> float:
	return LOOK.REGULAR.get_string_size(text, HORIZONTAL_ALIGNMENT_LEFT, -1, INTRO_SIZE).x


static func _draw_intro(node: Control, cap: String, lines: Array, width: float) -> void:
	var box := Rect2(Vector2(0, 3), CAP_BOX)
	node.draw_rect(box, Color(LOOK.GOLD, 0.12))
	node.draw_rect(box, Color(LOOK.GOLD, 0.6), false, 1.0)
	node.draw_rect(box.grow(-3.0), Color(LOOK.GOLD, 0.45), false, 1.0)
	node.draw_string(LOOK.REGULAR, Vector2(box.position.x, 44), cap, HORIZONTAL_ALIGNMENT_CENTER, box.size.x, 50, LOOK.RED)
	for row in lines.size():
		var words: Array = lines[row]
		var x := CAP_BOX.x + 6.0 if row < 2 else 0.0
		var gap := _width(" ")
		if row < lines.size() - 1 and words.size() > 1:
			var total := 0.0
			for word: String in words:
				total += _width(word)
			gap = (width - x - total) / (words.size() - 1)
		for word: String in words:
			node.draw_string(LOOK.REGULAR, Vector2(x, 19 + row * LINE_HEIGHT), word,
				HORIZONTAL_ALIGNMENT_LEFT, -1, INTRO_SIZE, LOOK.INK)
			x += _width(word) + gap
