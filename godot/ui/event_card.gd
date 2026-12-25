extends CenterContainer
## Presents the current decision. The campaign owns the card and executes choices.

signal choice_confirmed(option_id: String)
signal set_aside

var _body: VBoxContainer
var _panel: PanelContainer
var _scroll: ScrollContainer
var _confirm: Button
var _selection := ""
var _choices := ButtonGroup.new()
var _shown := {}


func show_decision(decision: Dictionary) -> void:
	_ensure_panel()
	# The same decision again keeps the buttons and the player's selection as they are.
	if visible and not decision.is_empty() and decision == _shown:
		return
	_reset()
	_scroll_to_top()
	visible = not decision.is_empty()
	if not visible:
		return
	_shown = decision.duplicate(true)
	add_paragraph(_body, decision.get("title", ""), "Heading", true)
	var month: Variant = decision.get("month", decision.get("t"))
	if month != null:
		add_paragraph(_body, campaign_date(int(month)), "Date")
	add_paragraph(_body, decision.get("txt", ""), "Situation")
	add_paragraph(_body, decision.get("history", ""), "HistoricalRecord")
	add_paragraph(_body, tr("EVENT_PAUSED_PROMPT"), "PausedPrompt")
	for option: Dictionary in decision.get("opts", []):
		var id: String = option["k"]
		var button := _button(option["label"], func(): _select(id))
		button.set_meta("label", option["label"])
		button.set_meta("option_id", id)
		button.toggle_mode = true
		button.button_group = _choices
		_body.add_child(button)
		add_paragraph(_body, option.get("txt", ""), "OptionDetails")
	_confirm = _button(tr("EVENT_CHOOSE_OPTION"), _confirm_selection)
	_confirm.disabled = true
	_body.add_child(_confirm)
	_body.add_child(_button(tr("EVENT_LAY_ASIDE"), _set_aside))


func show_event_record(record: Dictionary) -> void:
	_ensure_panel()
	_reset()
	_scroll_to_top()
	visible = true
	add_paragraph(_body, record.get("title", String(record["id"]).capitalize()), "Heading", true)
	var year: int = record.get("y", 1836 + int(record.get("date", 0) / 12.0))
	add_paragraph(_body, str(year), "Year")
	add_paragraph(_body, record.get("txt", ""), "Situation")
	add_paragraph(_body, record.get("history", ""), "HistoricalRecord")
	_body.add_child(_button(tr("EVENT_CLOSE"), _set_aside))


func _ensure_panel() -> void:
	if is_instance_valid(_panel):
		return
	set_anchors_and_offsets_preset(Control.PRESET_FULL_RECT)
	_panel = PanelContainer.new()
	_panel.mouse_filter = Control.MOUSE_FILTER_STOP
	add_child(_panel)
	_scroll = ScrollContainer.new()
	_scroll.horizontal_scroll_mode = ScrollContainer.SCROLL_MODE_DISABLED
	_scroll.follow_focus = true
	_panel.add_child(_scroll)
	_body = VBoxContainer.new()
	_body.size_flags_horizontal = Control.SIZE_EXPAND_FILL
	_body.add_theme_constant_override("separation", 8)
	_scroll.add_child(_body)
	resized.connect(_fit_panel)
	_fit_panel()


func _fit_panel() -> void:
	_panel.custom_minimum_size = Vector2(minf(size.x * 0.92, 480), size.y * 0.8)


func _reset() -> void:
	for child in _body.get_children():
		_body.remove_child(child)
		child.queue_free()
	_selection = ""
	_confirm = null
	_shown = {}


func _scroll_to_top() -> void:
	if is_instance_valid(_scroll):
		_scroll.scroll_vertical = 0
	_scroll_to_top_deferred.call_deferred()


func _scroll_to_top_deferred() -> void:
	if is_instance_valid(_scroll):
		_scroll.scroll_vertical = 0


func _select(id: String) -> void:
	_selection = id
	for child in _body.get_children():
		if child is Button and child.has_meta("label"):
			var button := child as Button
			var label: String = button.get_meta("label")
			var chosen: bool = button.get_meta("option_id") == id
			button.text = ("\u2713 " + label) if chosen else label
			button.theme_type_variation = "Primary" if chosen else ""
	_confirm.disabled = false
	_confirm.text = tr("EVENT_SEAL_DECREE")
	# The seal button sits below the fold on a phone; bring it into view.
	_scroll.ensure_control_visible.call_deferred(_confirm)


func _confirm_selection() -> void:
	if not _selection.is_empty():
		choice_confirmed.emit(_selection)


func _set_aside() -> void:
	hide()
	set_aside.emit()


static func campaign_date(month: int) -> String:
	var months := ["January", "February", "March", "April", "May", "June", "July", "August",
		"September", "October", "November", "December"]
	var year := 1836 + floori(month / 12.0)
	return "%s %d" % [months[posmod(month, 12)], year]


static func _button(caption: String, action: Callable) -> Button:
	var button := Button.new()
	button.text = caption
	button.autowrap_mode = TextServer.AUTOWRAP_WORD_SMART
	button.custom_minimum_size.y = 44
	button.pressed.connect(action)
	return button


static func add_paragraph(parent: Control, caption: String, node_name: String, heading := false) -> void:
	if caption.is_empty():
		return
	var label := Label.new()
	label.name = node_name
	label.text = caption
	label.autowrap_mode = TextServer.AUTOWRAP_WORD_SMART
	if heading:
		label.add_theme_font_size_override("font_size", roundi(parent.get_theme_default_font_size() * 1.25))
	parent.add_child(label)
