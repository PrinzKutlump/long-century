extends VBoxContainer
## B609: the parts the old game's pages share (src/ui3.js pageHTML, fr, tl, gz, lr, kr), for the
## Economy, Works and Research menus. Each page draws itself in _draw_page(); the shell passes the
## campaign view, and CampaignHost.MenuData supplies the figures the old pages worked out themselves.

const UI = preload("res://ui/parchment.gd")
const ENGLISH = preload("res://ui/menus.en.translation")

var exec_command: Callable
## Tests and tools may supply the figures; by default they come from the running campaign.
var data_source: Callable

var page := ""
var _view: Dictionary = {}
var _data: Dictionary = {}
var _jumpbar: Control
var _pinned: Control
var _sections: Array = []
var _dialog: CanvasLayer
var _result: Label
var _last_result := ""
## Folded frames, remembered for the session (the old game kept them in local storage).
static var _folded := {}


func _init() -> void:
	TranslationServer.add_translation(ENGLISH)
	add_theme_constant_override("separation", 12)


## The shell's two ways of wiring a page: a preview and a command, or the exec_command property.
func configure(_preview: Callable, command: Callable) -> void:
	exec_command = command


func set_campaign_view(view: Dictionary) -> void:
	_view = view
	_data = _fetch()
	_rebuild()


## Draws the page again from the figures already held (after a tick, a sort or a fold). Deferred, so
## the button that asked for it is not taken off the screen while it is still handling the finger.
func redraw() -> void:
	_rebuild.call_deferred()


func _rebuild() -> void:
	for child in get_children():
		remove_child(child)
		child.queue_free()
	_sections = []
	_jumpbar = null
	_pinned = null
	_dialog = null
	_result = null
	_draw_page()
	_pass_touches(self)


func _draw_page() -> void:
	pass


func _fetch() -> Dictionary:
	var found: Variant = {}
	if data_source.is_valid():
		found = data_source.call(page)
	elif is_inside_tree() and get_node_or_null("/root/CampaignHost") != null:
		found = get_node("/root/CampaignHost").call("MenuData", page)
	if not found is Dictionary:
		return {}
	var country := str((found as Dictionary).get("country", ""))
	return found if country == str(_view.get("country", country)) else {}


## A finger drag on anything here scrolls the page; a tap still presses a button.
func _pass_touches(node: Node) -> void:
	for child: Node in node.get_children():
		if child is Control and (child as Control).mouse_filter == Control.MOUSE_FILTER_STOP \
				and not child is LineEdit:
			(child as Control).mouse_filter = Control.MOUSE_FILTER_PASS
		if not child is CanvasLayer:
			_pass_touches(child)


# ---- page parts ----

## Vignette, title in red small capitals, italic line and the ornament.
func headpiece(vignette: Texture2D, title: String, line: String) -> void:
	var head := VBoxContainer.new()
	head.name = "Headpiece"
	head.add_theme_constant_override("separation", 1)
	head.add_child(picture(vignette, Vector2(96, 55)))
	head.add_child(UI.smallcaps(title, 30, UI.RED, true))
	var sub := UI.label(line, 16, UI.MUTED, UI.ITALIC)
	sub.horizontal_alignment = HORIZONTAL_ALIGNMENT_CENTER
	head.add_child(sub)
	head.add_child(picture(UI.HEADORN, Vector2(320, 22)))
	add_child(head)


func picture(texture: Texture2D, at_least: Vector2) -> TextureRect:
	var node := TextureRect.new()
	node.texture = texture
	node.expand_mode = TextureRect.EXPAND_IGNORE_SIZE
	node.stretch_mode = TextureRect.STRETCH_KEEP_ASPECT_CENTERED
	node.custom_minimum_size = at_least
	node.mouse_filter = Control.MOUSE_FILTER_IGNORE
	return node


## The jump pills under the headpiece; they stay at the top once the page scrolls past them.
func jump_pills(names: Array) -> void:
	_jumpbar = _pill_row(names)
	_jumpbar.name = "Jumpbar"
	add_child(_jumpbar)


func _pill_row(names: Array) -> Control:
	var bar := PanelContainer.new()
	bar.add_theme_stylebox_override("panel", UI.padded(UI.box(UI.BG), 6, 5))
	var row := HBoxContainer.new()
	row.add_theme_constant_override("separation", 6)
	bar.add_child(row)
	for index in names.size():
		var button := UI.pill(str(names[index]))
		button.name = "Jump%d" % index
		button.add_theme_font_override("font", UI.REGULAR)
		button.pressed.connect(jump_to.bind(index))
		row.add_child(button)
	bar.set_meta("names", names)
	return bar


func scroller() -> ScrollContainer:
	var node := get_parent()
	while node != null and not node is ScrollContainer:
		node = node.get_parent()
	return node as ScrollContainer


