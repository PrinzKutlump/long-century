extends "res://ui/menu_page.gd"
## B606: the Diplomacy pages as the old game drew them (src/ui4.js pgDip, pgDipNation): wars,
## infamy, causes, powers and relations; a tap on a nation opens its own page.

const VIGNETTE = preload("res://art/ui/vignette_diplomacy.svg")
const COAL_AT := 25.0

var _nation := ""


## Opens a nation's own page, or the world page when tag is empty.
func open_nation(tag: String) -> void:
	_nation = tag
	_status = ""
	_rebuild_later()
	var scroll := _scroll()
	if scroll:
		scroll.scroll_vertical = 0


func _build() -> void:
	var nation: Dictionary = _view.get("nation", {})
	if nation.is_empty() or _menus().is_empty():
		headpiece(VIGNETTE, "The world", "Rivals, allies and the balance of power")
		note(self, "Campaign diplomacy is unavailable.")
		return
	if _nation != "" and _menus()["nations"].has(_nation):
		_nation_page(nation)
	else:
		_nation = ""
		_world_page(nation)


func _world_page(nation: Dictionary) -> void:
	headpiece(VIGNETTE, "The world", "Rivals, allies and the balance of power")
	var wars: Array = _menus().get("wars", [])
	var names: Array = ["Infamy", "Causes", "Powers", "Relations"]
	if not wars.is_empty():
		names.push_front("Wars")
	jumpbar(names)
	if not wars.is_empty():
		var body := frame("Wars", str(wars.size()))
		for war: Dictionary in wars:
			_war_card(body, war)
	_infamy(frame("Infamy and coalitions", "", "Taking land and annexing states raises infamy; it fades slowly. "
		+ "Above 25 our neighbours and the Great Powers ally against us."), nation)
	_causes(frame("Causes for war", "", "The chance is our estimate of winning, counting allies and guarantors on "
		+ "both sides. Infamy is what the war would add to ours."))
	_powers(frame("The powers"))
	_relations(frame("Relations", "", "The bar runs from −100 on the left to +100 on the right. Tap a nation for "
		+ "its page: what it would answer to each move, before you make it.", true), nation)


func _war_card(body: VBoxContainer, war: Dictionary) -> void:
	var foes: Array = war["foes"]
	var head := HBoxContainer.new()
	for tag: String in foes.slice(0, 3):
		head.add_child(flag(tag))
	head.add_child(UI.label(", ".join(foes.map(name_of)), 18, UI.INK, UI.BOLD))
	body.add_child(head)
	var goal := str(war.get("goal", ""))
	if str(war.get("province", "")) != "":
		goal += ": " + str(war["province"])
	note(body, "%s; %d months old" % [goal, war["months"]])
	var score := float(war["score"])
	gauge(body, "War score", (score + 100.0) / 200.0, "%s of %s" % [whole(score), whole(war["need"])],
		UI.RED if score < 0 else UI.TURQ, clampf(0.5 + float(war["need"]) / 200.0, 0.0, 1.0))
	if war.get("lead", false):
		var flow := pills(body)
		var id: Variant = war["id"]
		for offer: Array in [["enforce", "Enforce our aim", "Demand what we went to war for?"],
				["white", "White peace", "Offer peace on the old borders?"],
				["concede", "Concede", "Give up and accept their terms?"]]:
			var button := UI.pill(offer[1], offer[0] == "enforce")
			button.name = "Peace_%s" % offer[0]
			if exec_command.is_valid():
				button.pressed.connect(open_dialog.bind(offer[1], offer[2], offer[1],
					order.bind({"kind": "diplomacy", "action": "peace", "war": id, "offer": offer[0]})))
			else:
				UI.disable(button)
			flow.add_child(button)
	else:
		note(body, "Only the leader of our side can make peace.")
	rule(body)


func _infamy(body: VBoxContainer, nation: Dictionary) -> void:
	var infamy := float(nation.get("infamy", 0.0))
	gauge(body, "Our infamy", infamy / (COAL_AT * 1.2), "%.1f of 25" % infamy,
		UI.RED if infamy > COAL_AT - 6 else UI.GOLD, 1.0 / 1.2)
	var coalitions: Dictionary = _view.get("world", {}).get("coalitions", {})
	var mine: Array = coalitions.get(_view.get("country", ""), {}).get("mem", [])
	if not mine.is_empty():
		alert(body, "A coalition of %d states stands against us: %s." % [mine.size(), ", ".join(mine.map(name_of))])
	var heading := false
	for tag: String in coalitions:
		var members: Array = coalitions[tag].get("mem", [])
		if tag == _view.get("country") or members.is_empty() or not _menus()["nations"].has(tag):
			continue
		if not heading:
			sub_head(body, "Coalitions in the world")
			heading = true
		row(body, name_of(tag), {"flag": tag, "sub": "against it: " + ", ".join(members.slice(0, 4).map(name_of)),
			"open": open_nation.bind(tag)})


