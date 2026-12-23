extends VBoxContainer
## The military sheet. Numbers come from the published CampaignView; the campaign must
## supply the ExecCommand adapter for recruitment and theatre orders.
## GD28-live-1 (#1200): live recruit and theatre orders through the campaign bridge.

const THEATRES = preload("res://map/theatres.gd")
const ENGLISH = preload("res://ui/military_sheet.en.translation")

var exec_command: Callable
var _view: Dictionary = {}
var _muster: Array = []
var _muster_supplied := false
var _status := ""
var _translated := false


## command(order) runs ExecCommand and returns {ok, txt|why, view?}.
func configure(command: Callable) -> void:
	exec_command = command
	if is_node_ready() and not _view.is_empty():
		show_campaign(_view)


## The campaign bridge exposes apply(command); apply returns a fresh view.
func configure_bridge(bridge: Object) -> void:
	configure(Callable(bridge, "apply"))


## Muster rows come from the campaign: {unit, name, province, cost, naval, ok, why}.
func set_muster(rows: Array) -> void:
	_muster = rows.duplicate(true)
	_muster_supplied = true
	if is_node_ready() and not _view.is_empty():
		show_campaign(_view)


func show_campaign(view: Dictionary) -> void:
	if not _translated:
		TranslationServer.add_translation(ENGLISH)
		_translated = true
	_view = view
	for child in get_children():
		remove_child(child)
		child.queue_free()

	var player: String = view.get("country", "")
	var nation: Dictionary = view.get("nation", {})
	if player.is_empty() or nation.is_empty():
		_add_row("Military records are unavailable.", "")
		return
	var military: Dictionary = view.get("military", {})
	var brigades := {"inf": 0, "cav": 0, "art": 0}
	var theatre_brigades := {}
	var conscripts := 0
	var reserve := 0
	var warships := 0
	var stations := {}
	var transports := 0
	var commanders: Array[Dictionary] = []
	for unit: Dictionary in view.get("units", []):
		if unit.get("owner") != player:
			continue
		var general: Variant = unit.get("general")
		if general is Dictionary:
			commanders.append(general)
		var kinds: Dictionary = unit.get("kinds", {})
		if unit.get("naval", false):
			var warship := kinds.keys().any(func(kind: String) -> bool: return kind not in ["clip", "steam"])
			if warship and not unit.get("rebel", false):
				warships += int(unit["count"])
				if unit.get("station") != null:
					stations[unit["station"]] = true
			elif not warship:
				transports += int(unit["count"])
			continue
		for kind: String in kinds:
			var group := kind if kind in ["cav", "art"] else "inf"
			brigades[group] += int(kinds[kind])
		conscripts += int(unit.get("conscripts", 0))
		var theatre: Variant = unit.get("theatre")
		if theatre != null and not unit.get("rebel", false):
			theatre_brigades[theatre] = int(theatre_brigades.get(theatre, 0)) + int(unit["count"])
			if theatre == "res":
				reserve += int(unit["count"])

	var population: Dictionary = nation.get("stat", {}).get("N", {})
	var queue: Array = military.get("recq", nation.get("recq", []))
	_add_row("Infantry", str(brigades.inf))
	_add_row("Cavalry", str(brigades.cav))
	_add_row("Artillery", str(brigades.art))
	_add_row("Reserve", str(reserve))
	_add_row("Soldiers", _format_people(float(population.get("SOL", 0))))
	_add_row("Being raised", str(queue.size()))
	_add_row("War exhaustion", "%d of 100" % floori(float(nation.get("we", 0)) + 0.5))
	_add_row("Conscripts", str(conscripts))
	_add_row("Warships", str(warships))
	_add_row("Fleet stations", str(stations.size()))
	_add_row("Transports", str(transports))
	var blockade: Dictionary = nation.get("blk", {})
	var share := float(blockade.get("share", 0.0))
	if share > 0.02:
		_add_row("Blockade on us", "%d%%" % floori(share * 100 + 0.5))
	var mobilization: Variant = military.get("mobilization")
	if mobilization != null and int(mobilization["st"]) > 0:
		var stage := int(mobilization["st"])
		var status := "Mobilized" if stage == 2 else "Demobilizing"
		if stage == 1:
			status = "Month %d of 2" % mini(2, int(mobilization["ph"]) + 1)
		_add_row("Mobilization", status)
		var away := 0.0
		for workers: Array in mobilization.get("tk", {}).values():
			away += float(workers[0]) + float(workers[1])
		_add_row("Away from work", _format_people(away))
	_mobilisation_controls(mobilization)
	for commander: Dictionary in commanders + nation.get("leaders", []):
		var title := "%s · age %d" % [commander["n"], floori(float(commander["age"]))]
		_add_row(title, "A %d · D %d · M %d" % [commander["atk"], commander["def"], commander["mv"]])
	_add_war_scores(view.get("world", {}).get("wars", []), player)

	for order: Dictionary in queue:
		var materials: float = 0.0
		for amount: float in order.get("left", {}).values():
			materials += amount
		_add_row("On order · %s" % order["k"], "%d materials" % ceili(materials))
	_muster_section()
	if military.has("theatres"):
		var theatres := THEATRES.new()
		theatres.configure(exec_command)
		theatres.order_sent.connect(_send)
		add_child(theatres)
		theatres.show_theatres(view, theatre_brigades)
	if not _status.is_empty():
		_add_row(tr("MILITARY_ORDER_RESULT"), _status)