func jump_to(index: int) -> void:
	var scroll := scroller()
	if scroll == null or index >= _sections.size():
		return
	var frame_node: Control = _sections[index]
	var offset := frame_node.global_position.y - scroll.global_position.y + scroll.scroll_vertical
	scroll.scroll_vertical = int(offset - _jumpbar.size.y - 4)


func _process(_delta: float) -> void:
	var scroll := scroller()
	if scroll == null or not is_instance_valid(_jumpbar):
		return
	var past := _jumpbar.global_position.y < scroll.global_position.y and is_visible_in_tree()
	if past and not is_instance_valid(_pinned):
		_pinned = _pill_row(_jumpbar.get_meta("names"))
		_pinned.name = "PinnedJumpbar"
		_pinned.top_level = true
		add_child(_pinned)
		_pass_touches(_pinned)
	if is_instance_valid(_pinned):
		_pinned.visible = past
		_pinned.global_position = scroll.global_position
		_pinned.size = Vector2(scroll.size.x, _jumpbar.size.y)


## One folding parchment frame. Returns its body; the order of frames matches the jump pills.
func frame(title: String, summary := "", info := "", closed := false) -> VBoxContainer:
	var margin := MarginContainer.new()
	margin.name = "Frame%d" % _sections.size()
	margin.add_theme_constant_override("margin_left", 13)
	margin.add_theme_constant_override("margin_right", 13)
	var panel := PanelContainer.new()
	var look := UI.padded(UI.box(UI.PANEL, UI.LINE2, 3, 1, 8), 16, 14)
	look.content_margin_bottom = 24
	panel.add_theme_stylebox_override("panel", look)
	panel.draw.connect(UI.ornaments.bind(panel))
	var content := VBoxContainer.new()
	content.add_theme_constant_override("separation", 6)
	panel.add_child(content)
	var head := HBoxContainer.new()
	head.custom_minimum_size.y = 44
	var name_label := UI.smallcaps(title, 23, UI.RED)
	name_label.autowrap_mode = TextServer.AUTOWRAP_OFF
	name_label.size_flags_horizontal = Control.SIZE_SHRINK_BEGIN
	name_label.size_flags_vertical = Control.SIZE_SHRINK_CENTER
	head.add_child(name_label)
	var note_label := UI.label(summary, 14, UI.MUTED, UI.ITALIC, false)
	note_label.size_flags_horizontal = Control.SIZE_EXPAND_FILL
	head.add_child(note_label)
	if info != "":
		var help := plain_button("i", 13, UI.MUTED, UI.box(Color.TRANSPARENT, UI.MUTED, 10))
		help.name = "Info"
		var coin: StyleBoxFlat = help.get_theme_stylebox("normal")
		coin.expand_margin_left = -12
		coin.expand_margin_right = -12
		coin.expand_margin_top = -12
		coin.expand_margin_bottom = -12
		help.pressed.connect(open_info.bind(title, info))
		head.add_child(help)
	var fold := plain_button("", 22, UI.MUTED, StyleBoxEmpty.new())
	fold.name = "Fold"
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
	var key := page + ":" + title
	body.visible = not _folded.get(key, closed)
	fold.text = "⌄" if body.visible else "›"
	fold.pressed.connect(func() -> void:
		body.visible = not body.visible
		_folded[key] = not body.visible
		fold.text = "⌄" if body.visible else "›"
		panel.queue_redraw())
	margin.add_child(panel)
	add_child(margin)
	_sections.append(margin)
	return body


func plain_button(text: String, size: int, color: Color, look: StyleBox) -> Button:
	var button := Button.new()
	button.text = text
	button.custom_minimum_size = Vector2(44, 44)
	button.add_theme_font_override("font", UI.BOLD)
	button.add_theme_font_size_override("font_size", size)
	UI.style_button(button, look, color)
	return button


func pill(text: String, primary := false, action := Callable(), why := "") -> Button:
	var button := UI.pill(text, primary and why == "")
	button.size_flags_vertical = Control.SIZE_SHRINK_CENTER
	if why != "":
		UI.disable(button)
		button.tooltip_text = why
	elif action.is_valid():
		button.pressed.connect(action)
	return button


func text_line(parent: Control, value: String, size := 16, color := UI.INK, font: Font = null) -> Label:
	var node := UI.label(value, size, color, font)
	parent.add_child(node)
	return node


func note(parent: Control, value: String) -> Label:
	return text_line(parent, value, 14, UI.MUTED, UI.ITALIC)


func line(parent: Control) -> void:
	var rule := ColorRect.new()
	rule.color = Color(UI.LINE2, 0.55)
	rule.custom_minimum_size.y = 1
	rule.mouse_filter = Control.MOUSE_FILTER_IGNORE
	parent.add_child(rule)


