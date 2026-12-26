extends VBoxContainer

const GOVERNMENTS := {
	"abs": "Absolute monarchy", "const": "Constitutional monarchy",
	"dem": "Democracy", "pres": "Presidential dictatorship",
	"prol": "Proletarian dictatorship", "fasc": "Fascist dictatorship",
}
const CITIZENSHIP := {
	"res": "Residency", "limited": "Limited citizenship", "culture": "Culture only",
}
## O6 (#2188): plural names, so "In power" no longer prints "Reactionarys".
const PARTIES := {
	"REA": "Reactionaries", "CON": "Conservatives", "LIB": "Liberals",
	"SOC": "Socialists", "ANL": "Anarcho-liberals", "COM": "Communists",
	"FAS": "Fascists",
}
## The singular names, for rebel movements ("Liberal rebels", not "Liberals rebels").
const PARTY_ONE := {
	"REA": "Reactionary", "CON": "Conservative", "LIB": "Liberal",
	"SOC": "Socialist", "ANL": "Anarcho-liberal", "COM": "Communist",
	"FAS": "Fascist",
}

const SOCIAL_LEVELS := ["None", "Trinket", "Low", "Acceptable", "Good"]

# The nine modernisation reforms (src/modern.js MOD_REFORMS): id, name, effect, progress, cost in research points.
const MODERNISATION := [
	["army", "Army", [
		["a1", "Foreign drill instructors", "+10% infantry quality", 10, 150],
		["a2", "Arsenal and artillery school", "artillery as effective as a civilised state's", 12, 250],
		["a3", "General staff and conscription law", "mobilisation pool +20%", 13, 350],
	]],
	["economy", "Economy", [
		["e1", "Western merchants and treaty ports", "+10% trade income", 10, 150],
		["e2", "State workshops and first mill", "factories buildable at 1.5x cost", 12, 250],
		["e3", "Railway concession", "railways buildable before civilised status", 13, 350],
	]],
	["administration", "Administration", [
		["d1", "Translation bureau and new schools", "literacy growth +50%", 10, 150],
		["d2", "Land survey and tax reform", "tax collection +10%", 10, 250],
		["d3", "Codified law and ministries", "stability; unlocks constitutional reforms", 10, 350],
	]],
]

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

const DECISIONS := preload("res://ui/politics_decisions.gd")

var exec_command: Callable


func set_campaign_view(view: Dictionary) -> void:
	for child in get_children():
		remove_child(child)
		child.queue_free()

	_add_line("Politics")
	var nation: Dictionary = view.get("nation", {})
	if nation.is_empty():
		_add_line("Campaign politics are unavailable.")
		return

	var politics: Dictionary = view.get("politics", {})
	var decisions := DECISIONS.new()
	add_child(decisions)
	decisions.setup(politics, nation, _send)
	var government: String = nation["gov"]
	var party: String = nation["ideo"]
	var upper_house: Dictionary = politics.get("upperHouse", nation.get("uh", {}))
	_add_line("Government: %s" % GOVERNMENTS.get(government, government))
	_add_line("In power: %s" % PARTIES.get(party, party))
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
	_add_modernisation(nation)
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
		var name := "%s rebels" % {"ANL": "Anarchist", "CON": "Legitimist"}.get(suffix, PARTY_ONE.get(suffix, suffix))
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
			_add_law_row(key, "%s: %s" % [definition[0], levels[level]], level < levels.size() - 1)


## One reform row with a Pass button when a higher level exists; a refusal reason shows under the row.
func _add_law_row(key: String, text: String, can_pass: bool) -> void:
	var box := VBoxContainer.new()
	var row := HBoxContainer.new()
	var label := Label.new()
	label.size_flags_horizontal = Control.SIZE_EXPAND_FILL
	label.autowrap_mode = TextServer.AUTOWRAP_WORD_SMART
	label.text = text
	row.add_child(label)
	var reason := Label.new()
	reason.autowrap_mode = TextServer.AUTOWRAP_WORD_SMART
	if can_pass:
		var button := Button.new()
		button.custom_minimum_size = Vector2(44, 44)
		button.text = tr("UI_POLITICS_PASS")
		button.pressed.connect(func() -> void: _order_into(reason, {"kind": "law", "reform": key}))
		row.add_child(button)
	box.add_child(row)
	box.add_child(reason)
	add_child(box)


func _order_into(target: Label, command: Dictionary) -> void:
	if not exec_command.is_valid():
		target.text = tr("UI_ORDERS_UNAVAILABLE")
		return
	var result: Variant = exec_command.call(command)
	if result is Dictionary and not bool(result.get("ok", false)):
		target.text = str(result.get("why", result.get("txt", tr("UI_ORDER_REFUSED"))))
	elif result is Dictionary:
		target.text = str(result.get("txt", tr("UI_ORDER_SENT")))
	else:
		target.text = tr("UI_ORDER_SENT")


## O6 (#2188): the decisions panel sends its orders through this, so the answer lands on the card.
func _send(command: Dictionary) -> Dictionary:
	if not exec_command.is_valid():
		return {"ok": false, "why": tr("UI_ORDERS_UNAVAILABLE")}
	var result: Variant = exec_command.call(command)
	if result is Dictionary:
		return result
	return {"ok": false, "why": tr("UI_ORDER_REFUSED")}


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


func _add_modernisation(nation: Dictionary) -> void:
	if bool(nation.get("civ", false)):
		return
	var points := float(nation.get("rp", 0.0))
	var done: Array = nation.get("modRef", [])
	_add_line("Modernisation: %d%% of 100" % floori(float(nation.get("modern", 0.0)) + 0.5))
	_add_line("Research points: %d" % floori(points))
	for track: Array in MODERNISATION:
		_add_line(track[1])
		for reform: Array in track[2]:
			_add_reform_row(reform, done.has(reform[0]), points)


func _add_reform_row(reform: Array, done: bool, points: float) -> void:
	var row := HBoxContainer.new()
	var text := Label.new()
	text.size_flags_horizontal = Control.SIZE_EXPAND_FILL
	text.autowrap_mode = TextServer.AUTOWRAP_WORD_SMART
	var state := ""
	if done:
		state = " Done."
	elif points < float(reform[4]):
		state = " Not enough research points."
	text.text = "%s: %s; +%d%%, %d points.%s" % [reform[1], reform[2], reform[3], reform[4], state]
	row.add_child(text)
	var button := Button.new()
	button.custom_minimum_size = Vector2(44, 44)
	button.text = "Done" if done else "Enact"
	button.disabled = done or points < float(reform[4])
	button.pressed.connect(func() -> void: _order({"kind": "reform", "reform": reform[0]}))
	row.add_child(button)
	add_child(row)


func _order(command: Dictionary) -> void:
	if not exec_command.is_valid():
		_add_line("Campaign orders are unavailable.")
		return
	var result: Variant = exec_command.call(command)
	if result is Dictionary:
		_add_line(str(result.get("txt", result.get("why", "Order sent."))))
	else:
		_add_line("Order sent.")
