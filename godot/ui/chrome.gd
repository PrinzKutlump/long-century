extends RefCounted
## B597: the old game's frame around the map (src/ui.js drawTop and nav, src/ui3.css landscape):
## top bar, icon rail, map buttons, event toast, page ticker and province search.
## The shell owns this object and passes itself in.

const UI = preload("res://ui/parchment.gd")
const SURROUND = preload("res://ui/paper_surround.gd")
const TOP_HEIGHT := 45.0
const RAIL_X := 4.0
const RAIL_HEIGHT := 280.0
const TICKER_HEIGHT := 32.0
const TOAST_SECONDS := 6.0
## Rail button, icon, page it opens ("" returns to the map).
const RAIL_ITEMS := [
	["Cabinet", "over", "over"], ["Atlas", "map", ""], ["Economy", "eco", "eco"],
	["Research", "tech", "research"], ["Works", "works", "works"], ["Government", "pol", "pol"],
]
## Buttons down the right edge of the map (#mapbtns).
const MAP_ITEMS := [
	["ZoomIn", ""], ["ZoomOut", ""], ["Capital", "cap"], ["Armies", "idle"], ["Find", "find"], ["Build", "works"],
]

var shell: Control
var strip: Control
var more_button: Button
var gear_button: Button
var end_button: Button
var stats_button: Button
var map_buttons: VBoxContainer
var toast: PanelContainer
var ticker: PanelContainer
var subtitle: Label
var _ticker_text: Label
var _toast_text: Label
var _stats: PanelContainer
var _finder: CanvasLayer
var _toast_serial := 0
var _last_report := ""
var _framed := false
var _page := ""


func _init(owner_shell: Control) -> void:
	shell = owner_shell
	strip = shell.get_node("TopStrip")
	_build_background()
	_build_top()
	_build_rail()
	_build_map_buttons()
	_build_messages()


func _build_background() -> void:
	var back := SURROUND.new(shell.get_node("Map") as Control)
	back.name = "Background"
	shell.add_child(back)
	shell.move_child(back, 0)


func _round_button(node_name: String, icon_name: String, size := 44.0) -> Button:
	var button := Button.new()
	button.name = node_name
	button.custom_minimum_size = Vector2(size, size)
	button.size = Vector2(size, size)
	UI.style_button(button, UI.box(Color("#FAF3E1"), Color(UI.LINE2, 0.75), 999, 1, 4), UI.INK,
		UI.box(UI.PANEL2, UI.RED, 999, 1, 4))
	if icon_name != "":
		UI.icon_on(button, icon_name, 20.0)
	return button


func _build_top() -> void:
	var back := UI.box(UI.PANEL, Color.TRANSPARENT, 0, 0, 8)
	back.border_color = Color(1, 1, 1, 0.72)
	back.border_width_bottom = 1
	strip.add_theme_stylebox_override("panel", back)
	var gauges := strip.get_node("Gauges") as Control
	stats_button = Button.new()
	stats_button.name = "Stats"
	UI.style_button(stats_button, StyleBoxEmpty.new())
	stats_button.pressed.connect(_toggle_stats)
	gauges.add_child(stats_button)
	var date := gauges.get_node("DateValue") as Label
	date.add_theme_font_override("font", UI.BOLD)
	date.add_theme_font_size_override("font_size", 15)
	date.mouse_filter = Control.MOUSE_FILTER_IGNORE
	var money := gauges.get_node("TreasuryValue") as Label
	money.add_theme_font_override("font", UI.BOLD)
	money.add_theme_font_size_override("font_size", 14)
	money.add_theme_color_override("font_color", UI.MUTED)
	subtitle = UI.label("", 12, UI.MUTED, UI.ITALIC, false)
	subtitle.name = "Subtitle"
	gauges.add_child(subtitle)
	var ring := Panel.new()
	ring.name = "Ring"
	ring.mouse_filter = Control.MOUSE_FILTER_IGNORE
	ring.add_theme_stylebox_override("panel", UI.box(Color.TRANSPARENT, UI.LINE2, 999, 2))
	gauges.add_child(ring)
	_round_flag(gauges.get_node("Flag") as TextureRect)
	more_button = _round_button("Menu", "disp")
	more_button.tooltip_text = shell.tr("UI_MENU")
	gauges.add_child(more_button)
	gear_button = _round_button("Settings", "gear")
	gear_button.tooltip_text = shell.tr("UI_SETTINGS")
	gauges.add_child(gear_button)
	end_button = Button.new()
	end_button.name = "EndMonth"
	end_button.text = shell.tr("UI_END_MONTH")
	end_button.add_theme_font_override("font", UI.BOLD)
	end_button.add_theme_font_size_override("font_size", 15)
	UI.style_button(end_button, UI.red_box(), UI.CREAM)
	gauges.add_child(end_button)


