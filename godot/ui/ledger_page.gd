extends VBoxContainer

signal nation_requested(tag: String)

const COLUMNS := {
	"rank": "GN_RANK", "pop": "GN_PEOPLE", "inc": "GN_INCOME", "ind": "GN_MILLS",
	"army": "GN_ARMY", "navy": "GN_NAVY", "lit": "GN_LITERACY",
}

var _view: Dictionary
var _sort_controls: VBoxContainer
var _direction: Button
var _rows: VBoxContainer
var _sort := "rank"
var _ascending := true
var _show_all := false


func _ready() -> void:
	_add_text(self, tr("GN_LEDGER"))
	_sort_controls = VBoxContainer.new()
	add_child(_sort_controls)
	var sort := OptionButton.new()
	sort.custom_minimum_size = Vector2(44, 44)
	sort.get_popup().add_theme_constant_override("v_separation", 24)
	for label in COLUMNS.values():
		sort.add_item(tr(label))
	sort.item_selected.connect(_sort_rows)
	_sort_controls.add_child(sort)
	_direction = Button.new()
	_direction.custom_minimum_size = Vector2(44, 44)
	_direction.pressed.connect(_flip_order)
	_sort_controls.add_child(_direction)
	_rows = VBoxContainer.new()
	add_child(_rows)
	_refresh()


func set_campaign_view(view: Dictionary) -> void:
	_view = view
	if is_node_ready():
		_refresh()


func _sort_rows(index: int) -> void:
	var column: String = COLUMNS.keys()[index]
	_ascending = true
	_sort = column
	_refresh()


func _flip_order() -> void:
	_ascending = not _ascending
	_refresh()


func _refresh() -> void:
	_sort_controls.visible = _view.has("ledger")
	_direction.text = tr("GN_ASCENDING" if _ascending else "GN_DESCENDING")
	for child in _rows.get_children():
		_rows.remove_child(child)
		child.queue_free()
	if not _view.has("ledger"):
		_add_text(_rows, tr("GN_LEDGER_UNAVAILABLE"))
		_show_player()
		return
	var nations: Array = _view["ledger"].duplicate()
	nations.sort_custom(_before)
	for row in nations.slice(0, nations.size() if _show_all else 20):
		var tag: String = row["tag"]
		var copy := "%s · %s" % [row["name"], _format(_sort, row[_sort])]
		_add_button(copy, func(): nation_requested.emit(tag))
	if nations.size() > 20:
		_add_button(tr("GN_FEWER_NATIONS" if _show_all else "GN_MORE_NATIONS"), _toggle_all)


func _before(left: Dictionary, right: Dictionary) -> bool:
	if left[_sort] == right[_sort]:
		return left["rank"] < right["rank"]
	return left[_sort] < right[_sort] if _ascending else left[_sort] > right[_sort]


func _show_player() -> void:
	var nation: Dictionary = _view.get("nation", {})
	if nation.is_empty():
		return
	_add_text(_rows, str(nation["n"]))
	var stats: Dictionary = nation.get("stat", {})
	_add_stat("pop", stats.get("pop"))
	_add_stat("inc", float(stats["gdp"]) * 12.0 if stats.has("gdp") else null)
	_add_stat("lit", stats.get("lit"))
	if _view.has("units"):
		var army := 0
		var navy := 0
		for unit in _view["units"]:
			if unit["owner"] != nation["tag"] or unit["rebel"]:
				continue
			if unit["naval"]:
				navy += int(unit["count"])
			else:
				army += int(unit["count"])
		_add_stat("army", army)
		_add_stat("navy", navy)


func _add_stat(key: String, value: Variant) -> void:
	if value != null:
		_add_text(_rows, "%s · %s" % [tr(COLUMNS[key]), _format(key, value)])


func _format(key: String, value: float) -> String:
	match key:
		"pop": return tr("GN_FIGURE_K") % str(roundi(value))
		"inc": return tr("GN_FIGURE_MONEY") % str(roundi(value))
		"lit": return tr("GN_FIGURE_PERCENT") % roundi(value * 100.0)
	return str(roundi(value))


func _toggle_all() -> void:
	_show_all = not _show_all
	_refresh()


func _add_button(copy: String, action: Callable) -> void:
	var button := Button.new()
	button.text_overrun_behavior = TextServer.OVERRUN_TRIM_ELLIPSIS
	button.custom_minimum_size = Vector2(44, 44)
	button.text = copy
	button.pressed.connect(action)
	_rows.add_child(button)


func _add_text(parent: VBoxContainer, copy: String) -> void:
	var label := Label.new()
	label.autowrap_mode = TextServer.AUTOWRAP_WORD_SMART
	label.text = copy
	parent.add_child(label)