func _causes(body: VBoxContainer) -> void:
	var claims: Array = _menus().get("claims", [])
	if claims.is_empty():
		note(body, "We have no cause for war. Fabricate one: tap a neighbour's province on the map.")
		return
	for claim: Dictionary in claims.slice(0, 12):
		_claim_row(body, claim, name_of(str(claim["t"])), true)
	if claims.size() > 12:
		note(body, "%d more causes. Open a nation's page to see all of its causes." % (claims.size() - 12))


func _claim_row(body: VBoxContainer, claim: Dictionary, title: String, flagged: bool) -> void:
	var goal := str(claim.get("goal", ""))
	if str(claim.get("provName", "")) != "":
		goal += ": " + str(claim["provName"])
	var chance := float(claim.get("chance", 0.0))
	var options := {"sub": "%s · %s" % [goal, claim.get("why", "")],
		"value": "%d%%" % floori(chance * 100 + 0.5),
		"value_sub": "to win · infamy +%d" % floori(float(claim.get("infamy", 0.0)) + 0.5),
		"value_color": UI.RED if chance < 0.4 else (UI.TURQ if chance > 0.65 else UI.INK)}
	if flagged:
		options["flag"] = claim["t"]
		options["open"] = open_nation.bind(str(claim["t"]))
	else:
		title = goal
		options["sub"] = str(claim.get("why", ""))
	var line := row(body, title, options)
	var busy: bool = not _view.get("nation", {}).get("war", []).is_empty()
	var button := act(line, "Declare", _ask_war.bind(claim), false, busy or not exec_command.is_valid())
	button.name = "Declare"
	if busy:
		button.tooltip_text = "Finish the war we are already fighting first."


func _ask_war(claim: Dictionary) -> void:
	var added := float(claim.get("infamy", 0.0))
	var total := float(_view["nation"].get("infamy", 0.0)) + added
	var text := "%s\n%s\n%s" % [name_of(str(claim["t"])), tr("DIP_WAR_TAKE") % str(claim.get("why", "")),
		tr("DIP_WAR_INFAMY") % [added, total]]
	if total > COAL_AT:
		text += "\n" + tr("DIP_WAR_COALITION")
	open_dialog("Declare war", text, tr("DIP_WAR_BUTTON"),
		order.bind({"kind": "declareWar", "target": claim["t"], "claim": claim["index"]}))


func _powers(body: VBoxContainer) -> void:
	var nations: Dictionary = _menus()["nations"]
	var place := 0
	for tag: String in _menus().get("powers", []):
		var other: Dictionary = nations.get(tag, {})
		if other.is_empty():
			continue
		place += 1
		var options := {"lead": str(place), "flag": tag, "value": whole(other["pres"]), "value_sub": "prestige",
			"sub": "%sindustry %s · army %s" % ["Great Power · " if other.get("great", false) else "",
				whole(other["industry"]), whole(other["military"])]}
		if tag != _view.get("country"):
			options["open"] = open_nation.bind(tag)
		row(body, str(other["n"]), options).name = "Power_%s" % tag


func _relations(body: VBoxContainer, nation: Dictionary) -> void:
	var relations: Dictionary = nation.get("rel", {})
	var facts: Dictionary = _view.get("diplomacy", {}).get("facts", {})
	var tags: Array = _menus()["nations"].keys().filter(func(tag: String) -> bool: return tag != _view.get("country"))
	tags.sort_custom(func(a: String, b: String) -> bool:
		return float(relations.get(a, 0.0)) > float(relations.get(b, 0.0)))
	for tag: String in tags:
		var rating := float(relations.get(tag, 0.0))
		var details: Dictionary = facts.get(tag, {})
		row(body, name_of(tag), {"flag": tag, "sub": " · ".join(_tags(details)), "value": whole(rating),
			"value_color": UI.RED if rating < 0 else UI.TURQ, "centre_bar": rating / 200.0,
			"open": open_nation.bind(tag)}).name = "Relation_%s" % tag