func _round_flag(flag: TextureRect) -> void:
	var shader := Shader.new()
	shader.code = "shader_type canvas_item;\nvarying vec2 at;\nvoid vertex() { at = VERTEX; }\n"\
		+ "void fragment() { if (distance(at, vec2(13.0)) > 13.0) COLOR.a = 0.0; }"
	var material := ShaderMaterial.new()
	material.shader = shader
	flag.material = material
	flag.mouse_filter = Control.MOUSE_FILTER_IGNORE


## Places the top bar's parts and returns its width. A page shows the government line and the gear;
## the map shows the treasury, as the old header did.
func layout_top(on_page: bool, speed_bar: Control) -> float:
	var gauges := strip.get_node("Gauges") as Control
	var flag := gauges.get_node("Flag") as Control
	var date := gauges.get_node("DateValue") as Label
	var money := gauges.get_node("TreasuryValue") as Label
	var ring := gauges.get_node("Ring") as Control
	flag.position = Vector2(5, 9)
	flag.size = Vector2(26, 26)
	ring.position = flag.position - Vector2(1, 1)
	ring.size = flag.size + Vector2(2, 2)
	money.visible = not on_page
	subtitle.visible = on_page
	gear_button.visible = on_page
	var second: Label = subtitle if on_page else money
	var text_width := maxf(date.get_minimum_size().x, second.get_minimum_size().x + (0.0 if on_page else 16.0))
	date.position = Vector2(37, 5)
	second.position = Vector2(37, 23)
	stats_button.position = Vector2(34, 0)
	stats_button.size = Vector2(maxf(44.0, text_width + 6), 44)
	stats_button.visible = not on_page
	var x := stats_button.position.x + maxf(44.0, text_width + 6) + 4
	var parts: Array = [more_button, gear_button] if on_page else [speed_bar, more_button]
	if on_page:
		parts.append(speed_bar)
	for part: Control in parts:
		if part != speed_bar:
			part.position = Vector2(x, 0)
			part.size = Vector2(44, 44)
		x += 48
	end_button.position = Vector2(x, 0)
	end_button.size = Vector2(maxf(92.0, end_button.get_minimum_size().x), 44)
	var width := x + end_button.size.x + 1
	gauges.custom_minimum_size = Vector2(width, 44)
	gauges.queue_redraw()
	return width


## Where the speed button sits inside the bar, in the shell's coordinates.
func speed_slot(on_page: bool) -> Vector2:
	var x := end_button.position.x - 48
	if not on_page:
		x = more_button.position.x - 48
	return strip.position + Vector2(x, 0)


func _draw_chevron(node: Control) -> void:
	var at := Vector2(node.size.x - 9, 31)
	node.draw_polyline([at + Vector2(-4, -2), at + Vector2(0, 2), at + Vector2(4, -2)], UI.MUTED, 1.6, true)


