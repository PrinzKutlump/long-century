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
		"diplomacy": {"facts": {"AAA": fact}}, "world": {}, "menus": {"names": {"AAA": "Aland"},
		"nations": {}, "powers": [], "claims": causes, "wars": []}}


func _claim(infamy: float, index: float) -> Dictionary:
	return {"t": "AAA", "k": "annex", "prov": null, "why": "Ancestral claim", "infamy": infamy, "index": index}


func _sheet(view: Dictionary, sent: Array) -> Node:
	var diplomacy := DIPLOMACY_SHEET.new()
	diplomacy.exec_command = func(command: Dictionary) -> Dictionary:
		sent.append(command.duplicate())
		return {"ok": true, "txt": "War is declared."}
	diplomacy.set_campaign_view(view)
	return diplomacy


func _check_no_claim() -> void:
	var diplomacy := _sheet(_view(0.0, []), [])
	_expect(diplomacy.find_child("Declare", true, false) == null, "no claim: no Declare button")
	_expect(_has_line(diplomacy, "We have no cause for war. Fabricate one: tap a neighbour's province on the map."),
		"no claim: reason is visible text")
	diplomacy.free()


func _check_confirm_flow() -> void:
	var sent: Array = []
	var diplomacy := _sheet(_view(3.0, [_claim(2.0, 0.0)]), sent)
	(diplomacy.find_child("Declare", true, false) as Button).pressed.emit()
	_expect(sent.is_empty(), "pressing Declare sends nothing")
	_expect(_has_text(diplomacy, tr("DIP_WAR_INFAMY") % [2.0, 5.0]), "confirm shows infamy and new total")
	(diplomacy.find_child("DialogConfirm", true, false) as Button).pressed.emit()
	_expect(sent == [{"kind": "declareWar", "target": "AAA", "claim": 0.0}], "confirm sends the order once")
	_expect(_has_line(diplomacy, "War is declared."), "war result is shown")
	diplomacy.free()


func _check_coalition_threshold() -> void:
	for case: Array in [[22.9, true], [22.7, false]]:
		var diplomacy := _sheet(_view(case[0], [_claim(2.2, 0.0)]), [])
		(diplomacy.find_child("Declare", true, false) as Button).pressed.emit()
		_expect(_has_text(diplomacy, tr("DIP_WAR_COALITION")) == case[1], "coalition warning at %.1f" % case[0])
		diplomacy.free()


func _has_text(page: Node, fragment: String) -> bool:
	for label: Label in page.find_children("*", "Label", true, false):
		if fragment in label.text:
			return true
	return false


func _has_line(page: Control, value: String) -> bool:
	for control: Control in _controls(page):
		if control is Label and (control as Label).text == value:
			return true
	return false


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
