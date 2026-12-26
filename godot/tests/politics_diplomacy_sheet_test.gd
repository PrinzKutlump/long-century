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
	await _check_decisions()
	await _check_voters_decide()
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
	politics.set_campaign_view(fixture)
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
	_expect(_has_line(politics, "Next election: %d months" % int(nation["elect"])), context + ": election month")
	_expect(_has_line(politics, "Support in the chamber: %d%%" % chamber), context + ": chamber support")
	_expect(_has_line(politics, "Conservatives: %d%%" % floori(float(nation["lastVote"]["CON"]) * 100.0 + 0.5)),
		context + ": last election share")
	_expect(_has_line(politics, "Franchise: %s" % franchise[int(nation["reforms"]["vote"])]), context + ": franchise")
	_expect(_has_line(diplomacy, "Infamy: %.1f of 25" % float(nation["infamy"])), context + ": infamy")
	_expect(_has_line(politics, "No movement threatens the state."), context + ": movements")
	_expect(_has_text(diplomacy, "NED: %d · Their rating: %d" % [int(facts["NED"]["rel"]), int(facts["NED"]["relBack"])]),
		context + ": two-way ratings")
	_expect(_has_text(diplomacy, "PRU: %d · Their rating: %d" % [int(facts["PRU"]["rel"]), int(facts["PRU"]["relBack"])]),
		context + ": negative relations")
	_expect(_has_line(diplomacy, "Causes for war"), context + ": causes section")

	politics.set_campaign_view({})
	_expect(not _has_line(politics, "Next election: 39 months"), context + ": stale values")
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
	_expect(_has_line(politics, "Modernisation: 10% of 100"), "modernisation progress")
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


## O6 (#2188): the decisions and the government choice on the Laws page, with real finger taps.
func _check_decisions() -> void:
	Input.set_emulate_touch_from_mouse(true)
	root.size = Vector2i(915, 900)  # taps are in window coordinates, so the whole page must be inside
	root.content_scale_size = Vector2i(915, 900)
	var view := _reform_view("abs", "REA", 0)
	view["politics"]["taken"] = ["Westernize"]
	var sheet := POLITICS_SHEET.new()
	root.add_child(sheet)
	sheet.set_anchors_and_offsets_preset(Control.PRESET_FULL_RECT)
	var sent: Array[Dictionary] = []
	sheet.exec_command = func(command: Dictionary) -> Dictionary:
		sent.append(command.duplicate())
		return {"ok": false, "why": "Only absolute monarchies."}
	sheet.set_campaign_view(view)
	await process_frame
	await process_frame
	_expect(_has_line(sheet, tr("POLITICS_NATIONAL_DECISIONS")), "decisions heading is on the page")
	_expect(_place(sheet, "Decide_const") < _place(sheet, "Decide_bank"), "the open decision comes first")
	_expect(_has_text(sheet, "Needs Central banking."), "a shut decision says why in words on the card")
	var bank := _button(sheet, "Decide_bank")
	_expect(bank != null and bank.disabled, "a shut decision's button is greyed out")
	_expect(_has_line(sheet, tr("POLITICS_ALREADY_DECIDED") % "Westernize"), "the taken decisions are listed")
	_expect(_has_line(sheet, "In power: Reactionaries"), "the party in power is named in the plural")
	for control: Control in _controls(sheet):
		if control is Label:
			_expect(not "Reactionarys" in (control as Label).text, "no line prints Reactionarys")
	var decide := _button(sheet, "Decide_const")
	var confirm := _button(sheet, "Confirm_const")
	var later := _button(sheet, "NotNow_const")
	if decide == null or confirm == null or later == null:
		_expect(false, "the decision card is missing its buttons")
		sheet.free()
		return
	await _tap(decide)
	_expect(sent.is_empty(), "one tap on Decide sends no order")
	_expect(confirm.visible and later.visible, "the card asks once more before it sends")
	await _tap(later)
	_expect(sent.is_empty() and decide.visible and not confirm.visible, "Not now brings Decide back")
	await _tap(decide)
	await _tap(confirm)
	_expect(sent == [{"kind": "decision", "id": "const"}], "only Confirm sends the decision order")
	_expect(_has_line(sheet, "Only absolute monarchies."), "a refusal shows its why on the card")
	var party := _button(sheet, "Party_CON")
	var in_power := _button(sheet, "Party_REA")
	_expect(party != null and not party.disabled, "a party out of power can be appointed")
	_expect(in_power != null and in_power.disabled and in_power.theme_type_variation == "Primary",
		"the party in power is lit and cannot be pressed")
	if party == null:
		sheet.free()
		return
	await _tap(party)
	_expect(sent == [{"kind": "decision", "id": "const"}, {"kind": "government", "party": "CON"}],
		"a party button sends the government order")
	sheet.free()


## A constitution with elections: the voters, not the player, choose who governs.
func _check_voters_decide() -> void:
	var sheet := POLITICS_SHEET.new()
	root.add_child(sheet)
	sheet.set_anchors_and_offsets_preset(Control.PRESET_FULL_RECT)
	sheet.set_campaign_view(_reform_view("dem", "CON", 39))
	await process_frame
	await process_frame
	var locked := true
	for id: String in ["REA", "CON", "LIB"]:
		var button := _button(sheet, "Party_" + id)
		locked = locked and button != null and button.disabled
	_expect(locked, "with elections, no party button can be pressed")
	_expect(_has_line(sheet, tr("POLITICS_VOTERS_DECIDE")), "the constitution says the voters decide")
	var taken := sheet.find_child("Taken", true, false) as Label
	_expect(taken != null and not taken.visible, "the taken line is hidden when nothing was taken")
	sheet.free()


## A small campaign view for the Laws page: one open and one shut decision, three parties.
func _reform_view(gov: String, ideo: String, elect: int) -> Dictionary:
	return {"nation": {"n": "Testland", "gov": gov, "ideo": ideo, "elect": elect, "cit": "res",
			"civ": true, "reforms": {}, "modRef": []},
		"politics": {"upperHouse": {}, "movements": [], "govElect": 1 if elect > 0 else 0,
			"decisions": [
				{"id": "bank", "name": "Establish a central bank", "text": "Tax collection +8%.",
					"state": "cond", "why": "Needs Central banking."},
				{"id": "const", "name": "Grant a constitution", "text": "A parliament follows.",
					"state": "ok", "why": ""}],
			"taken": [], "parties": [{"id": "REA", "name": "Reactionary"},
				{"id": "CON", "name": "Conservative"}, {"id": "LIB", "name": "Liberal"}]}}


## A real finger on a button, as event_card_touch_test.gd does it.
func _tap(button: Button) -> void:
	var at := button.get_global_rect().get_center()
	for down: bool in [true, false]:
		var touch := InputEventScreenTouch.new()
		touch.pressed = down
		touch.position = at
		Input.parse_input_event(touch)
		await process_frame
		await process_frame
	await process_frame


func _button(page: Control, node_name: String) -> Button:
	return page.find_child(node_name, true, false) as Button


## Where a named control sits on the page, so one thing can be checked to stand before another.
func _place(page: Control, node_name: String) -> int:
	return _controls(page).find_custom(func(control: Control) -> bool: return control.name == node_name)


func _has_line(page: Control, value: String) -> bool:
	for control: Control in _controls(page):
		if control is Label and (control as Label).text == value:
			return true
	return false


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