func _toggle_stats() -> void:
	if is_instance_valid(_stats):
		_stats.queue_free()
		_stats = null
		return
	var view: Dictionary = shell.get("_campaign_view")
	var nation: Dictionary = view.get("nation", {})
	var stat: Dictionary = nation.get("stat", {})
	_stats = PanelContainer.new()
	_stats.name = "StatsDrop"
	_stats.add_theme_stylebox_override("panel", UI.padded(UI.box(UI.PANEL, UI.LINE2, 11, 1, 8), 12, 8))
	var row := HBoxContainer.new()
	row.add_theme_constant_override("separation", 18)
	var net := float(stat.get("net", 0.0))
	for pair: Array in [["Treasury", money_text(float(view.get("treasury", 0.0)))],
			["A month", ("+" if net >= 0 else "") + money_text(net)],
			["Income", money_text(float(stat.get("inc", 0.0)))]]:
		var column := VBoxContainer.new()
		column.add_child(UI.smallcaps(pair[0], 13, UI.MUTED))
		column.add_child(UI.label(pair[1], 15, UI.INK, UI.BOLD, false))
		column.custom_minimum_size.x = 70
		row.add_child(column)
	_stats.add_child(row)
	shell.add_child(_stats)
	_stats.position = Vector2(shell.size.x - 300, strip.position.y + TOP_HEIGHT + 4)


## moneyS of src/ui.js: £49k, £1.0k, £2.4M.
func money_text(value: float) -> String:
	var amount := absf(value)
	var out := str(roundi(amount))
	if amount >= 1e6:
		out = ("%.0f" if amount >= 1e7 else "%.1f") % (amount / 1e6) + "M"
	elif amount >= 1e4:
		out = "%dk" % roundi(amount / 1e3)
	elif amount >= 1e3:
		out = "%.1fk" % (amount / 1e3)
	return ("-£" if value < 0 and roundi(value) != 0 else "£") + out


func _build_rail() -> void:
	var rail := shell.get_node("Rail") as PanelContainer
	rail.add_theme_stylebox_override("panel", UI.padded(UI.box(Color("#EFE7D5"), UI.LINE2, 14, 1, 6), 2, 2))
	var items := rail.get_node("Items") as VBoxContainer
	items.add_theme_constant_override("separation", 2)
	for item: Array in RAIL_ITEMS:
		var button := Button.new()
		button.name = item[0]
		button.tooltip_text = item[0]
		button.custom_minimum_size = Vector2(44, 44)
		UI.icon_on(button, item[1], 20.0, UI.MUTED)
		button.pressed.connect(_open_rail.bind(str(item[2])))
		items.add_child(button)
	highlight("")


func _open_rail(page: String) -> void:
	if page == "":
		shell.call("set_sheet_open", false)
		return
	shell.call("open_campaign_page", page)


## Marks the rail button of the page on screen; no page means the Atlas.
func highlight(page: String) -> void:
	_page = page
	if page == "nat":  # Budget & nation is opened from the Cabinet
		page = "over"
	var items := shell.get_node("Rail/Items")
	var index := 0
	for item: Array in RAIL_ITEMS:
		var button := items.get_child(index) as Button
		var active: bool = str(item[2]) == page
		var look: StyleBox = UI.box(UI.RED_SOFT, Color(UI.RED, 0.35), 14) if active else StyleBoxEmpty.new()
		UI.style_button(button, look)
		(button.get_node("Icon") as Control).modulate = UI.RED if active else UI.MUTED
		index += 1


func _build_map_buttons() -> void:
	map_buttons = VBoxContainer.new()
	map_buttons.name = "MapButtons"
	map_buttons.add_theme_constant_override("separation", 2)
	for item: Array in MAP_ITEMS:
		var button := _round_button(item[0], item[1])
		button.tooltip_text = item[0]
		if item[1] == "":
			button.text = "+" if item[0] == "ZoomIn" else "−"
			button.add_theme_font_size_override("font_size", 22)
		button.pressed.connect(_map_action.bind(str(item[0])))
		map_buttons.add_child(button)
	shell.add_child(map_buttons)