func _tags(details: Dictionary) -> PackedStringArray:
	var tags := PackedStringArray()
	if details.get("ally", false):
		tags.append("ally")
	if details.get("weGuar", false):
		tags.append("we guarantee")
	if details.get("theyGuarUs", false):
		tags.append("guarantees us")
	if details.get("atWar", false):
		tags.append("at war")
	if float(details.get("truce", 0)) > 0:
		tags.append("truce")
	var sphere: Variant = details.get("sphere")
	if sphere != null:
		tags.append("our sphere" if sphere == _view.get("country") else "%s sphere" % name_of(str(sphere)))
	return tags


func _nation_page(nation: Dictionary) -> void:
	var tag := _nation
	var other: Dictionary = _menus()["nations"][tag]
	var facts: Dictionary = _view.get("diplomacy", {}).get("facts", {}).get(tag, {})
	var back := UI.pill("← The world")
	back.name = "Back"
	back.size_flags_horizontal = Control.SIZE_SHRINK_BEGIN
	back.pressed.connect(open_nation.bind(""))
	add_child(back)
	var head := VBoxContainer.new()
	head.name = "Headpiece"
	var big := flag(tag, 78)
	big.size_flags_horizontal = Control.SIZE_SHRINK_CENTER
	head.add_child(big)
	head.add_child(UI.smallcaps(str(other["n"]), 30, UI.RED, true))
	var sub := UI.label("%s · %s · %d provinces · rank %d" % [other["gov"], people(float(other["pop"])),
		other["provinces"], other["rank"]], 16, UI.MUTED, UI.ITALIC)
	sub.horizontal_alignment = HORIZONTAL_ALIGNMENT_CENTER
	head.add_child(sub)
	var tags := _tags(facts)
	if other.get("great", false):
		tags.insert(0, "Great Power")
	var tag_line := UI.label(" · ".join(tags), 15, UI.GOLD, UI.BOLD)
	tag_line.horizontal_alignment = HORIZONTAL_ALIGNMENT_CENTER
	head.add_child(tag_line)
	add_child(head)
	var wars: Array = _menus().get("wars", []).filter(func(war: Dictionary) -> bool: return tag in war["foes"])
	var names: Array = ["Standing", "Ties", "Actions", "Going"]
	if not wars.is_empty():
		names.insert(2, "War")
	jumpbar(names)
	_standing(frame("Where we stand"), tag, other, nation, facts)
	_ties(frame("Treaties and ties"), facts)
	if not wars.is_empty():
		var body := frame("We are at war")
		for war: Dictionary in wars:
			_war_card(body, war)
	_actions(frame("What we can do"), tag, other, nation, facts)
	var going := frame("Going to war")
	var claims: Array = _menus().get("claims", []).filter(func(claim: Dictionary) -> bool: return claim["t"] == tag)
	if claims.is_empty():
		note(going, "We have no cause for war against them. Fabricate one by tapping their province next to ours on the map.")
	for claim: Dictionary in claims:
		_claim_row(going, claim, "", false)


func _standing(body: VBoxContainer, tag: String, other: Dictionary, nation: Dictionary, facts: Dictionary) -> void:
	var theirs := float(facts.get("relBack", 0))
	var ours := float(facts.get("rel", 0))
	tiles(body, [["They rate us", whole(theirs), "cool" if theirs < 0 else "warm", theirs < -40],
		["We rate them", whole(ours), "cool" if ours < 0 else "warm", ours < -40]])
	var infamy := float(facts.get("infamy", 0))
	gauge(body, "Their infamy", infamy / (COAL_AT * 1.2), "%d of 25" % floori(infamy + 0.5),
		UI.RED if infamy > COAL_AT - 6 else UI.GOLD, 1.0 / 1.2)
	var us: Dictionary = _menus()["nations"].get(_view.get("country", ""), {})
	note(body, "Red is %s, brown is %s." % [nation.get("n", "us"), name_of(tag)])
	for spec: Array in [["Army", "brigades"], ["Industry", "industry"], ["Navy", "ships"], ["Prestige", "pres"]]:
		var mine := float(us.get(spec[1], 0))
		var their := float(other.get(spec[1], 0))
		var top := maxf(maxf(mine, their), 1.0)
		gauge(body, spec[0], mine / top, whole(mine), UI.RED)
		gauge(body, "", their / top, whole(their), UI.LINE2)


