extends "res://tests/every_button_kit.gd"

## The Army, Research, Build and Works buttons of every_button_test.gd, which runs them. Instructions are there.

# ---- Army page -------------------------------------------------------------

func _army() -> void:
	await start("OTT")
	var front: Dictionary = {}
	for row: Dictionary in view()["army"]["fronts"]:
		if int(row["brigades"]) > 0:
			front = row
			break
	if not expect(not front.is_empty(), "army: no front with brigades"):
		return
	var region: String = front["id"]
	var fronts := func() -> Control:
		var sheet: Control = await page("mil")
		sheet.select_tab("fronts")
		sheet._open_front(region)
		await frames(3)
		return sheet
	for stance: String in ["attack", "probe", "dig", "fall", "garr", "hold"]:
		var open := func() -> Button:
			return named(await fronts.call(), "%s_stance_%s" % [region, stance])
		await press("army: stance " + stance, open, {"kind": "theatre", "region": region, "stance": stance},
			func(_before: Dictionary, after: Dictionary) -> bool: return _front(after, region)["stance"] == stance)
	remember()
	host.call("DebugWar", "EGY")  # objectives exist only in war
	for row: Dictionary in view()["army"]["fronts"]:
		if not (row.get("attack", []) as Array).is_empty() and int(row["brigades"]) > 0:
			region = row["id"]
			break
	order({"kind": "theatre", "region": region, "stance": "attack"})
	var choices: Array = _front(view(), region).get("attack", [])
	if expect(not choices.is_empty(), "army: no objective to pick"):
		var goal: String = choices[0]["id"]
		var open := func() -> Button:
			var sheet: Control = await fronts.call()
			await tap(named(sheet, region + "_objective"), "open the objectives")
			return named(sheet, "%s_ob_%s" % [region, goal])
		await press("army: objective", open, {"kind": "theatre", "region": region, "objective": goal},
			func(_before: Dictionary, after: Dictionary) -> bool: return _front(after, region)["objective"] == goal)
	rewind()
	for setting: Array in [["intensity", "it"], ["priority", "pr"]]:
		for level in 3:
			var command := {"kind": "theatre", "region": region}
			command[setting[0]] = float(level)
			var open := func() -> Button:
				var sheet: Control = await fronts.call()
				await tap(named(sheet, region + "_more"), "open More")
				return named(sheet, "%s_%s_%d" % [region, setting[1], level])
			await press("army: %s %d" % [setting[0], level], open, command,
				func(_before: Dictionary, after: Dictionary) -> bool: return int(_front(after, region)[setting[0]]) == level)
	await start("GBR")  # it can build ships too
	await _recruit()
	await _mobilise()


func _front(seen: Dictionary, region: String) -> Dictionary:
	for front: Dictionary in seen["army"]["fronts"]:
		if front["id"] == region:
			return front
	return {}


## Every unit on the Recruit and Navy tabs orders that unit.
func _recruit() -> void:
	var tried := 0
	for row: Dictionary in view()["army"]["muster"]:
		var unit: String = row["unit"]
		var command := {"kind": "recruit", "unit": unit, "province": row.get("province")}
		if not bool(row.get("ok", false)) or not accepted(command):
			continue
		var tab := "navy" if bool(row.get("naval", false)) else "recruit"
		tried += 1
		var open := func() -> Button:
			var sheet: Control = await page("mil")
			sheet.select_tab(tab)
			await frames(3)
			return named(sheet, "Recruit_" + unit)
		await press("army: recruit " + unit, open, command,
			func(before: Dictionary, after: Dictionary) -> bool:
				return _on_order(after, unit) == _on_order(before, unit) + 1)
	expect(tried >= 3, "army: only %d kinds of unit could be checked" % tried)


func _on_order(seen: Dictionary, unit: String) -> int:
	return (seen["military"].get("recq", []) as Array).filter(func(row: Dictionary) -> bool: return row["k"] == unit).size()


func _mobilise() -> void:
	var stage := func(seen: Dictionary) -> int:
		var state: Variant = seen["military"].get("mobilization")
		return int(state["st"]) if state is Dictionary and state.has("st") else 0
	var open_tab := func() -> Control:
		var sheet: Control = await page("mil")
		sheet.select_tab("recruit")
		await frames(3)
		return sheet
	var ask := func() -> Button:
		var sheet: Control = await open_tab.call()
		await tap(named(sheet, "Mobilise"), "ask to mobilise")
		return named(sheet, "MobiliseYes")
	await press("army: mobilise", ask, {"kind": "mobilise"},
		func(_before: Dictionary, after: Dictionary) -> bool: return stage.call(after) == 1)
	order({"kind": "mobilise"})
	var home := func() -> Button:
		return named(await open_tab.call(), "SendHome")
	await press("army: send home", home, {"kind": "demobilise"},
		func(before: Dictionary, after: Dictionary) -> bool: return stage.call(after) != stage.call(before))


