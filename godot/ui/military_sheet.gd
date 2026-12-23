extends "res://ui/menu_page.gd"
## B606: the Military page as the old game drew it (src/ui3.js pgMil, src/ui6.js thCard, navCard):
## Raise, Strength, Mobilize, Armies, Navy, Generals. Every order goes through the campaign bridge.

const VIGNETTE = preload("res://art/ui/vignette_military.svg")
const STANCES := [["attack", "Attack", "Push into enemy ground on the objective."],
	["probe", "Probe", "Small attacks on weak spots only, with few losses."],
	["hold", "Hold", "Stand on the line and dig in to level 3."],
	["dig", "Dig in", "Build trenches to level 5."],
	["fall", "Fall back", "Retire toward the hub."],
	["garr", "Garrison", "Spread out to keep order and guard the provinces."]]
const INTENSITIES := ["Cautious", "Normal", "All-out"]
const PRIORITIES := ["Low", "Normal", "High"]
const MISSIONS := [["port", "Fleet in port", "Stays in harbour, repairs, and keeps our ports from being blockaded."],
	["blockade", "Blockade", "Sits off the target's ports in this sea. Their trade falls and our war score rises."],
	["patrol", "Patrol and escort", "Covers our transports and convoys."],
	["seek", "Seek battle", "Goes for the strongest enemy fleet in this sea, if we are not far weaker."],
	["landing", "Support landing", "Sails to the coast we are landing on and covers the transports."]]
const KINDS := [["inf", "Infantry"], ["cav", "Cavalry"], ["art", "Artillery"]]

var _move := {}
var _move_layer: CanvasLayer


## command(order) runs ExecCommand and returns {ok, txt|why, view?}.
func configure(command: Callable) -> void:
	exec_command = command
	if is_node_ready() and not _view.is_empty():
		_rebuild()


func configure_bridge(bridge: Object) -> void:
	configure(Callable(bridge, "apply"))


func show_campaign(view: Dictionary) -> void:
	set_campaign_view(view)


func _build() -> void:
	headpiece(VIGNETTE, "The army", "Armies, fleets and commanders")
	var nation: Dictionary = _view.get("nation", {})
	var forces: Dictionary = _menus().get("military", {})
	if nation.is_empty() or forces.is_empty():
		note(self, "Military records are unavailable.")
		return
	jumpbar(["Raise", "Strength", "Mobilize", "Armies", "Navy", "Generals"])
	var player: String = _view.get("country", "")
	var units: Array = _view.get("units", []).filter(
		func(unit: Dictionary) -> bool: return unit.get("owner") == player and not unit.get("rebel", false))
	_raise(frame("Recruit brigades and order ships"), forces)
	_strength(frame("Men and supply", "", "War exhaustion rises with every month of war and every defeat. "
		+ "At 50 the people want peace; at 100 the government may fall."), nation, units)
	_mobilise(frame("Mobilization", "under way" if _stage() > 0 else "",
		"Mobilization calls reservists from the farms and mills. They cost supplies and leave work undone."), forces)
	var theatres: Array = forces.get("theatres", [])
	_theatres(frame("Theatres", str(theatres.size()) if not theatres.is_empty() else "", "Brigades in a region "
		+ "form a theatre. Give each a stance and, for an attack, an objective; its general does the marching."), theatres)
	_navy(forces.get("seas", {}), units, nation)
	_generals(frame("Commanders", "", "Each point of attack or defense is worth 8% in battle; each point of "
		+ "marching makes an army 10% faster."), units, nation)


