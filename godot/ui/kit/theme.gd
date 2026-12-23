extends RefCounted
## The Night atlas Theme, built from tokens.gd. Type variations: Primary, Tab, Rail (Button);
## Card, Chip (PanelContainer); Title, Muted, Small, Figure, Good, Bad (Label).

const T = preload("res://ui/kit/tokens.gd")


static func build(font_size: int = T.SIZE_BODY) -> Theme:
	var theme := Theme.new()
	var scale := float(font_size) / T.SIZE_BODY
	theme.default_font = load(T.BODY_FONT)
	theme.default_font_size = font_size
	theme.set_color("font_color", "Label", T.INK)
	_label(theme, "Title", T.TITLE_FONT, roundi(T.SIZE_TITLE * scale), T.INK)
	_label(theme, "Muted", T.BODY_FONT, roundi(T.SIZE_LABEL * scale), T.MUT)
	_label(theme, "Small", T.MEDIUM_FONT, roundi(T.SIZE_LABEL * scale), T.INK)
	_label(theme, "Figure", T.BOLD_FONT, roundi(T.SIZE_FIGURE * scale), T.INK)
	_label(theme, "Good", T.BOLD_FONT, roundi(T.SIZE_BODY * scale), T.GOOD)
	_label(theme, "Bad", T.BOLD_FONT, roundi(T.SIZE_BODY * scale), T.BAD)
	_button(theme, "Button", T.CARD2, T.INK)
	_button(theme, "Primary", T.ACC, T.ACC_INK)
	_button(theme, "Tab", Color.TRANSPARENT, T.INK)
	_button(theme, "Rail", T.PANEL, T.INK, T.LINE)
	for type_name in ["Tab", "Rail"]:
		for state in ["pressed", "hover_pressed"]:
			theme.set_stylebox(state, type_name, box(T.ACC, T.RADIUS))
		theme.set_color("font_pressed_color", type_name, T.ACC_INK)
		theme.set_color("font_hover_pressed_color", type_name, T.ACC_INK)
	# Four tabs must fit the narrow panel of a 640 wide screen.
	theme.set_font_size("font_size", "Tab", roundi((T.SIZE_BODY - 1) * scale))
	for state in ["normal", "hover", "pressed", "hover_pressed"]:
		var tight := (theme.get_stylebox(state, "Tab") as StyleBoxFlat).duplicate() as StyleBoxFlat
		tight.content_margin_left = 2
		tight.content_margin_right = 2
		theme.set_stylebox(state, "Tab", tight)
	theme.set_font_size("font_size", "Rail", roundi(T.SIZE_LABEL * scale))
	theme.set_stylebox("panel", "PanelContainer", floating(T.PANEL, T.RADIUS_PANEL, T.PAD))
	_panel(theme, "Card", box(T.CARD, T.RADIUS, T.PAD))
	_panel(theme, "Chip", floating(T.PANEL, T.RADIUS, 6))
	var line := StyleBoxLine.new()
	line.color = T.LINE
	theme.set_stylebox("separator", "HSeparator", line)
	for name in ["scroll", "scroll_focus"]:
		theme.set_stylebox(name, "VScrollBar", StyleBoxEmpty.new())
	for name in ["grabber", "grabber_highlight", "grabber_pressed"]:
		var grab := box(T.LINE, 2)
		grab.content_margin_left = 2
		grab.content_margin_right = 2
		theme.set_stylebox(name, "VScrollBar", grab)
	_slider(theme)
	return theme


static func box(fill: Color, radius: int, pad: int = 0, border := Color.TRANSPARENT) -> StyleBoxFlat:
	var style := StyleBoxFlat.new()
	style.bg_color = fill
	style.set_corner_radius_all(radius)
	style.set_content_margin_all(pad)
	if border.a > 0.0:
		style.set_border_width_all(1)
		style.border_color = border
	return style


static func floating(fill: Color, radius: int, pad: int) -> StyleBoxFlat:
	var style := box(fill, radius, pad, T.LINE)
	style.shadow_color = T.SHADOW
	style.shadow_size = T.SHADOW_SIZE
	style.shadow_offset = T.SHADOW_OFFSET
	return style


static func _label(theme: Theme, variation: String, font: String, size: int, color: Color) -> void:
	theme.set_type_variation(variation, "Label")
	theme.set_font("font", variation, load(font))
	theme.set_font_size("font_size", variation, size)
	theme.set_color("font_color", variation, color)


static func _panel(theme: Theme, variation: String, style: StyleBox) -> void:
	theme.set_type_variation(variation, "PanelContainer")
	theme.set_stylebox("panel", variation, style)


static func _button(theme: Theme, type_name: String, fill: Color, ink: Color, border := Color.TRANSPARENT) -> void:
	if type_name != "Button":
		theme.set_type_variation(type_name, "Button")
	theme.set_font("font", type_name, load(T.MEDIUM_FONT))
	var normal := box(fill, T.RADIUS, 6, border)
	for state in ["normal", "hover"]:
		theme.set_stylebox(state, type_name, normal)
	var down := box(fill.lightened(0.18) if fill.a > 0.0 else T.CARD2, T.RADIUS, 6, border)
	for state in ["pressed", "hover_pressed"]:
		theme.set_stylebox(state, type_name, down)
	theme.set_stylebox("disabled", type_name, box(Color(fill, fill.a * 0.45), T.RADIUS, 6, border))
	theme.set_stylebox("focus", type_name, StyleBoxEmpty.new())
	for color in ["font_color", "font_hover_color", "font_pressed_color", "font_focus_color", "font_hover_pressed_color"]:
		theme.set_color(color, type_name, ink)
	theme.set_color("font_disabled_color", type_name, Color(T.MUT, 0.7))


static func _slider(theme: Theme) -> void:
	var track := box(T.LINE, T.TRACK_H / 2)
	track.content_margin_top = T.TRACK_H / 2.0
	track.content_margin_bottom = T.TRACK_H / 2.0
	var fill := box(T.ACC, T.TRACK_H / 2)
	fill.content_margin_top = T.TRACK_H / 2.0
	fill.content_margin_bottom = T.TRACK_H / 2.0
	theme.set_stylebox("slider", "HSlider", track)
	theme.set_stylebox("grabber_area", "HSlider", fill)
	theme.set_stylebox("grabber_area_highlight", "HSlider", fill)
	var knob := _knob()
	for name in ["grabber", "grabber_highlight", "grabber_disabled"]:
		theme.set_icon(name, "HSlider", knob)


static func _knob() -> ImageTexture:
	var image := Image.create(T.KNOB, T.KNOB, false, Image.FORMAT_RGBA8)
	var centre := Vector2(T.KNOB, T.KNOB) / 2.0
	for y in T.KNOB:
		for x in T.KNOB:
			var d := Vector2(x + 0.5, y + 0.5).distance_to(centre)
			var colour: Color = Color.WHITE if d < T.KNOB / 2.0 - 3.5 else T.ACC
			colour.a = clampf(T.KNOB / 2.0 - d, 0.0, 1.0)
			image.set_pixel(x, y, colour)
	return ImageTexture.create_from_image(image)