# ---- Research page ---------------------------------------------------------

func _research() -> void:
	await start("OTT")
	order({"kind": "researchQueue", "op": "clear"})
	var open_studies: Array = view()["research"]["techs"].filter(func(tech: Dictionary) -> bool:
		return bool(tech.get("available", false)) and not bool(tech.get("known", false)))
	var pick: Variant = view()["research"].get("pick")
	if not expect(open_studies.size() >= 4 and pick != null and nation().get("res") == null,
			"research: needs an idle start with four open studies"):
		return
	var minister := func() -> Button:
		return named(await page("research"), "Pick")
	await press("research: start the minister's pick", minister, {"kind": "research", "tech": pick},
		func(_before: Dictionary, after: Dictionary) -> bool: return after["nation"]["res"] == pick)
	# The second open study, so a button that sends another study's order is caught.
	var study: String = open_studies[1]["id"]
	await press("research: start", _study_button.bind(study, tr("RESEARCH_START")), {"kind": "research", "tech": study},
		func(_before: Dictionary, after: Dictionary) -> bool: return after["nation"]["res"] == study)
	var later: String = open_studies[2]["id"]  # the one being studied cannot be queued
	await press("research: add to queue", _study_button.bind(later, tr("RESEARCH_ENQUEUE")),
		{"kind": "researchQueue", "op": "add", "tech": later},
		func(_before: Dictionary, after: Dictionary) -> bool: return later in after["nation"]["resQ"])
	for i in [0, 3]:
		order({"kind": "researchQueue", "op": "add", "tech": open_studies[i]["id"]})
	var queue: Array = nation()["resQ"]
	if not expect(queue.size() == 3, "research: could not queue three studies"):
		return
	var middle: String = queue[1]
	remember()
	# The three queue rows come first on the page, so the second button of each caption is the middle row's.
	await press("research: move up", _research_button.bind("↑", 1),
		{"kind": "researchQueue", "op": "move", "tech": middle, "direction": -1},
		func(_before: Dictionary, after: Dictionary) -> bool: return after["nation"]["resQ"][0] == middle)
	rewind()  # back in the middle
	await press("research: move down", _research_button.bind("↓", 1),
		{"kind": "researchQueue", "op": "move", "tech": middle, "direction": 1},
		func(_before: Dictionary, after: Dictionary) -> bool: return after["nation"]["resQ"][2] == middle)
	rewind()
	await press("research: remove", _research_button.bind(tr("RESEARCH_REMOVE"), 1),
		{"kind": "researchQueue", "op": "remove", "tech": middle},
		func(_before: Dictionary, after: Dictionary) -> bool: return not middle in after["nation"]["resQ"])


## The button in the row under one study's line.
func _study_button(study: String, caption: String) -> Button:
	var sheet: Control = await page("research")
	var line := ""
	for tech: Dictionary in view()["research"]["techs"]:
		if tech["id"] == study:
			line = str(tech["name"]) + " · "
	for label: Node in sheet.get_children():
		if label is Label and (label as Label).text.begins_with(line):
			var found := captioned(sheet.get_child(label.get_index() + 1), caption)
			return found[0] if not found.is_empty() else null
	return null


func _research_button(caption: String, index: int) -> Button:
	var all := captioned(await page("research"), caption)
	return all[index] if index < all.size() else null


# ---- Build page ------------------------------------------------------------

## Every kind on the page builds that kind, where the player chose it.
func _build() -> void:
	var left: Array = preload("res://ui/build_places.gd").MAIN_KINDS + preload("res://ui/build_places.gd").MORE_KINDS
	var queued := false
	for tag: String in ["GBR", "FRA", "OTT", "USA", "PRU"]:
		if left.is_empty():
			break
		await start(tag)
		give(tag, "tr", 10000000.0)  # money for anything, so only the button is under test
		give(tag, "tech", {"central": true})
		order({"kind": "decision", "id": "bank"})  # no page offers decisions yet (#2188)
		for kind: String in left.duplicate():
			var place := _place_for(kind)
			if place.is_empty():
				continue
			left.erase(kind)
			var command := {"kind": "rail", "province": place}
			if kind != "rail":
				command = {"kind": "building", "province": place, "building": kind}
			await press("build: " + kind, _build_button.bind(kind, place), command,
				func(before: Dictionary, after: Dictionary) -> bool:
					return str(before["construction"]) != str(after["construction"]))
		# With every building slot taken, the same button joins the queue.
		if not queued:
			queued = await _build_queued()
	expect(left.is_empty(), "build: nowhere to build %s, so those kinds were not checked" % [left])
	expect(queued, "build: the queue order was never checked")


