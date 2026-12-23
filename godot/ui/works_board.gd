extends "res://ui/works_orders.gd"
## B609: the Works board as the old JS game drew it (src/ui9.js): status strip, four views, building
## chips, bulk tools, province rows and one basket with one review and one confirm.

const VIEWS := ["bld", "prov", "grid", "ord"]
const GROUPS := ["mil", "eco", "soc", "cul", "rail"]
const SORTS := ["pay", "cost", "lv", "name"]
## Column heads of the grid (WB_SHORT in src/ui9.js).
const SHORT := {"fort": "Fort", "port": "Naval", "depot": "Depot", "barracks": "Barrack", "arsenal": "Arsenal",
	"dock": "Dock", "coal": "Coal", "irr": "Irrigat.", "minew": "Mines", "telegraph": "Telegr.", "customs": "Customs",
	"bank": "Bank", "exchange": "Exch.", "power": "Power", "uni": "Univ.", "hosp": "Hosp.", "school": "School",
	"college": "College", "silo": "Silo", "water": "Water", "police": "Police", "court": "Court", "worship": "Worship",
	"theatre": "Opera", "press": "Press", "rail": "Railway"}
const SYMBOLS := {"can": "+", "need": "–", "building": "…", "queued": "#", "max": "●", "na": ""}

## Kept for the session, as the old board kept them: the basket and how the player likes the page.
static var _owner := ""
static var _month := 0
static var _kind := ""
static var _sort := "pay"
static var _only_can := false
static var _group := "mil"
static var _more := false
static var _target := 2
static var _amount := ""
static var _open := {}
static var _chip_scroll := 0

func _init() -> void:
	super()
	page = "works"


func set_campaign_view(view: Dictionary) -> void:
	var country := str(view.get("country", ""))
	var month := int(view.get("month", 0))
	if country != _owner or month < _month:
		_basket.orders.clear()
		_open.clear()
	_owner = country
	_month = month
	super(view)


func _draw_page() -> void:
	_bar = null
	_review = null
	_basket.data = _data
	text_line(self, tr("MN_WORKS_TITLE"), 1).visible = false
	if _data.is_empty():
		headpiece(preload("res://art/ui/vignette_works.svg"), tr("MN_WORKS_TITLE"), tr("MN_WORKS_NONE"))
		return
	var title := UI.smallcaps(tr("MN_WORKS_TITLE"), 26, UI.RED, true)
	title.name = "Title"
	add_child(title)
	_strip()
	if _basket.kind_row(_kind).is_empty():
		_kind = _best_kind()
	_segments("View", VIEWS, _mode, "MN_VIEW_", func(value: String) -> void:
		_mode = value
		redraw())
	add_result_line()
	match _mode:
		"prov":
			_by_province()
		"grid":
			_grid_view()
		"ord":
			_orders_view()
		_:
			_by_building()
	if _mode != "ord":
		_great_works()
		_all_kinds()
	var space := Control.new()
	space.custom_minimum_size.y = BAR_HEIGHT + 8
	space.mouse_filter = Control.MOUSE_FILTER_IGNORE
	add_child(space)
	_make_bar()


## The building the old board opened on: the one with the best return for its price anywhere.
func _best_kind() -> String:
	var best := "school"
	var score := 0.0
	for pick: Dictionary in _basket.best_list():
		var here: float = pick["net"] / maxf(1.0, pick["cost"])
		if here > score:
			score = here
			best = pick["k"]
	return best


# ---- status strip and segments ----

