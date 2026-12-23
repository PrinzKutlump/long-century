extends VBoxContainer
## B606: the old JS page furniture (src/ui3.js hero, fr, lr, tl, gz) for Military, Diplomacy and
## Trade, drawn the way politics_sheet.gd draws it. Pages override _build().

const UI = preload("res://ui/parchment.gd")
const FLAG = preload("res://ui/nation_flag.gd")

var exec_command: Callable

static var _folded := {}

var _view: Dictionary = {}
var _status := ""
var _sections: Array = []
var _jump_names: Array = []
var _jumpbar: Control
var _pinned: Control
var _dialog: CanvasLayer


func set_campaign_view(view: Dictionary) -> void:
	_view = view
	_rebuild()


func _rebuild() -> void:
	add_theme_constant_override("separation", 12)
	for child in get_children():
		remove_child(child)
		child.queue_free()
	_sections = []
	_jumpbar = null
	_pinned = null
	_dialog = null
	_build()
	_pass_touches(self)


## After a tap: removing the pressed button while Godot is still handling it logs errors.
func _rebuild_later() -> void:
	if is_inside_tree():
		_rebuild.call_deferred()
	else:
		_rebuild()


func _build() -> void:
	pass


func _menus() -> Dictionary:
	return _view.get("menus", {})


func name_of(tag: String) -> String:
	return str(_menus().get("names", {}).get(tag, tag))


## A finger drag on anything here scrolls the page; a tap still presses a button.
func _pass_touches(node: Node) -> void:
	for child: Node in node.get_children():
		if child is Control and (child as Control).mouse_filter == Control.MOUSE_FILTER_STOP:
			(child as Control).mouse_filter = Control.MOUSE_FILTER_PASS
		if not child is CanvasLayer:
			_pass_touches(child)


func headpiece(vignette: Texture2D, title: String, subtitle: String) -> void:
	var head := VBoxContainer.new()
	head.name = "Headpiece"
	head.add_theme_constant_override("separation", 1)
	var picture := TextureRect.new()
	picture.texture = vignette
	picture.expand_mode = TextureRect.EXPAND_IGNORE_SIZE
	picture.stretch_mode = TextureRect.STRETCH_KEEP_ASPECT_CENTERED
	picture.custom_minimum_size = Vector2(96, 55)
	picture.mouse_filter = Control.MOUSE_FILTER_IGNORE
	head.add_child(picture)
	head.add_child(UI.smallcaps(title, 30, UI.RED, true))
	var sub := UI.label(subtitle, 16, UI.MUTED, UI.ITALIC)
	sub.horizontal_alignment = HORIZONTAL_ALIGNMENT_CENTER
	head.add_child(sub)
	var ornament := TextureRect.new()
	ornament.texture = UI.HEADORN
	ornament.expand_mode = TextureRect.EXPAND_IGNORE_SIZE
	ornament.stretch_mode = TextureRect.STRETCH_KEEP_ASPECT_CENTERED
	ornament.custom_minimum_size = Vector2(220, 14)
	ornament.mouse_filter = Control.MOUSE_FILTER_IGNORE
	head.add_child(ornament)
	add_child(head)


## The jump pills (.jumpbar); also adds the order result line under them.
func jumpbar(names: Array) -> void:
	_jump_names = names
	_jumpbar = _pills_bar()
	add_child(_jumpbar)
	if _status != "":
		var line := UI.label(_status, 15, UI.RED, UI.ITALIC)
		line.name = "OrderResult"
		add_child(line)


func _pills_bar() -> Control:
	var bar := PanelContainer.new()
	bar.name = "Jumpbar"
	bar.add_theme_stylebox_override("panel", UI.padded(UI.box(UI.BG), 6, 5))
	var row := HBoxContainer.new()
	row.add_theme_constant_override("separation", 6)
	bar.add_child(row)
	for index in _jump_names.size():
		var button := UI.pill(_jump_names[index])
		button.name = "Jump%s" % _jump_names[index]
		button.add_theme_font_override("font", UI.REGULAR)
		button.pressed.connect(_jump_to.bind(index))
		row.add_child(button)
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


