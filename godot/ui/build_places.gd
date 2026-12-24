extends VBoxContainer
## "Build in many places" (B620, round 8 pick B): choose a building here, tap price tags on the map,
## read the count, cost and worth, then one Build. Prices come from the campaign host.

const T = preload("res://ui/kit/tokens.gd")
const PARTS = preload("res://ui/kit/parts.gd")
const HEADER = preload("res://ui/kit/panel_header.gd")
const ICON = preload("res://ui/kit/icon.gd")
## The four in the owner's picture; the rest sit behind More.
const MAIN_KINDS := ["rail", "school", "fort", "irr"]
const MORE_KINDS := ["uni", "hosp", "barracks", "bank", "silo", "police", "court", "worship"]

var exec_command: Callable
## (kind) -> {rows: {province: {name, cost, net} or {name, why}}, free, treasury}; the host by default.
var quotes_of := Callable()
var kind := ""
var chosen: Array[String] = []
var pinned_header: Control
var pinned_footer: Control
var _map: Node
var _quotes: Dictionary = {}
var _message := ""
var _opened_up := false
var _kind_buttons := {}
var _more: Button
var _more_box: HFlowContainer
var _summary: VBoxContainer
var _hint_card: PanelContainer
var _hint: Label
var _tiles: HBoxContainer
var _note: Label
var _clear: Button
var _build: Button


func _init() -> void:
	name = "BuildPlaces"
	add_theme_constant_override("separation", T.GAP)
	var header := HEADER.new("PlacesTitle", "NoFlag")
	var icon: Control = ICON.new()
	icon.shape = "economy"
	icon.size_flags_vertical = Control.SIZE_SHRINK_CENTER
	header.add_child(icon)
	header.move_child(icon, 0)
	header.title.add_theme_font_size_override("font_size", T.SIZE_TITLE - 2)  # the long title must fit
	header.resized.connect(func(): icon.visible = header.size.x >= 230)  # no room for it on a small screen
	pinned_header = header
	_build_kinds()
	_summary = PARTS.column(T.GAP)
	add_child(_summary)
	_hint_card = PARTS.card("Hint")
	_hint = PARTS.label("", "Small", "HintText", true)
	_hint_card.add_child(_hint)
	_summary.add_child(_hint_card)
	_tiles = PARTS.row(T.GAP)
	_summary.add_child(_tiles)
	for tile: String in ["Chosen", "Cost", "Worth"]:
		_tiles.add_child(_tile(tile))
	_note = PARTS.label("", "Muted", "Note", true)
	_summary.add_child(_note)
	var footer := PARTS.row(T.GAP)
	footer.name = "PlacesFooter"
	_clear = PARTS.button("", "", "Clear")
	_clear.custom_minimum_size.x = 92
	_clear.pressed.connect(clear_choice)
	footer.add_child(_clear)
	_build = PARTS.button("", "Primary", "BuildAll")
	_build.size_flags_horizontal = Control.SIZE_EXPAND_FILL
	_build.pressed.connect(build_chosen)
	footer.add_child(_build)
	pinned_footer = footer


func _build_kinds() -> void:
	var row := PARTS.row(4)
	add_child(row)
	for id: String in MAIN_KINDS:
		row.add_child(_kind_button(id))
	_more = PARTS.button("", "", "More")
	_more.toggle_mode = true
	_more.size_flags_horizontal = Control.SIZE_EXPAND_FILL
	_tight(_more)
	_more.toggled.connect(func(open: bool):
		_more_box.visible = open
		pinned_footer.visible = not open  # room for every kind
		_summary.visible = not open)
	row.add_child(_more)
	_more_box = HFlowContainer.new()
	_more_box.visible = false
	add_child(_more_box)
	for id: String in MORE_KINDS:
		var button := _kind_button(id)
		button.size_flags_horizontal = Control.SIZE_FILL
		button.custom_minimum_size.x = 104
		_more_box.add_child(button)


func _kind_button(id: String) -> Button:
	var button := PARTS.button("", "", "Kind_" + id)
	button.size_flags_horizontal = Control.SIZE_EXPAND_FILL
	_tight(button)
	button.pressed.connect(choose_kind.bind(id))
	_kind_buttons[id] = button
	return button


# Five kinds must share the narrow panel.
func _tight(button: Button) -> void:
	button.add_theme_font_size_override("font_size", T.SIZE_BODY - 1)


