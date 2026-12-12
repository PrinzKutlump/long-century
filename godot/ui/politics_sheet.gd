extends VBoxContainer

const GOVERNMENTS := {
	"abs": "Absolute monarchy", "const": "Constitutional monarchy",
	"dem": "Democracy", "pres": "Presidential dictatorship",
	"prol": "Proletarian dictatorship", "fasc": "Fascist dictatorship",
}
const PARTIES := {
	"REA": "Reactionary", "CON": "Conservative", "LIB": "Liberal",
	"SOC": "Socialist", "ANL": "Anarcho-liberal", "COM": "Communist",
	"FAS": "Fascist",
}
const CITIZENSHIP := {
	"res": "Residency", "limited": "Limited citizenship", "culture": "Culture only",
}

const SOCIAL_LEVELS := ["None", "Trinket", "Low", "Acceptable", "Good"]
const POLITICAL_REFORMS := {
	"slavery": ["Slavery", ["Allowed", "Freedom of womb", "Abolished"]],
	"vote": ["Franchise", ["Landed", "Wealth-weighted", "Universal male", "Universal"]],
	"system": ["Voting system", ["Open ballot", "Secret ballot"]],
	"meet": ["Public meetings", ["Forbidden", "Allowed"]],
	"press": ["Press", ["State press", "Censored", "Free"]],
	"unions": ["Trade unions", ["Forbidden", "State-controlled", "Free"]],
	"parties": ["Political parties", ["Underground", "Harassed", "Non-secret ballot", "Free"]],
}
const SOCIAL_REFORMS := {
	"wage": ["Minimum wage", SOCIAL_LEVELS],
	"hours": ["Working hours", ["No limit", "Fourteen hours", "Twelve hours", "Ten hours", "Eight hours"]],
	"safety": ["Safety at work", SOCIAL_LEVELS],
	"unemp": ["Unemployment relief", SOCIAL_LEVELS],
	"pension": ["Pensions", SOCIAL_LEVELS],
	"health": ["Health care", SOCIAL_LEVELS],
	"school": ["Schools", SOCIAL_LEVELS],
}


func set_campaign_view(view: Dictionary) -> void:
	for child in get_children():
		remove_child(child)
		child.queue_free()

	_add_line("Politics")
	var nation: Dictionary = view.get("nation", {})
	if nation.is_empty():
		_add_line("Campaign politics are unavailable.")
		return

	var government: String = nation["gov"]
	var party: String = nation["ideo"]
	var politics: Dictionary = view.get("politics", {})
	var upper_house: Dictionary = politics.get("upperHouse", nation.get("uh", {}))
	_add_line("Government: %s" % GOVERNMENTS.get(government, government))
	_add_line("In power: %ss" % PARTIES.get(party, party))
	var election := "None"
	if int(politics.get("govElect", int(government in ["const", "dem"]))) > 0:
		election = "%d months" % int(nation["elect"])
	_add_line("Next election: %s" % election)
	_add_line("Citizenship: %s" % CITIZENSHIP.get(nation["cit"], nation["cit"]))
	_add_line("Support in the chamber: %s" % _percent(upper_house.get(party, 0.0)))
	_add_party_shares("Upper house", upper_house)
	var last_election: Variant = nation.get("lastVote")
	if last_election is Dictionary:
		_add_party_shares("Last election", last_election)
	var reforms: Dictionary = nation.get("reforms", {})
	_add_reforms("Political reforms", POLITICAL_REFORMS, reforms)
	_add_reforms("Social reforms", SOCIAL_REFORMS, reforms)
	if politics.has("movements"):
		_add_movements(politics["movements"])


func _add_movements(movements: Array) -> void:
	_add_line("Movements")
	if movements.is_empty():
		_add_line("No movement threatens the state.")
	for movement: Dictionary in movements.slice(0, 6):
		var key: String = movement["key"]
		var suffix := key.substr(2)
		var name := "%s rebels" % {"ANL": "Anarchist", "CON": "Legitimist"}.get(suffix, PARTIES.get(suffix, suffix))
		if key.begins_with("N:"):
			name = "%s nationalists" % (suffix.left(1).to_upper() + suffix.substr(1))
		var size: float = movement["n"]
		var people := "%dk" % floori(size + 0.5)
		if size >= 1000000:
			people = "%.2fbn" % (size / 1000000)
		elif size >= 1000:
			people = ("%.0fM" if size >= 10000 else "%.1fM") % (size / 1000)
		_add_line("%s: %s" % [name, people])


func _add_reforms(heading: String, catalogue: Dictionary, reforms: Dictionary) -> void:
	_add_line(heading)
	for key in catalogue:
		if not reforms.has(key):
			continue
		var definition: Array = catalogue[key]
		var levels: Array = definition[1]
		var level := int(reforms[key])
		if level >= 0 and level < levels.size():
			_add_line("%s: %s" % [definition[0], levels[level]])


func _add_party_shares(heading: String, shares: Dictionary) -> void:
	_add_line(heading)
	for party in PARTIES:
		if shares.has(party):
			_add_line("%s: %s" % [PARTIES[party], _percent(shares[party])])


func _percent(share: float) -> String:
	return "%d%%" % floori(share * 100.0 + 0.5)


func _add_line(value: String) -> void:
	var label := Label.new()
	label.autowrap_mode = TextServer.AUTOWRAP_WORD_SMART
	label.text = value
	add_child(label)
