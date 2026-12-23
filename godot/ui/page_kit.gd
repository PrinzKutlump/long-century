extends VBoxContainer
## The parts every old-look page is built from (src/ui3.js pageHTML, fr, tl, kr, gz, CSS .frame):
## headpiece, sticky jump pills, folding parchment frames, tiles, fact rows, gauges and number text.

const UI = preload("res://ui/parchment.gd")

static var _folded := {}

var _sections: Array = []
var _jumpbar: Control
var _pinned: Control
var _dialog: CanvasLayer


func _init() -> void:
	add_theme_constant_override("separation", 12)


func clear_page() -> void:
	for child in get_children():
		remove_child(child)
		child.queue_free()
	_sections = []
	_jumpbar = null
	_pinned = null
	_dialog = null


## A finger drag on anything here scrolls the page; a tap still presses a button.
## Sliders keep their own touches (scroll_slider.gd scrolls the sheet itself).
func pass_touches(node: Node) -> void:
	for child: Node in node.get_children():
		if child is Control and not child is Slider and (child as Control).mouse_filter == Control.MOUSE_FILTER_STOP:
			(child as Control).mouse_filter = Control.MOUSE_FILTER_PASS
		if not child is CanvasLayer:
			pass_touches(child)


func headpiece(vignette: Texture2D, title: String, sub: String, title_name := "Title") -> void:
	var head := VBoxContainer.new()
	head.name = "Headpiece"
	head.add_theme_constant_override("separation", 1)
	head.add_child(_picture(vignette, Vector2(96, 55)))
	var heading := UI.smallcaps(title, 30, UI.RED, true)
	heading.name = title_name
	head.add_child(heading)
	var line := UI.label(sub, 16, UI.MUTED, UI.ITALIC)
	line.name = "Subtitle"
	line.horizontal_alignment = HORIZONTAL_ALIGNMENT_CENTER
	head.add_child(line)
	head.add_child(_picture(UI.HEADORN, Vector2(320, 22)))
	add_child(head)


func _picture(texture: Texture2D, minimum: Vector2) -> TextureRect:
	var picture := TextureRect.new()
	picture.texture = texture
	picture.expand_mode = TextureRect.EXPAND_IGNORE_SIZE
	picture.stretch_mode = TextureRect.STRETCH_KEEP_ASPECT_CENTERED
	picture.custom_minimum_size = minimum
	picture.mouse_filter = Control.MOUSE_FILTER_IGNORE
	return picture


func jumpbar(names: Array) -> void:
	_jumpbar = _pills(names)
	add_child(_jumpbar)


func _pills(names: Array) -> Control:
	var bar := PanelContainer.new()
	bar.name = "Jumpbar"
	bar.add_theme_stylebox_override("panel", UI.padded(UI.box(UI.BG), 6, 5))
	var row := HBoxContainer.new()
	row.add_theme_constant_override("separation", 6)
	bar.add_child(row)
	for index in names.size():
		var button := UI.pill(str(names[index]))
		button.name = "Jump%s" % names[index]
		button.add_theme_font_override("font", UI.REGULAR)
		button.pressed.connect(_jump_to.bind(index))
		row.add_child(button)
	bar.set_meta("names", names)
	return bar


func _scroll() -> ScrollContainer:
	var node := get_parent()
	while node != null and not node is ScrollContainer:
		node = node.get_parent()
	return node as ScrollContainer


func _jump_to(index: int) -> void:
	var scroll := _scroll()
	if scroll == null or index >= _sections.size():
		return
	var target: Control = _sections[index]
	var offset := target.global_position.y - scroll.global_position.y + scroll.scroll_vertical
	scroll.scroll_vertical = int(offset - _jumpbar.size.y - 4)


## The jump pills stay at the top of the page once they scroll past it (.jumpbar is sticky).
func _process(_delta: float) -> void:
	var scroll := _scroll()
	if scroll == null or not is_instance_valid(_jumpbar):
		return
	var past := _jumpbar.global_position.y < scroll.global_position.y and is_visible_in_tree()
	if past and not is_instance_valid(_pinned):
		_pinned = _pills(_jumpbar.get_meta("names"))
		_pinned.name = "PinnedJumpbar"
		_pinned.top_level = true
		add_child(_pinned)
		pass_touches(_pinned)
	if is_instance_valid(_pinned):
		_pinned.visible = past
		_pinned.global_position = scroll.global_position
		_pinned.size = Vector2(scroll.size.x, _jumpbar.size.y)