func _process(_delta: float) -> void:
	var scroll := _scroll()
	if scroll == null or not is_instance_valid(_jumpbar):
		return
	var past := _jumpbar.global_position.y < scroll.global_position.y and is_visible_in_tree()
	if past and not is_instance_valid(_pinned):
		_pinned = _pills_bar()
		_pinned.name = "PinnedJumpbar"
		_pinned.top_level = true
		add_child(_pinned)
		_pass_touches(_pinned)
	if is_instance_valid(_pinned):
		_pinned.visible = past
		_pinned.global_position = scroll.global_position
		_pinned.size = Vector2(scroll.size.x, _jumpbar.size.y)


## One folding parchment frame (.frame); returns its body.
func frame(title: String, summary := "", info := "", closed := false) -> VBoxContainer:
	var margin := MarginContainer.new()
	margin.add_theme_constant_override("margin_left", 13)
	margin.add_theme_constant_override("margin_right", 13)
	var panel := PanelContainer.new()
	panel.add_theme_stylebox_override("panel", UI.padded(UI.box(UI.PANEL, UI.LINE2, 3, 1, 8), 16, 14))
	(panel.get_theme_stylebox("panel") as StyleBox).content_margin_bottom = 24
	panel.draw.connect(UI.ornaments.bind(panel))
	var content := VBoxContainer.new()
	content.add_theme_constant_override("separation", 6)
	panel.add_child(content)
	var head := HBoxContainer.new()
	head.custom_minimum_size.y = 36
	var heading := UI.smallcaps(title, 23, UI.RED)
	heading.autowrap_mode = TextServer.AUTOWRAP_OFF
	heading.size_flags_horizontal = Control.SIZE_SHRINK_BEGIN
	heading.size_flags_vertical = Control.SIZE_SHRINK_CENTER
	head.add_child(heading)
	var note := UI.label(summary, 14, UI.MUTED, UI.ITALIC, false)
	note.size_flags_horizontal = Control.SIZE_EXPAND_FILL
	head.add_child(note)
	if info != "":
		var help := Button.new()
		help.name = "Info"
		help.text = "i"
		help.custom_minimum_size = Vector2(44, 36)
		help.add_theme_font_override("font", UI.BOLD)
		help.add_theme_font_size_override("font_size", 13)
		var coin := UI.box(Color.TRANSPARENT, UI.MUTED, 10)
		for side: String in ["expand_margin_left", "expand_margin_right"]:
			coin.set(side, -12)
		coin.expand_margin_top = -8
		coin.expand_margin_bottom = -8
		UI.style_button(help, coin, UI.MUTED)
		help.pressed.connect(open_dialog.bind(title, info))
		head.add_child(help)
	var fold := Button.new()
	fold.name = "Fold"
	fold.custom_minimum_size = Vector2(44, 36)
	var lift := StyleBoxEmpty.new()
	lift.content_margin_bottom = 10
	UI.style_button(fold, lift, UI.MUTED)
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
	var key := "%s:%s" % [get_script().resource_path, title]
	body.visible = not _folded.get(key, closed)
	fold.text = "⌄" if body.visible else "›"
	fold.add_theme_font_size_override("font_size", 22)
	fold.pressed.connect(func() -> void:
		body.visible = not body.visible
		_folded[key] = not body.visible
		fold.text = "⌄" if body.visible else "›"
		panel.queue_redraw())
	margin.add_child(panel)
	add_child(margin)
	_sections.append(margin)
	return body


