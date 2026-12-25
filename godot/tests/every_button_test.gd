extends "res://tests/every_button_pages.gd"

## C9 (#2215): every order button on every page, touched in the real game, does its own job and nothing else.
## Run: godot --headless --path godot --script res://tests/every_button_test.gd
##
## ADDING A BUTTON (every pull request that adds or changes an order button does this):
## 1. Find the function for your page, here or in every_button_pages.gd, or add one and call it from _run().
## 2. Set the scene up: start("GBR"), and order({...}) or months(n) if the button needs a debt, a queue...
## 3. Call press(name, open, command, changed):
##      var open := func() -> Button:
##          return named(await page("dip"), "EndAlliance")
##      await press("world: end alliance", open, {"kind": "diplomacy", "action": "unally", "target": friend},
##          func(_before, after) -> bool: return not friend in after["nation"]["ally"])
##    `open` opens the page from nothing and returns the button; tap through confirm steps inside it.
##    `command` is the order the button must send. Type it here; never copy it from the screen's code.
##    `changed` reads the view and says the thing happened. Use press_refused() where the answer is "no".
## The test also fails if a screen holds an order "kind" or "action" that nothing here presses.

const POLITICS := preload("res://ui/politics_sheet.gd")
const DIPLOMACY := preload("res://ui/diplomacy_sheet.gd")
## What each World page button must send.
const STANCE_ORDERS := {
	"Improve relations": "improveDo", "Alliance": "ally", "Guarantee": "guarantee", "Build influence": "influenceDo",
}
## Screen files the game never opens with orders: build_mode (old Build page), ad_reward (no ads wired yet),
## settings (the test-build money cheat, only offered on the title screen; cheat_test covers it).
const NOT_IN_GAME := ["build_mode.gd", "ad_reward.gd", "settings.gd"]


func _initialize() -> void:
	create_timer(380.0).timeout.connect(func() -> void:
		push_error("every_button_test timed out")
		quit(1))
	call_deferred("_run")


func _run() -> void:
	begin()
	await _budget()
	await _loans()
	await _laws()
	await _modernisation()
	await _diplomacy()
	await _declare_war()
	await _subjects()
	await _army()
	await _research()
	await _build()
	await _works()
	await _war_scene()
	await _decision_card()
	await _phone_call()
	_every_order_covered()
	finish("every_button_test")


# ---- Nation page: taxes, tariff, spending ----------------------------------

func _budget() -> void:
	await _tariff_over_limit()
	await start("OTT")
	var rates := [["taxes", "TaxRate0", "tax0"], ["taxes", "TaxRate1", "tax1"], ["taxes", "TaxRate2", "tax2"],
		["taxes", "TariffRate", "tariff"], ["spending", "Spending_edu", "edu"], ["spending", "Spending_adm", "adm"],
		["spending", "Spending_soc", "soc"], ["spending", "Spending_mil", "mil"]]
	for rate: Array in rates:
		var item: String = rate[2]
		var now := _rate_of(view(), item)
		var up := accepted({"kind": "budget", "item": item, "value": now + 1})  # down when already at the top
		var target := now + (1 if up else -1)
		var open := func() -> Button:
			var sheet: Control = await page("nat")
			sheet.pinned_tabs.select(rate[0])
			await frames(3)
			return named(sheet, rate[1] + ("Plus" if up else "Minus"))
		await press("budget: " + item, open, {"kind": "budget", "item": item, "value": target},
			func(_before: Dictionary, after: Dictionary) -> bool: return _rate_of(after, item) == target)


## Britain starts at 20% under free trade's 15% limit: − goes straight to the limit.
func _tariff_over_limit() -> void:
	await start("GBR")
	if not expect(_rate_of(view(), "tariff") > int(view()["tariffMax"]), "tariff: GBR no longer starts over its limit"):
		return
	var open := func() -> Button:
		var sheet: Control = await page("nat")
		sheet.pinned_tabs.select("taxes")
		await frames(3)
		return named(sheet, "TariffRateMinus")
	await press("budget: tariff over its limit", open, {"kind": "budget", "item": "tariff", "value": 15},
		func(_before: Dictionary, after: Dictionary) -> bool: return _rate_of(after, "tariff") == 15)