# Sets the gold or navy look, then trims the side padding so five words fit 270 points.
func _look(button: Button, variation: String) -> void:
	for state: String in ["normal", "hover", "pressed", "hover_pressed"]:
		button.remove_theme_stylebox_override(state)
	button.theme_type_variation = variation
	if not is_inside_tree():
		return
	for state: String in ["normal", "hover", "pressed", "hover_pressed"]:
		var style := button.get_theme_stylebox(state).duplicate() as StyleBox
		style.content_margin_left = 2
		style.content_margin_right = 2
		button.add_theme_stylebox_override(state, style)

func _tile(title: String) -> PanelContainer:
	var tile := PARTS.card(title)
	tile.theme_type_variation = "Well"
	var box := PARTS.column(0)
	tile.add_child(box)
	box.add_child(PARTS.label("", "Muted", "Name"))
	box.add_child(PARTS.label("", "Figure", "Figure"))
	box.add_child(PARTS.label("", "Muted", "Under"))
	return tile


func _set_tile(title: String, figure: String, under: String, heading := "") -> void:
	var tile := _tiles.get_node(title)
	(tile.find_child("Name", true, false) as Label).text = tr(heading if heading != "" else "PLACES_" + title.to_upper())
	(tile.find_child("Figure", true, false) as Label).text = figure
	(tile.find_child("Under", true, false) as Label).text = under


func _ready() -> void:
	for id: String in _kind_buttons:
		(_kind_buttons[id] as Button).text = tr("PLACES_FARM" if id == "irr" else "BUILD_" + id.to_upper())
	_more.text = tr("PLACES_MORE")
	_clear.text = tr("PLACES_CLEAR")
	(pinned_header as HEADER).title.text = tr("PLACES_TITLE")
	_refresh()


func attach_map(map: Node) -> void:
	_map = map
	_refresh()


## Called on opening, after each month and after each order: re-price and drop what can no longer be built.
func set_campaign_view(_view: Dictionary) -> void:
	if kind == "":
		for id: String in MAIN_KINDS:
			kind = id
			_quotes = _read_quotes(id)
			if not _open_places().is_empty():
				break
		if _open_places().is_empty():
			kind = MAIN_KINDS[0]
	_requote()


func choose_kind(id: String) -> void:
	kind = id
	chosen.clear()
	_message = ""
	_more.button_pressed = false
	_requote()


## A tag, a tapped province or a long press.
func toggle_province(province: String) -> void:
	var row: Dictionary = (_quotes.get("rows", {}) as Dictionary).get(province, {})
	_message = ""
	if province in chosen:
		chosen.erase(province)
	elif row.is_empty():
		_message = tr("PLACES_NOT_OURS")
	elif row.has("why"):
		_message = "%s: %s" % [row.name, row.why]
	else:
		chosen.append(province)
	_refresh()


func map_tapped(province: String) -> void:
	toggle_province(province)


func clear_choice() -> void:
	chosen.clear()
	_message = ""
	_refresh()


## One order for each chosen province; a building beyond the free slots joins the queue.
func build_chosen() -> void:
	if chosen.is_empty() or not exec_command.is_valid():
		return
	var free := int(_quotes.get("free", 0))
	var started := 0
	var queued := 0
	var refused := PackedStringArray()
	var rows: Dictionary = _quotes.get("rows", {})
	for province: String in chosen.duplicate():
		var order := {"kind": "rail", "province": province}
		if kind != "rail":
			order = {"kind": "building" if free > 0 else "queue", "province": province, "building": kind}
		var result: Dictionary = exec_command.call(order.duplicate())
		if not result.get("ok", false) and result.get("full", false):
			order.kind = "queue"
			result = exec_command.call(order.duplicate())
		if not result.get("ok", false):
			var why := str(result.get("txt", result.get("why", "")))
			refused.append("%s: %s" % [rows.get(province, {}).get("name", province), why])
		elif order.kind == "queue":
			queued += 1
		else:
			started += 1
			free -= 1
	chosen.clear()
	_message = tr("PLACES_DONE") % started
	if queued > 0:
		_message += " " + tr("PLACES_QUEUED") % queued
	if not refused.is_empty():
		_message += "\n" + "\n".join(refused)
	_requote()


func _read_quotes(id: String) -> Dictionary:
	if quotes_of.is_valid():
		return quotes_of.call(id)
	var host := get_node_or_null("/root/CampaignHost") if is_inside_tree() else null
	return host.call("BuildQuotes", id) if host != null else {}


func _requote() -> void:
	_quotes = _read_quotes(kind)
	var open := _open_places()
	chosen.assign(chosen.filter(func(id: String) -> bool: return id in open))
	_refresh()


func _open_places() -> Array:
	var rows: Dictionary = _quotes.get("rows", {})
	return rows.keys().filter(func(id) -> bool: return not (rows[id] as Dictionary).has("why"))