static func flag(tag: String, width := 24.0) -> TextureRect:
	var node := TextureRect.new()
	node.texture = FLAG.texture_for(tag)
	node.expand_mode = TextureRect.EXPAND_IGNORE_SIZE
	node.stretch_mode = TextureRect.STRETCH_KEEP_ASPECT_CENTERED
	node.custom_minimum_size = Vector2(width, width * 0.67)
	node.size_flags_vertical = Control.SIZE_SHRINK_CENTER
	node.mouse_filter = Control.MOUSE_FILTER_IGNORE
	return node


## A list row (.lr). options: sub, flag, lead, value, value_sub, value_color, bar, bar_color,
## centre_bar (-1..1), open (Callable for a tap on the row). Returns the row, for buttons.
func row(body: Container, title: String, options := {}) -> HBoxContainer:
	var line := HBoxContainer.new()
	line.add_theme_constant_override("separation", 8)
	line.custom_minimum_size.y = 52
	line.set_meta("plain", title)
	var main := MarginContainer.new()
	main.size_flags_horizontal = Control.SIZE_EXPAND_FILL
	var inner := HBoxContainer.new()
	inner.add_theme_constant_override("separation", 8)
	inner.mouse_filter = Control.MOUSE_FILTER_IGNORE
	if options.has("lead"):
		var lead := UI.label(str(options["lead"]), 15, UI.MUTED, UI.BOLD, false)
		lead.custom_minimum_size.x = 20
		inner.add_child(lead)
	if options.has("flag"):
		inner.add_child(flag(str(options["flag"])))
	var text := VBoxContainer.new()
	text.size_flags_horizontal = Control.SIZE_EXPAND_FILL
	text.size_flags_vertical = Control.SIZE_SHRINK_CENTER
	text.add_theme_constant_override("separation", 1)
	text.mouse_filter = Control.MOUSE_FILTER_IGNORE
	text.add_child(UI.label(title, 16, UI.INK, UI.BOLD))
	if str(options.get("sub", "")) != "":
		var sub := UI.label(str(options["sub"]), 14, UI.MUTED, UI.ITALIC)
		sub.name = "Detail"
		text.add_child(sub)
	if options.has("bar"):
		text.add_child(meter(float(options["bar"]), options.get("bar_color", UI.GOLD)))
	if options.has("centre_bar"):
		text.add_child(_centre_meter(float(options["centre_bar"])))
	inner.add_child(text)
	if options.has("value"):
		var value := VBoxContainer.new()
		value.size_flags_vertical = Control.SIZE_SHRINK_CENTER
		value.mouse_filter = Control.MOUSE_FILTER_IGNORE
		var figure := UI.label(str(options["value"]), 16, options.get("value_color", UI.INK), UI.BOLD, false)
		figure.horizontal_alignment = HORIZONTAL_ALIGNMENT_RIGHT
		value.add_child(figure)
		if str(options.get("value_sub", "")) != "":
			var small := UI.label(str(options["value_sub"]), 13, UI.MUTED, UI.ITALIC, false)
			small.horizontal_alignment = HORIZONTAL_ALIGNMENT_RIGHT
			value.add_child(small)
		inner.add_child(value)
	main.add_child(inner)
	if options.has("open"):
		var tap := Button.new()
		tap.name = "Open"
		tap.flat = true
		for state: String in ["normal", "hover", "pressed", "focus"]:
			tap.add_theme_stylebox_override(state, StyleBoxEmpty.new())
		tap.pressed.connect(options["open"])
		main.add_child(tap)
	line.add_child(main)
	body.add_child(line)
	rule(body)
	return line


func rule(body: Container) -> void:
	var line := ColorRect.new()
	line.color = Color(UI.LINE2, 0.55)
	line.custom_minimum_size.y = 1
	line.mouse_filter = Control.MOUSE_FILTER_IGNORE
	body.add_child(line)


## The small button at the end of a row; an order that cannot be given is greyed.
func act(line: Container, text: String, action: Callable, primary := false, off := false) -> Button:
	var button := UI.pill(text, primary and not off)
	button.size_flags_vertical = Control.SIZE_SHRINK_CENTER
	if off or not action.is_valid():
		UI.disable(button)
	else:
		button.pressed.connect(action)
	line.add_child(button)
	return button


