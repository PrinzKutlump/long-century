extends VBoxContainer
## The Army page, Night atlas round 8 option A (B620): one card per front showing our brigades against the
## enemy's; the open card holds its order keys and the others stay short. Navy and Recruit are tabs.
## Numbers come from the published CampaignView ("army" and "military"); orders go through the bridge.

const T = preload("res://ui/kit/tokens.gd")
const PARTS = preload("res://ui/kit/parts.gd")
const TABS = preload("res://ui/kit/tabs.gd")
const VERSUS = preload("res://ui/military_versus.gd")
const ENGLISH = preload("res://ui/military_sheet.en.translation")

const STANCES := ["attack", "probe", "hold", "dig", "fall", "garr"]
const OBJECTIVE_STANCES := ["attack", "probe", "fall"]
const LEVEL_WIDTH := 3

var exec_command: Callable
## The shell keeps it in place of the panel title, beside the close button (side_panel.pin): the picked
## picture has no title, so the three tabs take that line and the cards start right under it.
var pinned_header: Control
var _view: Dictionary = {}
var _body: VBoxContainer
var _tab := "fronts"
var _open := ""
var _picking := false  # the objective list of the open card
var _asking := false  # "mobilise now?" is on screen
var _more := false  # caution and supply priority of the open card
var _status := ""
var _shown := ""  # what is on screen; unchanged data never rebuilds a key under a finger
var _translated := false


func _ready() -> void:
	_translate()
	add_theme_constant_override("separation", T.GAP)
	var tabs := TABS.new()
	tabs.name = "ArmyTabs"
	tabs.size_flags_horizontal = Control.SIZE_EXPAND_FILL
	pinned_header = tabs
	add_child(tabs)
	tabs.setup([
		["fronts", tr("ARMY_TAB_FRONTS"), "Tab_fronts"], ["navy", tr("ARMY_TAB_NAVY"), "Tab_navy"],
		["recruit", tr("ARMY_TAB_RECRUIT"), "Tab_recruit"],
	], _tab)
	tabs.selected.connect(select_tab)
	_body = PARTS.column(T.GAP)
	_body.name = "Details"
	add_child(_body)
	_render()


func _translate() -> void:
	if not _translated:
		TranslationServer.add_translation(ENGLISH)
		_translated = true


## command(order) runs ExecCommand and returns {ok, txt|why, view?}.
func configure(command: Callable) -> void:
	exec_command = command
	_shown = ""
	if is_node_ready() and not _view.is_empty():
		_render()


## The campaign bridge exposes apply(command); apply returns a fresh view.
func configure_bridge(bridge: Object) -> void:
	configure(Callable(bridge, "apply"))


func show_campaign(view: Dictionary) -> void:
	_view = view
	if is_node_ready():
		_render()


func select_tab(tab: String) -> void:
	_tab = tab
	_status = ""
	_asking = false
	_picking = false
	(pinned_header as TABS).select(tab)
	_render()


func _render() -> void:
	var shape := var_to_str([_tab, _open, _picking, _asking, _more, _status, exec_command.is_valid(),
		_view.get("army"), _view.get("military"), _view.get("units"), _view.get("world", {}), _view.get("month"),
		(_view.get("nation", {}) as Dictionary).get("we"), (_view.get("nation", {}) as Dictionary).get("leaders")])
	if shape == _shown:
		return
	_shown = shape
	for child in _body.get_children():
		_body.remove_child(child)
		child.queue_free()
	if not _view.get("army") is Dictionary or not _view.get("nation") is Dictionary:
		_body.add_child(PARTS.label(tr("ARMY_UNAVAILABLE"), "", "Unavailable", true))
		return
	if not _status.is_empty():
		_body.add_child(PARTS.label(_status, "Small", "OrderStatus", true))
	match _tab:
		"navy":
			_navy()
		"recruit":
			_recruit()
		_:
			_fronts()


