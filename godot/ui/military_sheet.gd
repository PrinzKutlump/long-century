extends VBoxContainer

const THEATRES = preload("res://map/theatres.gd")


func show_campaign(view: Dictionary) -> void:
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
	for commander: Dictionary in commanders + nation.get("leaders", []):
		var title := "%s · age %d" % [commander["n"], floori(float(commander["age"]))]
		_add_row(title, "A %d · D %d · M %d" % [commander["atk"], commander["def"], commander["mv"]])
	_add_war_scores(view.get("world", {}).get("wars", []), player)

	for order: Dictionary in queue:
		var materials: float = 0.0
		for amount: float in order.get("left", {}).values():
			materials += amount
		_add_row("On order · %s" % order["k"], "%d materials" % ceili(materials))
	if military.has("theatres"):
		var theatres := THEATRES.new()
		add_child(theatres)
		theatres.show_theatres(view, theatre_brigades)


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
	row.add_child(number)
	add_child(row)
