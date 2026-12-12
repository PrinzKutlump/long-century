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
	var population: Dictionary = nation.get("stat", {}).get("N", {})
	if population.has("SOL"):
		_add_stat("UI_MIL_SOLDIERS", _format_people(float(population.SOL)))
	if nation.has("we"):
		_add_stat("UI_MIL_WAR_EXHAUSTION", tr("UI_MIL_OUT_OF_100") % floori(float(nation.we) + 0.5))
	if nation.has("recq"):
		_add_stat("UI_MIL_BEING_RAISED", str(nation.recq.size()))

	for war: Dictionary in view.get("world", {}).get("wars", []):
		var attackers: Array = war.get("att", [])
		var defenders: Array = war.get("def", [])
		if not (player in attackers or player in defenders):
			continue
		var is_attacker := player in attackers
		var opponents: Array = defenders if is_attacker else attackers
		var score := float(war.get("ws", 0.0)) * (1.0 if is_attacker else -1.0)
		_add_row(tr("UI_MIL_AT_WAR_WITH") % ", ".join(PackedStringArray(opponents)), str(floori(score + 0.5)))


func _format_people(thousands: float) -> String:
	if thousands >= 1000000:
		return "%.2fbn" % (thousands / 1000000.0)
	if thousands >= 10000:
		return "%dM" % floori(thousands / 1000.0 + 0.5)
	if thousands >= 1000:
		return "%.1fM" % (thousands / 1000.0)
	return "%dk" % floori(thousands + 0.5)


func _add_stat(key: String, value: String) -> void:
	_add_row(tr(key), value)


func _add_row(label: String, value: String) -> void:
	var row := HBoxContainer.new()
	row.custom_minimum_size.y = 44
	var title := Label.new()
	title.text = label
	title.autowrap_mode = TextServer.AUTOWRAP_WORD_SMART
	title.size_flags_horizontal = Control.SIZE_EXPAND_FILL
	row.add_child(title)
	var number := Label.new()
	number.text = value
	row.add_child(number)
	_rows.add_child(row)
