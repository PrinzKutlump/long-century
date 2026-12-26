extends VBoxContainer

## Port of the province sheet (GD19a, #1065, ledger B179): read-only, from the frozen campaign view.

const TOOLTIP = preload("res://ui/tooltip.gd")
const MIN_TOUCH := Vector2(44, 44)
const MAX_GROUPS := 8
const GOOD_KEYS := {"coffee": "UI_PROV_COFFEE", "gold": "UI_PROV_GOLD"}
var _province: Dictionary = {}
var _nation_names: Dictionary = {}
var _name_label: Label
var _meta: Label
var _stats: VBoxContainer
var _tooltip: PanelContainer
var _build_button: Button

## PLAY5c: the player pressed Build here; the shell opens the build page for this province.
signal build_requested(province: String)


func _ready() -> void:
	add_theme_constant_override("separation", 6)
	_name_label = Label.new()
	_name_label.name = "Name"
	_name_label.autowrap_mode = TextServer.AUTOWRAP_WORD_SMART
	add_child(_name_label)
	_meta = Label.new()
	_meta.name = "Meta"
	_meta.autowrap_mode = TextServer.AUTOWRAP_WORD_SMART
	add_child(_meta)
	_stats = VBoxContainer.new()
	_stats.name = "Stats"
	_stats.add_theme_constant_override("separation", 4)
	add_child(_stats)
	_tooltip = TOOLTIP.new()
	_tooltip.name = "Tooltip"
	add_child(_tooltip)
	_build_button = Button.new()
	_build_button.name = "BuildHere"
	_build_button.text = tr("UI_PROV_BUILD")
	_build_button.custom_minimum_size = MIN_TOUCH
	_build_button.pressed.connect(func(): build_requested.emit(str(_province.get("id", ""))))
	add_child(_build_button)


func show_province(view: Dictionary, province_id: String) -> bool:
	_nation_names = view.get("nationNames", {})
	var entries: Variant = view.get("provinces")
	if entries is Array:
		for entry: Variant in entries:
			if entry is Dictionary and str(entry.get("id", "")) == province_id:
				_province = entry
				var mine := str(view.get("country", ""))
				_build_button.visible = _province.get("owner") != null and str(_province.get("owner")) == mine
				_render()
				return true
	_province = {}
	_name_label.text = ""
	_meta.text = ""
	_clear_rows()
	return false


func _render() -> void:
	_name_label.text = str(_province.get("name", ""))
	_meta.text = _meta_text()
	_clear_rows()
	_add_row("People", "UI_PROV_PEOPLE", _ppl(float(_province.get("population", 0.0))), _people_rows())
	_add_row("Unrest", "UI_PROV_UNREST", str(roundi(float(_province.get("unrest", 0.0)))), _unrest_rows())
	_add_row("Farms", "UI_PROV_FARMS", _product("farm"), [])
	_add_row("Mines", "UI_PROV_MINES", _product("mine"), [])
	_add_row("Railway", "UI_PROV_RAILWAY", str(roundi(float(_province.get("rail", 0.0)))), [])
	_add_row("Fort", "UI_PROV_FORT", str(roundi(float(_province.get("fort", 0.0)))), [])


func _add_row(key: String, label_key: String, value: String, rows: Array) -> void:
	var text := tr("UI_PROV_STAT") % [tr(label_key), value]
	if rows.is_empty():
		var label := Label.new()
		label.name = key
		label.autowrap_mode = TextServer.AUTOWRAP_WORD_SMART
		label.text = text
		_stats.add_child(label)
		return
	var button := Button.new()
	button.name = "Stat" + key
	button.text = text
	button.alignment = HORIZONTAL_ALIGNMENT_LEFT
	# Owner (23 Dec 2026): facts with a breakdown look like text, not buttons. The tap target stays.
	button.flat = true
	button.custom_minimum_size = MIN_TOUCH
	button.size_flags_horizontal = Control.SIZE_EXPAND_FILL
	button.pressed.connect(_open_breakdown.bind(tr(label_key), rows, button))
	_stats.add_child(button)


func _open_breakdown(title: String, rows: Array, button: Node) -> void:
	if _tooltip.get_parent() == _stats and _tooltip.visible and _tooltip.get_index() == button.get_index() + 1:
		_tooltip.visible = false
		return
	if _tooltip.get_parent() != null:
		_tooltip.get_parent().remove_child(_tooltip)
	_stats.add_child(_tooltip)
	_stats.move_child(_tooltip, button.get_index() + 1)
	_tooltip.show_breakdown(title, rows)


func _clear_rows() -> void:
	if _tooltip.get_parent() != null:
		_tooltip.get_parent().remove_child(_tooltip)
	add_child(_tooltip)
	_tooltip.visible = false
	for child in _stats.get_children():
		_stats.remove_child(child)
		child.queue_free()


func _meta_text() -> String:
	var parts: Array[String] = []
	var owner_tag := "" if _province.get("owner") == null else str(_province.get("owner"))
	if not owner_tag.is_empty():
		var owner_text: String = str(_nation_names.get(owner_tag, owner_tag))
		if roundi(float(_province.get("colony", 0.0))) == 0:
			owner_text += " " + tr("UI_PROV_COLONY")
		parts.append(owner_text)
	elif bool(_province.get("waste", false)):
		parts.append(tr("UI_PROV_WASTELAND"))
	else:
		parts.append(tr("UI_PROV_UNCLAIMED"))
	var controller := "" if _province.get("controller") == null else str(_province.get("controller"))
	if not controller.is_empty() and controller != owner_tag:
		parts.append(tr("UI_PROV_OCCUPIED") % str(_nation_names.get(controller, controller)))
	if bool(_province.get("sea", false)):
		parts.append(tr("UI_PROV_COASTAL"))
	return " · ".join(PackedStringArray(parts))


func _people_rows() -> Array:
	var groups: Dictionary = _province.get("popGroups", {})
	var codes: Array = groups.keys()
	codes.sort_custom(func(a: Variant, b: Variant) -> bool:
		return (groups[a] as Dictionary).get("n", 0.0) > (groups[b] as Dictionary).get("n", 0.0))
	var rows: Array = []
	for index in mini(codes.size(), MAX_GROUPS):
		var code := str(codes[index])
		rows.append([code, _ppl(float((groups[code] as Dictionary).get("n", 0.0)))])
	return rows


func _unrest_rows() -> Array:
	var controller := "" if _province.get("controller") == null else str(_province.get("controller"))
	return [
		[tr("UI_PROV_CONTROLLER"), controller if not controller.is_empty() else tr("UI_PROV_NONE")],
		[tr("UI_PROV_OCCUPATION"), str(roundi(float(_province.get("occupation", 0.0))))],
		[tr("UI_PROV_REBELS"), str(roundi(float(_province.get("rebels", 0.0))))],
	]


func _product(key: String) -> String:
	var value: Variant = _province.get(key)
	if value == null or str(value).is_empty():
		return tr("UI_PROV_NONE")
	var code := str(value)
	return tr(GOOD_KEYS[code]) if GOOD_KEYS.has(code) else code.capitalize()


func _ppl(value: float) -> String:
	if value >= 1_000_000.0:
		return "%.2fbn" % (value / 1_000_000.0)
	if value >= 1_000.0:
		if value >= 10_000.0:
			return "%.0fM" % (value / 1_000.0)
		return "%.1fM" % (value / 1_000.0)
	return "%dk" % roundi(value)