func meter(share: float, fill: Color, mark := -1.0) -> Control:
	var node := Control.new()
	node.custom_minimum_size.y = 8
	node.size_flags_horizontal = Control.SIZE_EXPAND_FILL
	node.size_flags_vertical = Control.SIZE_SHRINK_CENTER
	node.mouse_filter = Control.MOUSE_FILTER_IGNORE
	node.draw.connect(func() -> void:
		node.draw_rect(Rect2(Vector2.ZERO, node.size), Color(UI.LINE, 0.7))
		node.draw_rect(Rect2(0, 0, node.size.x * clampf(share, 0.0, 1.0), node.size.y), fill)
		if mark >= 0.0:
			node.draw_rect(Rect2(node.size.x * mark - 1, -3, 2, node.size.y + 6), UI.INK))
	return node


func _centre_meter(share: float) -> Control:
	var node := Control.new()
	node.custom_minimum_size.y = 8
	node.mouse_filter = Control.MOUSE_FILTER_IGNORE
	node.draw.connect(func() -> void:
		var middle := node.size.x * 0.5
		var width := middle * clampf(absf(share), 0.0, 1.0)
		node.draw_rect(Rect2(Vector2.ZERO, node.size), Color(UI.LINE, 0.7))
		node.draw_rect(Rect2(middle if share >= 0 else middle - width, 0, width, node.size.y),
			UI.TURQ if share >= 0 else UI.RED)
		node.draw_rect(Rect2(middle - 1, -2, 2, node.size.y + 4), Color(UI.INK, 0.8)))
	return node


## A gauge row (.gz): name, bar, figure.
func gauge(body: Container, key: String, share: float, shown: String, fill: Color = UI.GOLD, mark := -1.0) -> void:
	var line := HBoxContainer.new()
	line.custom_minimum_size.y = 30
	line.add_theme_constant_override("separation", 10)
	line.set_meta("plain", "%s: %s" % [key, shown])
	var name_label := UI.smallcaps(key, 15, UI.MUTED)
	name_label.custom_minimum_size.x = 140
	name_label.size_flags_horizontal = Control.SIZE_SHRINK_BEGIN
	name_label.size_flags_vertical = Control.SIZE_SHRINK_CENTER
	line.add_child(name_label)
	line.add_child(meter(share, fill, mark))
	line.add_child(UI.label(shown, 15, UI.INK, UI.BOLD, false))
	body.add_child(line)


## The two-column figure tiles (.kgrid). Each entry: [name, figure, note, bad].
func tiles(body: Container, entries: Array) -> void:
	var grid := GridContainer.new()
	grid.columns = 2
	grid.add_theme_constant_override("h_separation", 8)
	grid.add_theme_constant_override("v_separation", 8)
	body.add_child(grid)
	for entry: Array in entries:
		var tile := PanelContainer.new()
		tile.set_meta("plain", "%s: %s" % [entry[0], entry[1]])
		tile.size_flags_horizontal = Control.SIZE_EXPAND_FILL
		tile.add_theme_stylebox_override("panel", UI.padded(UI.box(UI.PANEL2, Color(UI.LINE2, 0.6), 2), 10, 7))
		var column := VBoxContainer.new()
		column.add_theme_constant_override("separation", 0)
		column.add_child(UI.smallcaps(entry[0], 15, UI.MUTED))
		var bad: bool = entry.size() > 3 and entry[3]
		column.add_child(UI.label(str(entry[1]), 19, UI.RED if bad else UI.INK, UI.BOLD))
		if entry.size() > 2 and str(entry[2]) != "":
			column.add_child(UI.label(str(entry[2]), 14, UI.MUTED, UI.ITALIC))
		tile.add_child(column)
		grid.add_child(tile)