func _rate_of(seen: Dictionary, item: String) -> int:
	var country: Dictionary = seen["nation"]
	if item.begins_with("tax"):
		return roundi(float(country["tax"][int(item.right(1))]) * 100.0)
	if item == "tariff":
		return roundi(float(country["tariff"]) * 100.0)
	return roundi(float(country["sp"][item]) * 100.0)


# ---- Repaying loans, on both pages that offer it ---------------------------

func _loans() -> void:
	await start("OTT")
	give("OTT", "debt", 500.0)
	give("OTT", "tr", 5000.0)
	remember()
	var repaid := func(before: Dictionary, after: Dictionary) -> bool:
		return float(after["nation"]["debt"]) < float(before["nation"]["debt"]) \
			and float(after["treasury"]) < float(before["treasury"])
	var on_nation := func() -> Button:
		var sheet: Control = await page("nat")
		sheet.pinned_tabs.select("spending")
		await frames(3)
		return named(sheet, "RepayLoans")
	await press("nation page: repay loans", on_nation, {"kind": "repayall"}, repaid)
	rewind()  # owing again
	var on_markets := func() -> Button:
		return named(await page("eco"), "RepayAll")
	await press("markets page: repay loans", on_markets, {"kind": "repayall"}, repaid)


# ---- Reform page: laws -----------------------------------------------------

## A chamber that backs reform, so the rules say yes.
func _laws() -> void:
	await start("GBR")
	give("GBR", "uh", {"LIB": 0.5, "SOC": 0.5})
	var names := {}
	for catalogue: Dictionary in [POLITICS.POLITICAL_REFORMS, POLITICS.SOCIAL_REFORMS]:
		for key: String in catalogue:
			names[key] = catalogue[key]
	var done := 0
	for key: String in names:
		if done >= 2 or not nation()["reforms"].has(key):
			continue
		var level := int(nation()["reforms"][key])
		if level >= (names[key][1] as Array).size() - 1 or not accepted({"kind": "law", "reform": key}):
			continue
		var line := "%s: %s" % [names[key][0], names[key][1][level]]
		var open := func() -> Button:
			return button_beside(await page("pol"), line, tr("UI_POLITICS_PASS"))
		await press("laws: pass " + key, open, {"kind": "law", "reform": key},
			func(_before: Dictionary, after: Dictionary) -> bool: return int(after["nation"]["reforms"][key]) == level + 1)
		done += 1
		give("GBR", "cd", 0.0)  # no wait before the next law
	expect(done == 2, "laws: only %d Pass buttons could be checked" % done)


func _modernisation() -> void:
	await start("JAP")
	give("JAP", "rp", 1000.0)
	var reform: Array = POLITICS.MODERNISATION[1][2][0]  # not the first Enact on the page
	var open := func() -> Button:
		return button_beside(await page("pol"), reform[1] + ":", "Enact")
	await press("modernisation: " + reform[0], open, {"kind": "reform", "reform": reform[0]},
		func(_before: Dictionary, after: Dictionary) -> bool: return reform[0] in after["nation"]["modRef"])


# ---- World page ------------------------------------------------------------