func _map() -> Node:
	return shell.get("_map")


func _map_action(action: String) -> void:
	match action:
		"ZoomIn":
			zoom_by(1.4)
		"ZoomOut":
			zoom_by(1.0 / 1.4)
		"Capital":
			centre_on(str(shell.get("_campaign_view").get("nation", {}).get("cap", "")))
		"Armies":
			shell.call("open_campaign_page", "mil")
		"Find":
			_open_finder()
		"Build":
			shell.call("open_campaign_page", "build")


func zoom_by(factor: float) -> void:
	var map := _map()
	if is_instance_valid(map):
		var screen: Vector2 = (shell.get_node("Map/Viewport") as SubViewport).size
		map.call("_zoom_at", screen * 0.5, factor)


## Puts a sim province in the middle of the map.
func centre_on(province: String) -> bool:
	var map := _map()
	if not is_instance_valid(map):
		return false
	var units: Object = map.get("units")
	var centres: Dictionary = units.get("_centres") if units else {}
	if not centres.has(province):
		return false
	var screen: Vector2 = (shell.get_node("Map/Viewport") as SubViewport).size
	var rect := map.get("map_rect") as Control
	rect.position = screen * 0.5 - Vector2(centres[province]) * float(map.get("zoom"))
	map.call("_clamp_pan")
	return true


## The old game opens on the player's capital, not on the whole world.
func frame_capital(view: Dictionary) -> void:
	var map := _map()
	if _framed or not is_instance_valid(map) or map.get("zoom") == null:
		return
	var capital := str(view.get("nation", {}).get("cap", ""))
	if capital == "":
		return
	var fit := float(map.get("fit_scale"))
	zoom_by(fit * 5.15 / maxf(0.001, float(map.get("zoom"))))
	_framed = centre_on(capital)


func _build_messages() -> void:
	ticker = PanelContainer.new()
	ticker.name = "Ticker"
	var strip_look := UI.box(Color("#EDE1C3"))
	strip_look.border_color = UI.LINE2
	strip_look.border_width_bottom = 1
	ticker.add_theme_stylebox_override("panel", UI.padded(strip_look, 12, 3))
	var row := HBoxContainer.new()
	row.add_theme_constant_override("separation", 9)
	var diamond := Control.new()
	diamond.custom_minimum_size = Vector2(11, 11)
	diamond.size_flags_vertical = Control.SIZE_SHRINK_CENTER
	diamond.draw.connect(func() -> void:
		diamond.draw_colored_polygon([Vector2(5.5, 0), Vector2(11, 5.5), Vector2(5.5, 11), Vector2(0, 5.5)], UI.RED))
	row.add_child(diamond)
	_ticker_text = UI.label("", 14, UI.INK, UI.ITALIC, false)
	_ticker_text.size_flags_horizontal = Control.SIZE_EXPAND_FILL
	_ticker_text.clip_text = true
	row.add_child(_ticker_text)
	ticker.add_child(row)
	ticker.visible = false
	shell.add_child(ticker)
	toast = PanelContainer.new()
	toast.name = "Toast"
	toast.add_theme_stylebox_override("panel", UI.padded(UI.box(UI.PANEL, UI.LINE2, 14, 1, 8), 14, 8))
	_toast_text = UI.label("", 15, UI.INK, UI.ITALIC)
	_toast_text.custom_minimum_size.x = 196
	toast.add_child(_toast_text)
	toast.visible = false
	toast.mouse_filter = Control.MOUSE_FILTER_IGNORE
	shell.add_child(toast)
	stats_button.draw.connect(_draw_chevron.bind(stats_button))


