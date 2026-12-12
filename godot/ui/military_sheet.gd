extends ScrollContainer

var _rows := VBoxContainer.new()


func _ready() -> void:
	horizontal_scroll_mode = ScrollContainer.SCROLL_MODE_DISABLED
	_rows.size_flags_horizontal = Control.SIZE_EXPAND_FILL
	add_child(_rows)


func show_campaign(view: Dictionary) -> void:
	for row in _rows.get_children():
		_rows.remove_child(row)
		row.queue_free()

	var player: String = view.get("country", "")
	var brigades := {"inf": 0, "cav": 0, "art": 0}
	for unit: Dictionary in view.get("units", []):
		if unit.get("owner") != player or unit.get("naval", false):
			continue
		var kinds: Dictionary = unit.get("kinds", {})
		for kind: String in kinds:
			var group := kind if kind in ["cav", "art"] else "inf"
			brigades[group] += int(kinds[kind])

	_add_stat("UI_MIL_INFANTRY", str(brigades.inf))
	_add_stat("UI_MIL_CAVALRY", str(brigades.cav))
	_add_stat("UI_MIL_ARTILLERY", str(brigades.art))
	var nation: Dictionary = view.get("nation", {})
	if nation.has("we"):
		_add_stat("UI_MIL_WAR_EXHAUSTION", tr("UI_MIL_OUT_OF_100") % floori(float(nation.we) + 0.5))


func _add_stat(key: String, value: String) -> void:
	var row := HBoxContainer.new()
	row.custom_minimum_size.y = 44
	var title := Label.new()
	title.text = tr(key)
	title.autowrap_mode = TextServer.AUTOWRAP_WORD_SMART
	title.size_flags_horizontal = Control.SIZE_EXPAND_FILL
	row.add_child(title)
	var number := Label.new()
	number.text = value
	row.add_child(number)
	_rows.add_child(row)
