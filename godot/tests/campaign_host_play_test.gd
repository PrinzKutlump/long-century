extends SceneTree

## PLAY1a (#2072): CampaignHost can start as a chosen nation, list nations, send orders and answer cards.

const OTT_TAG := "OTT"
var failures: Array[String] = []


func _initialize() -> void:
	call_deferred("_run")


func _run() -> void:
	var host := root.get_node_or_null("CampaignHost")
	if host == null:
		_fail("campaign host was not started")
		return

	host.call("StartNewGame", 7, "OTT")
	var view: Dictionary = host.call("GetCampaignView")
	_expect(str(view.get("country", "")) == OTT_TAG, "OTT start did not set country")
	_expect(int(view.get("month", -1)) == 0, "OTT start did not begin at month 0")
	_expect(bool(host.call("ClockState").get("paused", false)), "new campaign clock must be paused")

	var idle: Dictionary = host.call("ClockStep", 1.0)
	_expect(not bool(idle.get("advanced", true)) and not bool(idle.get("card", true)),
		"paused ClockStep must not progress")
	var idle_view: Dictionary = idle.get("view", {})
	_expect(idle_view.is_empty(), "a non-progress ClockStep must return an empty view")

	var hash_before := str(host.call("GetCoreHash"))
	host.call("StartNewGame", 7, "ZZZ")
	host.call("StartNewGame", 7, "")
	_expect(str(host.call("GetCoreHash")) == hash_before, "unknown or empty tag replaced the campaign")

	_check_nations(host)
	_check_orders(host)

	host.call("StartNewGame", 7, "OTT")
	host.call("ClockSetSpeed", 1)
	host.call("ClockResume")
	var card_view: Dictionary = {}
	for _index in range(200):
		var step: Dictionary = host.call("ClockStep", 4.0)
		if bool(step.get("card", false)):
			card_view = step.get("view", {})
			break
	_expect(not card_view.is_empty(), "no card appeared within 200 months")
	if not card_view.is_empty():
		_check_card(host, card_view)

	for failure in failures:
		push_error(failure)
	print("campaign_host_play_test: %d failure(s)" % failures.size())
	quit(0 if failures.is_empty() else 1)


func _check_nations(host: Node) -> void:
	var nations: Array = host.call("ListNations")
	_expect(not nations.is_empty(), "ListNations returned no nations")
	var found_ott := false
	var seen_other := false
	var last_great := true
	var last_pop := 0.0
	var last_tag := ""
	var have_last := false
	for raw in nations:
		var nation: Dictionary = raw
		for key: String in ["tag", "name", "civ", "great", "provinces", "population"]:
			_expect(nation.has(key), "ListNations entry lacks " + key)
			if not nation.has(key):
				return
		var tag := str(nation["tag"])
		var great := bool(nation["great"])
		var population := float(nation["population"])
		if tag == OTT_TAG:
			found_ott = true
		if seen_other:
			_expect(not great, "ListNations put a Great Power after a non-Great Power")
		if not great:
			seen_other = true
		if have_last and great == last_great:
			_expect(population <= last_pop, "ListNations is not sorted by population descending")
			if population == last_pop:
				_expect(tag > last_tag, "ListNations ties are not ordered by tag")
		last_great = great
		last_pop = population
		last_tag = tag
		have_last = true
	_expect(found_ott, "ListNations omitted living nation OTT")


func _check_orders(host: Node) -> void:
	var research: Dictionary = host.call("ApplyOrder",
		{"kind": "research", "tech": "mil_drill", "month": 99, "serial": 99})
	_expect(bool(research.get("ok", false)), "research order with forged stamp was refused")
	_expect(research.has("view"), "successful order did not return a view")
	var second: Dictionary = host.call("ApplyOrder", {"kind": "research", "tech": "army_mass"})
	_expect(bool(second.get("ok", false)), "second order in the same month was refused")
	var cheat: Dictionary = host.call("ApplyOrder", {"kind": "cheat"})
	_expect(not bool(cheat.get("ok", true)), "ApplyOrder accepted kind cheat")
	_expect(not cheat.has("view"), "refused order returned a view")


func _check_card(host: Node, card_view: Dictionary) -> void:
	_expect(bool(host.call("ClockState").get("paused", false)), "a card did not pause the clock")
	var decision: Dictionary = card_view.get("decision", {})
	var options: Array = decision.get("opts", [])
	_expect(not options.is_empty(), "the card has no options")
	if options.is_empty():
		return
	var option_id := str(options[0].get("k", ""))
	var unknown: Dictionary = host.call("ChooseCard", "nope")
	_expect(not bool(unknown.get("ok", true)), "an unknown card option was accepted")
	var still: Dictionary = host.call("GetCampaignView").get("decision", {})
	_expect(still.has("opts"), "an unknown card option dismissed the card")
	var chosen: Dictionary = host.call("ChooseCard", option_id)
	_expect(bool(chosen.get("ok", false)), "the first card option was refused")
	var chosen_view: Dictionary = chosen.get("view", {})
	_expect(chosen_view.get("decision") == null, "the card remained after choosing")
	_expect(not bool(host.call("ClockState").get("paused", true)),
		"the clock did not resume after a card that appeared while running")
	var month_before := int(chosen_view.get("month", -1))
	var next: Dictionary = host.call("ClockStep", 4.0)
	_expect(bool(next.get("advanced", false)), "the next due step after a card did not advance")
	var next_view: Dictionary = next.get("view", {})
	_expect(int(next_view.get("month", -1)) == month_before + 1,
		"the next due step after a card did not advance one month")
	var no_card: Dictionary = host.call("ChooseCard", "nope")
	_expect(not bool(no_card.get("ok", true)), "ChooseCard accepted an option with no card")


func _expect(condition: bool, message: String) -> void:
	if not condition:
		failures.append(message)


func _fail(reason: String) -> void:
	push_error(reason)
	quit(1)