func _raise(body: VBoxContainer, forces: Dictionary) -> void:
	for unit: Dictionary in forces.get("muster", []):
		var ok := bool(unit.get("ok", false))
		var detail := "%s · %s" % [unit.get("site", ""), unit.get("cost", "")] if ok else str(unit.get("why", ""))
		var line := row(body, str(unit["name"]), {"sub": detail})
		line.name = "Muster_%s" % unit["unit"]
		var command := {"kind": "recruit", "unit": unit["unit"], "province": unit.get("province")}
		var button := act(line, "Order ship" if unit.get("naval", false) else "Recruit",
			orderable(command), true, not ok)
		button.name = "Recruit_%s" % unit["unit"]
	var queue: Array = forces.get("queue", [])
	if not queue.is_empty():
		sub_head(body, "On order")
	for item: Dictionary in queue:
		row(body, str(item["name"]), {"sub": str(item.get("province", "")),
			"value": "%d" % ceili(float(item["left"])), "value_sub": "materials left"})
	var ids: Array = ["", "res"]
	ids.append_array(forces.get("destinations", []))
	var names: Array = ids.map(func(id: String) -> String:
		return "Where they are raised (the capital)" if id == "" else str(forces.get("regionNames", {}).get(id, id)))
	picker(body, "New brigades join", "Destination", names, ids.find(forces.get("rdest", "")),
		(func(index: int) -> void: order({"kind": "rdest", "region": ids[index]})) if exec_command.is_valid() else Callable())
	note(body, "Ships are ordered at the port shown. Orders receive materials each month.")


func _strength(body: VBoxContainer, nation: Dictionary, units: Array) -> void:
	var player: String = _view.get("country", "")
	var count := {"inf": 0, "cav": 0, "art": 0}
	var conscripts := 0
	var reserve := 0
	for unit: Dictionary in units:
		if unit.get("naval", false):
			continue
		var kinds: Dictionary = unit.get("kinds", {})
		for kind: String in kinds:
			count[kind if kind in ["cav", "art"] else "inf"] += int(kinds[kind])
		conscripts += int(unit.get("conscripts", 0))
		if unit.get("theatre") == "res":
			reserve += int(unit["count"])
	var blockade: Dictionary = nation.get("blk", {})
	if float(blockade.get("share", 0.0)) > 0.02:
		alert(body, "Our ports are blockaded by %s: %d%% of our coast." % [
			name_of(str(blockade.get("by", ""))), floori(float(blockade["share"]) * 100 + 0.5)])
	for war: Dictionary in _menus().get("wars", []):
		alert(body, "At war with %s: score %s." % [", ".join(war["foes"].map(name_of)), whole(war["score"])],
			UI.RED if float(war["score"]) < -20 else UI.GOLD)
	var pool: Dictionary = nation.get("stat", {}).get("N", {})
	tiles(body, [
		["Infantry", str(count.inf), "%d are conscripts" % conscripts if conscripts > 0 else "brigades"],
		["Cavalry", str(count.cav), "scouts and pursuit"],
		["Artillery", str(count.art), "breaks trenches and forts"],
		["Reserve", str(reserve), "brigades at the capital"],
		["Soldiers", people(float(pool.get("SOL", 0))), "the conscription pool"],
		["Being raised", str(_menus()["military"].get("queue", []).size()), "in the barracks"]])
	var tired := float(nation.get("we", 0))
	gauge(body, "War exhaustion", tired / 100.0, "%d of 100" % floori(tired + 0.5),
		UI.RED if tired >= 40 else UI.GOLD, 0.5)


func _stage() -> int:
	var mobilization: Variant = _view.get("military", {}).get("mobilization")
	return int(mobilization.get("st", 0)) if mobilization is Dictionary else 0


func _mobilise(body: VBoxContainer, forces: Dictionary) -> void:
	var stage := _stage()
	var plan: Dictionary = forces.get("mobPlan", {})
	if stage == 0:
		var why := str(plan.get("why", ""))
		tiles(body, [["Standing army", str(int(plan.get("now", 0))), "brigades"],
			["Could be raised", str(int(plan.get("units", 0))),
				"more brigades, %s men" % people(float(plan.get("men", 0)))]])
		var button := act(body, tr("UI_MOBILISE"), open_dialog.bind("Mobilize", tr("UI_MOBILISE_CONFIRM"),
			tr("UI_MOBILISE"), order.bind({"kind": "mobilise"})), true, why != "" or not exec_command.is_valid())
		button.name = "Mobilise"
		if why != "":
			note(body, why)
		return
	var mobilization: Dictionary = _view["military"]["mobilization"]
	var state := "Mobilized." if stage == 2 else "Demobilizing: the men go home at the start of next month."
	if stage == 1:
		state = "Mobilizing, month %d of 2." % mini(2, int(mobilization.get("ph", 0)) + 1)
	alert(body, state, UI.TURQ if stage == 3 else UI.GOLD)
	var away := 0.0
	for workers: Array in mobilization.get("tk", {}).values():
		away += float(workers[0]) + float(workers[1])
	tiles(body, [["Away from work", people(away), "in the fields and mines"]])
	if stage == 3:
		note(body, tr("UI_ARMY_GOING_HOME"))
	else:
		act(body, tr("UI_SEND_HOME"), orderable({"kind": "demobilise"})).name = "SendHome"