func _strip() -> void:
	var strip := Button.new()
	strip.name = "Strip"
	strip.custom_minimum_size.y = 58
	UI.style_button(strip, UI.box(UI.PANEL, UI.LINE2, 12, 1, 4), UI.INK)
	strip.pressed.connect(open_info.bind(tr("MN_STATUS_TITLE"), tr("MN_STATUS_BODY") % [
		money(_data["treasury"]), money(_data["spend"]), int(_data["active"]), int(_data["slots"]),
		int(_data["waiting"])]))
	var row := HBoxContainer.new()
	row.set_anchors_and_offsets_preset(Control.PRESET_FULL_RECT)
	row.mouse_filter = Control.MOUSE_FILTER_IGNORE
	strip.add_child(row)
	for entry: Array in [["MN_TREASURY", money(_data["treasury"])], ["MN_SPEND", "~" + money(_data["spend"])],
			["MN_SLOTS", "%d/%d" % [int(_data["active"]), int(_data["slots"])]], ["MN_QUEUE", str(int(_data["waiting"]))]]:
		var column := VBoxContainer.new()
		column.size_flags_horizontal = Control.SIZE_EXPAND_FILL
		column.alignment = BoxContainer.ALIGNMENT_CENTER
		column.add_theme_constant_override("separation", 0)
		column.mouse_filter = Control.MOUSE_FILTER_IGNORE
		for part: Array in [[tr(entry[0]), 12, UI.MUTED, UI.ITALIC], [entry[1], 16, UI.INK, UI.BOLD]]:
			var label := UI.label(part[0], part[1], part[2], part[3], false)
			label.horizontal_alignment = HORIZONTAL_ALIGNMENT_CENTER
			column.add_child(label)
		row.add_child(column)
	add_child(strip)


func _segments(name_prefix: String, values: Array, current: String, key: String, choose: Callable,
		parent: Control = self) -> void:
	var row := HBoxContainer.new()
	row.name = name_prefix + "Seg"
	row.add_theme_constant_override("separation", 6)
	parent.add_child(row)
	for value: String in values:
		var button := UI.pill(tr(key + value.to_upper()), false, 14)
		button.name = name_prefix + "_" + value
		button.size_flags_horizontal = Control.SIZE_EXPAND_FILL
		if value == current:
			UI.style_button(button, UI.box(UI.PANEL2, UI.GOLD, 999, 2))
		button.pressed.connect(choose.bind(value))
		row.add_child(button)


# ---- view 1: by building ----

func _by_building() -> void:
	_chips()
	var info: Dictionary = _basket.kind_row(_kind)
	text_line(self, "%s. %s" % [info.get("n", ""), info.get("d", "")], 15, UI.INK, UI.ITALIC).name = "Description"
	_tools()
	var rows: Array = []
	for province: Dictionary in _data["provinces"]:
		var cell: Dictionary = province["cells"][_kind]
		if _only_can and cell["st"] != "can":
			continue
		rows.append(province)
	rows.sort_custom(_sorts_before)
	var list := VBoxContainer.new()
	list.name = "Rows"
	list.add_theme_constant_override("separation", 2)
	add_child(list)
	for province: Dictionary in rows:
		list.add_child(_row(province))
		line(list)
	if rows.is_empty():
		note(list, tr("MN_NO_PROVINCE"))


func _sorts_before(a: Dictionary, b: Dictionary) -> bool:
	var x: Dictionary = a["cells"][_kind]
	var y: Dictionary = b["cells"][_kind]
	var rank := func(cell: Dictionary) -> int: return 0 if cell["st"] == "can" else (2 if cell["st"] == "na" else 1)
	if _sort == "lv" and x["lv"] != y["lv"]:
		return x["lv"] < y["lv"]
	if _sort == "cost" or _sort == "pay":
		if rank.call(x) != rank.call(y):
			return rank.call(x) < rank.call(y)
		if _sort == "pay":
			var first := float(x["yrs"]) if x.get("yrs") != null else 1e9
			var second := float(y["yrs"]) if y.get("yrs") != null else 1e9
			if not is_equal_approx(first, second):
				return first < second
		if not is_equal_approx(float(x["cost"]), float(y["cost"])):
			return float(x["cost"]) < float(y["cost"])
	return str(a["n"]) < str(b["n"])


func _chips() -> void:
	var scroll := ScrollContainer.new()
	scroll.name = "Chips"
	scroll.vertical_scroll_mode = ScrollContainer.SCROLL_MODE_DISABLED
	scroll.horizontal_scroll_mode = ScrollContainer.SCROLL_MODE_SHOW_NEVER
	scroll.scroll_deadzone = 10
	scroll.custom_minimum_size.y = 56
	add_child(scroll)
	var row := HBoxContainer.new()
	row.add_theme_constant_override("separation", 6)
	scroll.add_child(row)
	for group: String in GROUPS:
		var head := UI.label(tr("MN_GROUP_" + group.to_upper()).to_upper(), 12, UI.MUTED, UI.ITALIC, false)
		head.size_flags_vertical = Control.SIZE_SHRINK_CENTER
		row.add_child(head)
		for info: Dictionary in _data["kinds"]:
			if info["grp"] == group:
				row.add_child(_chip(info))
	_show_chip.call_deferred(scroll, _chip_scroll)
	scroll.get_h_scroll_bar().value_changed.connect(func(value: float) -> void: _chip_scroll = int(value))