func grid(parent: Control, columns: int) -> GridContainer:
	var node := GridContainer.new()
	node.columns = columns
	node.add_theme_constant_override("h_separation", 8)
	node.add_theme_constant_override("v_separation", 8)
	parent.add_child(node)
	return node


## A figure tile (.kpi), with a sparkline when there is history for it.
func tile(parent: Control, key: String, value: String, detail: String, history: Array = []) -> PanelContainer:
	var panel := PanelContainer.new()
	panel.size_flags_horizontal = Control.SIZE_EXPAND_FILL
	panel.add_theme_stylebox_override("panel", UI.padded(UI.box(UI.PANEL2, UI.LINE, 2), 12, 8))
	var row := HBoxContainer.new()
	var column := VBoxContainer.new()
	column.size_flags_horizontal = Control.SIZE_EXPAND_FILL
	column.add_theme_constant_override("separation", 0)
	column.add_child(UI.smallcaps(key, 15, UI.MUTED))
	column.add_child(UI.label(value, 21, UI.INK, UI.BOLD))
	if detail != "":
		column.add_child(UI.label(detail, 14, UI.MUTED, UI.ITALIC))
	row.add_child(column)
	var values := history.filter(func(x): return x != null)
	if values.size() >= 3:
		var spark := Control.new()
		spark.custom_minimum_size = Vector2(72, 24)
		spark.size_flags_vertical = Control.SIZE_SHRINK_CENTER
		spark.mouse_filter = Control.MOUSE_FILTER_IGNORE
		spark.draw.connect(func() -> void:
			var low: float = values.min()
			var high: float = values.max()
			var points := PackedVector2Array()
			for index in values.size():
				var share := 0.5 if high - low < 1e-9 else (float(values[index]) - low) / (high - low)
				points.append(Vector2(2.0 + index * 68.0 / (values.size() - 1), 21.0 - share * 18.0))
			spark.draw_polyline(points, UI.GOLD, 1.5, true)
			spark.draw_circle(points[points.size() - 1], 2.2, UI.GOLD))
		row.add_child(spark)
	panel.add_child(row)
	parent.add_child(panel)
	return panel


func bar(share: float, fill: Color, mark := -1.0, height := 16.0) -> Control:
	var node := Control.new()
	node.custom_minimum_size = Vector2(40, height)
	node.mouse_filter = Control.MOUSE_FILTER_IGNORE
	node.set_meta("share", clampf(share, 0.0, 1.0))
	node.draw.connect(func() -> void:
		var top := node.size.y * 0.5 - 4
		node.draw_style_box(UI.box(Color(UI.LINE, 0.8), Color.TRANSPARENT, 4), Rect2(0, top, node.size.x, 8))
		var width: float = node.size.x * clampf(share, 0.0, 1.0)
		if width >= 1.0:
			node.draw_style_box(UI.box(fill, Color.TRANSPARENT, 4), Rect2(0, top, width, 8))
		if mark >= 0.0:
			node.draw_rect(Rect2(node.size.x * mark - 1, 0, 2, node.size.y), Color(UI.INK, 0.7)))
	return node


## A gauge row (.gz): label, bar with its mark, figure on the right.
func gauge(parent: Control, key: String, share: float, shown: String, fill: Color, mark := -1.0) -> HBoxContainer:
	var row := HBoxContainer.new()
	row.add_theme_constant_override("separation", 10)
	row.custom_minimum_size.y = 36
	var name_label := UI.smallcaps(key, 15, UI.MUTED)
	name_label.size_flags_horizontal = Control.SIZE_FILL
	name_label.size_flags_vertical = Control.SIZE_SHRINK_CENTER
	name_label.custom_minimum_size.x = 210
	row.add_child(name_label)
	var meter := bar(share, fill, mark)
	meter.size_flags_horizontal = Control.SIZE_EXPAND_FILL
	meter.size_flags_vertical = Control.SIZE_SHRINK_CENTER
	row.add_child(meter)
	var number := UI.label(shown, 15, UI.INK, UI.BOLD, false)
	number.horizontal_alignment = HORIZONTAL_ALIGNMENT_RIGHT
	number.vertical_alignment = VERTICAL_ALIGNMENT_CENTER
	number.custom_minimum_size.x = 64
	row.add_child(number)
	row.set_meta("plain", "%s: %s" % [key, shown])
	parent.add_child(row)
	return row


