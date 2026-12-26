extends SceneTree

const SHELL = preload("res://ui/shell.tscn")
const TRADE = preload("res://ui/trade_sheet.gd")
const RESEARCH = preload("res://ui/research_sheet.gd")
const FIXTURE := "res://tests/fixtures/campaign_view_seed7.json"
const JITTER := Vector2(2, 4)
const SAY_PERCENT = {
	"atk": "Our soldiers hit %d%% harder in attack.", "def": "Our soldiers hit %d%% harder in defence.",
	"nav": "Our warships fight %d%% better.", "move": "Armies march %d%% faster.",
	"tax": "Tax collection rises by %d points.", "admin": "Administration rises by %d points.",
	"research": "Research goes %d%% faster.", "fac": "Factories make %d%% more.",
	"rgo": "Farms and mines yield %d%% more.",
}

var failures: Array[String] = []
var orders: Array[Dictionary] = []


func _initialize() -> void:
	call_deferred("_run")


func _run() -> void:
	var view: Variant = JSON.parse_string(FileAccess.get_file_as_string(FIXTURE))
	if not view is Dictionary:
		push_error("Missing or invalid CampaignView fixture")
		quit(1)
		return
	for target in [Vector2i(915, 412), Vector2i(640, 360)]:
		for scale in [1.0, 1.25]:
			await _check_view(view, target, scale)
	_check_world_prices(view)
	_check_research_previews(view)
	await _check_order_routing(view)
	var host := root.get_node_or_null("CampaignHost")
	if host == null:
		failures.append("campaign host was not started")
	else:
		await _check_tech_catalogue(host)
	for message in failures:
		push_error(message)
	print("Trade and research sheet: %d failures" % failures.size())
	quit(0 if failures.is_empty() else 1)


func _check_view(view: Dictionary, target: Vector2i, scale: float) -> void:
	var viewport := SubViewport.new()
	viewport.size = target
	root.add_child(viewport)
	var shell := SHELL.instantiate()
	shell.map_scene = null
	shell.theme = shell.theme.duplicate()
	shell.theme.default_font_size = roundi(shell.theme.default_font_size * scale)
	viewport.add_child(shell)
	shell.set_sheet_open(true)

	var trade := TRADE.new()
	shell.sheet_host.add_child(trade)
	trade.set_campaign_view(view)
	_expect(trade.get_child(1).text == "Imports £14k a month", "JS imports total")
	_expect(trade.get_child(2).text == "Exports £1.3k a month", "JS exports total")
	_expect(trade.get_child(4).text == "Grain · £4.0k", "JS top import valued at world price")
	_expect(trade.get_child(5).text == "Timber · £2.8k", "JS second import ranked by value")
	_expect(trade.get_child(12).text == "Fabric · £13k", "JS top export valued at world price")
	_expect(trade.get_child(14).text == "Clothes · £1.1k\nTo sphere partner. No tariff.", "JS sphere export threshold")
	await process_frame
	_check_width(trade, target)
	trade.free()

	var research := RESEARCH.new()
	research.configure(Callable(), _record_order)
	shell.sheet_host.add_child(research)
	research.set_campaign_view(view)
	_expect(research.get_child(1).text == "Research points 18.8 a month", "JS monthly points")
	_expect(research.get_child(2).text == "Banked 21289 points", "JS banked points")
	_expect(research.get_child(3).text == "Known studies 3 of 69", "JS known studies")
	_expect(research.get_child(6).text == "Queue (0 of 5)", "JS queue capacity")
	_expect(_has_label(research, "Mechanized spinning · Factories make 10% more. · 1836 · 400 points · Minister’s pick"),
		"JS minister's study with its effect sentence")
	_expect(_has_label(research, "Private banking · Tax collection rises by 5 points. · 1836 · Known"),
		"JS completed study with its effect sentence")
	_expect(_has_label(research, "Post-Napoleonic drill · Our soldiers hit 10% harder in attack. · 1836 · 400 points"),
		"JS available study with its effect sentence")

	var with_queue := view.duplicate(true)
	with_queue.nation.resQ = ["mil_drill", "army_mass"]
	research.set_campaign_view(with_queue)
	_expect(research.get_child(7).text ==
		"1. Post-Napoleonic drill · Our soldiers hit 10% harder in attack. · 400 points", "JS queued study")
	await process_frame
	_check_width(research, target)
	for button: Button in research.find_children("*", "Button", true, false):
		_expect(button.size.x >= 48 and button.size.y >= 48, "Order touch target is 48")
	var first_row: HBoxContainer = research.get_child(8)
	var first: Button = first_row.get_child(1)
	var second: Button = first_row.get_child(2)
	_expect(first.disabled and not first.tooltip_text.is_empty(), "First queued study cannot move up")
	_expect(second.size.x >= 48 and second.size.y >= 48, "Second queue button is 48")
	_expect(with_queue.nation.resQ == ["mil_drill", "army_mass"], "CampaignView is read-only")
	viewport.queue_free()