## One line above the cards while we fight: who, and how the war goes. Nothing at peace.
func _war_line() -> void:
	var player: String = _view.get("country", "")
	for war: Dictionary in (_view.get("world", {}) as Dictionary).get("wars", []):
		var attacking: bool = player in war["att"]
		if not attacking and player not in war["def"]:
			continue
		var enemies := PackedStringArray()
		for tag: String in war["def" if attacking else "att"]:
			enemies.append(_nation_name(tag))
		var score := floori(float(war["ws"]) * (1.0 if attacking else -1.0) + 0.5)
		var line := PARTS.row(T.GAP)
		line.name = "War"
		line.add_child(PARTS.label(tr("ARMY_AT_WAR") % ", ".join(enemies), "Small", "WarWith", true))
		var shown := ("+%d" % score) if score > 0 else str(score).replace("-", "−")
		line.add_child(PARTS.label(tr("ARMY_WAR_SCORE") % shown, "Bad" if score < 0 else ("Good" if score > 0 else "Muted"), "WarScore"))
		_body.add_child(line)


func _nation_name(tag: String) -> String:
	for row: Variant in _view.get("ledger", []):
		if row is Dictionary and str(row.get("tag", "")) == tag:
			return str(row.get("name", tag))
	return tag


# ---- Fronts ----------------------------------------------------------------

func _fronts() -> void:
	var army: Dictionary = _view["army"]
	var fronts: Array = army.get("fronts", [])
	_war_line()
	if fronts.is_empty():
		_body.add_child(PARTS.label(tr("ARMY_NO_BRIGADES"), "Muted", "NoBrigades", true))
	var ids := fronts.map(func(front: Dictionary) -> String: return front["id"])
	if _open not in ids:
		_open = ""
		for front: Dictionary in fronts:
			if float(front["brigades"]) > 0:
				_open = front["id"]
				break
	for front: Dictionary in fronts:
		if front["id"] == _open:
			_open_card(front)
		else:
			_short_card(front)
	var reserve := int(army.get("reserve", 0))
	if reserve > 0:
		var well := _card("Reserve")
		well.add_child(PARTS.label(tr("ARMY_RESERVE") % reserve, "Small", "", true))
		well.add_child(PARTS.label(tr("ARMY_RESERVE_NOTE"), "Muted", "", true))
	_strength()


## A well with a column inside; returns the column.
func _card(node_name: String) -> VBoxContainer:
	var card := PARTS.card(node_name)
	card.theme_type_variation = "Well"
	var box := PARTS.column(T.GAP)
	card.add_child(box)
	_body.add_child(card)
	return box


func _facing_text(front: Dictionary) -> String:
	var facing: Array = front.get("facing", [])
	var enemy := int(front["enemy"])
	var parts := PackedStringArray()
	if int(front["brigades"]) == 0:
		parts.append(tr("ARMY_NONE_HERE"))
		if enemy > 0:
			parts.append(tr("ARMY_ENEMY") % enemy)
	elif enemy > 0:
		parts.append(tr("ARMY_YOU_ENEMY") % [int(front["brigades"]), enemy])
	elif facing.is_empty():
		parts.append(tr("ARMY_QUIET") % int(front["brigades"]))
	else:
		parts.append(tr("ARMY_NONE_SEEN") % int(front["brigades"]))
	if int(front.get("rebels", 0)) > 0:
		parts.append(tr("ARMY_REBELS") % int(front["rebels"]))
	return " · ".join(parts)


func _versus(box: VBoxContainer, front: Dictionary) -> void:
	if int(front["enemy"]) <= 0:
		return
	var line := PARTS.row(T.GAP)
	line.add_child(PARTS.label(str(int(front["brigades"])), "Small", "Ours"))
	var bar := VERSUS.new()
	bar.name = "Versus"
	bar.ours = float(front["brigades"])
	bar.theirs = float(front["enemy"])
	line.add_child(bar)
	var theirs := PARTS.label(str(int(front["enemy"])), "Small", "Theirs")
	theirs.add_theme_color_override("font_color", T.BAD)
	line.add_child(theirs)
	box.add_child(line)


