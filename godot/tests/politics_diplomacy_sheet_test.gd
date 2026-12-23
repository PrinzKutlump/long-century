extends SceneTree

const SHELL = preload("res://ui/shell.tscn")
const POLITICS_SHEET = preload("res://ui/politics_sheet.gd")
const DIPLOMACY_SHEET = preload("res://ui/diplomacy_sheet.gd")
const FIXTURE := "res://tests/fixtures/campaign_view_seed7.json"

var failures: Array[String] = []


func _initialize() -> void:
	call_deferred("_run")


func _run() -> void:
	var fixture: Variant = JSON.parse_string(FileAccess.get_file_as_string(FIXTURE))
	if not fixture is Dictionary or not fixture.has_all(["politics", "diplomacy", "world"]):
		push_error("Expanded campaign view fixture could not be read")
		quit(1)
		return
	for target in [Vector2i(915, 412), Vector2i(640, 360)]:
		for text_scale in [1.0, 1.25]:
			await _check_layout(target, text_scale, fixture)
	_check_modernisation_orders()
	_check_nation_orders()
	for failure in failures:
		push_error(failure)
	print("Politics and diplomacy sheets: %d failures" % failures.size())
	quit(0 if failures.is_empty() else 1)


func _check_layout(target: Vector2i, text_scale: float, fixture: Dictionary) -> void:
	var viewport := SubViewport.new()
	viewport.size = target
	root.add_child(viewport)
	var shell := SHELL.instantiate()
	shell.map_scene = null
	shell.theme = shell.theme.duplicate()
	shell.theme.default_font_size = roundi(shell.theme.default_font_size * text_scale)
	viewport.add_child(shell)
	shell.set_sheet_open(true)

	var politics := POLITICS_SHEET.new()
	var diplomacy := DIPLOMACY_SHEET.new()
	shell.sheet_host.add_child(politics)
	shell.sheet_host.add_child(diplomacy)
	var with_rows: Dictionary = fixture.duplicate(true)
	with_rows["politics"]["reforms"] = [{"id": "vote", "kind": "p", "name": "Franchise", "can": false,
		"why": "", "level": int(fixture["nation"]["reforms"]["vote"]),
		"levels": ["Landed", "Wealth-weighted", "Universal male", "Universal"]}]
	politics.set_campaign_view(with_rows)
	var with_menus: Dictionary = fixture.duplicate(true)
	with_menus["menus"] = _diplomacy_view(true)["menus"]
	diplomacy.set_campaign_view(with_menus)
	await process_frame
	await process_frame

	var context := "%s at %d%% text" % [target, roundi(text_scale * 100)]
	var sheet: Control = shell.get_node("Sheet")
	var nation: Dictionary = fixture["nation"]
	var chamber := floori(float(fixture["politics"]["upperHouse"]["CON"]) * 100.0 + 0.5)
	var franchise: Array = ["Landed", "Wealth-weighted", "Universal male", "Universal"]
	for page: Control in [politics, diplomacy]:
		for control: Control in _controls(page):
			_expect(control.get_global_rect().end.x <= sheet.get_global_rect().end.x, context + ": " + control.name)
	_expect(_has_line(politics, "%d months" % int(nation["elect"])), context + ": election month")
	_expect(_has_line(politics, "Support in the chamber: %d%%" % chamber), context + ": chamber support")
	_expect(_has_line(politics, "Conservative %d%%" % floori(float(nation["lastVote"]["CON"]) * 100.0 + 0.5)),
		context + ": last election share")
	_expect(_reform_level(politics, "vote") == franchise[int(nation["reforms"]["vote"])], context + ": franchise")
	_expect(_has_line(diplomacy, "Our infamy: %.1f of 25" % float(nation["infamy"])), context + ": infamy")
	_expect(_has_line(politics, "No movement threatens the state."), context + ": movements")
	_expect(diplomacy.find_child("Relation_AAA", true, false) != null, context + ": relations list")
	politics.set_campaign_view({})
	_expect(not _has_line(politics, "39 months"), context + ": stale values")
	viewport.queue_free()


