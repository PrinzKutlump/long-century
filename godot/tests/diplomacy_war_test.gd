extends SceneTree

## PLAY4d (#2081): the Declare war button, its claim list, confirm panel and coalition warning.

const DIPLOMACY_SHEET = preload("res://ui/diplomacy_sheet.gd")
const ENGLISH = preload("res://ui/strings.en.translation")

var failures: Array[String] = []


func _initialize() -> void:
	call_deferred("_run")


func _run() -> void:
	TranslationServer.add_translation(ENGLISH)
	_check_no_claim()
	_check_confirm_flow()
	_check_coalition_threshold()
	for failure in failures:
		push_error(failure)
	print("Declare war sheet: %d failures" % failures.size())
	quit(0 if failures.is_empty() else 1)


func _view(infamy: float, causes: Array) -> Dictionary:
	var fact := {"rel": 5, "relBack": 4, "ally": false, "weGuar": false, "sphere": null,
		"overlord": null, "truce": 0, "atWar": false}
	var nation := {"n": "Switzerland", "overlord": null, "ally": [], "war": [], "truce": {},
		"sphere": null, "rel": {"AAA": 5.0}, "infamy": infamy, "reforms": {}}
	return {"country": "SWI", "month": 1200, "nation": nation,
		"diplomacy": {"facts": {"AAA": fact}, "casusBelli": causes}, "world": {}}


func _claim(infamy: float, index: float) -> Dictionary:
	return {"t": "AAA", "k": "annex", "prov": null, "why": "Ancestral claim", "infamy": infamy, "index": index}


func _check_no_claim() -> void:
	var diplomacy := DIPLOMACY_SHEET.new()
	diplomacy.exec_command = func(_command: Dictionary) -> Dictionary:
		return {"ok": false, "why": "unused"}
	diplomacy.set_campaign_view(_view(0.0, []))
	var war := _find_button(diplomacy, tr("DIP_WAR_BUTTON"), false)
	_expect(war != null and war.disabled, "no claim: button disabled")
	_expect(_has_line(diplomacy, tr("DIP_WAR_NO_CAUSE")), "no claim: reason is visible text")
	diplomacy.free()


func _check_confirm_flow() -> void:
	var diplomacy := DIPLOMACY_SHEET.new()
	var sent: Array[Dictionary] = []
	diplomacy.exec_command = func(command: Dictionary) -> Dictionary:
		sent.append(command.duplicate())
		return {"ok": true, "txt": "War is declared."}
	diplomacy.set_campaign_view(_view(3.0, [_claim(2.0, 0.0)]))
	var war := _find_button(diplomacy, tr("DIP_WAR_BUTTON"), true)
	_expect(war != null and not war.disabled, "with a claim: button enabled")
	_expect(_find_button(diplomacy, tr("DIP_WAR_NO_CAUSE"), true) == null, "with a claim: no reason shown")
	war.pressed.emit()
	_expect(sent.is_empty(), "pressing the button sends nothing")
	_find_button(diplomacy, tr("DIP_WAR_CLAIM_ROW") % ["Ancestral claim", 2.0], true).pressed.emit()
	_expect(sent.is_empty(), "choosing a claim sends nothing")
	_expect(_has_line(diplomacy, tr("DIP_WAR_INFAMY") % [2.0, 5.0]), "confirm shows infamy and new total")
	diplomacy.find_child("ConfirmWar", true, false).pressed.emit()
	_expect(sent == [{"kind": "declareWar", "target": "AAA", "claim": 0.0}], "confirm sends the order once")
	_expect(_has_line(diplomacy, "War is declared."), "war result is shown")
	diplomacy.free()


func _check_coalition_threshold() -> void:
	var diplomacy := DIPLOMACY_SHEET.new()
	diplomacy.exec_command = func(_command: Dictionary) -> Dictionary:
		return {"ok": false, "why": "unused"}
	diplomacy.set_campaign_view(_view(22.9, [_claim(2.2, 0.0)]))
	_find_button(diplomacy, tr("DIP_WAR_BUTTON"), true).pressed.emit()
	_find_button(diplomacy, tr("DIP_WAR_CLAIM_ROW") % ["Ancestral claim", 2.2], true).pressed.emit()
	_expect(_has_line(diplomacy, tr("DIP_WAR_COALITION")), "coalition warning at a total of 25.1")
	diplomacy.set_campaign_view(_view(22.7, [_claim(2.2, 0.0)]))
	_find_button(diplomacy, tr("DIP_WAR_BUTTON"), true).pressed.emit()
	_find_button(diplomacy, tr("DIP_WAR_CLAIM_ROW") % ["Ancestral claim", 2.2], true).pressed.emit()
	_expect(not _has_line(diplomacy, tr("DIP_WAR_COALITION")), "no coalition warning at a total of 24.9")
	diplomacy.free()


func _has_line(page: Control, value: String) -> bool:
	for control: Control in _controls(page):
		if control is Label and (control as Label).text == value:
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
		stack.append_array(node.get_children())
	return out


func _expect(condition: bool, label: String) -> void:
	if not condition:
		failures.append(label)
