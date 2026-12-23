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
	_check_stance_forwarding()
	_check_modernisation_orders()
	_check_subject_stance_orders()
	_check_stance_orders()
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
	diplomacy.set_campaign_view(fixture)
	await process_frame
	await process_frame

	var context := "%s at %d%% text" % [target, roundi(text_scale * 100)]
	var sheet: Control = shell.get_node("Sheet")
	var nation: Dictionary = fixture["nation"]
	var facts: Dictionary = fixture["diplomacy"]["facts"]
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
	_expect(_has_line(diplomacy, "Infamy: %.1f of 25" % float(nation["infamy"])), context + ": infamy")
	_expect(_has_line(politics, "No movement threatens the state."), context + ": movements")
	_expect(_has_text(diplomacy, "NED: %d · Their rating: %d" % [int(facts["NED"]["rel"]), int(facts["NED"]["relBack"])]),
		context + ": two-way ratings")
	_expect(_has_text(diplomacy, "PRU: %d · Their rating: %d" % [int(facts["PRU"]["rel"]), int(facts["PRU"]["relBack"])]),
		context + ": negative relations")
	_expect(_has_line(diplomacy, "Causes for war"), context + ": causes section")

	politics.set_campaign_view({})
	_expect(not _has_line(politics, "39 months"), context + ": stale values")
	viewport.queue_free()


func _check_stance_forwarding() -> void:
	var diplomacy := DIPLOMACY_SHEET.new()
	var sent: Array[Dictionary] = []
	var payload := {"stance": "example", "target": "example"}
	_expect(not diplomacy.submit_stance(payload)["ok"], "missing command handler reports failure")
	diplomacy.exec_command = func(command: Dictionary) -> Dictionary:
		sent.append(command.duplicate())
		return {"ok": false, "why": "Example engine rejection"}
	var result: Dictionary = diplomacy.submit_stance(payload)
	_expect(sent == [payload], "stance reaches the command callable exactly once")
	_expect(result.get("why") == "Example engine rejection", "engine rejection is returned")
	diplomacy.free()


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


func _check_subject_stance_orders() -> void:
	var fact := {"rel": 5, "relBack": 4, "ally": false, "weGuar": false, "sphere": null,
		"overlord": null, "truce": 0, "atWar": false}
	var nation := {"n": "Switzerland", "overlord": "AAA", "ally": [], "war": [], "truce": {},
		"sphere": null, "rel": {"AAA": 5.0}, "infamy": 0.0, "reforms": {}}
	var diplomacy := DIPLOMACY_SHEET.new()
	var sent: Array[Dictionary] = []
	diplomacy.exec_command = func(command: Dictionary) -> Dictionary:
		sent.append(command.duplicate())
		return {"ok": true, "txt": "A fiscal compact is agreed."}
	diplomacy.set_campaign_view({"country": "SWI", "month": 1200, "nation": nation,
		"diplomacy": {"facts": {"AAA": fact}}, "world": {}})
	_expect(_has_line(diplomacy, "Terms with AAA"), "subject stance row")
	_find_button(diplomacy, "Fiscal compact").pressed.emit()
	_expect(sent == [{"kind": "subject", "target": "AAA", "term": "compact"}],
		"subject stance goes through the command callable")
	_expect(_has_line(diplomacy, "A fiscal compact is agreed."), "subject answer is shown")
	diplomacy.exec_command = func(_command: Dictionary) -> Dictionary:
		return {"ok": false, "why": "There is no active subject relationship."}
	_find_button(diplomacy, "Independence").pressed.emit()
	_expect(_has_line(diplomacy, "There is no active subject relationship."), "subject refusal is shown")
	diplomacy.free()


func _check_stance_orders() -> void:
	var fact := {"rel": 5, "relBack": 4, "ally": false, "weGuar": false, "sphere": null,
		"overlord": null, "truce": 0, "atWar": false}
	var nation := {"n": "Switzerland", "overlord": null, "ally": [], "war": [], "truce": {},
		"sphere": null, "rel": {"AAA": 5.0, "BBB": 1.0}, "infamy": 0.0, "reforms": {}}
	var diplomacy := DIPLOMACY_SHEET.new()
	var sent: Array[Dictionary] = []
	diplomacy.exec_command = func(command: Dictionary) -> Dictionary:
		sent.append(command.duplicate())
		return {"ok": true, "txt": "Order accepted."}
	diplomacy.set_campaign_view({"country": "SWI", "month": 1200, "nation": nation,
		"diplomacy": {"facts": {"AAA": fact, "BBB": fact}}, "world": {}})
	var actions := {
		"Improve relations": "improveDo", "Alliance": "ally",
		"Guarantee": "guarantee", "Build influence": "influenceDo",
	}
	for label: String in actions:
		_find_button(diplomacy, label).pressed.emit()
	var expected: Array[Dictionary] = []
	for action: String in actions.values():
		expected.append({"kind": "diplomacy", "action": action, "target": "AAA"})
	_expect(sent == expected, "the four stances send diplomacy commands")
	_expect(_has_line(diplomacy, "Order accepted."), "stance answer is shown")
	var picker := diplomacy.find_child("StanceTarget", true, false) as OptionButton
	picker.select(1)
	_find_button(diplomacy, "Improve relations").pressed.emit()
	_expect(sent.back().get("target") == picker.get_item_text(1), "stance target follows the picker")
	var war := _find_button(diplomacy, tr("DIP_WAR_BUTTON"), false)
	_expect(war != null and war.disabled, "declare war stays disabled without a claim")
	_expect(_has_line(diplomacy, tr("DIP_WAR_NO_CAUSE")), "declare war reason is visible text")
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