func _ties(body: VBoxContainer, facts: Dictionary) -> void:
	var guarantees := PackedStringArray()
	if facts.get("weGuar", false):
		guarantees.append("we guarantee them")
	if not facts.get("guarBy", []).is_empty():
		guarantees.append("also by " + ", ".join(facts["guarBy"].map(name_of)))
	if facts.get("theyGuarUs", false):
		guarantees.append("they guarantee us")
	var sphere := "independent"
	if facts.get("sphere") != null:
		sphere = "in our sphere" if facts["sphere"] == _view.get("country") else "in the sphere of " + name_of(facts["sphere"])
	elif facts.get("overlord") != null:
		sphere = "vassal of " + name_of(facts["overlord"])
	var allies: Array = facts.get("allies", [])
	var truce := int(facts.get("truce", 0))
	var last: Variant = facts.get("last")
	var war_text := "None on record"
	if last is Dictionary:
		war_text = "%d: %s" % [1836 + int(last["t"]) / 12,
			{"won": "we won", "lost": "we lost"}.get(last.get("res"), "it ended in a draw")]
	for pair: Array in [["Alliance", "allied" if facts.get("ally", false) else "none"],
			["Their allies", ", ".join(allies.map(name_of)) if not allies.is_empty() else "none"],
			["Guarantees", "; ".join(guarantees) if not guarantees.is_empty() else "none"], ["Sphere", sphere],
			["Truce", "until %d" % (1836 + truce / 12) if truce > 0 else "none"], ["Last war with us", war_text]]:
		var line := HBoxContainer.new()
		line.set_meta("plain", "%s: %s" % pair)
		line.add_child(UI.label(pair[0], 15, UI.MUTED, null, false))
		var value := UI.label(pair[1], 15, UI.INK, UI.BOLD)
		value.horizontal_alignment = HORIZONTAL_ALIGNMENT_RIGHT
		line.add_child(value)
		body.add_child(line)
		rule(body)


func _actions(body: VBoxContainer, tag: String, other: Dictionary, nation: Dictionary, facts: Dictionary) -> void:
	note(body, "The answer is shown before you commit.")
	var asks: Dictionary = other.get("asks", {})
	_action(body, "Improve relations", asks.get("improve", {}), "Improve", "improveDo", tag)
	if facts.get("ally", false):
		_withdraw(body, "Alliance", "Allied. Breaking it costs 25 relations on both sides.", "Break it", "unally", tag)
	else:
		_action(body, "Alliance", asks.get("ally", {}), "Propose", "ally", tag)
	if not other.get("great", false):
		if facts.get("weGuar", false):
			_withdraw(body, "Guarantee", "We guarantee them. Withdrawing costs 20 relations.", "Withdraw", "unguar", tag)
		else:
			_action(body, "Guarantee independence", asks.get("guarantee", {}), "Guarantee", "guarantee", tag)
		if _menus()["nations"].get(_view.get("country", ""), {}).get("great", false):
			_action(body, "Build influence", asks.get("influence", {}), "Spend 10", "influenceDo", tag)
	if facts.get("overlord") == _view.get("country") or nation.get("overlord") == tag:
		var flow := pills(body)
		for term: Array in [["compact", "Fiscal compact"], ["release", "Independence"]]:
			var button := UI.pill(term[1])
			button.name = "Subject_%s" % term[0]
			if exec_command.is_valid():
				button.pressed.connect(order.bind({"kind": "subject", "target": tag, "term": term[0]}))
			else:
				UI.disable(button)
			flow.add_child(button)


func _action(body: VBoxContainer, title: String, answer: Dictionary, button: String, action: String, tag: String) -> void:
	var ok := bool(answer.get("ok", false))
	var line := row(body, title, {"sub": str(answer.get("why", ""))})
	act(line, button, orderable({"kind": "diplomacy", "action": action, "target": tag}), true, not ok).name = "Act_%s" % action


func _withdraw(body: VBoxContainer, title: String, text: String, button: String, action: String, tag: String) -> void:
	var line := row(body, title, {"sub": text})
	var command := {"kind": "diplomacy", "action": action, "target": tag}
	act(line, button, open_dialog.bind(title, text, button, order.bind(command)),
		false, not exec_command.is_valid()).name = "Act_%s" % action