func _diplomacy() -> void:
	await start("GBR")
	give("GBR", "infPts", 100.0)
	for friend: String in ["POR", "SPA"]:  # two who think well of us, so an alliance can be agreed
		give(friend, "rel", {"GBR": 80.0})
	expect(DIPLOMACY.STANCES.size() == STANCE_ORDERS.size(), "world: a button was added or removed; update this test")
	for label: String in STANCE_ORDERS:
		var action: String = STANCE_ORDERS[label]
		var sheet: Control = await page("dip")
		var picker: OptionButton = sheet.find_child("StanceTarget", true, false)
		var index := -1
		var target := ""
		for i in range(1, picker.item_count):  # not the first, so a button that ignores the list is caught
			if accepted({"kind": "diplomacy", "action": action, "target": picker.get_item_text(i)}):
				index = i
				target = picker.get_item_text(i)
				break
		if not expect(index >= 0, "world: no nation accepts '%s'" % label):
			continue
		var open := func() -> Button:
			var shown: Control = await page("dip")
			shown.select_tab("treaties")  # the stances live on the Treaties tab (O7)
			await frames(3)
			(shown.find_child("StanceTarget", true, false) as OptionButton).select(index)
			return captioned(shown, label)[0]
		await press("world: " + label, open, {"kind": "diplomacy", "action": action, "target": target},
			func(before: Dictionary, after: Dictionary) -> bool:
				return str(before["nation"]) + str(before["diplomacy"]) != str(after["nation"]) + str(after["diplomacy"]))
	var allies: Array = view()["nation"]["ally"]  # the Alliance press above agreed it
	var ally := str(allies[0]) if not allies.is_empty() else ""
	if not expect(not ally.is_empty(), "world: no alliance was agreed, so EndAlliance was not checked"):
		return
	var end := func() -> Button:
		var sheet: Control = await page("dip")
		sheet.select_tab("treaties")
		await frames(3)
		return named(sheet, "EndAlliance_" + ally)
	await press("world: end alliance", end, {"kind": "diplomacy", "action": "unally", "target": ally},
		func(_before: Dictionary, after: Dictionary) -> bool: return not ally in after["nation"]["ally"])


func _declare_war() -> void:
	for tag: String in ["RUS", "GBR", "FRA", "OTT", "USA"]:
		await start(tag)
		for claim: Dictionary in view()["diplomacy"]["casusBelli"]:
			var command := {"kind": "declareWar", "target": claim["t"], "claim": claim["index"]}
			if not accepted(command):
				continue
			var open := func() -> Button:
				var sheet: Control = await page("dip")
				sheet.select_tab("war")
				await frames(3)
				var picker: OptionButton = sheet.find_child("WarTarget", true, false)
				for i in picker.item_count:
					if picker.get_item_text(i) == claim["t"]:
						picker.select(i)
						picker.item_selected.emit(i)
				await tap(named(sheet, "DeclareWar"), "declare war")
				var row: String = tr("DIP_WAR_CLAIM_ROW") % [str(claim.get("why", claim.get("k", ""))),
					float(claim.get("infamy", 0.0))]
				await tap(captioned(sheet, row)[0], "choose the claim")
				return named(sheet, "ConfirmWar")
			var at_war := func(_before: Dictionary, after: Dictionary) -> bool:
				return not after["nation"]["war"].is_empty() or after.get("decision") != null
			await press("world: declare war", open, command, at_war)
			return
	expect(false, "world: nobody could declare a war, so the war buttons were never checked")


func _subjects() -> void:
	await start("OTT")
	give("EGY", "overlord", "OTT")
	give("EGY", "rel", {"OTT": 80.0})
	give("EGY", "tr", 1000.0)
	give("EGY", "war", [])
	give("OTT", "war", [])
	remember()
	for term: Array in [["compact", "Fiscal compact"], ["release", "Independence"]]:
		rewind()
		var open := func() -> Button:
			var sheet: Control = await page("dip")
			sheet.select_tab("treaties")  # the subject terms live on the Treaties tab (O7)
			await frames(3)
			return button_beside(sheet, "Terms with EGY", term[1])
		await press("world: " + term[1], open, {"kind": "subject", "target": "EGY", "term": term[0]})


# ---- War scene -------------------------------------------------------------