func _check_world_prices(view: Dictionary) -> void:
	var changed := view.duplicate(true)
	changed["world"]["price"]["grain"] = 2.0
	var trade := TRADE.new()
	root.add_child(trade)
	trade.set_campaign_view(changed)
	_expect(trade.get_child(4).text == "Grain · £6.4k", "World price drives the import total")
	var pending := view.duplicate(true)
	pending["nation"].erase("_tIm")
	trade.set_campaign_view(pending)
	_expect(trade.get_child(4).text == "Trade figures appear after the next month.",
		"Missing trade figures wait for the next month")
	trade.free()


func _check_research_previews(view: Dictionary) -> void:
	var current := view.duplicate(true)
	current["nation"]["res"] = "mil_drill"
	current["nation"]["rp"] = 120
	var research := RESEARCH.new()
	research.configure(_preview_cost, Callable())
	root.add_child(research)
	research.set_campaign_view(current)
	_expect(_has_label(research, "Under way Post-Napoleonic drill"), "Current study comes from the view")
	_expect(_has_label(research, "Our soldiers hit 10% harder in attack."),
		"Current study shows its effect sentence")
	_expect(_has_label(research, "Progress 120 of 500"), "Preview sets the live study cost")
	_expect(_has_label(research, "About 21 months at this pace."), "Months left use the live cost")
	var queued := view.duplicate(true)
	queued["nation"]["resQ"] = ["mil_drill"]
	research.configure(_preview_cost, Callable())
	research.set_campaign_view(queued)
	_expect(_has_label(research,
		"1. Post-Napoleonic drill · Our soldiers hit 10% harder in attack. · 500 points"),
		"Queue row shows the preview cost")
	research.configure(Callable(), Callable())
	research.set_campaign_view(queued)
	_expect(_has_label(research,
		"1. Post-Napoleonic drill · Our soldiers hit 10% harder in attack. · 400 points"),
		"Without a preview the view cost stands")
	research.free()


func _check_order_routing(view: Dictionary) -> void:
	root.size = Vector2i(915, 1200)
	root.content_scale_size = Vector2i(915, 1200)
	var research := RESEARCH.new()
	research.configure(_preview_cost, _record_order)
	root.add_child(research)
	orders.clear()
	research.set_campaign_view(view)
	await process_frame
	var start: Button = research.get_child(5).get_child(0)
	_expect(start.text == "Start Mechanized spinning", "Idle screen offers the minister's pick")
	await _tap(start)
	_expect(orders == [{"kind": "research", "tech": "mech_spin"}], "The pick goes through ExecCommand")
	_expect(research.get_node("OrderResult").text == "Queue order updated.", "Order feedback")
	_expect(view.nation.res == null and view.nation.resQ.is_empty(), "The fixture view is unchanged")
	var queued := view.duplicate(true)
	queued["nation"]["resQ"] = ["mil_drill", "army_mass"]
	research.set_campaign_view(queued)
	await process_frame
	var row: HBoxContainer = null
	for child in research.get_children():
		if child is Label and (child as Label).text.begins_with("1. Post-Napoleonic drill · "):
			row = research.get_child(child.get_index() + 1) as HBoxContainer
	if row == null:
		failures.append("No queued study buttons to tap")
	else:
		orders.clear()
		await _tap(row.get_child(2))
		_expect(orders == [{"kind": "researchQueue", "op": "move", "tech": "mil_drill", "direction": 1}],
			"Queue move goes through ExecCommand from a finger")
		_expect(research.get_node("OrderResult").text == "Queue order updated.", "Queue order feedback")
		_expect(queued.nation.resQ == ["mil_drill", "army_mass"], "View is read-only")
	research.set_campaign_view(view)
	await process_frame
	var missing := RESEARCH.new()
	root.add_child(missing)
	missing.set_campaign_view(view)
	var disabled: Button = missing.get_child(5).get_child(0)
	_expect(disabled.disabled and disabled.tooltip_text == "Research orders are unavailable in this campaign view.",
		"Without a command adapter an order says why it is disabled")
	missing.free()
	research.free()


