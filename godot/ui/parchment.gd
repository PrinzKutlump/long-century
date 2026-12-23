extends RefCounted
## B597: the old JS game's parchment look (src/ui.css, src/ui3.css). Colours, fonts and the
## small widgets the screens share. All sizes are the JS CSS pixels at 915x412.

const BG := Color("#E4D6B8")
const PANEL := Color("#F8F0DC")
const PANEL2 := Color("#F0E3C6")
const INK := Color("#2A1D0E")
const MUTED := Color("#6A5535")
const LINE := Color("#D5C199")
const LINE2 := Color("#B59A66")
const RED := Color("#9C2A22")
const RED_SOFT := Color("#F2DACE")
const GOLD := Color("#8A6116")
const TURQ := Color("#126E63")
const CREAM := Color("#FFF6E2")

const REGULAR := preload("res://fonts/LiberationSerif-Regular.ttf")
const BOLD := preload("res://fonts/LiberationSerif-Bold.ttf")
const ITALIC := preload("res://fonts/LiberationSerif-Italic.ttf")
const PAPER := preload("res://art/ui/paper.png")
const PILL_RED := preload("res://art/ui/pill_red.png")
const CORNERS := [
	preload("res://art/ui/corner_tl.svg"), preload("res://art/ui/corner_tr.svg"),
	preload("res://art/ui/corner_bl.svg"), preload("res://art/ui/corner_br.svg"),
]
const HEADORN := preload("res://art/ui/headorn.svg")


static func box(bg: Color, border: Color = Color.TRANSPARENT, radius := 0, width := 1, shadow := 0) -> StyleBoxFlat:
	var style := StyleBoxFlat.new()
	style.bg_color = bg
	style.border_color = border
	style.set_border_width_all(width if border.a > 0 else 0)
	style.set_corner_radius_all(radius)
	style.corner_detail = 12
	if shadow > 0:
		style.shadow_color = Color(0.31, 0.2, 0.05, 0.16)
		style.shadow_size = shadow
		style.shadow_offset = Vector2(0, 2)
	return style


static func padded(style: StyleBox, horizontal: float, vertical: float) -> StyleBox:
	style.content_margin_left = horizontal
	style.content_margin_right = horizontal
	style.content_margin_top = vertical
	style.content_margin_bottom = vertical
	return style


static func red_box() -> StyleBoxTexture:
	var style := StyleBoxTexture.new()
	style.texture = PILL_RED
	style.set_texture_margin_all(21)
	style.content_margin_top = 4
	style.content_margin_bottom = 4
	style.content_margin_left = 13
	style.content_margin_right = 13
	return style


static func label(text: String, size := 16, color := INK, font: Font = null, wrap := true) -> Label:
	var node := Label.new()
	node.text = text
	node.add_theme_font_size_override("font_size", size)
	node.add_theme_color_override("font_color", color)
	if font:
		node.add_theme_font_override("font", font)
	if wrap:
		node.autowrap_mode = TextServer.AUTOWRAP_WORD_SMART
		node.size_flags_horizontal = Control.SIZE_EXPAND_FILL
	node.mouse_filter = Control.MOUSE_FILTER_IGNORE
	return node


## Small capitals the way a browser fakes them: lowercase letters as capitals at 0.72 size.
static func smallcaps(text: String, size: int, color := INK, centre := false) -> RichTextLabel:
	var node := RichTextLabel.new()
	node.bbcode_enabled = true
	node.fit_content = true
	node.scroll_active = false
	node.autowrap_mode = TextServer.AUTOWRAP_WORD_SMART
	node.size_flags_horizontal = Control.SIZE_EXPAND_FILL
	node.mouse_filter = Control.MOUSE_FILTER_IGNORE
	node.add_theme_font_override("normal_font", REGULAR)
	node.add_theme_font_size_override("normal_font_size", size)
	node.add_theme_color_override("default_color", color)
	node.add_theme_stylebox_override("normal", StyleBoxEmpty.new())
	var out := "[center]" if centre else ""
	var small := roundi(size * 0.72)
	var run := ""
	for letter in text:
		if letter != letter.to_upper():
			run += letter.to_upper()
			continue
		if run != "":
			out += "[font_size=%d]%s[/font_size]" % [small, run]
			run = ""
		out += "[lb]" if letter == "[" else letter
	if run != "":
		out += "[font_size=%d]%s[/font_size]" % [small, run]
	node.text = out + ("[/center]" if centre else "")
	node.set_meta("plain", text)
	return node


static func icon(name: String, size: float, color := INK) -> TextureRect:
	var node := TextureRect.new()
	node.texture = load("res://art/ui/icon_%s.svg" % name)
	node.expand_mode = TextureRect.EXPAND_IGNORE_SIZE
	node.stretch_mode = TextureRect.STRETCH_KEEP_ASPECT_CENTERED
	node.custom_minimum_size = Vector2(size, size)
	node.size = Vector2(size, size)
	node.modulate = color
	node.mouse_filter = Control.MOUSE_FILTER_IGNORE
	return node


