extends VBoxContainer


func set_campaign_view(view: Dictionary) -> void:
	for child in get_children():
		remove_child(child)
		child.queue_free()

	_add_line("Diplomacy")
	var nation: Dictionary = view.get("nation", {})
	if nation.is_empty():
		_add_line("Campaign diplomacy is unavailable.")
		return

	_add_line("Infamy: %d" % floori(float(nation.get("infamy", 0.0)) + 0.5))
	_add_nations("Allies", nation.get("ally", []))
	_add_nations("At war with", nation.get("war", []))
	_add_nations("Truces", nation.get("truce", {}).keys())
	var sphere: Variant = nation.get("sphere")
	_add_line("Sphere: %s" % (sphere if sphere else "None"))

	_add_line("Relations")
	var relations: Dictionary = nation.get("rel", {})
	var countries := relations.keys()
	countries.sort_custom(
		func(a: String, b: String) -> bool: return relations[a] > relations[b])
	for country: String in countries:
		var rating := floori(float(relations[country]) + 0.5)
		_add_line("%s: %d" % [country, rating])


func _add_nations(heading: String, countries: Array) -> void:
	var display := ", ".join(PackedStringArray(countries)) if not countries.is_empty() else "None"
	_add_line("%s: %s" % [heading, display])


func _add_line(value: String) -> void:
	var label := Label.new()
	label.autowrap_mode = TextServer.AUTOWRAP_WORD_SMART
	label.text = value
	add_child(label)
