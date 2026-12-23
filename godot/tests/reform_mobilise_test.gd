extends SceneTree

## PLAY4e (#2082): Pass buttons on reforms and Mobilise / Send home on the military sheet.

const POLITICS_SHEET = preload("res://ui/politics_sheet.gd")
const MILITARY_SHEET = preload("res://ui/military_sheet.gd")
const FIXTURE := "res://tests/fixtures/campaign_view_seed7.json"

var failures: Array[String] = []
var sent: Array = []


func _initialize() -> void:
	call_deferred("_run")


func _run() -> void:
	var fixture: Variant = JSON.parse_string(FileAccess.get_file_as_string(FIXTURE))
	if not fixture is Dictionary or not fixture.has_all(["politics", "military", "nation", "world", "units"]):
		push_error("Campaign fixture could not be read")
		quit(1)
		return
	await _check_pass_buttons(fixture)
	await _check_refusal_reason(fixture)
	await _check_mobilise_controls(fixture)
	for failure in failures:
		push_error(failure)
	print("Reform and mobilise buttons: %d failures" % failures.size())
	quit(0 if failures.is_empty() else 1)


func _check_pass_buttons(fixture: Dictionary) -> void:
	var view: Dictionary = fixture.duplicate(true)
	view["politics"]["reforms"] = _reform_rows(0, 2)
	var sheet := POLITICS_SHEET.new()
	root.add_child(sheet)
	sent.clear()
	sheet.exec_command = func(command: Dictionary) -> Dictionary:
		sent.append(command)
		return {"ok": true, "txt": "Passed."}
	sheet.set_campaign_view(view)
	await process_frame
	var passes := sheet.find_children("Pass", "Button", true, false)
	_expect(passes.size() == 1, "one Pass button, under the franchise row only (found %d)" % passes.size())
	if passes.size() == 1:
		passes[0].pressed.emit()
		(sheet.find_child("DialogConfirm", true, false) as Button).pressed.emit()
		_expect(sent.size() == 1 and sent[0] == {"kind": "law", "reform": "vote"}, "Pass sends one law order for vote")
	sheet.queue_free()
	await process_frame


## B597: the sheet draws reform rows from politics.reforms, which the host fills from the sim.
func _reform_rows(vote: int, press: int = -1) -> Array:
	var rows := [{"id": "vote", "kind": "p", "name": "Franchise", "level": vote, "can": true, "why": "",
		"levels": ["Landed", "Wealth-weighted", "Universal male", "Universal"]}]
	if press >= 0:
		rows.append({"id": "press", "kind": "p", "name": "Press", "level": press, "can": false, "why": "",
			"levels": ["State press", "Censored", "Free"]})
	return rows


func _check_refusal_reason(fixture: Dictionary) -> void:
	var view: Dictionary = fixture.duplicate(true)
	view["politics"]["reforms"] = _reform_rows(0)
	var sheet := POLITICS_SHEET.new()
	root.add_child(sheet)
	sheet.exec_command = func(_command: Dictionary) -> Dictionary:
		return {"ok": false, "why": "Parliament will not pass it yet."}
	sheet.set_campaign_view(view)
	await process_frame
	var passes := sheet.find_children("Pass", "Button", true, false)
	if passes.size() == 1:
		passes[0].pressed.emit()
		(sheet.find_child("DialogConfirm", true, false) as Button).pressed.emit()
		await process_frame
		_expect(_has_label(sheet, "Parliament will not pass it yet."), "refusal reason is shown under the row")
	else:
		_expect(false, "refusal test needs one Pass button")
	sheet.queue_free()
	await process_frame


func _check_mobilise_controls(fixture: Dictionary) -> void:
	var cases := {
		"null": null,
		"0": {"st": 0, "ph": 0, "tk": {}},
		"1": {"st": 1, "ph": 0, "tk": {}},
		"2": {"st": 2, "ph": 0, "tk": {}},
		"3": {"st": 3, "ph": 0, "tk": {}},
	}
	for name in cases:
		var view: Dictionary = fixture.duplicate(true)
		view["military"]["mobilization"] = cases[name]
		view["menus"] = {"military": {"mobPlan": {"now": 3, "units": 2, "men": 6.0, "why": ""}}}
		var sheet := MILITARY_SHEET.new()
		root.add_child(sheet)
		sent.clear()
		sheet.configure(func(command: Dictionary) -> Dictionary:
			sent.append(command)
			return {"ok": true, "txt": "Done."})
		sheet.show_campaign(view)
		await process_frame
		var mobilise := _buttons(sheet, tr("UI_MOBILISE")).size()
		var home := _buttons(sheet, tr("UI_SEND_HOME")).size()
		var going := _has_label(sheet, tr("UI_ARMY_GOING_HOME"))
		var context := "stage %s" % name
		if name == "null" or name == "0":
			_expect(mobilise == 1 and home == 0 and not going, context + ": Mobilise only")
		elif name == "3":
			_expect(mobilise == 0 and home == 0 and going, context + ": going-home text, no button")
		else:
			_expect(mobilise == 0 and home == 1 and not going, context + ": Send home only")
		sheet.queue_free()
		await process_frame


func _buttons(node: Node, text: String) -> Array[Button]:
	var found: Array[Button] = []
	for child in node.find_children("*", "Button", true, false):
		if child.text == text:
			found.append(child)
	return found


func _has_label(node: Node, text: String) -> bool:
	for child in node.find_children("*", "Label", true, false):
		if child.text == text:
			return true
	return false


func _expect(condition: bool, message: String) -> void:
	if not condition:
		failures.append(message)