func _short_card(front: Dictionary) -> void:
	var region: String = front["id"]
	var box := _card("Front_" + region)
	var top := PARTS.row(T.GAP)
	box.add_child(top)
	var words := PARTS.button("", "Tab", region + "_open")
	words.size_flags_horizontal = Control.SIZE_EXPAND_FILL
	var lines := PARTS.column(0)
	lines.set_anchors_and_offsets_preset(Control.PRESET_FULL_RECT)
	lines.alignment = BoxContainer.ALIGNMENT_CENTER
	lines.mouse_filter = Control.MOUSE_FILTER_IGNORE
	lines.add_child(PARTS.label(str(front["name"]), "Small", "Name"))
	var sub := PARTS.label(_facing_text(front), "Muted", "Sub", true)
	lines.add_child(sub)
	words.add_child(lines)
	words.pressed.connect(_open_front.bind(region))
	top.add_child(words)
	if int(front["brigades"]) > 0:
		var key := PARTS.button(tr("ARMY_STANCE_" + str(front["stance"]).to_upper()), "", region + "_key")
		key.custom_minimum_size.x = 92
		key.size_flags_vertical = Control.SIZE_SHRINK_CENTER
		key.pressed.connect(_open_front.bind(region))
		top.add_child(key)
	# The words are inside a button, which does not grow to fit them.
	words.custom_minimum_size.y = _words_height(front)
	_versus(box, front)


## A sub line that wraps needs a taller tap area.
func _words_height(front: Dictionary) -> float:
	return 64.0 if _facing_text(front).length() > 28 else T.TOUCH


func _open_front(region: String) -> void:
	_open = region
	_picking = false
	_more = false
	_status = ""
	_render()
	_reveal.call_deferred("Front_" + region)


func _reveal(node_name: String) -> void:
	var card := _body.find_child(node_name, false, false) as Control
	var list := _scroll()
	if card != null and list != null:
		list.ensure_control_visible.call_deferred(card)


func _scroll() -> ScrollContainer:
	var parent := get_parent()
	while parent != null and not parent is ScrollContainer:
		parent = parent.get_parent()
	return parent as ScrollContainer


func _open_card(front: Dictionary) -> void:
	var region: String = front["id"]
	var box := _card("Front_" + region)
	var top := PARTS.row(T.GAP)
	box.add_child(top)
	var head := PARTS.column(0)
	head.alignment = BoxContainer.ALIGNMENT_CENTER
	top.add_child(head)
	head.add_child(PARTS.label(str(front["name"]), "Small", "Name"))
	var facing: Array = front.get("facing", [])
	var note := _facing_text(front)
	if not facing.is_empty():
		note = tr("ARMY_FACING") % ", ".join(PackedStringArray(facing))
		if int(front["enemy"]) <= 0:
			note = "%s · %s" % [note, tr("ARMY_NONE_SEEN") % int(front["brigades"])]
		if int(front.get("rebels", 0)) > 0:
			note = "%s · %s" % [note, tr("ARMY_REBELS") % int(front["rebels"])]
	head.add_child(PARTS.label(note, "Muted", "Sub", true))
	if int(front["brigades"]) > 0:
		var more := PARTS.button(tr("ARMY_LESS" if _more else "ARMY_MORE"), "", region + "_more")
		more.custom_minimum_size.x = 76
		more.size_flags_vertical = Control.SIZE_SHRINK_CENTER
		more.pressed.connect(func() -> void:
			_more = not _more
			_render())
		top.add_child(more)
	_versus(box, front)
	if int(front["brigades"]) == 0:
		return
	var stance: String = front["stance"]
	var keys: Array = []
	for id: String in STANCES:
		keys.append([tr("ARMY_STANCE_" + id.to_upper()), "%s_stance_%s" % [region, id], id == stance,
			{"kind": "theatre", "region": region, "stance": id}])
	_keys(box, keys)
	if stance in OBJECTIVE_STANCES:
		_objective(box, front, stance)
	if not _more:
		return
	box.add_child(PARTS.label(tr("ARMY_CAUTION"), "Muted"))
	_keys(box, _levels(front, "intensity", "it", ["ARMY_IT_0", "ARMY_IT_1", "ARMY_IT_2"]))
	box.add_child(PARTS.label(tr("ARMY_SUPPLY"), "Muted"))
	_keys(box, _levels(front, "priority", "pr", ["ARMY_PR_0", "ARMY_PR_1", "ARMY_PR_2"]))