## Keeps the row where the player left it, but never with the chosen building out of sight.
func _show_chip(scroll: ScrollContainer, keep: int) -> void:
	await get_tree().process_frame
	if not is_instance_valid(scroll):
		return
	scroll.scroll_horizontal = keep
	var chosen := scroll.find_child("Chip_" + _kind, true, false) as Control
	if chosen:
		scroll.ensure_control_visible(chosen)


func _chip(info: Dictionary) -> Button:
	var kind: String = info["k"]
	var button := Button.new()
	button.name = "Chip_" + kind
	button.text = str(info["n"])
	button.icon = load("res://art/ui/icon_b_%s.svg" % kind)
	button.add_theme_constant_override("icon_max_width", 22)
	button.add_theme_constant_override("h_separation", 6)
	button.custom_minimum_size.y = 52
	button.add_theme_font_override("font", UI.BOLD)
	button.add_theme_font_size_override("font_size", 14)
	var chosen := kind == _kind
	var look := UI.box(UI.PANEL2, UI.GOLD if chosen else UI.LINE2, 12, 2 if chosen else 1)
	UI.padded(look, 10, 4)
	look.content_margin_right = 40
	UI.style_button(button, look)
	for key in ["icon_normal_color", "icon_hover_color", "icon_pressed_color", "icon_focus_color"]:
		button.add_theme_color_override(key, UI.INK)
	var count := int(info["count"])
	var ticks: int = _basket.ticked(kind)
	var badge := UI.label(("%d/%d" % [ticks, count]) if ticks > 0 else str(count), 12,
		Color.WHITE if count > 0 else UI.INK, UI.BOLD, false)
	badge.name = "Count"
	badge.add_theme_stylebox_override("normal", UI.padded(UI.box(UI.TURQ if count > 0 else UI.LINE2,
		Color.TRANSPARENT, 999), 6, 1))
	badge.set_anchors_preset(Control.PRESET_CENTER_RIGHT)
	badge.grow_horizontal = Control.GROW_DIRECTION_BEGIN
	badge.grow_vertical = Control.GROW_DIRECTION_BOTH
	badge.offset_right = -6
	button.add_child(badge)
	button.pressed.connect(func() -> void:
		_kind = kind
		_message = ""
		redraw())
	return button


func _tools() -> void:
	var info: Dictionary = _basket.kind_row(_kind)
	var count := int(info.get("count", 0))
	var box := PanelContainer.new()
	box.name = "Tools"
	box.add_theme_stylebox_override("panel", UI.padded(UI.box(Color("#F1E5C8"), UI.LINE2, 12), 8, 8))
	add_child(box)
	var column := VBoxContainer.new()
	column.add_theme_constant_override("separation", 6)
	box.add_child(column)
	var top := HBoxContainer.new()
	top.add_theme_constant_override("separation", 8)
	column.add_child(top)
	var label := tr("MN_SELECT_ALL") % count if _mode == "bld" else tr("MN_SELECT_ALL_OF") % [info.get("n", ""), count]
	var all := pill(label, true, _select_all, "" if count > 0 else tr("MN_NONE_CAN"))
	all.name = "SelectAll"
	all.size_flags_horizontal = Control.SIZE_EXPAND_FILL
	top.add_child(all)
	if _mode == "bld":
		var more := pill(tr("MN_MORE") + ("  ⌃" if _more else "  ⌄"), false, func() -> void:
			_more = not _more
			redraw())
		more.name = "More"
		top.add_child(more)
	if _more or _mode != "bld":
		_more_tools(column, info, count)
	if _message != "":
		note(column, _message).name = "Message"