## A parchment card: a margin around a ruled panel. Returns the column inside it.
func card(node_name: String, fill := UI.PANEL, ornate := true) -> VBoxContainer:
	var margin := MarginContainer.new()
	margin.name = node_name
	margin.add_theme_constant_override("margin_left", 3)
	margin.add_theme_constant_override("margin_right", 13)
	var panel := PanelContainer.new()
	var look := UI.padded(UI.box(fill, UI.LINE2 if ornate else Color.TRANSPARENT, 3, 1, 8 if ornate else 0), 16, 12)
	if ornate:
		look.content_margin_bottom = 22
		panel.draw.connect(UI.ornaments.bind(panel))
	panel.add_theme_stylebox_override("panel", look)
	var content := VBoxContainer.new()
	content.add_theme_constant_override("separation", 6)
	panel.add_child(content)
	margin.add_child(panel)
	add_child(margin)
	return content


## One folding parchment frame (.frame): title in red small capitals, ruled underneath.
func frame(title: String, summary := "", info := "") -> VBoxContainer:
	var content := card("Frame" + title.to_pascal_case())
	var head := HBoxContainer.new()
	head.custom_minimum_size.y = 36
	var heading := UI.smallcaps(title, 23, UI.RED)
	heading.autowrap_mode = TextServer.AUTOWRAP_OFF
	heading.size_flags_horizontal = Control.SIZE_SHRINK_BEGIN
	heading.size_flags_vertical = Control.SIZE_SHRINK_CENTER
	head.add_child(heading)
	var note := UI.label(summary, 14, UI.MUTED, UI.ITALIC, false)
	note.size_flags_horizontal = Control.SIZE_EXPAND_FILL
	note.vertical_alignment = VERTICAL_ALIGNMENT_CENTER
	head.add_child(note)
	if info != "":
		head.add_child(info_button(title, info))
	var fold := Button.new()
	fold.name = "Fold"
	fold.custom_minimum_size = Vector2(44, 36)
	UI.style_button(fold, StyleBoxEmpty.new(), UI.MUTED)
	fold.add_theme_font_size_override("font_size", 22)
	head.add_child(fold)
	content.add_child(head)
	var rule := Control.new()
	rule.custom_minimum_size.y = 4
	rule.mouse_filter = Control.MOUSE_FILTER_IGNORE
	rule.draw.connect(func() -> void:
		for y in [0, 3]:
			rule.draw_rect(Rect2(0, y, rule.size.x, 1), Color(UI.LINE2, 0.9)))
	content.add_child(rule)
	var body := VBoxContainer.new()
	body.name = "Body"
	body.add_theme_constant_override("separation", 6)
	content.add_child(body)
	body.visible = not _folded.get(title, false)
	fold.text = "⌄" if body.visible else "›"
	fold.pressed.connect(func() -> void:
		body.visible = not body.visible
		_folded[title] = not body.visible
		fold.text = "⌄" if body.visible else "›")
	_sections.append(content.get_parent().get_parent())
	return body


## The small round "i" of the old game; a tap opens the explanation.
func info_button(title: String, text: String) -> Button:
	var help := Button.new()
	help.name = "Info"
	help.text = "i"
	help.custom_minimum_size = Vector2(44, 44)
	help.add_theme_font_override("font", UI.ITALIC)
	help.add_theme_font_size_override("font_size", 14)
	var coin := UI.box(Color.TRANSPARENT, UI.MUTED, 10)
	for side in [SIDE_LEFT, SIDE_TOP, SIDE_RIGHT, SIDE_BOTTOM]:
		coin.set_expand_margin(side, -12)
	UI.style_button(help, coin, UI.MUTED)
	help.pressed.connect(open_dialog.bind(title, text))
	return help


func open_dialog(title: String, body: String, confirm := "", action := Callable()) -> void:
	close_dialog()
	var close_text := "Cancel" if action.is_valid() else tr("UI_CLOSE")
	_dialog = UI.dialog(title, body, close_text, close_dialog, confirm, action)
	add_child(_dialog)


func close_dialog() -> void:
	if is_instance_valid(_dialog):
		_dialog.queue_free()
		_dialog.name = "ClosingDialog"
	_dialog = null


func grid(body: Control) -> GridContainer:
	var node := GridContainer.new()
	node.columns = 2
	node.add_theme_constant_override("h_separation", 8)
	node.add_theme_constant_override("v_separation", 8)
	body.add_child(node)
	return node