## A boxed card (.thc) for a theatre or a sea.
func _card(body: VBoxContainer, title: String, tag: String, tag_color: Color) -> VBoxContainer:
	var panel := PanelContainer.new()
	panel.add_theme_stylebox_override("panel", UI.padded(UI.box(UI.PANEL2, UI.LINE2, 6), 11, 9))
	var column := VBoxContainer.new()
	column.add_theme_constant_override("separation", 6)
	panel.add_child(column)
	var head := HBoxContainer.new()
	head.add_child(UI.label(title, 17, UI.INK, UI.BOLD))
	if tag != "":
		head.add_child(UI.label(tag, 15, tag_color, UI.BOLD, false))
	column.add_child(head)
	body.add_child(panel)
	return column


func _chip(flow: Container, text: String, on: bool, action: Callable) -> Button:
	var button := UI.pill(text, on, 14)
	if action.is_valid():
		button.pressed.connect(action)
	else:
		UI.disable(button)
	flow.add_child(button)
	return button


func _theatres(body: VBoxContainer, theatres: Array) -> void:
	if theatres.is_empty():
		note(body, "No brigades in the field. Raise some above; they join the reserve or the theatre you choose.")
		return
	for theatre: Dictionary in theatres:
		var id: String = theatre["id"]
		var strength := "Inf %d · Cav %d · Art %d" % [theatre["inf"], theatre["cav"], theatre["art"]]
		var card := _card(body, str(theatre["name"]), "Needs orders" if theatre.get("needsOrders", false) else "", UI.RED)
		card.get_parent().name = "Theatre_%s" % id
		card.add_child(UI.label(strength, 15, UI.INK, UI.BOLD))
		if id == "res":
			note(card, "Brigades held back at the capital with no orders.")
			_move_button(card, theatre)
			continue
		var facing: Array = theatre.get("facing", [])
		var hub := str(theatre.get("hub", ""))
		note(card, "%s · hub %s" % ["Facing " + ", ".join(facing) if not facing.is_empty() else "No enemy border",
			hub if hub != "" else "none held"])
		gauge(card, "Morale", float(theatre.get("morale", 0)), "%d%%" % floori(float(theatre.get("morale", 0)) * 100 + 0.5),
			UI.RED if float(theatre.get("morale", 0)) < 0.4 else UI.TURQ)
		var dug := float(theatre.get("dug", 0))
		gauge(card, "Dug in", dug / (5.0 if theatre["st"] == "dig" else 3.0), "%.1f" % dug, UI.TURQ)
		var flow := pills(card)
		for stance: Array in STANCES:
			var chip := _chip(flow, stance[1], theatre["st"] == stance[0],
				orderable({"kind": "theatre", "region": id, "stance": stance[0]}))
			chip.name = "Stance_%s" % stance[0]
			if theatre["st"] == stance[0]:
				note(card, stance[2])
		var choices := HBoxContainer.new()
		choices.add_theme_constant_override("separation", 8)
		card.add_child(choices)
		_objective(choices, theatre)
		for spec: Array in [["Intensity", INTENSITIES, "it", "intensity"], ["Priority", PRIORITIES, "pr", "priority"]]:
			var pick := func(index: int) -> void:
				order({"kind": "theatre", "region": id, spec[3]: float(index)})
			picker(choices, spec[0], "%s_%s" % [id, spec[3]], spec[1], int(theatre.get(spec[2], 1)),
				pick if exec_command.is_valid() else Callable())
		_move_button(card, theatre)