func _place_for(kind: String) -> String:
	var rows: Dictionary = host.call("BuildQuotes", kind).get("rows", {})
	for id: String in rows:
		var command := {"kind": "rail", "province": id}
		if kind != "rail":
			command = {"kind": "building", "province": id, "building": kind}
		if not (rows[id] as Dictionary).has("why") and accepted(command):
			return id
	return ""


func _build_button(kind: String, place: String) -> Button:
	var sheet: Control = await page("build")
	var kind_button := named(sheet, "Kind_" + kind)
	if not kind_button.is_visible_in_tree():
		await tap(named(sheet, "More"), "open More buildings")
	await tap(kind_button, "choose " + kind)
	sheet.toggle_province(place)  # what a tap on the map does
	return named(shell.get_node("Sheet"), "BuildAll")


func _build_queued() -> bool:
	var rows: Dictionary = host.call("BuildQuotes", "fort").get("rows", {})
	for id: String in rows:
		if int(host.call("BuildQuotes", "fort").get("free", 0)) <= 0:
			break
		order({"kind": "building", "province": id, "building": "fort"})
	if int(host.call("BuildQuotes", "fort").get("free", 0)) > 0:
		return false
	for kind: String in ["school", "fort", "hosp"]:
		var places: Dictionary = host.call("BuildQuotes", kind).get("rows", {})
		for id: String in places:
			var command := {"kind": "queue", "province": id, "building": kind}
			if not (places[id] as Dictionary).has("why") and accepted(command):
				await press("build: queue " + kind, _build_button.bind(kind, id), command,
					func(before: Dictionary, after: Dictionary) -> bool:
						return after["construction"]["queue"].size() == before["construction"]["queue"].size() + 1)
				return true
	return false


# ---- Works page ------------------------------------------------------------

func _works() -> void:
	await start("GBR")
	var rows: Dictionary = host.call("BuildQuotes", "school").get("rows", {})
	for id: String in rows:  # fill the slots, then queue three more
		if (nation().get("bq", []) as Array).size() >= 3:
			break
		if not order({"kind": "building", "province": id, "building": "school"}):
			order({"kind": "queue", "province": id, "building": "school"})
	var queue: Array = view()["construction"]["queue"]
	if not expect(queue.size() >= 3, "works: could not queue three orders"):
		return
	var ids := func(seen: Dictionary) -> Array:
		return seen["construction"]["queue"].map(func(row: Dictionary) -> Variant: return row["id"])
	# The page lists the queue top to bottom. The first order has no "Move up", the last no "Move down".
	var works_button := func(caption: String, index: int) -> Button:
		var sheet: Control = await page("works")
		await tap(captioned(sheet, "Orders")[0], "show the orders")
		return captioned(sheet, caption)[index]
	var second: Variant = ids.call(view())[1]
	await press("works: move up", works_button.bind("Move up", 0), {"kind": "queueMove", "id": second, "direction": -1},
		func(_before: Dictionary, after: Dictionary) -> bool: return ids.call(after)[0] == second)
	second = ids.call(view())[1]
	await press("works: move down", works_button.bind("Move down", 1),
		{"kind": "queueMove", "id": second, "direction": 1},
		func(_before: Dictionary, after: Dictionary) -> bool: return ids.call(after)[2] == second)
	second = ids.call(view())[1]
	await press("works: remove", works_button.bind("Remove queued order", 1), {"kind": "queueRemove", "id": second},
		func(_before: Dictionary, after: Dictionary) -> bool: return not second in ids.call(after))
	await _decrees()


# ---- Reform page: decisions and who governs ---------------------------------

## O6 (#2188): the national decisions and the choice of who governs on the Laws page.
func _decrees() -> void:
	await start("OTT")  # an absolute monarchy that can grant a constitution in 1836
	var asked := func() -> Button:
		var sheet: Control = await page("pol")
		await tap(named(sheet, "Decide_const"), "ask to decide")
		return named(sheet, "Confirm_const")
	await press("laws: decide const", asked, {"kind": "decision", "id": "const"},
		func(_before: Dictionary, after: Dictionary) -> bool: return str(after["nation"]["gov"]) != "abs" \
			or not (after["politics"]["taken"] as Array).is_empty())
	await start("OTT")  # the constitution above brought elections; a fresh start has none
	var party := ""
	for row: Dictionary in view()["politics"]["parties"]:
		if str(row["id"]) != str(nation()["ideo"]):
			party = str(row["id"])
			break
	if not expect(not party.is_empty(), "laws: no party out of power for OTT"):
		return
	var open := func() -> Button:
		return named(await page("pol"), "Party_" + party)
	await press("laws: appoint " + party, open, {"kind": "government", "party": party},
		func(_before: Dictionary, after: Dictionary) -> bool: return str(after["nation"]["ideo"]) == party)