## A figure tile (.kpi): small-capital name, large figure, italic note.
func tile(parent: GridContainer, node_name: String, key: String, value: String, detail: String, bad := false) -> void:
	var panel := PanelContainer.new()
	panel.name = node_name
	panel.set_meta("plain", "%s · %s" % [key, value])
	panel.size_flags_horizontal = Control.SIZE_EXPAND_FILL
	var edge := Color(UI.RED, 0.6) if bad else UI.LINE
	panel.add_theme_stylebox_override("panel", UI.padded(UI.box(UI.PANEL2, edge, 2), 12, 8))
	var column := VBoxContainer.new()
	column.add_theme_constant_override("separation", 0)
	column.add_child(UI.smallcaps(key, 15, UI.MUTED))
	column.add_child(UI.label(value, 21, UI.RED if bad else UI.INK, UI.BOLD))
	if detail != "":
		column.add_child(UI.label(detail, 14, UI.MUTED, UI.ITALIC))
	panel.add_child(column)
	parent.add_child(panel)


## A fact line (.kr): name at the left, value at the right, dotted rule below.
func fact(body: Control, node_name: String, key: String, value: String, colour := UI.INK) -> void:
	var row := HBoxContainer.new()
	row.name = node_name
	row.set_meta("plain", "%s · %s" % [key, value])
	row.custom_minimum_size.y = 30
	var label := UI.smallcaps(key, 16, UI.MUTED)
	label.size_flags_vertical = Control.SIZE_SHRINK_CENTER
	row.add_child(label)
	var shown := UI.label(value, 16, colour, UI.BOLD, false)
	shown.vertical_alignment = VERTICAL_ALIGNMENT_CENTER
	row.add_child(shown)
	body.add_child(row)
	var line := ColorRect.new()
	line.color = Color(UI.LINE2, 0.45)
	line.custom_minimum_size.y = 1
	line.mouse_filter = Control.MOUSE_FILTER_IGNORE
	body.add_child(line)


## A gauge row (.gz): name, bar with an optional mark, figure.
func gauge(body: Control, node_name: String, key: String, share: float, shown: String, fill: Color, mark := -1.0) -> void:
	var row := HBoxContainer.new()
	row.name = node_name
	row.set_meta("plain", "%s · %s" % [key, shown])
	row.add_theme_constant_override("separation", 10)
	row.custom_minimum_size.y = 32
	var label := UI.smallcaps(key, 15, UI.MUTED)
	label.size_flags_horizontal = Control.SIZE_FILL
	label.size_flags_vertical = Control.SIZE_SHRINK_CENTER
	label.custom_minimum_size.x = 150
	row.add_child(label)
	var bar := Control.new()
	bar.size_flags_horizontal = Control.SIZE_EXPAND_FILL
	bar.size_flags_vertical = Control.SIZE_SHRINK_CENTER
	bar.custom_minimum_size = Vector2(40, 16)
	bar.mouse_filter = Control.MOUSE_FILTER_IGNORE
	var track := UI.box(Color(UI.LINE, 0.7), Color.TRANSPARENT, 4)
	var level := UI.box(fill, Color.TRANSPARENT, 4)
	bar.draw.connect(func() -> void:
		bar.draw_style_box(track, Rect2(0, 4, bar.size.x, 8))
		var width := bar.size.x * clampf(share, 0.0, 1.0)
		if width >= 1.0:
			bar.draw_style_box(level, Rect2(0, 4, width, 8))
		if mark >= 0.0:
			bar.draw_rect(Rect2(bar.size.x * mark - 1, 0, 2, 16), Color(UI.INK, 0.7)))
	row.add_child(bar)
	var number := UI.label(shown, 15, UI.INK, UI.BOLD, false)
	number.horizontal_alignment = HORIZONTAL_ALIGNMENT_RIGHT
	number.vertical_alignment = VERTICAL_ALIGNMENT_CENTER
	number.custom_minimum_size.x = 48
	row.add_child(number)
	body.add_child(row)


static func percent(value: float) -> String:
	return "%d%%" % floori(value * 100.0 + 0.5)


## ppl of the old game: the sim counts people in thousands.
static func people(value: float) -> String:
	if value >= 1_000_000:
		return "%.2fbn" % (value / 1_000_000.0)
	if value >= 10_000:
		return "%.0fM" % (value / 1_000.0)
	if value >= 1_000:
		return "%.1fM" % (value / 1_000.0)
	return "%dk" % floori(value + 0.5)


static func money(value: float) -> String:
	var amount := absf(value)
	var prefix := ("−" if value < 0 and roundi(amount) != 0 else "") + "£"
	if amount >= 10_000_000:
		return prefix + ("%.0fM" % (amount / 1_000_000.0))
	if amount >= 1_000_000:
		return prefix + ("%.1fM" % (amount / 1_000_000.0))
	if amount >= 10_000:
		return prefix + ("%dk" % floori(amount / 1_000.0 + 0.5))
	if amount >= 1_000:
		return prefix + ("%.1fk" % (amount / 1_000.0))
	return prefix + str(floori(amount + 0.5))
