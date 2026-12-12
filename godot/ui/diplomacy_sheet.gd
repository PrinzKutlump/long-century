extends VBoxContainer

var exec_command: Callable


func submit_stance(command: Dictionary) -> Variant:
	if not exec_command.is_valid():
		return {"ok": false, "why": "Campaign orders are unavailable."}
	return exec_command.call(command)


func set_campaign_view(view: Dictionary) -> void:
	for child in get_children():
		remove_child(child)
		child.queue_free()

	_add_line("Diplomacy")
	var nation: Dictionary = view.get("nation", {})
	if nation.is_empty():
		_add_line("Campaign diplomacy is unavailable.")
		return

	_add_line("Infamy: %.1f" % float(nation.get("infamy", 0.0)))
	_add_nations("Allies", nation.get("ally", []))
	_add_nations("At war with", nation.get("war", []))
	_add_nations("Truces", nation.get("truce", {}).keys())
	var sphere: Variant = nation.get("sphere")
	_add_line("Sphere: %s" % (sphere if sphere else "None"))

	var world: Dictionary = view.get("world", {})
	_add_war_scores(world.get("wars", []), view["country"], int(view["month"]))
	var diplomacy: Dictionary = view.get("diplomacy", {})
	if diplomacy.has("casusBelli"):
		_add_line("Causes for war")
		var causes: Array = diplomacy["casusBelli"]
		if causes.is_empty():
			_add_line("None")
		for cause: Dictionary in causes.slice(0, 12):
			_add_line("%s: %s" % [cause["t"], cause["why"]])

	_add_line("Relations")
	var relations: Dictionary = nation.get("rel", {})
	var facts: Dictionary = diplomacy.get("facts", {})
	var countries := facts.keys() if diplomacy.has("facts") else relations.keys()
	countries.sort_custom(
		func(a: String, b: String) -> bool: return relations.get(a, 0.0) > relations.get(b, 0.0))
	for country: String in countries:
		var details: Dictionary = facts.get(country, {})
		var rating := int(details.get("rel", floori(float(relations.get(country, 0.0)) + 0.5)))
		var line := "%s: %d" % [country, rating]
		if details.has("relBack"):
			line += " · Their rating: %d" % int(details["relBack"])
		_add_line(line)


func _add_war_scores(wars: Array, country: String, month: int) -> void:
	for war: Dictionary in wars:
		var attackers: Array = war["att"]
		var defenders: Array = war["def"]
		if country not in attackers and country not in defenders:
			continue
		var attacks := country in attackers
		var enemies := defenders if attacks else attackers
		var score: float = float(war["ws"]) * (1 if attacks else -1)
		_add_line("War with %s: score %d · %d months" % [
			", ".join(PackedStringArray(enemies)), floori(score + 0.5), month - int(war["start"]),
		])


func _add_nations(heading: String, countries: Array) -> void:
	var display := ", ".join(PackedStringArray(countries)) if not countries.is_empty() else "None"
	_add_line("%s: %s" % [heading, display])


func _add_line(value: String) -> void:
	var label := Label.new()
	label.autowrap_mode = TextServer.AUTOWRAP_WORD_SMART
	label.text = value
	add_child(label)