# The reason most provinces give, for when none can take this building.
func _common_refusal() -> String:
	var count := {}
	var best := ""
	for row: Dictionary in (_quotes.get("rows", {}) as Dictionary).values():
		var why := str(row.get("why", ""))
		count[why] = int(count.get(why, 0)) + 1
		if best == "" or count[why] > count[best]:
			best = why
	return best


func _refresh() -> void:
	if not is_node_ready():
		return
	var rows: Dictionary = _quotes.get("rows", {})
	var treasury := float(_quotes.get("treasury", 0.0))
	(pinned_header as HEADER).set_sub(tr("PLACES_TREASURY") % PARTS.money(treasury))
	for id: String in _kind_buttons:
		if id in MAIN_KINDS:
			_look(_kind_buttons[id], "Primary" if id == kind else "")
		else:
			(_kind_buttons[id] as Button).theme_type_variation = "Primary" if id == kind else ""
	_look(_more, "Primary" if kind in MORE_KINDS else "")
	var cost := 0.0
	var crops := 0.0
	var gains := PackedStringArray()
	for id: String in chosen:
		cost += float(rows[id].get("cost", 0.0))
		crops += float(rows[id].get("val", 0.0))
		var gain := str(rows[id].get("gain", ""))
		if gain != "" and not gain in gains:
			gains.append(gain)
	var open := _open_places()
	_tiles.visible = not chosen.is_empty()
	_hint_card.visible = chosen.is_empty() or not _message.is_empty()
	if not _message.is_empty():
		_hint.text = _message
	elif open.is_empty():
		_hint.text = tr("PLACES_NONE") + " " + _common_refusal()
	else:
		_hint.text = tr("PLACES_HINT")
	_set_tile("Chosen", str(chosen.size()), tr("PLACES_ONE" if chosen.size() == 1 else "PLACES_MANY"))
	_set_tile("Cost", PARTS.money(cost), tr("PLACES_OF") % PARTS.money(treasury))
	# Only farm works have a money figure, and it is the farmers' crops, not the treasury's income.
	# The game's figure for the other buildings is the AI's ranking score, so it is not shown.
	if kind == "irr":
		_set_tile("Worth", PARTS.signed_money(crops), tr("PLACES_MONTH"), "PLACES_CROPS")
	else:
		_set_tile("Worth", "—", tr("PLACES_NO_VALUE"))
	var notes := PackedStringArray()
	if not chosen.is_empty() and _message.is_empty():
		var free := int(_quotes.get("free", 0))
		if chosen.size() > free:
			notes.append(tr("PLACES_SLOTS") % free)
		if cost > treasury:
			notes.append(tr("PLACES_TOO_DEAR"))
		if kind == "irr":
			notes.append(tr("PLACES_CROPS_NOTE"))
		elif kind == "rail":
			notes.append(tr("PLACES_RAIL_NOTE"))
		else:
			notes.append(tr("PLACES_NOTE") % ", ".join(gains))
	_note.text = " ".join(notes)
	_note.visible = not notes.is_empty()
	_clear.disabled = chosen.is_empty()
	_build.disabled = chosen.is_empty()
	_build.text = tr("PLACES_BUILD") if chosen.is_empty() else \
		tr("PLACES_BUILD_N") % [chosen.size(), PARTS.money(cost)]
	_sync_tags()


func _sync_tags() -> void:
	if not is_instance_valid(_map) or not is_inside_tree():
		return
	if not is_visible_in_tree():
		_map.price_tags.clear()
		return
	var list: Array = []
	var rows: Dictionary = _quotes.get("rows", {})
	for id: String in _open_places():
		var anchor: Vector2 = _map.sim_centre(id)
		if not anchor.is_finite():
			continue
		var price := PARTS.money(float(rows[id].cost))
		list.append({"id": id, "anchor": anchor, "chosen": id in chosen,
			"text": "✓ " + price if id in chosen else price})
	_map.price_tags.show_tags(list, toggle_province)
	if not _opened_up and not list.is_empty():
		_opened_up = true
		_open_up.call_deferred()  # after the shell has told the map how much the panel covers


func _open_up() -> void:
	if is_instance_valid(_map) and is_visible_in_tree():
		_map.price_tags.open_up()


func _notification(what: int) -> void:
	if what == NOTIFICATION_VISIBILITY_CHANGED and is_node_ready():
		_sync_tags()
	elif what == NOTIFICATION_EXIT_TREE:
		if is_instance_valid(_map):
			_map.price_tags.clear()
		if is_instance_valid(pinned_footer) and pinned_footer.get_parent() == null:
			pinned_footer.queue_free()
		if is_instance_valid(pinned_header) and pinned_header.get_parent() == null:
			pinned_header.queue_free()