## Stage 0 or no record: Mobilise (asks first). Stage 1 or 2: Send home. Stage 3: the army is going home.
func _mobilisation_controls(mobilization: Variant) -> void:
	var stage := 0
	if mobilization is Dictionary and mobilization.has("st"):
		stage = int(mobilization["st"])
	if stage == 3:
		var going := Label.new()
		going.text = tr("UI_ARMY_GOING_HOME")
		add_child(going)
		return
	var button := Button.new()
	button.custom_minimum_size = Vector2(44, 44)
	if stage == 0:
		button.text = tr("UI_MOBILISE")
		var confirm := ConfirmationDialog.new()
		confirm.dialog_text = tr("UI_MOBILISE_CONFIRM")
		confirm.confirmed.connect(func() -> void: _send({"kind": "mobilise"}))
		add_child(confirm)
		button.pressed.connect(func() -> void: confirm.popup_centered())
	else:
		button.text = tr("UI_SEND_HOME")
		button.pressed.connect(func() -> void: _send({"kind": "demobilise"}))
	add_child(button)


func _muster_section() -> void:
	_add_row(tr("MILITARY_RAISE"), "")
	if not _muster_supplied:
		_add_row(tr("MILITARY_MUSTER"), tr("MILITARY_NO_MUSTER"))
		return
	for row: Dictionary in _muster:
		_add_muster_row(row)


func _add_muster_row(row: Dictionary) -> void:
	var line := HBoxContainer.new()
	line.custom_minimum_size.y = 44
	var label := Label.new()
	label.text = "%s · %s" % [row.get("name", row.get("unit", "")), row.get("cost", "")]
	label.autowrap_mode = TextServer.AUTOWRAP_WORD_SMART
	label.size_flags_horizontal = Control.SIZE_EXPAND_FILL
	line.add_child(label)
	var button := Button.new()
	button.name = "Recruit_%s" % row.get("unit", "")
	button.custom_minimum_size = Vector2(44, 44)
	button.text = tr("MILITARY_ORDER_SHIP") if row.get("naval", false) else tr("MILITARY_RECRUIT")
	var ready: bool = bool(row.get("ok", false)) and exec_command.is_valid()
	button.disabled = not ready
	if ready:
		button.pressed.connect(_send.bind({
			"kind": "recruit", "unit": row["unit"], "province": row["province"],
		}))
	else:
		button.tooltip_text = str(row.get("why", tr("MILITARY_ORDERS_UNAVAILABLE")))
	line.add_child(button)
	add_child(line)


func _send(command: Dictionary) -> void:
	if not exec_command.is_valid():
		_status = tr("MILITARY_ORDERS_UNAVAILABLE")
		show_campaign(_view)
		return
	var result: Variant = exec_command.call(command)
	_status = tr("MILITARY_ORDER_SENT")
	if result is Dictionary:
		_status = str(result.get("txt", result.get("why", tr("MILITARY_ORDER_SENT"))))
	if result is Dictionary and result.get("view") is Dictionary:
		show_campaign(result["view"])
		return
	var local := _view.duplicate(true)
	if result is Dictionary and bool(result.get("ok", false)):
		_apply_locally(local, command)
	show_campaign(local)


## A successful order without a returned view updates the local copy so the screen agrees at once.
func _apply_locally(view: Dictionary, command: Dictionary) -> void:
	if command.get("kind") != "theatre":
		return
	var military: Variant = view.get("military")
	if not military is Dictionary or not military.get("theatres") is Dictionary:
		return
	var orders: Variant = military["theatres"].get(view.get("country", ""), {})
	if not orders is Dictionary or not orders.get(command.get("region")) is Dictionary:
		return
	var order: Dictionary = orders[command["region"]]
	for pair: Array in [["stance", "st"], ["objective", "ob"], ["intensity", "it"], ["priority", "pr"]]:
		if command.has(pair[0]):
			order[pair[1]] = command[pair[0]]


func _add_war_scores(wars: Array, player: String) -> void:
	for war: Dictionary in wars:
		var attackers: Array = war["att"]
		var defenders: Array = war["def"]
		if player not in attackers and player not in defenders:
			continue
		var is_attacker := player in attackers
		var opponents := defenders if is_attacker else attackers
		var score: float = float(war["ws"]) * (1.0 if is_attacker else -1.0)
		_add_row("At war with %s" % ", ".join(PackedStringArray(opponents)), str(floori(score + 0.5)).replace("-", "−"))


func _format_people(thousands: float) -> String:
	if thousands >= 1000000:
		return "%.2fbn" % (thousands / 1000000.0)
	if thousands >= 10000:
		return "%dM" % floori(thousands / 1000.0 + 0.5)
	if thousands >= 1000:
		return "%.1fM" % (thousands / 1000.0)
	return "%dk" % floori(thousands + 0.5)


func _add_row(title: String, value: String) -> void:
	var row := HBoxContainer.new()
	row.custom_minimum_size.y = 44
	var label := Label.new()
	label.text = title
	label.autowrap_mode = TextServer.AUTOWRAP_WORD_SMART
	label.size_flags_horizontal = Control.SIZE_EXPAND_FILL
	row.add_child(label)
	var number := Label.new()
	number.text = value
	number.autowrap_mode = TextServer.AUTOWRAP_WORD_SMART
	number.size_flags_horizontal = Control.SIZE_EXPAND_FILL
	number.horizontal_alignment = HORIZONTAL_ALIGNMENT_RIGHT
	row.add_child(number)
	add_child(row)