func _levels(front: Dictionary, field: String, short: String, captions: Array) -> Array:
	var keys: Array = []
	for level in captions.size():
		var order := {"kind": "theatre", "region": front["id"]}
		order[field] = float(level)
		keys.append([tr(captions[level]), "%s_%s_%d" % [front["id"], short, level],
			int(front[field]) == level, order])
	return keys


## keys: [[caption, node_name, chosen, order], ...], three to a line; the chosen one is gold.
func _keys(box: VBoxContainer, keys: Array) -> void:
	var grid := GridContainer.new()
	grid.columns = LEVEL_WIDTH
	grid.add_theme_constant_override("h_separation", T.GAP)
	grid.add_theme_constant_override("v_separation", T.GAP + 2)
	box.add_child(grid)
	for key: Array in keys:
		var button := PARTS.button(key[0], "Primary" if key[2] else "", key[1],
			"" if exec_command.is_valid() else tr("MILITARY_ORDERS_UNAVAILABLE"))
		button.size_flags_horizontal = Control.SIZE_EXPAND_FILL
		button.clip_text = true
		if not button.disabled:
			button.pressed.connect(_send.bind(key[3]))
		grid.add_child(button)


func _objective(box: VBoxContainer, front: Dictionary, stance: String) -> void:
	var region: String = front["id"]
	var choices: Array = front.get("fall" if stance == "fall" else "attack", [])
	var automatic := tr("ARMY_OB_HUB" if stance == "fall" else "ARMY_OB_NEAREST")
	var chosen: String = front.get("objective", "")
	var shown := automatic
	for choice: Dictionary in choices:
		if choice["id"] == chosen:
			shown = choice["name"]
	box.add_child(PARTS.label(tr("ARMY_OBJECTIVE"), "Muted"))
	var toggle := PARTS.button(shown, "", region + "_objective")
	toggle.clip_text = true
	toggle.pressed.connect(func() -> void:
		_picking = not _picking
		_render())
	box.add_child(toggle)
	if not _picking:
		return
	var rows := [{"id": "", "name": automatic}]
	rows.append_array(choices)
	for choice: Dictionary in rows:
		var key := PARTS.button(choice["name"], "Primary" if choice["id"] == chosen else "",
			"%s_ob_%s" % [region, choice["id"]])
		key.clip_text = true
		key.pressed.connect(func() -> void:
			_picking = false
			_send({"kind": "theatre", "region": region, "objective": choice["id"]}))
		box.add_child(key)


## The men behind the cards: brigades by arm, the soldier pool, weariness and the commanders.
func _strength() -> void:
	var arms := {"inf": 0, "cav": 0, "art": 0}
	var conscripts := 0
	var commanders: Array = []
	for unit: Dictionary in _units(false):
		if unit.get("general") is Dictionary:
			commanders.append(unit["general"])
		var kinds: Dictionary = unit.get("kinds", {})
		for kind: String in kinds:
			arms[kind if kind in ["cav", "art"] else "inf"] += int(kinds[kind])
		conscripts += int(unit.get("conscripts", 0))
	var nation: Dictionary = _view["nation"]
	var population: Dictionary = nation.get("stat", {}).get("N", {})
	var box := _card("Strength")
	_row(box, tr("ARMY_INFANTRY"), str(arms.inf))
	_row(box, tr("ARMY_CAVALRY"), str(arms.cav))
	_row(box, tr("ARMY_ARTILLERY"), str(arms.art))
	_row(box, tr("ARMY_CONSCRIPTS"), str(conscripts))
	_row(box, tr("ARMY_SOLDIERS"), PARTS.people(float(population.get("SOL", 0))))
	_row(box, tr("ARMY_EXHAUSTION"), tr("ARMY_OF_100") % floori(float(nation.get("we", 0)) + 0.5))
	commanders.append_array(nation.get("leaders", []))
	if commanders.is_empty():
		return
	var generals := _card("Commanders")
	generals.add_child(PARTS.label(tr("ARMY_COMMANDERS"), "Small"))
	for commander: Dictionary in commanders:
		_row(generals, tr("ARMY_GENERAL") % [commander["n"], floori(float(commander["age"]))],
			tr("ARMY_SKILLS") % [commander["atk"], commander["def"], commander["mv"]])