func _more_tools(column: VBoxContainer, info: Dictionary, count: int) -> void:
	if _mode == "bld":
		var filter := HBoxContainer.new()
		filter.add_theme_constant_override("separation", 6)
		column.add_child(filter)
		var sort_label := UI.label(tr("MN_SORT"), 14, UI.MUTED, UI.ITALIC, false)
		sort_label.size_flags_vertical = Control.SIZE_SHRINK_CENTER
		filter.add_child(sort_label)
		_segments("Sort", SORTS, _sort, "MN_SORT_", func(value: String) -> void:
			_sort = value
			redraw(), filter)
		filter.get_child(1).size_flags_horizontal = Control.SIZE_EXPAND_FILL
		var only := pill(tr("MN_CAN_NOW"), _only_can, func() -> void:
			_only_can = not _only_can
			redraw())
		only.name = "CanNow"
		filter.add_child(only)
	var levels := maxi(1, int(info.get("max", 1)))
	var target := clampi(_target, 1, levels)
	var raise_row := HBoxContainer.new()
	raise_row.add_theme_constant_override("separation", 6)
	column.add_child(raise_row)
	for level in range(1, levels + 1):
		var button := pill(str(level), level == target, func() -> void:
			_target = level
			redraw())
		button.name = "Level_%d" % level
		raise_row.add_child(button)
	var raise := pill(tr("MN_RAISE") % [str(info.get("n", "")).to_lower(), target], false, func() -> void:
		var added: int = _basket.select_all(_kind, target)
		_message = tr("MN_RAISED") % [added, target]
		redraw(), "" if count > 0 else tr("MN_NONE_CAN"))
	raise.name = "Raise"
	raise.size_flags_horizontal = Control.SIZE_EXPAND_FILL
	raise_row.add_child(raise)
	var money_row := HBoxContainer.new()
	money_row.add_theme_constant_override("separation", 6)
	column.add_child(money_row)
	var amount := LineEdit.new()
	amount.name = "Amount"
	amount.placeholder_text = tr("MN_AMOUNT_HINT")
	amount.text = _amount
	amount.custom_minimum_size = Vector2(170, 44)
	amount.theme = preload("res://ui/theme.tres")
	amount.add_theme_color_override("font_color", UI.INK)
	amount.add_theme_color_override("font_placeholder_color", UI.MUTED)
	amount.add_theme_color_override("caret_color", UI.INK)
	amount.add_theme_stylebox_override("normal", UI.padded(UI.box(UI.PANEL, UI.LINE2, 10), 10, 4))
	amount.add_theme_stylebox_override("focus", UI.padded(UI.box(Color.TRANSPARENT, UI.GOLD, 10, 2), 10, 4))
	amount.text_changed.connect(func(value: String) -> void: _amount = value)
	money_row.add_child(amount)
	var best := pill(tr("MN_BEST"), false, _best)
	best.name = "Best"
	best.size_flags_horizontal = Control.SIZE_EXPAND_FILL
	money_row.add_child(best)
	var fill := pill(tr("MN_FILL") % _basket.free_slots(), false, func() -> void:
		var added: int = _basket.fill_slots()
		_message = tr("MN_TICKED") % added if added > 0 else tr("MN_FILL_NONE")
		redraw())
	fill.name = "Fill"
	column.add_child(fill)
	note(column, tr("MN_TICKS_ONLY"))


func _select_all() -> void:
	var added: int = _basket.select_all(_kind)
	_message = tr("MN_TICKED") % added if added > 0 else tr("MN_ALL_TICKED")
	redraw()


func _best() -> void:
	var limit: float = BASKET.parse_money(_amount)
	if limit <= 0:
		_message = tr("MN_AMOUNT_FIRST")
	else:
		var added: int = _basket.best_within(limit)
		_message = tr("MN_TICKED_WITHIN") % [added, money(limit)]
	redraw()


func _payback(kind: String, cell: Dictionary) -> String:
	if cell["st"] != "can":
		return ""
	if kind == "rail":
		return tr("MN_NOT_PRICED")
	if cell.get("yrs") == null:
		return tr("MN_NO_RETURN")
	var years := float(cell["yrs"])
	return tr("MN_UNDER_A_YEAR") if years < 1 else tr("MN_PAYS_IN") % roundi(years)


func toggle_order(kind: String, province: String) -> void:
	_basket.toggle(kind, province)
	_message = ""
	redraw()