## Every study from the real data file, on a real new game, says a full plain sentence and no raw code.
func _check_tech_catalogue(host: Node) -> void:
	host.call("StartNewGame", 7, "OTT")
	var view: Dictionary = host.call("GetCampaignView")
	var path := ProjectSettings.globalize_path("res://../data/game/TECHS.json")
	var raw: Variant = JSON.parse_string(FileAccess.get_file_as_string(path))
	if not raw is Array or (raw as Array).is_empty():
		failures.append("Could not read data/game/TECHS.json")
		return
	var research := RESEARCH.new()
	root.add_child(research)
	research.set_campaign_view(view)
	await process_frame
	var codes := PackedStringArray()
	for tech: Dictionary in raw:
		for key: String in tech.get("fx", {}):
			if not key in codes:
				codes.append(key)
	var raw_code := RegEx.new()
	raw_code.compile("\\b(%s)\\b" % "|".join(codes))
	for tech: Dictionary in raw:
		var study := str(tech["n"])
		var row := _study_label(research, study)
		if row.is_empty():
			failures.append("No study row for %s in a real new game" % study)
			continue
		var expected := _plain_effect(tech.get("fx", {}))
		_expect(row.begins_with("%s · %s · " % [study, expected]),
			"Study row for %s says a full sentence: %s" % [study, row])
		_expect(raw_code.search(row) == null, "Study row for %s holds a raw effect code: %s" % [study, row])
		_expect(expected.contains(" ") and expected.ends_with("."), "Study %s has a full sentence" % study)
	_expect(_study_label(research, "Mass conscription").begins_with(
		"Mass conscription · Mobilization calls up 40% more men. · "), "Mass conscription says 40%")
	_expect(_study_label(research, "Private banking").begins_with(
		"Private banking · Tax collection rises by 5 points. · "), "Private banking says the tax sentence only")
	_expect(_study_label(research, "Romanticism").begins_with(
		"Romanticism · No effect in this version yet. · "), "Romanticism says it has no effect yet")
	research.free()


func _study_label(sheet: Control, study: String) -> String:
	var prefix := study + " · "
	for child in sheet.get_children():
		if child is Label and (child as Label).text.begins_with(prefix):
			return (child as Label).text
	return ""


func _plain_effect(fx: Dictionary) -> String:
	var parts := PackedStringArray()
	for key: String in fx:
		var value: Variant = fx[key]
		if key in ["inv", "pres", "colony"]:
			continue
		elif key == "unit":
			parts.append("Unlocks %s." % tr("RESEARCH_UNIT_" + str(value).to_upper()))
		elif key == "good":
			parts.append("Unlocks %s." % tr("GD20B_GOOD_" + str(value).to_upper()))
		elif key == "rail":
			parts.append("Railways can reach level %d." % int(value))
		elif key == "growth":
			parts.append("The population grows %s%% faster a month." % String.num(float(value) * 100.0))
		elif key == "mob":
			parts.append("Mobilization calls up %d%% more men." % (2 * roundi(float(value) * 100.0)))
		elif key == "lit":
			parts.append("More people learn to read.")
		elif key == "mil":
			parts.append("The people are calmer.")
		elif SAY_PERCENT.has(key):
			parts.append(SAY_PERCENT[key] % roundi(float(value) * 100.0))
	return "No effect in this version yet." if parts.is_empty() else " ".join(parts)


func _check_width(sheet: Control, target: Vector2i) -> void:
	var bounds := Rect2(Vector2.ZERO, Vector2(target))
	var rect := sheet.get_global_rect()
	_expect(rect.position.x >= 0 and rect.end.x <= bounds.end.x, "%s horizontal fit" % target)
	for row: Control in sheet.get_children():
		_expect(row.get_global_rect().end.x <= rect.end.x, "%s row horizontal fit" % target)


func _has_label(sheet: Control, expected: String) -> bool:
	for child in sheet.get_children():
		if child is Label and child.text == expected:
			return true
	return false


func _preview_cost(tech: String) -> Dictionary:
	if tech == "mil_drill":
		return {"ok": true, "cost": 500}
	return {"ok": false}


func _record_order(order: Dictionary) -> Dictionary:
	orders.append(order)
	return {"ok": true, "txt": "Queue order updated."}


func _tap(button: Control) -> void:
	if button == null:
		failures.append("No button to tap")
		return
	var at := root.get_final_transform() * button.get_global_rect().get_center()
	await _touch(at, true)
	var drag := InputEventScreenDrag.new()
	drag.position = at + JITTER
	drag.relative = JITTER
	Input.parse_input_event(drag)
	await process_frame
	await _touch(at + JITTER, false)


func _touch(at: Vector2, pressed: bool) -> void:
	var event := InputEventScreenTouch.new()
	event.position = at
	event.pressed = pressed
	Input.parse_input_event(event)
	for frame in 3:
		await process_frame


func _expect(condition: bool, message: String) -> void:
	if not condition:
		failures.append(message)