## A dotted key and figure row (.kr).
func pair(parent: Control, key: String, value: String, color := UI.INK) -> HBoxContainer:
	var row := HBoxContainer.new()
	row.add_theme_constant_override("separation", 12)
	row.custom_minimum_size.y = 28
	var name_label := UI.smallcaps(key, 16, UI.MUTED)
	name_label.size_flags_horizontal = Control.SIZE_EXPAND_FILL
	row.add_child(name_label)
	var figure := UI.label(value, 16, color, UI.BOLD, false)
	figure.horizontal_alignment = HORIZONTAL_ALIGNMENT_RIGHT
	row.add_child(figure)
	row.set_meta("plain", "%s: %s" % [key, value])
	parent.add_child(row)
	line(parent)
	return row


## A list row (.lr): lead, bold name over a small line and bar, a figure, then buttons.
func item(parent: Control, title: String, detail := "", value := "", value_detail := "",
		share := -1.0, fill := UI.GOLD, lead: Control = null) -> HBoxContainer:
	var row := HBoxContainer.new()
	row.add_theme_constant_override("separation", 10)
	row.custom_minimum_size.y = 52
	if lead:
		lead.size_flags_vertical = Control.SIZE_SHRINK_CENTER
		row.add_child(lead)
	var column := VBoxContainer.new()
	column.size_flags_horizontal = Control.SIZE_EXPAND_FILL
	column.size_flags_vertical = Control.SIZE_SHRINK_CENTER
	column.add_theme_constant_override("separation", 0)
	column.add_child(UI.label(title, 16, UI.INK, UI.BOLD))
	if detail != "":
		var second := UI.label(detail, 14, UI.MUTED, UI.ITALIC)
		second.name = "Detail"
		column.add_child(second)
	if share >= 0.0:
		column.add_child(bar(share, fill, -1.0, 10.0))
	row.add_child(column)
	if value != "":
		var right := VBoxContainer.new()
		right.size_flags_vertical = Control.SIZE_SHRINK_CENTER
		right.add_theme_constant_override("separation", 0)
		var figure := UI.label(value, 15, UI.INK, UI.BOLD, false)
		figure.horizontal_alignment = HORIZONTAL_ALIGNMENT_RIGHT
		right.add_child(figure)
		if value_detail != "":
			var small := UI.label(value_detail, 13, UI.MUTED, UI.ITALIC, false)
			small.horizontal_alignment = HORIZONTAL_ALIGNMENT_RIGHT
			right.add_child(small)
		row.add_child(right)
	row.set_meta("plain", title)
	parent.add_child(row)
	return row


# ---- sheets and orders ----

func open_info(title: String, body: String) -> void:
	ask(title, body, "", Callable())


## The confirm sheet of the old game; with no action it is only an explanation.
func ask(title: String, body: String, confirm: String, action: Callable) -> void:
	close_dialog()
	var close_text := tr("MN_CANCEL") if action.is_valid() else tr("MN_CLOSE")
	_dialog = UI.dialog(title, body, close_text, close_dialog, confirm, action)
	add_child(_dialog)


func close_dialog() -> void:
	if is_instance_valid(_dialog):
		_dialog.name = "ClosingDialog"
		_dialog.queue_free()
	_dialog = null


## Sends one order and remembers the answer for the next drawing of the page.
func order(command: Dictionary) -> Dictionary:
	close_dialog()
	var result: Dictionary = {"ok": false, "why": tr("MN_ORDERS_UNAVAILABLE")}
	if exec_command.is_valid():
		var answer: Variant = exec_command.call(command)
		result = answer if answer is Dictionary else {"ok": true}
	var fallback := tr("MN_ORDER_SENT") if bool(result.get("ok", false)) else tr("MN_ORDER_REFUSED")
	show_result(str(result.get("txt", result.get("why", fallback))))
	return result


## The line under the jump pills that answers an order; call add_result_line() where it belongs.
func show_result(text: String) -> void:
	_last_result = text
	if is_instance_valid(_result):
		_result.text = text
		_result.visible = true


func add_result_line() -> void:
	_result = UI.label(_last_result, 15, UI.RED, UI.ITALIC)
	_result.name = "OrderResult"
	_result.visible = _last_result != ""
	add_child(_result)


# ---- figures, as src/ui.js printed them ----

static func money(value: float) -> String:
	var amount := absf(value)
	var out := str(roundi(amount))
	if amount >= 1e6:
		out = ("%.0f" if amount >= 1e7 else "%.1f") % (amount / 1e6) + "M"
	elif amount >= 1e4:
		out = "%dk" % roundi(amount / 1e3)
	elif amount >= 1e3:
		out = "%.1fk" % (amount / 1e3)
	return ("-£" if value < 0 and roundi(value) != 0 else "£") + out


static func people(value: float) -> String:
	if value >= 1e6:
		return "%.2fbn" % (value / 1e6)
	if value >= 1e3:
		return ("%.0f" if value >= 1e4 else "%.1f") % (value / 1e3) + "M"
	return "%dk" % roundi(value)


static func percent(share: float) -> String:
	return "%d%%" % roundi(share * 100.0)