func _units(naval: bool) -> Array:
	var player: String = _view.get("country", "")
	return _view.get("units", []).filter(func(unit: Dictionary) -> bool:
		return unit.get("owner") == player and bool(unit.get("naval", false)) == naval \
			and not bool(unit.get("rebel", false)))


func _row(box: VBoxContainer, title: String, value: String) -> void:
	var line := PARTS.row(T.GAP)
	var label := PARTS.label(title, "Muted", "", true)
	line.add_child(label)
	var number := PARTS.label(value, "Small")
	number.horizontal_alignment = HORIZONTAL_ALIGNMENT_RIGHT
	line.add_child(number)
	box.add_child(line)


# ---- Navy ------------------------------------------------------------------

func _navy() -> void:
	var warships := 0
	var transports := 0
	var stations := {}
	for unit: Dictionary in _units(true):
		var kinds: Dictionary = unit.get("kinds", {})
		if kinds.keys().any(func(kind: String) -> bool: return kind not in ["clip", "steam"]):
			warships += int(unit["count"])
			if unit.get("station") != null:
				stations[unit["station"]] = true
		else:
			transports += int(unit["count"])
	var box := _card("Fleet")
	_row(box, tr("ARMY_WARSHIPS"), str(warships))
	_row(box, tr("ARMY_TRANSPORTS"), str(transports))
	_row(box, tr("ARMY_STATIONS"), str(stations.size()))
	var share := float((_view["nation"].get("blk", {}) as Dictionary).get("share", 0.0))
	if share > 0.02:
		_row(box, tr("ARMY_BLOCKADE"), "%d%%" % floori(share * 100 + 0.5))
	box.add_child(PARTS.label(tr("ARMY_NAVY_NOTE"), "Muted", "", true))
	_muster(true)


# ---- Recruit ---------------------------------------------------------------

func _recruit() -> void:
	_mobilisation()
	_muster(false)
	var queue: Array = (_view.get("military", {}) as Dictionary).get("recq", [])
	if queue.is_empty():
		return
	var box := _card("OnOrder")
	box.add_child(PARTS.label(tr("ARMY_ON_ORDER") % queue.size(), "Small"))
	var names := {}
	for row: Dictionary in (_view["army"] as Dictionary).get("muster", []):
		names[row["unit"]] = row["name"]
	for order: Dictionary in queue:
		var materials := 0.0
		for amount: float in order.get("left", {}).values():
			materials += amount
		_row(box, str(names.get(order["k"], order["k"])), tr("ARMY_MATERIALS") % ceili(materials))


func _muster(naval: bool) -> void:
	for row: Dictionary in (_view["army"] as Dictionary).get("muster", []):
		if bool(row.get("naval", false)) != naval:
			continue
		var box := _card("Muster_" + str(row["unit"]))
		var line := PARTS.row(T.GAP)
		box.add_child(line)
		var words := PARTS.column(0)
		words.alignment = BoxContainer.ALIGNMENT_CENTER
		line.add_child(words)
		words.add_child(PARTS.label(str(row["name"]), "Small", "", true))
		words.add_child(PARTS.label(str(row["cost"]), "Muted", "", true))
		var ok: bool = bool(row.get("ok", false)) and exec_command.is_valid()
		var why := str(row.get("why", ""))
		if not ok and why.is_empty():
			why = tr("MILITARY_ORDERS_UNAVAILABLE")
		var key := PARTS.button(tr("MILITARY_ORDER_SHIP" if naval else "MILITARY_RECRUIT"),
			"Primary" if ok else "", "Recruit_%s" % row["unit"], "" if ok else why)
		key.custom_minimum_size.x = 92
		key.size_flags_vertical = Control.SIZE_SHRINK_CENTER
		if ok:
			key.pressed.connect(_send.bind({"kind": "recruit", "unit": row["unit"], "province": row["province"]}))
		line.add_child(key)
		box.add_child(PARTS.label(tr("ARMY_BUILT_AT" if naval else "ARMY_RAISED_AT") % row["place"] if ok else why, "Muted", "Note", true))