func alert(body: Container, text: String, tone: Color = UI.RED) -> void:
	var panel := PanelContainer.new()
	var style := UI.box(UI.PANEL.lerp(tone, 0.1), Color(tone, 0.4), 2)
	style.border_width_left = 3
	panel.add_theme_stylebox_override("panel", UI.padded(style, 10, 7))
	panel.add_child(UI.label(text, 15))
	body.add_child(panel)


func note(body: Container, text: String) -> Label:
	var line := UI.label(text, 14, UI.MUTED, UI.ITALIC)
	body.add_child(line)
	return line


func sub_head(body: Container, text: String) -> void:
	body.add_child(UI.smallcaps(text, 17))


func pills(body: Container) -> HFlowContainer:
	var flow := HFlowContainer.new()
	flow.add_theme_constant_override("h_separation", 6)
	flow.add_theme_constant_override("v_separation", 6)
	body.add_child(flow)
	return flow


func picker(body: Container, key: String, node_name: String, options: Array, selected: int,
		on_pick: Callable) -> OptionButton:
	var column := VBoxContainer.new()
	column.size_flags_horizontal = Control.SIZE_EXPAND_FILL
	column.add_child(UI.smallcaps(key, 15, UI.MUTED))
	var choice := OptionButton.new()
	choice.name = node_name
	choice.custom_minimum_size = Vector2(44, 44)
	choice.fit_to_longest_item = false
	choice.text_overrun_behavior = TextServer.OVERRUN_TRIM_ELLIPSIS
	choice.add_theme_font_override("font", UI.REGULAR)
	UI.style_button(choice, UI.padded(UI.box(Color("#FAF3E1"), Color(UI.LINE2, 0.75), 3), 12, 6))
	choice.get_popup().add_theme_constant_override("v_separation", 20)
	for option in options:
		choice.add_item(str(option))
	if not options.is_empty():
		choice.select(clampi(selected, 0, options.size() - 1))
	choice.disabled = options.is_empty() or not on_pick.is_valid()
	if on_pick.is_valid():
		choice.item_selected.connect(on_pick)
	column.add_child(choice)
	body.add_child(column)
	return choice


## Sends one order and keeps its answer for the line under the jump pills.
func order(command: Dictionary) -> Dictionary:
	close_dialog()
	if not exec_command.is_valid():
		_status = tr("UI_ORDERS_UNAVAILABLE")
		_rebuild_later()
		return {"ok": false}
	var result: Variant = exec_command.call(command)
	var answer: Dictionary = result if result is Dictionary else {}
	_status = str(answer.get("txt", answer.get("why", tr("UI_ORDER_SENT"))))
	var fresh: Variant = answer.get("view")
	if fresh is Dictionary and not (fresh as Dictionary).is_empty():
		_view = fresh
	_rebuild_later()
	return answer


func orderable(command: Dictionary) -> Callable:
	return order.bind(command) if exec_command.is_valid() else Callable()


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


static func money(value: float) -> String:
	var amount := absf(value)
	var sign_text := "−" if value < 0 else ""
	if amount >= 10_000_000:
		return "£%s%.0fM" % [sign_text, amount / 1_000_000]
	if amount >= 1_000_000:
		return "£%s%.1fM" % [sign_text, amount / 1_000_000]
	if amount >= 10_000:
		return "£%s%dk" % [sign_text, floori(amount / 1_000 + 0.5)]
	if amount >= 1_000:
		return "£%s%.1fk" % [sign_text, amount / 1_000]
	return "£%s%d" % [sign_text, floori(amount + 0.5)]


## People are counted in thousands.
static func people(thousands: float) -> String:
	if thousands >= 1000000:
		return "%.2fbn" % (thousands / 1000000.0)
	if thousands >= 10000:
		return "%dM" % floori(thousands / 1000.0 + 0.5)
	if thousands >= 1000:
		return "%.1fM" % (thousands / 1000.0)
	return "%dk" % floori(thousands + 0.5)


static func whole(value: float) -> String:
	return str(floori(value + 0.5)).replace("-", "−")