func _objective(choices: HBoxContainer, theatre: Dictionary) -> void:
	var id: String = theatre["id"]
	var values: Array = [""]
	var names: Array = ["No objective for this stance"]
	if theatre["st"] in ["attack", "probe", "fall"]:
		names[0] = "Our hub" if theatre["st"] == "fall" else "Nearest enemy ground"
		for entry: Array in theatre.get("objectives", []):
			values.append(entry[0])
			names.append(entry[1])
	var pick := func(index: int) -> void:
		order({"kind": "theatre", "region": id, "objective": values[index]})
	picker(choices, "Objective", "%s_objective" % id, names, values.find(theatre.get("ob", "")),
		pick if exec_command.is_valid() and values.size() > 1 else Callable())


func _move_button(card: VBoxContainer, theatre: Dictionary) -> void:
	var have := {"inf": int(theatre["inf"]), "cav": int(theatre["cav"]), "art": int(theatre["art"])}
	var button := act(card, "Move brigades", _open_move.bind("thmove", str(theatre["id"]), str(theatre["name"]), have),
		false, not exec_command.is_valid() or have.inf + have.cav + have.art == 0)
	button.name = "MoveBrigades"
	button.size_flags_horizontal = Control.SIZE_SHRINK_BEGIN


func _navy(seas: Dictionary, units: Array, nation: Dictionary) -> void:
	var warships := 0
	var transports := 0
	for unit: Dictionary in units:
		if not unit.get("naval", false):
			continue
		var armed: bool = unit.get("kinds", {}).keys().any(func(kind: String) -> bool: return kind not in ["clip", "steam"])
		if armed:
			warships += int(unit["count"])
		else:
			transports += int(unit["count"])
	var body := frame("Navy by station", "%d ships" % (warships + transports) if warships + transports > 0 else "",
		"Ships are posted to a sea, not moved one by one. Each sea has a mission.")
	var blockade: Dictionary = nation.get("blk", {})
	var share := float(blockade.get("share", 0.0))
	tiles(body, [["Warships", str(warships), "at sea and in port"], ["Transports", str(transports), "carry armies"],
		["Blockade on us", "%d%%" % floori(share * 100 + 0.5) if share > 0.02 else "none",
			name_of(str(blockade.get("by", ""))) if share > 0.02 else "", share > 0.02]])
	var rows: Array = seas.get("rows", [])
	if rows.is_empty():
		note(body, "We have no ships. Raise them at a port above.")
		return
	for sea: Dictionary in rows:
		_sea_card(body, sea, seas.get("all", []))


func _sea_card(body: VBoxContainer, sea: Dictionary, all: Array) -> void:
	var id: String = sea["id"]
	var mission: String = sea["m"]
	var label := ""
	for spec: Array in MISSIONS:
		if spec[0] == mission and mission != "port":
			label = spec[1]
	var card := _card(body, str(sea["name"]), label, UI.GOLD)
	card.get_parent().name = "Sea_%s" % id
	var here := int(sea["here"])
	var enemy := int(sea["enemy"])
	card.add_child(UI.label("%d ships here%s" % [here,
		" · %d sailing here" % sea["sailing"] if int(sea["sailing"]) > 0 else ""], 15, UI.INK, UI.BOLD))
	gauge(card, "Our ships", float(here) / maxf(maxf(here, enemy), 1.0), "%d : %d" % [here, enemy] if enemy > 0 else str(here),
		UI.RED if enemy > here else UI.TURQ)
	var flow := pills(card)
	for spec: Array in MISSIONS:
		var chip := _chip(flow, spec[1], mission == spec[0],
			orderable({"kind": "navmission", "region": id, "mission": spec[0]}))
		chip.name = "Mission_%s" % spec[0]
		if mission == spec[0]:
			note(card, spec[2])
	if mission == "blockade" or mission == "landing":
		var values: Array = [""]
		var names: Array = ["Any enemy with a port here" if mission == "blockade" else "Choose the coast to cover"]
		if mission == "blockade":
			for tag: String in sea.get("enemies", []):
				values.append(tag)
				names.append(name_of(tag))
		else:
			for coast: Array in sea.get("coasts", []):
				values.append(coast[0])
				names.append(coast[1])
		var pick := func(index: int) -> void:
			order({"kind": "navmission", "region": id, "mission": mission, "target": values[index]})
		picker(card, "Target" if mission == "blockade" else "Coast", "%s_target" % id, names,
			values.find(sea.get("tg", "")), pick if exec_command.is_valid() else Callable())
	var others: Array = all.filter(func(entry: Array) -> bool: return entry[0] != id)
	var send := act(card, "Send ships", _open_move.bind("navmove", id, str(sea["name"]), {"n": here}, others),
		false, not exec_command.is_valid() or here == 0)
	send.name = "SendShips"
	send.size_flags_horizontal = Control.SIZE_SHRINK_BEGIN