## Stage 0 or no record: Mobilise (asks first). Stage 1 or 2: Send home. Stage 3: the army is going home.
func _mobilisation() -> void:
	var military: Dictionary = _view.get("military", {})
	var mobilization: Variant = military.get("mobilization")
	var stage := 0
	if mobilization is Dictionary and mobilization.has("st"):
		stage = int(mobilization["st"])
	var box := _card("Mobilisation")
	box.add_child(PARTS.label(tr("ARMY_MOBILISATION"), "Small"))
	if stage > 0:
		var status := tr("ARMY_MOBILIZED") if stage == 2 else tr("ARMY_DEMOBILIZING")
		if stage == 1:
			status = tr("ARMY_MOB_MONTH") % mini(2, int(mobilization["ph"]) + 1)
		_row(box, tr("ARMY_STATUS"), status)
		var away := 0.0
		for workers: Array in mobilization.get("tk", {}).values():
			away += float(workers[0]) + float(workers[1])
		_row(box, tr("ARMY_AWAY"), PARTS.people(away))
	if stage == 3:
		box.add_child(PARTS.label(tr("UI_ARMY_GOING_HOME"), "Muted", "GoingHome", true))
		return
	if stage > 0:
		_order_key(box, tr("UI_SEND_HOME"), "SendHome", {"kind": "demobilise"})
		return
	if not _asking:
		var ask := PARTS.button(tr("UI_MOBILISE"), "", "Mobilise")
		ask.pressed.connect(func() -> void:
			_asking = true
			_render())
		box.add_child(ask)
		return
	box.add_child(PARTS.label(tr("UI_MOBILISE_CONFIRM"), "", "MobiliseQuestion", true))
	_order_key(box, tr("ARMY_YES_MOBILISE"), "MobiliseYes", {"kind": "mobilise"}, "Primary")
	var no := PARTS.button(tr("ARMY_NOT_YET"), "", "MobiliseNo")
	no.pressed.connect(func() -> void:
		_asking = false
		_render())
	box.add_child(no)


func _order_key(box: VBoxContainer, caption: String, node_name: String, order: Dictionary, variant := "") -> void:
	var key := PARTS.button(caption, variant, node_name,
		"" if exec_command.is_valid() else tr("MILITARY_ORDERS_UNAVAILABLE"))
	if not key.disabled:
		key.pressed.connect(_send.bind(order))
	box.add_child(key)


# ---- Orders ----------------------------------------------------------------

func _send(command: Dictionary) -> void:
	_asking = false
	if not exec_command.is_valid():
		_status = tr("MILITARY_ORDERS_UNAVAILABLE")
		_render()
		return
	var result: Variant = exec_command.call(command)
	_status = ""
	if result is Dictionary:
		var said := str(result.get("txt", result.get("why", "")))
		if not said.is_empty():
			_status = said
		elif not bool(result.get("ok", false)):
			_status = tr("ARMY_ORDER_REFUSED")
		if result.get("view") is Dictionary:
			_view = result["view"]
		elif bool(result.get("ok", false)):
			_apply_locally(command)
	_render()


## A successful order without a returned view updates the local copy so the card agrees at once.
func _apply_locally(command: Dictionary) -> void:
	if command.get("kind") != "theatre" or not _view.get("army") is Dictionary:
		return
	_view = _view.duplicate(true)
	for front: Dictionary in _view["army"].get("fronts", []):
		if front["id"] == command.get("region"):
			for field: String in ["stance", "objective", "intensity", "priority"]:
				if command.has(field):
					front[field] = command[field]