func _check_modernisation_orders() -> void:
	var nation := {"n": "Switzerland", "gov": "dem", "ideo": "CON", "elect": 39, "cit": "limited",
		"civ": false, "modern": 10.0, "rp": 200.0, "modRef": ["a1"], "reforms": {}}
	var politics := POLITICS_SHEET.new()
	var sent: Array[Dictionary] = []
	politics.exec_command = func(command: Dictionary) -> Dictionary:
		sent.append(command.duplicate())
		return {"ok": true, "txt": "Modernisation order accepted."}
	politics.set_campaign_view({"nation": nation, "politics": {}})
	_expect(_has_line(politics, "Progress: 10%"), "modernisation progress")
	_expect(_has_line(politics, "Research points: 200"), "modernisation points")
	_expect(_has_text(politics, "Not enough research points."), "disabled reform reason")
	_find_button(politics, "Enact").pressed.emit()
	_expect(sent == [{"kind": "reform", "reform": "e1"}], "reform goes through the command callable")
	_expect(_has_line(politics, "Modernisation order accepted."), "reform answer is shown")
	politics.free()


func _diplomacy_view(rel_ok: bool) -> Dictionary:
	var ask := {"ok": rel_ok, "why": "Would accept." if rel_ok else "Would refuse."}
	var nation := {"n": "Switzerland", "overlord": "AAA", "war": [], "rel": {"AAA": 5.0}, "infamy": 0.0}
	var other := {"n": "Aland", "gov": "Democracy", "great": false, "pop": 100.0, "provinces": 1, "rank": 2,
		"pres": 1.0, "industry": 1.0, "military": 1.0, "brigades": 1.0, "ships": 0.0,
		"asks": {"improve": ask, "ally": ask, "guarantee": ask, "influence": ask}}
	return {"country": "SWI", "nation": nation, "diplomacy": {"facts": {"AAA": {"rel": 5, "relBack": 4}}},
		"world": {}, "menus": {"names": {"AAA": "Aland"}, "nations": {"AAA": other, "SWI": other},
		"powers": [], "claims": [], "wars": []}}


func _check_nation_orders() -> void:
	var diplomacy := DIPLOMACY_SHEET.new()
	var sent: Array[Dictionary] = []
	diplomacy.exec_command = func(command: Dictionary) -> Dictionary:
		sent.append(command.duplicate())
		return {"ok": true, "txt": "Order accepted."}
	diplomacy.set_campaign_view(_diplomacy_view(true))
	diplomacy.open_nation("AAA")
	for action: String in ["improveDo", "ally", "guarantee"]:
		(diplomacy.find_child("Act_%s" % action, true, false) as Button).pressed.emit()
	var expected: Array[Dictionary] = []
	for action: String in ["improveDo", "ally", "guarantee"]:
		expected.append({"kind": "diplomacy", "action": action, "target": "AAA"})
	_expect(sent == expected, "the nation page sends diplomacy commands")
	_expect(_has_line(diplomacy, "Order accepted."), "the answer is shown")
	(diplomacy.find_child("Subject_compact", true, false) as Button).pressed.emit()
	_expect(sent.back() == {"kind": "subject", "target": "AAA", "term": "compact"}, "subject terms are sent")
	diplomacy.set_campaign_view(_diplomacy_view(false))
	_expect((diplomacy.find_child("Act_ally", true, false) as Button).disabled, "a refusal greys the button")
	_expect(_has_line(diplomacy, "Would refuse."), "the reason is visible before the order")
	diplomacy.free()


func _has_line(page: Control, value: String) -> bool:
	for control: Control in _controls(page):
		if control is Label and (control as Label).text == value:
			return true
		if control.has_meta("plain") and str(control.get_meta("plain")) == value:
			return true
	return false


func _reform_level(page: Control, id: String) -> String:
	var row := page.find_child("Reform_" + id, true, false)
	if row == null:
		return ""
	return (row.find_child("Detail", true, false) as Label).text


func _has_text(page: Control, fragment: String) -> bool:
	for control: Control in _controls(page):
		if control is Label and fragment in (control as Label).text:
			return true
	return false


func _find_button(page: Control, text: String, enabled: bool = true) -> Button:
	for control: Control in _controls(page):
		if control is Button and (control as Button).text == text and (control as Button).disabled != enabled:
			return control as Button
	return null


func _controls(page: Control) -> Array[Control]:
	var out: Array[Control] = []
	var stack: Array[Node] = [page]
	while not stack.is_empty():
		var node: Node = stack.pop_back()
		if node is Control:
			out.append(node)
		for i in range(node.get_child_count() - 1, -1, -1):
			stack.append(node.get_child(i))
	return out


func _expect(condition: bool, message: String) -> void:
	if not condition:
		failures.append(message)