## The old move sheet: a destination and a stepper for each kind (thMoveHTML, nsMoveHTML).
func _open_move(kind: String, from: String, from_name: String, have: Dictionary, places := []) -> void:
	if places.is_empty():
		var forces: Dictionary = _menus()["military"]
		if from != "res":
			places.append(["res", "Reserve at the capital"])
		for id: String in forces.get("destinations", []):
			if id != from:
				places.append([id, forces.get("regionNames", {}).get(id, id)])
	var count := {}
	for key: String in have:
		count[key] = 0
	_move = {"kind": kind, "from": from, "name": from_name, "have": have, "places": places, "count": count, "to": 0}
	_draw_move()


func _close_move() -> void:
	if is_instance_valid(_move_layer):
		_move_layer.queue_free()
		_move_layer.name = "ClosingMove"
	_move_layer = null


func _draw_move() -> void:
	_close_move()
	var ships: bool = _move.kind == "navmove"
	_move_layer = UI.dialog("Send ships from %s" % _move.name if ships else "Move brigades from %s" % _move.name,
		"Send to", "Cancel", _close_move, "Send", _send_move)
	_move_layer.name = "MoveSheet"
	var column: Node = _move_layer.get_child(1).get_child(0).get_child(0)
	var buttons := column.get_child(column.get_child_count() - 1)
	var extra := VBoxContainer.new()
	column.add_child(extra)
	column.move_child(extra, buttons.get_index())
	var places: Array = _move.places
	var choice := picker(extra, "Destination", "MoveTo", places.map(func(p: Array) -> String: return str(p[1])),
		_move.to, func(index: int) -> void: _move.to = index)
	choice.disabled = places.is_empty()
	var total := 0
	for key: String in _move.have:
		var line := HBoxContainer.new()
		var kind_name := "Ships"
		for spec: Array in KINDS:
			if spec[0] == key:
				kind_name = spec[1]
		line.add_child(UI.label("%s (%d here)" % [kind_name, _move.have[key]], 16))
		for step: int in [-1, 1]:
			var button := UI.pill("−" if step < 0 else "+")
			button.name = "%s_%s" % ["Less" if step < 0 else "More", key]
			button.pressed.connect(func() -> void:
				_move.count[key] = clampi(_move.count[key] + step, 0, int(_move.have[key]))
				_draw_move())
			line.add_child(button)
			if step < 0:
				line.add_child(UI.label(str(_move.count[key]), 18, UI.INK, UI.BOLD, false))
		extra.add_child(line)
		total += int(_move.count[key])
	if total == 0 or places.is_empty():
		UI.disable(buttons.get_node("DialogConfirm"))
	add_child(_move_layer)


func _send_move() -> void:
	var command := {"kind": _move.kind, "from": _move.from, "to": _move.places[_move.to][0]}
	command.merge(_move.count)
	_close_move()
	order(command)


func _generals(body: VBoxContainer, units: Array, nation: Dictionary) -> void:
	var seen := false
	for unit: Dictionary in units:
		var general: Variant = unit.get("general")
		if general is Dictionary:
			seen = true
			_general(body, general, "leads %d %s, age %d" % [unit["count"],
				"ships" if unit.get("naval", false) else "brigades", floori(float(general["age"]))])
	for general: Dictionary in nation.get("leaders", []):
		seen = true
		_general(body, general, "no army, age %d" % floori(float(general["age"])))
	if not seen:
		note(body, "We have no generals yet.")


func _general(body: VBoxContainer, general: Dictionary, detail: String) -> void:
	row(body, str(general["n"]), {"sub": detail,
		"value": "A %d · D %d · M %d" % [general["atk"], general["def"], general["mv"]]})