## The newest dispatch, or the welcome line of a new campaign, as ticker and toast.
func announce(view: Dictionary, date_text: String) -> void:
	var nation := str(view.get("name", view.get("nation", {}).get("n", "")))
	var text := ""
	var reports: Array = view.get("reports", [])
	if not reports.is_empty():
		text = str(reports[0].get("text", ""))
	if int(view.get("month", -1)) == 0 and nation != "":
		text = shell.tr("UI_YOU_LEAD") % [nation, date_text]
	var government := str(view.get("nation", {}).get("gov", ""))
	var names: Dictionary = preload("res://ui/politics_sheet.gd").GOVERNMENTS
	subtitle.text = "%s, month %d" % [names.get(government, ""), int(view.get("month", 0)) + 1] if government else ""
	if text == "" or text == _last_report:
		return
	_last_report = text
	_ticker_text.text = text
	_toast_text.text = text
	toast.visible = true
	toast.reset_size()
	_toast_serial += 1
	if shell.is_inside_tree():
		shell.get_tree().create_timer(TOAST_SECONDS).timeout.connect(_hide_toast.bind(_toast_serial))


func _hide_toast(serial: int) -> void:
	if serial == _toast_serial and is_instance_valid(toast):
		toast.visible = false


## findprovince of src/ui5.js: type part of a name, tap a result.
func _open_finder() -> void:
	close_finder()
	_finder = CanvasLayer.new()
	_finder.name = "Finder"
	_finder.layer = 5
	var panel := PanelContainer.new()
	panel.add_theme_stylebox_override("panel", UI.padded(UI.box(UI.PANEL, UI.LINE2, 6, 2, 14), 14, 10))
	panel.position = Vector2(shell.size.x * 0.5 - 180, 8)
	panel.size = Vector2(360, 260)
	var column := VBoxContainer.new()
	var head := HBoxContainer.new()
	head.add_child(UI.smallcaps("Find a province", 22, UI.RED))
	var close := UI.pill(shell.tr("UI_CLOSE"))
	close.name = "FinderClose"
	close.pressed.connect(close_finder)
	head.add_child(close)
	column.add_child(head)
	var query := LineEdit.new()
	query.name = "Query"
	query.placeholder_text = "Province name"
	query.custom_minimum_size.y = 40
	query.theme = preload("res://ui/theme.tres")
	column.add_child(query)
	var scroll := ScrollContainer.new()
	scroll.name = "Results"
	scroll.size_flags_vertical = Control.SIZE_EXPAND_FILL
	scroll.horizontal_scroll_mode = ScrollContainer.SCROLL_MODE_DISABLED
	scroll.scroll_deadzone = 10
	var results := VBoxContainer.new()
	results.name = "Rows"
	results.size_flags_horizontal = Control.SIZE_EXPAND_FILL
	scroll.add_child(results)
	column.add_child(scroll)
	panel.add_child(column)
	_finder.add_child(panel)
	shell.add_child(_finder)
	query.text_changed.connect(_fill_results.bind(results))
	_fill_results("", results)


func _fill_results(query: String, results: VBoxContainer) -> void:
	for child in results.get_children():
		results.remove_child(child)
		child.queue_free()
	var needle := query.strip_edges().to_lower()
	var found: Array = shell.get("_campaign_view").get("provinces", []).filter(
		func(entry): return needle == "" or str(entry.get("name", "")).to_lower().contains(needle))
	found.sort_custom(func(a, b): return str(a.get("name", "")) < str(b.get("name", "")))
	for entry: Dictionary in found.slice(0, 40):
		var button := UI.pill(str(entry.get("name", "")))
		button.mouse_filter = Control.MOUSE_FILTER_PASS
		button.pressed.connect(_pick_province.bind(str(entry.get("id", ""))))
		results.add_child(button)


func _pick_province(province: String) -> void:
	close_finder()
	centre_on(province)
	shell.call("_show_province", province)


func close_finder() -> void:
	if is_instance_valid(_finder):
		_finder.queue_free()
		_finder.name = "ClosingFinder"
	_finder = null


func close_stats() -> void:
	if is_instance_valid(_stats):
		_toggle_stats()