## A real war declared on us, then "Offer terms" and "Offer peace" on the map.
func _war_scene() -> void:
	await start("OTT")
	host.call("DebugWar", "EGY")
	var wars: Array = nation()["war"]
	if not expect(not wars.is_empty(), "war scene: the war was not declared"):
		return
	var war_id: String = wars[0]
	# The screen must see peace first, then the war, to play the scene.
	var open := func() -> Button:
		var seen := view()
		var peaceful: Dictionary = seen.duplicate(true)
		peaceful["nation"]["war"] = []
		peaceful["world"]["wars"] = []
		shell._war.finish()
		shell._stop_notice._stops._country = ""
		shell.set_campaign_view(peaceful)
		shell.set_campaign_view(seen)
		await frames(3)
		for step in 30:
			shell._war._process(0.1)
		if not expect(shell._war.active(), "war scene: it did not appear"):
			return null
		await tap(named(shell._war, "OfferTerms"), "offer terms")
		return named(shell._war, "Offer")
	# In the first year the attacker refuses, so the war goes on.
	await press_refused("war scene: offer peace", open,
		{"kind": "diplomacy", "action": "peace", "war": war_id, "offer": "white"},
		func(_before: Dictionary, after: Dictionary) -> bool: return war_id in after["nation"]["war"])


# ---- Decision cards --------------------------------------------------------

func _decision_card() -> void:
	await start("OTT")
	host.call("ClockSetSpeed", 1)
	var decision: Variant = null
	for attempt in 600:
		decision = view().get("decision")
		if decision is Dictionary and (decision as Dictionary).get("opts", []).size() > 1:
			break
		answer_cards()
		host.call("ClockResume")
		host.call("ClockStep", 1000.0)
	host.call("ClockPause")
	if not expect(decision is Dictionary and not (decision as Dictionary).is_empty(), "decision: no card came"):
		return
	var option: Dictionary = decision["opts"][1]  # the second, so "always the first" is caught
	checks += 1
	_save()
	_load()
	host.call("ChooseCard", str(option["k"]))
	var wanted: String = host.call("GetCoreHash")
	_load()
	await show_state()
	var card: Control = shell._event_card
	await tap(captioned(card, option["label"])[0], "decision: pick an answer")
	await tap(captioned(card, tr("EVENT_SEAL_DECREE"))[0], "decision: seal it")
	expect(host.call("GetCoreHash") == wanted, "decision: sealing the answer did not give the chosen answer")


# ---- Autosave when the phone interrupts ------------------------------------

## Not a button, but the same promise: a phone call must not lose the campaign.
func _phone_call() -> void:
	await start("SWI")
	months(2)
	for row: Dictionary in host.call("ListSaves"):
		if bool(row.get("auto", false)):
			host.call("DeleteSave", row["slot"])
	var now: String = host.call("GetCoreHash")
	root.propagate_notification(Node.NOTIFICATION_APPLICATION_PAUSED)
	await frames(3)
	var slot := ""
	for row: Dictionary in host.call("ListSaves"):
		if bool(row.get("auto", false)) and bool(row.get("current", false)):
			slot = row["slot"]
			break
	var loaded: Dictionary = host.call("LoadGame", slot)
	expect(bool(loaded.get("ok", false)) and host.call("GetCoreHash") == now,
		"phone call: the campaign was not autosaved when the app was interrupted")


# ---- Nothing left out ------------------------------------------------------

func _every_order_covered() -> void:
	var literal := RegEx.create_from_string("\"(kind|action)\": \"(\\w+)\"")
	for folder: String in ["res://ui", "res://ui/war", "res://ui/kit"]:
		for file: String in DirAccess.get_files_at(folder):
			if not file.ends_with(".gd") or file in NOT_IN_GAME:
				continue
			for found: RegExMatch in literal.search_all(FileAccess.get_file_as_string(folder.path_join(file))):
				var sent := found.get_string(1) + ":" + found.get_string(2)
				expect(pressed_orders.has(sent), "%s sends %s and no check here presses it" % [file, sent])