## A province row (.wb-row): a big tick box, level pips, then cost and payback.
func _row(province: Dictionary) -> Button:
	var id: String = province["id"]
	var cell: Dictionary = province["cells"][_kind]
	var on: bool = _basket.has(_kind, id)
	var can: bool = cell["st"] == "can"
	var button := Button.new()
	button.name = "Row_" + id
	button.custom_minimum_size.y = 58
	var look := UI.box(Color(UI.RED, 0.08) if on else Color.TRANSPARENT, Color.TRANSPARENT, 4)
	UI.style_button(button, look)
	button.disabled = not can and not on
	button.tooltip_text = str(cell["txt"]) if button.disabled else ""
	button.pressed.connect(toggle_order.bind(_kind, id))
	var row := HBoxContainer.new()
	row.set_anchors_and_offsets_preset(Control.PRESET_FULL_RECT)
	row.add_theme_constant_override("separation", 10)
	row.mouse_filter = Control.MOUSE_FILTER_IGNORE
	button.add_child(row)
	var tick := Control.new()
	tick.custom_minimum_size = Vector2(44, 44)
	tick.size_flags_vertical = Control.SIZE_SHRINK_CENTER
	tick.mouse_filter = Control.MOUSE_FILTER_IGNORE
	tick.draw.connect(func() -> void:
		var fill := UI.RED if on else (UI.PANEL if can else Color.TRANSPARENT)
		tick.draw_style_box(UI.box(fill, UI.INK if on else (UI.TURQ if can else UI.LINE2), 12, 2),
			Rect2(Vector2.ZERO, tick.size))
		if on:
			tick.draw_polyline([Vector2(13, 23), Vector2(20, 31), Vector2(32, 14)], Color.WHITE, 3.0, true))
	row.add_child(tick)
	var middle := VBoxContainer.new()
	middle.size_flags_horizontal = Control.SIZE_EXPAND_FILL
	middle.alignment = BoxContainer.ALIGNMENT_CENTER
	middle.add_theme_constant_override("separation", 0)
	middle.mouse_filter = Control.MOUSE_FILTER_IGNORE
	middle.add_child(UI.label(str(province["n"]), 16, UI.INK if can or on else UI.MUTED, UI.BOLD, false))
	var state := HBoxContainer.new()
	state.mouse_filter = Control.MOUSE_FILTER_IGNORE
	state.add_child(_pips(int(cell["lv"]), maxi(1, int(cell["max"]))))
	var words := UI.label(str(cell["txt"]), 14, UI.MUTED, UI.ITALIC, false)
	words.name = "State"
	state.add_child(words)
	middle.add_child(state)
	row.add_child(middle)
	var right := VBoxContainer.new()
	right.alignment = BoxContainer.ALIGNMENT_CENTER
	right.add_theme_constant_override("separation", 0)
	right.mouse_filter = Control.MOUSE_FILTER_IGNORE
	if cell["st"] != "na":
		for part: Array in [[money(cell["cost"]), 15, UI.INK, UI.BOLD], [_payback(_kind, cell), 13, UI.MUTED, UI.ITALIC]]:
			var label := UI.label(part[0], part[1], part[2], part[3], false)
			label.horizontal_alignment = HORIZONTAL_ALIGNMENT_RIGHT
			right.add_child(label)
	row.add_child(right)
	return button


func _pips(level: int, count: int) -> Control:
	var node := Control.new()
	node.custom_minimum_size = Vector2(count * 12 + 4, 10)
	node.size_flags_vertical = Control.SIZE_SHRINK_CENTER
	node.mouse_filter = Control.MOUSE_FILTER_IGNORE
	node.draw.connect(func() -> void:
		for index in count:
			var box := Rect2(index * 12, 1, 8, 8)
			if index < level:
				node.draw_rect(box, UI.RED)
			else:
				node.draw_rect(box, UI.RED, false, 1.0))
	return node


# ---- view 2: by province ----

func _by_province() -> void:
	_tools()
	for province: Dictionary in _data["provinces"]:
		var id: String = province["id"]
		var kinds: Array = (_data["kinds"] as Array).filter(func(info): return province["cells"][info["k"]]["st"] != "na")
		var can := kinds.filter(func(info): return province["cells"][info["k"]]["st"] == "can").size()
		var ticks := kinds.filter(func(info): return _basket.has(info["k"], id)).size()
		var open: bool = _open.get(id, id == str(_data["capital"]) and _open.is_empty())
		var head := pill("%s   %s%s  %s" % [province["n"], tr("MN_TICKS_N") % ticks if ticks else "",
			tr("MN_CAN_N") % can, "⌄" if open else "›"], false, func() -> void:
				_open[id] = not open
				redraw())
		head.name = "Fold_" + id
		head.alignment = HORIZONTAL_ALIGNMENT_LEFT
		add_child(head)
		if not open:
			continue
		var tiles := grid(self, 5)
		tiles.name = "Tiles_" + id
		for info: Dictionary in kinds:
			tiles.add_child(_cell_button(info, province, true))