## Puts a centred icon on a button.
static func icon_on(button: Button, name: String, size: float, color := INK) -> TextureRect:
	var node := icon(name, size, color)
	node.name = "Icon"
	node.set_anchors_preset(Control.PRESET_CENTER)
	node.offset_left = -size / 2
	node.offset_top = -size / 2
	node.offset_right = size / 2
	node.offset_bottom = size / 2
	button.add_child(node)
	return node


static func style_button(button: Button, normal: StyleBox, color := INK, pressed: StyleBox = null) -> void:
	var down: StyleBox = pressed if pressed else normal
	button.add_theme_stylebox_override("normal", normal)
	button.add_theme_stylebox_override("hover", normal)
	button.add_theme_stylebox_override("pressed", down)
	button.add_theme_stylebox_override("hover_pressed", down)
	button.add_theme_stylebox_override("focus", StyleBoxEmpty.new())
	button.add_theme_stylebox_override("disabled", normal)
	for key in ["font_color", "font_hover_color", "font_pressed_color", "font_focus_color", "font_hover_pressed_color"]:
		button.add_theme_color_override(key, color)


## The red call-to-action pill (.btn.pri); a plain cream pill when not primary.
static func pill(text: String, primary := false, size := 15) -> Button:
	var button := Button.new()
	button.text = text
	button.custom_minimum_size = Vector2(44, 44)
	button.add_theme_font_override("font", BOLD)
	button.add_theme_font_size_override("font_size", size)
	if primary:
		style_button(button, red_box(), CREAM)
	else:
		style_button(button, padded(box(Color("#FAF3E1"), Color(LINE2, 0.75), 999, 1, 4), 15, 6))
	button.add_theme_color_override("font_disabled_color", Color(MUTED, 0.6))
	if primary and button.disabled:
		button.disabled = false
	return button


## A greyed pill for an order that cannot be given now (.btn:disabled).
static func disable(button: Button) -> void:
	button.disabled = true
	style_button(button, padded(box(Color(PANEL, 0.6), Color(LINE, 0.8), 999), 15, 6), Color(MUTED, 0.6))
	button.add_theme_color_override("font_disabled_color", Color(MUTED, 0.65))


static func paper_rect() -> TextureRect:
	var node := TextureRect.new()
	node.texture = PAPER
	node.stretch_mode = TextureRect.STRETCH_TILE
	node.expand_mode = TextureRect.EXPAND_IGNORE_SIZE
	node.mouse_filter = Control.MOUSE_FILTER_IGNORE
	node.set_anchors_preset(Control.PRESET_FULL_RECT)
	return node


## Double border and corner ornaments of a parchment frame; connect to a panel's draw signal.
static func ornaments(panel: Control) -> void:
	var inner := Rect2(Vector2(5, 5), panel.size - Vector2(10, 10))
	panel.draw_rect(inner, Color(LINE2, 0.6), false, 1.0)
	var far := panel.size - Vector2(29, 29)
	var places := [Vector2(7, 7), Vector2(far.x, 7), Vector2(7, far.y), far]
	for index in 4:
		panel.draw_texture_rect(CORNERS[index], Rect2(places[index], Vector2(22, 22)), false)


## The old game's confirm sheet; with no action it is only an explanation. Caller adds and frees it.
static func dialog(title: String, body: String, close_text: String, close: Callable,
		confirm := "", action := Callable()) -> CanvasLayer:
	var layer := CanvasLayer.new()
	layer.name = "Dialog"
	layer.layer = 5
	var shade := ColorRect.new()
	shade.color = Color(0.12, 0.07, 0.02, 0.45)
	shade.set_anchors_preset(Control.PRESET_FULL_RECT)
	layer.add_child(shade)
	var centre := CenterContainer.new()
	centre.set_anchors_preset(Control.PRESET_FULL_RECT)
	layer.add_child(centre)
	var panel := PanelContainer.new()
	panel.custom_minimum_size.x = 440
	panel.add_theme_stylebox_override("panel", padded(box(PANEL, LINE2, 3, 2, 14), 20, 16))
	panel.draw.connect(ornaments.bind(panel))
	centre.add_child(panel)
	var column := VBoxContainer.new()
	column.add_theme_constant_override("separation", 10)
	panel.add_child(column)
	column.add_child(smallcaps(title, 23, RED, true))
	var text := label(body, 16)
	text.custom_minimum_size.x = 400
	text.horizontal_alignment = HORIZONTAL_ALIGNMENT_CENTER
	column.add_child(text)
	var buttons := HBoxContainer.new()
	buttons.alignment = BoxContainer.ALIGNMENT_CENTER
	buttons.add_theme_constant_override("separation", 10)
	var shut := pill(close_text)
	shut.name = "DialogClose"
	shut.pressed.connect(close)
	buttons.add_child(shut)
	if action.is_valid():
		var go := pill(confirm, true)
		go.name = "DialogConfirm"
		go.pressed.connect(action)
		buttons.add_child(go)
	column.add_child(buttons)
	return layer
