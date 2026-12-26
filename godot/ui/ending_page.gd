extends Control
## C4: the page shown when the campaign is over (1936, or the nation has fallen) or a month stopped on an
## error. The host decides which; this only shows it. "Look at the map" leaves one button to come back.

const T = preload("res://ui/kit/tokens.gd")
const PARTS = preload("res://ui/kit/parts.gd")
const CARD = preload("res://ui/event_card.gd")
const WIDTH := 420.0

var kind := ""  # "", "end", "fall" or "failed"
var copy_to := Callable()
var _shell: Control
var _shade: ColorRect
var _body: VBoxContainer
var _see: Button


func setup(shell: Control) -> void:
	_shell = shell
	name = "EndingPage"
	mouse_filter = Control.MOUSE_FILTER_IGNORE
	set_anchors_and_offsets_preset(Control.PRESET_FULL_RECT)
	_shade = ColorRect.new()
	_shade.name = "Shade"
	_shade.color = T.GUIDE_SHADE
	_shade.set_anchors_and_offsets_preset(Control.PRESET_FULL_RECT)
	add_child(_shade)
	var centre := CenterContainer.new()
	centre.set_anchors_and_offsets_preset(Control.PRESET_FULL_RECT)
	centre.mouse_filter = Control.MOUSE_FILTER_IGNORE
	_shade.add_child(centre)
	var panel := PanelContainer.new()
	panel.name = "Panel"
	centre.add_child(panel)
	_body = PARTS.column(T.GAP)
	_body.name = "Body"
	panel.add_child(_body)
	_see = PARTS.button(tr("END_SEE"), "Primary", "SeeEnding")
	_see.pressed.connect(_open)
	add_child(_see)
	_shade.hide()
	_see.hide()
	resized.connect(_fit)


## Every new campaign view passes through here.
func show_view(view: Dictionary) -> void:
	var ending := str(view.get("ending", ""))
	if ending == kind:
		return
	kind = ending
	if kind.is_empty():
		_shade.hide()
		_see.hide()
		return
	_start()
	_fill(view)


func show_failed() -> void:
	kind = "failed"
	_start()
	_fill_failed()


func is_open() -> bool:
	return _shade.visible


## Android back: the page is put away, except after an error, when a save must be loaded.
func close() -> void:
	if kind == "failed":
		return
	_shade.hide()
	_see.show()
	_fit()


func _start() -> void:
	_shell.sync_clock_buttons()
	_shell._layout()
	for child: Node in _body.get_children():
		_body.remove_child(child)
		child.queue_free()
	_open()


func _open() -> void:
	_see.hide()
	_shade.show()
	_fit()


func _fill(view: Dictionary) -> void:
	var nation := str(view.get("name", ""))
	var fall := kind == "fall"
	_title(tr("END_TITLE_FALL") % nation if fall else tr("END_TITLE_1936"))
	var month := int(view.get("month", 0))
	_line(tr("END_TEXT_FALL") % [nation, CARD.campaign_date(month)] if fall else tr("END_TEXT_1936") % nation)
	if not fall:
		var held := 0
		for province: Variant in view.get("provinces", []):
			if str(province.get("owner", "")) == str(view.get("country", "")):
				held += 1
		var rank := 0
		for row: Variant in view.get("ledger", []):
			if str(row.get("tag", "")) == str(view.get("country", "")):
				rank = int(row.get("rank", 0))
		if rank > 0:
			_line(tr("END_RANK") % rank)
		_line(tr("END_PROVINCES") % held)
	var map := _button("Map", tr("END_MAP"), "")
	map.pressed.connect(close)
	_menu_button()


func _fill_failed() -> void:
	_title(tr("END_BROKEN_TITLE"))
	_line(tr("END_BROKEN_TEXT"))
	var host := get_node_or_null("/root/CampaignHost")
	var save := {}
	if host != null:
		for row: Dictionary in host.call("ListSaves"):  # newest first
			if not row.get("broken", false) and bool(row.get("current", false)):
				save = row
				break
	if save.is_empty():
		_button("Load", tr("END_NO_SAVE"), "").disabled = true
	else:
		var load_last := _button("Load", tr("END_LOAD") % int(save["year"]), "Primary")
		load_last.pressed.connect(_load.bind(str(save["slot"])))
	var copy := _button("CopyError", tr("END_COPY"), "")
	copy.pressed.connect(_copy_error.bind(copy))
	_menu_button()


func _copy_error(button: Button) -> void:
	var host := get_node_or_null("/root/CampaignHost")
	var text := str(host.call("FailedText")) if host != null else ""
	if copy_to.is_valid():
		copy_to.call(text)
	else:
		DisplayServer.clipboard_set(text)
	button.text = tr("END_COPIED")


func _load(slot: String) -> void:
	var result: Dictionary = get_node("/root/CampaignHost").call("LoadGame", slot)
	if bool(result.get("ok", false)):
		get_tree().reload_current_scene()
	else:
		_line(str(result.get("why", "")))


func _menu_button() -> void:
	var menu := _button("Menu", tr("END_MENU"), "")
	menu.pressed.connect(func() -> void: _shell._menu.go_main_menu())


func _title(text: String) -> void:
	var label := PARTS.label(text, "Title", "Title", true)
	label.horizontal_alignment = HORIZONTAL_ALIGNMENT_CENTER
	_body.add_child(label)


func _line(text: String) -> void:
	var label := PARTS.label(text, "", "", true)
	label.horizontal_alignment = HORIZONTAL_ALIGNMENT_CENTER
	_body.add_child(label)


func _button(node_name: String, text: String, variant: String) -> Button:
	var button := PARTS.button(text, variant, node_name)
	_body.add_child(button)
	return button


func _fit() -> void:
	_body.custom_minimum_size.x = minf(WIDTH, size.x * 0.8)
	var margins: Dictionary = _shell._safe_margins()
	_see.size = Vector2(220.0, T.TOUCH)
	_see.position = Vector2(margins["left"] + T.RAIL_AT.x + T.RAIL_ITEM.x + T.EDGE,
		size.y - margins["bottom"] - T.TOUCH - T.EDGE)