## A building in one province: a tile in the province view, a narrow cell in the grid.
func _cell_button(info: Dictionary, province: Dictionary, tall: bool) -> Button:
	var kind: String = info["k"]
	var id: String = province["id"]
	var cell: Dictionary = province["cells"][kind]
	var on: bool = _basket.has(kind, id)
	var button := Button.new()
	button.name = "Cell_%s_%s" % [kind, id]
	var state := tr("MN_TICKED_WORD") if on else str(cell["txt"])
	if not on and cell["st"] == "can":
		state = money(cell["cost"])
	if tall:
		button.text = "%s %d/%d\n%s" % [info["n"], int(cell["lv"]), int(cell["max"]), state]
		button.custom_minimum_size = Vector2(120, 62)
		button.size_flags_horizontal = Control.SIZE_EXPAND_FILL
		button.autowrap_mode = TextServer.AUTOWRAP_WORD_SMART
	else:
		button.text = "" if cell["st"] == "na" else "%d %s" % [int(cell["lv"]), "✓" if on else SYMBOLS[cell["st"]]]
		button.custom_minimum_size = Vector2(46, 44)
	button.add_theme_font_override("font", UI.BOLD)
	button.add_theme_font_size_override("font_size", 13)
	var border := UI.RED if on else (UI.TURQ if cell["st"] == "can" else UI.LINE)
	UI.style_button(button, UI.box(UI.RED_SOFT if on else UI.PANEL, border, 8, 2 if on else 1),
		UI.INK if cell["st"] == "can" or on else UI.MUTED)
	button.add_theme_color_override("font_disabled_color", UI.MUTED)
	button.disabled = cell["st"] != "can" and not on
	button.tooltip_text = "%s, %s: %s" % [info["n"], province["n"], cell["txt"]] if button.disabled else ""
	button.pressed.connect(toggle_order.bind(kind, id))
	return button


# ---- view 3: grid ----

func _grid_view() -> void:
	_segments("Group", GROUPS, _group, "MN_GROUP_", func(value: String) -> void:
		_group = value
		var first: Array = (_data["kinds"] as Array).filter(func(info): return info["grp"] == value)
		_kind = first[0]["k"] if first else _kind
		redraw())
	note(self, tr("MN_GRID_KEY"))
	var scroll := ScrollContainer.new()
	scroll.name = "GridScroll"
	scroll.vertical_scroll_mode = ScrollContainer.SCROLL_MODE_DISABLED
	scroll.scroll_deadzone = 10
	add_child(scroll)
	var kinds: Array = (_data["kinds"] as Array).filter(func(info): return info["grp"] == _group)
	var table := GridContainer.new()
	table.columns = kinds.size() + 1
	table.add_theme_constant_override("h_separation", 4)
	table.add_theme_constant_override("v_separation", 4)
	scroll.add_child(table)
	var corner := UI.label(tr("MN_PROVINCE"), 13, UI.MUTED, UI.ITALIC, false)
	corner.custom_minimum_size.x = 150
	table.add_child(corner)
	for info: Dictionary in kinds:
		var head := VBoxContainer.new()
		head.mouse_filter = Control.MOUSE_FILTER_IGNORE
		var mark := picture(load("res://art/ui/icon_b_%s.svg" % info["k"]), Vector2(20, 20))
		mark.modulate = UI.INK
		head.add_child(mark)
		var short := UI.label(str(SHORT.get(info["k"], info["n"])), 11, UI.MUTED, UI.REGULAR, false)
		short.horizontal_alignment = HORIZONTAL_ALIGNMENT_CENTER
		head.add_child(short)
		table.add_child(head)
	for province: Dictionary in _data["provinces"]:
		var name_label := UI.label(str(province["n"]), 13, UI.INK, UI.BOLD, false)
		name_label.clip_text = true
		name_label.custom_minimum_size.x = 150
		table.add_child(name_label)
		for info: Dictionary in kinds:
			table.add_child(_cell_button(info, province, false))
	_tools()
